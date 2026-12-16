using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DungeonSovereign.Architect;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Cameras;
using DungeonSovereign.Combat;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;

namespace DungeonSovereign.Dev
{
    /// <summary>
    /// CP028: performance test of the real game in a standalone build. Started only by the command line
    /// (<c>-dsPerf 20 -dsSeconds 60 -dsOut path.json</c>); otherwise the build plays normally.
    /// Puts parties of five heroes (the slice's production models) into the necropolis' encounter rooms, each fighting
    /// the room's real defenders (Meshy skins, DSM on the throne) on the detailed combat level through EncounterView –
    /// the same systems as the game, looping fights. The camera follows a fighting party at gameplay distance, cycling
    /// rooms (streaming and fading run), then pulls out to the strategic view; a last phase turns shadows off to
    /// measure their cost. Records frame time (avg, 1% low), CPU main/render, GPU (FrameTimingManager), draw calls,
    /// SetPass calls, batches, triangles, memory, the combat simulation's own cost and animation markers.
    /// </summary>
    public sealed class PerfHarness : MonoBehaviour
    {
        public int heroes = 5;
        public float seconds = 60f, warmup = 8f, shadowPhase = 15f;
        public string outPath;

        static string[] args;
        static string Arg(string name)
        {
            var a = args ??= Args();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }

        static string[] Args()
        {
#if UNITY_EDITOR
            // editor trial run: the same arguments from Temp/ds_perf_args.txt (consumed once)
            var f = Path.Combine(Application.dataPath, "../Temp/ds_perf_args.txt");
            if (File.Exists(f)) { var a = File.ReadAllText(f).Trim().Split(' '); File.Delete(f); return a; }
#endif
            return System.Environment.GetCommandLineArgs();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            args = null;
            var n = Arg("-dsPerf");
            if (n == null) return;
            Application.runInBackground = true;      // a measurement must not pause when the window loses focus (CP028 run 2: 20/40 stalled)
            foreach (var d in FindObjectsByType<NecropolisDirector>(FindObjectsInactive.Include)) { d.autoStart = false; d.enabled = false; }
            foreach (var r in FindObjectsByType<PartyRunner>(FindObjectsInactive.Include)) r.enabled = false;
            var h = new GameObject("PerfHarness").AddComponent<PerfHarness>();
            h.heroes = int.Parse(n, CultureInfo.InvariantCulture);
            if (Arg("-dsSeconds") is { } s) h.seconds = float.Parse(s, CultureInfo.InvariantCulture);
            h.outPath = Arg("-dsOut") ?? Path.Combine(Application.persistentDataPath, $"perf_{h.heroes}.json");
        }

        sealed class Group { public EncounterView view; public List<Transform> heroes = new(), foes = new(); public NecropolisWorld.Room room; public ProgressionNode node; public int fights, wins; }
        readonly List<Group> groups = new();
        NecropolisWorld world; PartyRunner runner; ArchitectCatalog cat; DungeonLayout layout; Camera cam; OcclusionFader fader;

