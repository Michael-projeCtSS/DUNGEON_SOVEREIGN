using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.Architect.View;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

namespace DungeonSovereign.Dev
{
    /// <summary>
    /// CP042 (ISS-007): frame-hitch measurement of the real game in a standalone build. Started only by the command line
    /// (<c>-dsWalk -dsSeconds 900 -dsOut path.json</c>); otherwise the build plays normally. Unlike PerfHarness it does
    /// not stage fights: the necropolis plays its own expedition at timeScale 1 (NecropolisDirector, PartyRunner, the
    /// player's camera path). Every frame: unscaled frame time, CPU main/render and GPU time (FrameTimingManager), GC
    /// allocation in the frame, room and progression node. Every frame over the hitch threshold also keeps the profiler
    /// markers that cost the most in that frame (PlayerLoop phases and loading, activation, instantiation, shader,
    /// audio, NavMesh and GC markers available in a development build), so a hitch is attributed, not guessed.
    /// </summary>
    public sealed class WalkPerf : MonoBehaviour
    {
        public float seconds = 900f, hitchMs = 25f;
        public string outPath;

        static readonly string[] Keys =
        {
            "GC.Collect", "Shader", "CreateGPUProgram", "Activate", "Deactivate", "Instantiate", "Loading.", "Audio", "NavMesh", "Carve",
            "Destroy", "UIElements", "Animator", "Rebind", "Playable", "Physics.Sync", "AwakeFromLoad", "Light", "ReflectionProbe",
            "Texture", "Mesh.", "Particle", "VFX",
        };
        static readonly HashSet<string> Exact = new() { "PlayerLoop", "GC.Collect", "GC.Alloc", "Gfx.WaitForPresentOnGfxThread", "Gfx.PresentFrame", "Semaphore.WaitForSignal",
            "BehaviourUpdate", "LateBehaviourUpdate", "CoroutinesDelayedCalls", "Camera.Render", "RenderPipelineManager.DoRenderLoop_Internal()", "Inl_UniversalRenderPipeline.RenderSingleCameraInternal" };
        string markerNames = "";
        static readonly string[] Phases = { "Initialization.", "EarlyUpdate.", "FixedUpdate.", "PreUpdate.", "Update.", "PreLateUpdate.", "PostLateUpdate.", "TimeUpdate." };