        IEnumerator Start()
        {
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0;
            world = FindAnyObjectByType<NecropolisWorld>();
            runner = FindAnyObjectByType<PartyRunner>(FindObjectsInactive.Include);
            cat = runner ? runner.catalog : null;
            cam = Camera.main; fader = cam ? cam.GetComponent<OcclusionFader>() : null;
            layout = ArchitectDemoLayouts.VerticalSlice(cat);
            var nodes = ExpeditionRunner.Encounters(layout).ToList();
            int count = Mathf.Max(1, heroes / 5);
            for (int g = 0; g < count; g++)
            {
                var node = nodes[g % nodes.Count];
                var room = world.Find(layout.Room(node.roomId)?.displayName);
                var grp = new Group { node = node, room = room };
                var go = new GameObject($"PerfGroup {g}");
                grp.view = go.AddComponent<EncounterView>();
                grp.view.showHud = g == 0; grp.view.spatial = true; grp.view.lordAuto = true; grp.view.arenaRadius = room?.arena ?? 18f;
                // the second visit of a room fights a few metres to the side
                var side = Quaternion.Euler(0, 90, 0) * (room != null && room.encounter ? room.encounter.forward : Vector3.forward) * (g / nodes.Count) * 9f;
                var ep = (room != null ? world.EncounterPoint(room) : Vector3.zero) + side;
                SpawnHeroes(grp, ep);
                groups.Add(grp);
                StartCoroutine(Loop(grp, (ulong)(28 + g * 7), ep));
            }
            yield return new WaitForSeconds(warmup);

            var samples = new List<Sample>();
            var rec = Recorders();
            CombatSim.ResetProfile();
            float t0 = Time.realtimeSinceStartup, strategic = seconds * 0.8f;
            int focusGroup = 0; float nextSwitch = 0;
            while (Time.realtimeSinceStartup - t0 < seconds)
            {
                float t = Time.realtimeSinceStartup - t0;
                if (t >= nextSwitch) { focusGroup = (focusGroup + 1) % groups.Count; nextSwitch = t + 10f; }
                Frame(groups[focusGroup], t < strategic ? 22f : 60f);
                yield return null;
                samples.Add(Sample.Take(rec, t < strategic ? "gameplay" : "strategic"));
            }
            double simMs = CombatSim.ProfileMs; int simSteps = CombatSim.ProfileSteps;
            // shadows off: the difference is the shadow cost in this view
            var lights = FindObjectsByType<Light>(FindObjectsInactive.Exclude).Select(l => (l, l.shadows)).ToList();
            foreach (var (l, _) in lights) l.shadows = LightShadows.None;
            float t1 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t1 < shadowPhase)
            {
                Frame(groups[0], 22f);
                yield return null;
                samples.Add(Sample.Take(rec, "no_shadows"));
            }
            foreach (var (l, sh) in lights) if (l) l.shadows = sh;
            Write(samples, simMs, simSteps, Time.realtimeSinceStartup - t0);
            foreach (var r in rec.Values) r.Dispose();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void SpawnHeroes(Group g, Vector3 at)
        {
            var root = new GameObject("Party").transform; root.SetParent(g.view.transform, false);
            for (int i = 0; i < 5; i++)
            {
                var prefab = (runner && runner.prefabs ? runner.prefabs.Get(PartyRunner.SliceHeroes[i]) ?? runner.prefabs.Get(PartyRunner.DefaultHeroes[i]) : null);
                var go = prefab ? Instantiate(prefab, root) : GameObject.CreatePrimitive(PrimitiveType.Capsule);
                foreach (var an in go.GetComponentsInChildren<Animator>()) an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
                var p = at + new Vector3((i - 2) * 1.6f, 0, -9f);
                if (NavMesh.SamplePosition(p, out var hit, 4f, NavMesh.AllAreas)) p = hit.position;
                go.transform.position = p;
                g.heroes.Add(go.transform);
            }
        }

        IEnumerator Loop(Group g, ulong seed, Vector3 ep)
        {
            yield return null;
            while (true)
            {
                var ex = new PartyExpedition(cat, seed + (ulong)g.fights, LordPlan.Preset("balanced"));
                var enemies = ex.Enemies(layout, g.node);
                if (g.foes.Count != enemies.Count) { foreach (var f in g.foes) if (f) Destroy(f.gameObject); g.foes.Clear(); SpawnFoes(g, enemies, ep); }
                var sim = ex.Begin(g.node.label, enemies, g.node.kind == NodeKind.Boss);
                var map = new List<(Combatant, Transform)>();
                for (int i = 0; i < 5; i++) map.Add((ex.heroes[i], g.heroes[i]));
                for (int i = 0; i < enemies.Count; i++) map.Add((enemies[i], i < g.foes.Count ? g.foes[i] : null));
                yield return g.view.Fight(sim, map, c => Add(g, c), 1);
                g.fights++; if (sim.outcome == CombatOutcome.Victory) g.wins++;
                g.view.ResetActors(); g.view.ReviveParty();
                for (int i = 0; i < 5; i++)
                {
                    var p = ep + new Vector3((i - 2) * 1.6f, 0, -9f);
                    if (NavMesh.SamplePosition(p, out var hit, 4f, NavMesh.AllAreas)) p = hit.position;
                    g.heroes[i].position = p;
                }
            }
        }

        void SpawnFoes(Group g, List<Combatant> enemies, Vector3 ep)
        {
            int k = 0;
            foreach (var c in enemies)
            {
                var skin = world.SkinFor(c.unitId);
                var prefab = skin != null ? skin.asset : null;
                var local = c.isBoss ? new Vector3(0, 0, 2.5f) : new Vector3((k++ - 1.5f) * 2.4f, 0, 0.5f);
                var p = ep + local;
                if (NavMesh.SamplePosition(p, out var hit, 4f, NavMesh.AllAreas)) p = hit.position;
                var go = prefab ? Instantiate(prefab, p, Quaternion.Euler(0, 180, 0), g.view.transform) : GameObject.CreatePrimitive(PrimitiveType.Capsule);
                if (!prefab) go.transform.position = p + Vector3.up;
                if (skin != null && prefab) go.transform.localScale *= skin.scale;
                foreach (var col in go.GetComponentsInChildren<Collider>()) col.enabled = false;
                foreach (var an in go.GetComponentsInChildren<Animator>()) an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                g.foes.Add(go.transform);
            }
        }

        Transform Add(Group g, Combatant c)
        {
            var skin = world.SkinFor("skeleton_warrior");
            var go = skin != null && skin.asset ? Instantiate(skin.asset, g.view.transform) : GameObject.CreatePrimitive(PrimitiveType.Capsule);
            foreach (var col in go.GetComponentsInChildren<Collider>()) col.enabled = false;
            go.transform.position = g.foes.Count > 0 && g.foes[0] ? g.foes[0].position + Vector3.right * 2f : g.view.transform.position;
            return go.transform;
        }

        void Frame(Group g, float distance)
        {
            var live = g.heroes.Where(h => h).ToList();
            var c = live.Count > 0 ? live.Aggregate(Vector3.zero, (s, h) => s + h.position) / live.Count : Vector3.zero;
            if (world) { var room = world.RoomAt(c); if (room != null && room != world.Current) world.Stream(room); }
            if (!cam) return;
            var rot = Quaternion.Euler(55f, 18f, 0);
            cam.transform.SetPositionAndRotation(c - rot * Vector3.forward * distance + Vector3.up * 1.2f, rot);
            if (fader) { if (!fader.focus) fader.focus = new GameObject("PerfFocus").transform; fader.focus.position = c; }
        }

        // ------------------------------------------------------------------ measurement
        static readonly (string key, ProfilerCategory cat, string name)[] Counters =
        {
            ("draw_calls", ProfilerCategory.Render, "Draw Calls Count"), ("setpass", ProfilerCategory.Render, "SetPass Calls Count"),
            ("batches", ProfilerCategory.Render, "Batches Count"), ("triangles", ProfilerCategory.Render, "Triangles Count"),
            ("shadow_casters", ProfilerCategory.Render, "Shadow Casters Count"),
            ("mem_total", ProfilerCategory.Memory, "Total Used Memory"), ("mem_system", ProfilerCategory.Memory, "System Used Memory"),
            ("mem_gfx", ProfilerCategory.Memory, "Gfx Used Memory"), ("mem_gc", ProfilerCategory.Memory, "GC Used Memory"),
            ("anim_ms", ProfilerCategory.Animation, "PreLateUpdate.DirectorUpdateAnimationEnd"),
            ("anim_begin_ms", ProfilerCategory.Animation, "PreLateUpdate.DirectorUpdateAnimationBegin"),
            ("render_ms", ProfilerCategory.Render, "PostLateUpdate.FinishFrameRendering"),
            ("gc_alloc_bytes", ProfilerCategory.Memory, "GC Allocated In Frame"),          // CP042
        };

        static Dictionary<string, ProfilerRecorder> Recorders()
        {
            var d = new Dictionary<string, ProfilerRecorder>();
            foreach (var (k, c, n) in Counters) d[k] = ProfilerRecorder.StartNew(c, n);
            return d;
        }

        struct Sample
        {
            public string phase; public float dt, cpuMain, cpuRender, gpu; public Dictionary<string, double> v;
            static readonly FrameTiming[] ft = new FrameTiming[1];
            public static Sample Take(Dictionary<string, ProfilerRecorder> rec, string phase)
            {
                FrameTimingManager.CaptureFrameTimings();
                var s = new Sample { phase = phase, dt = Time.unscaledDeltaTime * 1000f, v = new Dictionary<string, double>() };
                if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { s.cpuMain = (float)ft[0].cpuMainThreadFrameTime; s.cpuRender = (float)ft[0].cpuRenderThreadFrameTime; s.gpu = (float)ft[0].gpuFrameTime; }
                foreach (var kv in rec) if (kv.Value.Valid) s.v[kv.Key] = kv.Key.EndsWith("_ms") ? kv.Value.LastValue * 1e-6 : kv.Value.LastValue;
                return s;
            }
        }