        static string Arg(string name)
        {
            var a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length; i++) if (a[i] == name) return i < a.Length - 1 ? a[i + 1] : "";
            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Arg("-dsWalk") == null) return;
            Application.runInBackground = true;
            var w = new GameObject("WalkPerf").AddComponent<WalkPerf>();
            DontDestroyOnLoad(w.gameObject);
            if (Arg("-dsSeconds") is { } s && s.Length > 0) w.seconds = float.Parse(s, CultureInfo.InvariantCulture);
            w.outPath = Arg("-dsOut") ?? Path.Combine(Application.persistentDataPath, "walk_perf.json");
            w.profileDir = Arg("-dsProfile");
        }

        // CP042: the binary Unity Profiler log for 3 s after every room change and fight start (all threads, full
        // marker hierarchy), one .raw per window, read in the editor by tools/unity/u09/U09ProfileHitches.cs
        public string profileDir;
        float profileUntil = -1; int profileWindows; string lastRoom; object lastSim;

        void ProfileWindow(float t, string why)
        {
            if (string.IsNullOrEmpty(profileDir) || profileWindows >= 40) return;
            if (profileUntil < 0)
            {
                Directory.CreateDirectory(profileDir);
                UnityEngine.Profiling.Profiler.logFile = Path.Combine(profileDir, $"w{profileWindows:00}_{t:000}s_{why}");
                UnityEngine.Profiling.Profiler.enableBinaryLog = true;
                UnityEngine.Profiling.Profiler.enabled = true;
                profileWindows++;
            }
            profileUntil = t + 3f;
        }

        struct Frame { public float t, dt, cpu, render, gpu; public long gcAlloc; public int room, node; }
        struct Hitch { public float t, dt, cpu, render, gpu; public int room, node; public string top; public long gcAlloc; }

        readonly List<Frame> frames = new();
        readonly List<Hitch> hitches = new();
        readonly List<string> rooms = new(), nodes = new();
        readonly List<(string name, ProfilerRecorder rec)> markers = new();
        ProfilerRecorder gcAlloc, mainThread, totalMem, gfxMem;
        PartyRunner runner; NecropolisWorld world;
        float t0 = -1; bool done; int gc0;
        static readonly FrameTiming[] ft = new FrameTiming[1];

        void Start()
        {
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0; Time.timeScale = 1f;
            gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            mainThread = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
            totalMem = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            gfxMem = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Gfx Used Memory");
            // priority: the game's own DS.* markers, PlayerLoop phases, then engine markers by keyword; Default options sum every thread (render
            // thread shader/PSO work included); the first run (CP042 before) hit the cap before the phases
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            var descs = handles.Select(ProfilerRecorderHandle.GetDescription).Where(d => d.UnitType == ProfilerMarkerDataUnit.TimeNanoseconds).ToList();
            int Rank(ProfilerRecorderDescription d) =>
                d.Name.StartsWith("DS.") ? 0 : Phases.Any(p => d.Name.StartsWith(p)) && d.Name.Count(c => c == '.') == 1 ? 1 : Exact.Contains(d.Name) ? 2 : Keys.Any(k => d.Name.Contains(k)) ? 3 : 9;
            foreach (var d in descs.Where(d => Rank(d) < 9).OrderBy(Rank).Take(700))
                markers.Add((d.Name, ProfilerRecorder.StartNew(d.Category, d.Name, 1, ProfilerRecorderOptions.Default)));
            markerNames = string.Join("|", markers.Select(m => m.name));
            gc0 = System.GC.CollectionCount(0);
        }

        int Index(List<string> list, string s) { int i = list.IndexOf(s); if (i < 0) { list.Add(s); i = list.Count - 1; } return i; }

        void Update()
        {
            if (done) return;
            if (!runner) { runner = FindAnyObjectByType<PartyRunner>(); world = FindAnyObjectByType<NecropolisWorld>(); }
            if (!runner || runner.outcome == PartyRunner.Outcome.NotRun) return;
            if (t0 < 0) t0 = Time.realtimeSinceStartup;
            float t = Time.realtimeSinceStartup - t0, dt = Time.unscaledDeltaTime * 1000f;
            FrameTimingManager.CaptureFrameTimings();
            var f = new Frame { t = t, dt = dt, gcAlloc = gcAlloc.Valid ? gcAlloc.LastValue : 0, room = Index(rooms, world && world.Current != null ? world.Current.name : "-"), node = Index(nodes, runner.CurrentNode ?? "-") };
            if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { f.cpu = (float)ft[0].cpuMainThreadFrameTime; f.render = (float)ft[0].cpuRenderThreadFrameTime; f.gpu = (float)ft[0].gpuFrameTime; }
            if (t > 3f) frames.Add(f);
            string roomName = world && world.Current != null ? world.Current.name : "-";
            var sim = runner.encounter ? runner.encounter.Sim : null;
            if (t > 3f && roomName != lastRoom) ProfileWindow(t, "room");
            if (t > 3f && sim != null && sim != lastSim) ProfileWindow(t, "fight");
            lastRoom = roomName; lastSim = sim;
            if (profileUntil >= 0 && t > profileUntil)
            {
                UnityEngine.Profiling.Profiler.enabled = false; UnityEngine.Profiling.Profiler.enableBinaryLog = false; UnityEngine.Profiling.Profiler.logFile = "";
                profileUntil = -1;
            }
            if (t > 3f && dt > hitchMs)
            {
                // the markers' LastValue is the previous frame - the one whose duration unscaledDeltaTime reports
                var top = markers.Where(m => m.rec.Valid).Select(m => (m.name, ms: m.rec.LastValue * 1e-6)).Where(x => x.ms >= 0.5)
                                 .OrderByDescending(x => x.ms).Take(16).Select(x => $"{x.name}={x.ms.ToString("0.0", CultureInfo.InvariantCulture)}");
                hitches.Add(new Hitch { t = t, dt = dt, cpu = f.cpu, render = f.render, gpu = f.gpu, room = f.room, node = f.node, gcAlloc = f.gcAlloc, top = string.Join("; ", top) });
            }
            bool finished = runner.outcome is PartyRunner.Outcome.Cleared or PartyRunner.Outcome.Stuck or PartyRunner.Outcome.Timeout;
            if (finished || t > seconds) { done = true; Write(finished ? runner.outcome.ToString() : "time limit"); Quit(); }
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        static string F(double x) => double.IsNaN(x) || double.IsInfinity(x) ? "null" : x.ToString("0.###", CultureInfo.InvariantCulture);

        static string Stats(List<Frame> fs)
        {
            if (fs.Count == 0) return "{\"frames\": 0}";
            var d = fs.Select(f => (double)f.dt).OrderBy(x => x).ToList();
            double Q(double q) => d[(int)(q * (d.Count - 1))];
            double LowAvg(double frac) { int n = System.Math.Max(1, (int)(d.Count * frac)); return d.Skip(d.Count - n).Average(); }
            double avg = d.Average();
            return $"{{\"frames\": {d.Count}, \"fps\": {F(1000 / avg)}, \"fps_1pct_low\": {F(1000 / LowAvg(0.01))}, \"fps_01pct_low\": {F(1000 / LowAvg(0.001))}, " +
                   $"\"ft_avg_ms\": {F(avg)}, \"ft_p95_ms\": {F(Q(0.95))}, \"ft_p99_ms\": {F(Q(0.99))}, \"ft_max_ms\": {F(d[^1])}, " +
                   $"\"frames_over_25ms\": {d.Count(x => x > 25)}, \"frames_over_50ms\": {d.Count(x => x > 50)}, " +
                   $"\"cpu_main_ms_p50\": {F(Med(fs.Select(f => f.cpu)))}, \"cpu_render_ms_p50\": {F(Med(fs.Select(f => f.render)))}, \"gpu_ms_p50\": {F(Med(fs.Select(f => f.gpu)))}, " +
                   $"\"gc_alloc_kb_per_frame\": {F(fs.Average(f => f.gcAlloc) / 1024.0)}, \"gc_alloc_kb_max\": {F(fs.Max(f => f.gcAlloc) / 1024.0)}}}";
        }

        static double Med(IEnumerable<float> xs) { var v = xs.Where(x => x > 0 && x < 1000).OrderBy(x => x).ToList(); return v.Count == 0 ? double.NaN : v[v.Count / 2]; }

        void Write(string outcome)
        {
            var sb = new StringBuilder("{\n");
            sb.Append($" \"mode\": \"walk\", \"outcome\": \"{outcome}\", \"resolution\": \"{Screen.width}x{Screen.height}\", \"gpu\": \"{SystemInfo.graphicsDeviceName}\", \"gpu_api\": \"{SystemInfo.graphicsDeviceType}\",\n");
            sb.Append($" \"cpu\": \"{SystemInfo.processorType.Trim()}\", \"development\": {(Debug.isDebugBuild ? "true" : "false")}, \"unity\": \"{Application.unityVersion}\", \"markers\": {markers.Count},\n");
            sb.Append($" \"gc_collections_gen0\": {System.GC.CollectionCount(0) - gc0}, \"mem_total_mb\": {F(totalMem.Valid ? totalMem.LastValue / 1048576.0 : double.NaN)}, \"mem_gfx_mb\": {F(gfxMem.Valid ? gfxMem.LastValue / 1048576.0 : double.NaN)},\n");
            sb.Append($" \"overall\": {Stats(frames)},\n \"rooms\": {{\n");
            sb.Append(string.Join(",\n", rooms.Select((r, i) => $"  \"{r}\": {Stats(frames.Where(f => f.room == i).ToList())}")));
            sb.Append("\n },\n \"hitches\": [\n");
            sb.Append(string.Join(",\n", hitches.Select(h => $"  {{\"t\": {F(h.t)}, \"ms\": {F(h.dt)}, \"room\": \"{rooms[h.room]}\", \"node\": \"{nodes[h.node]}\", \"gc_kb\": {F(h.gcAlloc / 1024.0)}, \"cpu_ms\": {F(h.cpu)}, \"render_ms\": {F(h.render)}, \"gpu_ms\": {F(h.gpu)}, \"top\": \"{h.top.Replace("\"", "'")}\"}}")));
            sb.Append("\n ],\n \"series\": [\n");
            // a compact series: one point per 0.25 s (max frame time in the window) for plotting
            var series = frames.GroupBy(f => (int)(f.t * 4)).Select(g => $"[{F(g.Key / 4.0)}, {F(g.Max(f => f.dt))}, {g.First().room}]");
            sb.Append("  " + string.Join(", ", series));
            sb.Append($"\n ],\n \"marker_names\": \"{markerNames.Replace("\"", "'")}\",\n \"room_names\": [{string.Join(", ", rooms.Select(r => "\"" + r + "\""))}]\n}}\n");
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllText(outPath, sb.ToString());
            foreach (var m in markers) m.rec.Dispose();
            gcAlloc.Dispose(); mainThread.Dispose(); totalMem.Dispose(); gfxMem.Dispose();
        }
    }
}