        // FrameTimingManager occasionally reports garbage (zero or 1e8 ms) for a frame: medians over plausible samples only
        static bool Valid(float ms) => ms > 0 && ms < 1000;
        static double Med(IEnumerable<float> xs)
        {
            var v = xs.Where(Valid).OrderBy(x => x).ToList();
            return v.Count == 0 ? double.NaN : v[v.Count / 2];
        }

        void Write(List<Sample> all, double simMs, int simSteps, float wall)
        {
            var ic = CultureInfo.InvariantCulture;
            string F(double x) => double.IsNaN(x) ? "null" : x.ToString("0.###", ic);
            var sb = new StringBuilder("{\n");
            sb.Append($"  \"heroes\": {groups.Count * 5}, \"groups\": {groups.Count}, \"enemies\": {groups.Sum(g => g.foes.Count)},\n");
            sb.Append($"  \"resolution\": \"{Screen.width}x{Screen.height}\", \"fullscreen\": {(Screen.fullScreen ? "true" : "false")},\n");
            sb.Append($"  \"gpu\": \"{SystemInfo.graphicsDeviceName}\", \"gpu_api\": \"{SystemInfo.graphicsDeviceType}\", \"vram_mb\": {SystemInfo.graphicsMemorySize},\n");
            sb.Append($"  \"cpu\": \"{SystemInfo.processorType.Trim()}\", \"cores\": {SystemInfo.processorCount}, \"ram_mb\": {SystemInfo.systemMemorySize},\n");
            sb.Append($"  \"unity\": \"{Application.unityVersion}\", \"development\": {(Debug.isDebugBuild ? "true" : "false")}, \"quality\": \"{QualitySettings.names[QualitySettings.GetQualityLevel()]}\",\n");
            sb.Append($"  \"fights\": {groups.Sum(g => g.fights)}, \"wins\": {groups.Sum(g => g.wins)},\n");
            sb.Append($"  \"sim_ms_per_frame\": {F(simMs / Mathf.Max(1, all.Count(s => s.phase != "no_shadows")))}, \"sim_steps\": {simSteps}, \"sim_ms_per_step\": {F(simSteps > 0 ? simMs / simSteps : double.NaN)},\n");
            sb.Append("  \"phases\": {\n");
            var phases = all.GroupBy(s => s.phase).ToList();
            for (int p = 0; p < phases.Count; p++)
            {
                var ss = phases[p].ToList();
                var dts = ss.Select(s => (double)s.dt).OrderBy(x => x).ToList();
                double avg = dts.Average(), low1 = dts.Skip((int)(dts.Count * 0.99)).DefaultIfEmpty(dts.Last()).Average();
                sb.Append($"    \"{phases[p].Key}\": {{\"frames\": {ss.Count}, \"frametime_ms\": {F(avg)}, \"fps\": {F(1000 / avg)}, \"fps_1pct_low\": {F(1000 / low1)}, " +
                          $"\"frametime_p99_ms\": {F(low1)}, \"cpu_main_ms\": {F(Med(ss.Select(s => s.cpuMain)))}, \"cpu_render_ms\": {F(Med(ss.Select(s => s.cpuRender)))}, \"gpu_ms\": {F(Med(ss.Select(s => s.gpu)))}, " +
                          $"\"timing_samples_valid\": {ss.Count(s => Valid(s.gpu))}");
                // CP042: true percentiles, 0.1% low and the worst frame ("frametime_p99_ms" above is the mean of the worst 1%)
                double Q(double q) => dts[(int)(q * (dts.Count - 1))];
                double low01 = dts.Skip(dts.Count - System.Math.Max(1, dts.Count / 1000)).Average();
                sb.Append($", \"fps_01pct_low\": {F(1000 / low01)}, \"ft_p95_ms\": {F(Q(0.95))}, \"ft_p99_ms\": {F(Q(0.99))}, \"ft_max_ms\": {F(dts[^1])}");
                foreach (var key in Counters.Select(c => c.key))
                {
                    var vals = ss.Where(s => s.v.ContainsKey(key)).Select(s => s.v[key]).ToList();
                    sb.Append($", \"{key}\": {(vals.Count == 0 ? "null" : F(key.StartsWith("mem") ? vals.Max() / 1048576.0 : vals.Average()))}");
                }
                sb.Append(p < phases.Count - 1 ? "},\n" : "}\n");
            }
            sb.Append("  },\n");
            sb.Append($"  \"wall_s\": {F(wall)}\n}}\n");
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllText(outPath, sb.ToString());
        }
    }
}
