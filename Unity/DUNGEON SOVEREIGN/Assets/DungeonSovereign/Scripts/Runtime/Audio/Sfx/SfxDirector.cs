using System.Collections.Generic;
using DungeonSovereign.Characters;
using DungeonSovereign.Combat;
using UnityEngine;

namespace DungeonSovereign.Audio.Sfx
{
    /// <summary>
    /// AUD-07 (U09 CP032): combat sound effects of the running game. Reads the real events of the active encounter (same
    /// bridge as <see cref="Voice.VoiceDirector"/>), maps them to contract keys with <see cref="SfxDirectorCore"/>, and plays
    /// the admitted cues from a pool of 32 AudioSources at the combatant's position on the Sfx bus. Footsteps come from
    /// the view (distance walked by each actor). Variants: <see cref="ShuffleBag"/>, ±2 semitones / ±1.5 dB jitter.
    /// <see cref="Timeline"/> lists every played clip in game seconds for frame-accurate recordings (volume = level before
    /// the duck; the duck envelope is <see cref="SfxDirectorCore.duckLog"/>). CP034: mix V2 (see <see cref="SfxDirectorCore"/>).
    /// </summary>
    public sealed class SfxDirector : MonoBehaviour
    {
        public struct Shot { public float t; public string clip; public float volume; public float pan; public string key; public int priority; }

        public static SfxDirector Instance { get; private set; }
        public SfxBank bank;
        public Architect.View.PartyRunner runner;
        [Range(0, 1)] public float volume = 0.9f;
        [Tooltip("Share of 3D positioning: the strategic camera is 12-60 m away, so effects stay audible.")]
        [Range(0, 1)] public float spatial = 0.55f;
        public float strideHeavy = 1.5f, strideLight = 1.2f;
        public bool recordTimeline;
        [Tooltip("CP034 mix V2: category trims, duck under boss warnings and dialogue, staggered coincident starts. Off = CP032 mix.")]
        public bool mixV2 = true;

        public SfxDirectorCore Core { get; } = new();
        /// <summary>While recording: a second core with the other mix sees the same cues, files and jitter, so one fight
        /// yields both timelines (A/B that differs only in the mix). <see cref="ShadowTimeline"/> holds its plays.</summary>
        public SfxDirectorCore Shadow { get; private set; }
        public readonly List<Shot> ShadowTimeline = new();
        public float Clock { get; private set; }
        public readonly List<Shot> Timeline = new();
        public int Played { get; private set; }
        /// <summary>Main-thread cost of the director (bridge, footsteps, duck), ms: total, worst frame, frames measured.</summary>
        public double CpuMs { get; private set; }
        public double CpuMaxMs { get; private set; }
        public int CpuFrames { get; private set; }

        AudioSource[] pool;
        float[] poolBase; int[] poolPriority;
        int next;
        CombatSim sim;
        int seen;
        readonly Dictionary<string, ShuffleBag> bags = new();
        readonly Dictionary<int, Vector3> lastPos = new();
        readonly Dictionary<int, float> walked = new();
        readonly List<SfxCue> cues = new();
        readonly List<(float due, SfxCue cue)> pending = new();
        DeterministicRandom rng = new(0xA0D07);

        void Awake()
        {
            Instance = this;
            if (!bank) bank = Resources.Load<SfxBank>("Audio/SFX_Necropolis");
            if (!runner) runner = FindAnyObjectByType<Architect.View.PartyRunner>();
            pool = new AudioSource[SfxDirectorCore.MaxVoices];
            poolBase = new float[pool.Length]; poolPriority = new int[pool.Length];
            for (int i = 0; i < pool.Length; i++)
            {
                var go = new GameObject($"Sfx{i:00}"); go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = spatial; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 10f; s.maxDistance = 80f; s.dopplerLevel = 0;
                pool[i] = s;
            }
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            float dt = Time.timeScale > 0 ? Time.deltaTime : 0f;          // game seconds: follows the 1/2/4 speed-up and captureFramerate
            Clock += dt;
            if (dt <= 0 || !bank) return;
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            Core.mixV2 = mixV2;
            if (recordTimeline && Shadow == null) Shadow = new SfxDirectorCore { mixV2 = !mixV2 };
            if (!recordTimeline) Shadow = null;
            var v = Voice.VoiceDirector.Instance;
            bool speaking = v && v.HasClip;
            Core.Voice(speaking, Clock); Shadow?.Voice(speaking, Clock);
            for (int i = 0; i < pending.Count; i++)
                if (pending[i].due <= Clock) { var c = pending[i].cue; pending.RemoveAt(i--); Play(c); }
            Bridge();
            Footsteps();
            Duck();
            double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            CpuMs += ms; CpuFrames++; if (ms > CpuMaxMs) CpuMaxMs = ms;
        }

        /// <summary>V2: weapons, creatures and steps that are already sounding follow the duck envelope.</summary>
        void Duck()
        {
            float bus = AudioMix.Levels.Linear(AudioBus.Sfx);
            for (int i = 0; i < pool.Length; i++)
            {
                var s = pool[i];
                if (!s.isPlaying || !SfxDirectorCore.Duckable(poolPriority[i])) continue;
                s.volume = poolBase[i] * AudioBusLevels.DbToLinear(Core.DuckDb(Clock, poolPriority[i])) * bus;
            }
        }

        Transform At(int id) => runner && runner.encounter && runner.encounter.actors.TryGetValue(id, out var a) && a.t ? a.t : null;

        void Bridge()
        {
            var s = runner && runner.encounter ? runner.encounter.Sim : null;
            if (s != sim)
            {
                sim = s; seen = 0; lastPos.Clear(); walked.Clear(); pending.Clear();
                if (sim == null) return;
                int first = -1; foreach (var h in sim.Party) { first = h.id; break; }
                Play(new SfxCue("sfx.encounter.start", first, SfxDirectorCore.PBoss));
                Play(new SfxCue("sfx.encounter.ready", -1, SfxDirectorCore.PBoss));
                foreach (var en in sim.Enemies) if (en.isBoss) { Play(new SfxCue("sfx.stinger.boss_start", -1, SfxDirectorCore.PBoss)); break; }   // CP038
            }
            if (sim == null) return;
            for (; seen < sim.events.Count; seen++)
            {
                var e = sim.events[seen];
                cues.Clear();
                SfxDirectorCore.Map(e, sim.Get(e.source), sim.Get(e.target), cues);
                foreach (var c in cues)
                    if (c.delay > 0f) pending.Add((Clock + c.delay, new SfxCue(c.key, c.at, c.priority)));
                    else Play(c);
            }
        }

        void Footsteps()
        {
            if (!runner || !runner.encounter || sim == null) return;
            foreach (var kv in runner.encounter.actors)
            {
                var a = kv.Value; if (a.t == null || a.c == null || !a.c.Alive) continue;
                var p = a.t.position;
                if (lastPos.TryGetValue(kv.Key, out var q))
                {
                    float d = Vector3.Distance(new Vector3(p.x, 0, p.z), new Vector3(q.x, 0, q.z));
                    if (d < 3f) walked[kv.Key] = (walked.TryGetValue(kv.Key, out var w) ? w : 0) + d;   // ignore teleports
                    string foot = SfxDirectorCore.FootFor(a.c); bool heavy = foot == "sfx.foot.heavy.stone";
                    if (walked.TryGetValue(kv.Key, out var sum) && sum >= (heavy ? strideHeavy : strideLight))
                    { walked[kv.Key] = 0; Play(new SfxCue(foot, kv.Key, SfxDirectorCore.PFoot)); }
                }
                lastPos[kv.Key] = p;
            }
        }

        public bool Play(SfxCue c)
        {
            var entry = bank ? bank.Get(c.key) : null;
            if (entry == null || entry.clips.Count == 0)
            {
                Core.Missing(c.key);
                var fb = SfxDirectorCore.Fallback(c.key);
                if (fb == null) return false;
                c = new SfxCue(fb, c.at, c.priority);
                entry = bank ? bank.Get(c.key) : null;
                if (entry == null || entry.clips.Count == 0) return false;
            }
            if (!bags.TryGetValue(c.key, out var bag)) bags[c.key] = bag = new ShuffleBag(entry.clips.Count, (ulong)c.key.GetHashCode() & 0xffffffffUL);
            var clip = entry.clips[bag.Next()];
            if (!clip) return false;
            // jitter is drawn for every cue so the live and the shadow mix share one random stream
            float semis = entry.jitter ? Mathf.Lerp(-2f, 2f, rng.Value()) : 0f, jdb = entry.jitter ? Mathf.Lerp(-1.5f, 1.5f, rng.Value()) : 0f;
            float raw = entry.volume * volume * AudioBusLevels.DbToLinear(jdb);
            var t = c.at >= 0 ? At(c.at) : null;
            var cam = Camera.main ? Camera.main.transform : null;
            float pan = 0f;
            if (recordTimeline && t && cam) { var local = cam.InverseTransformPoint(t.position); pan = Mathf.Clamp(local.x / Mathf.Max(8f, local.z), -1f, 1f) * spatial; }
            if (recordTimeline && Shadow != null && Shadow.Admit(c, Clock, clip.length))
                ShadowTimeline.Add(new Shot { t = Clock + Shadow.LastDelay, clip = clip.name, volume = raw * Shadow.Trim(c), pan = pan, key = c.key, priority = c.priority });
            if (!Core.Admit(c, Clock, clip.length)) return false;
            float delay = Core.LastDelay, vol = raw * Core.Trim(c);
            int slot = next; var src = pool[slot]; next = (next + 1) % pool.Length;
            src.transform.position = t ? t.position + Vector3.up : cam ? cam.position : Vector3.zero;
            src.spatialBlend = t ? spatial : 0f;
            src.pitch = Mathf.Pow(2f, semis / 12f); src.clip = clip;
            poolBase[slot] = vol; poolPriority[slot] = c.priority;
            src.volume = vol * AudioBusLevels.DbToLinear(Core.DuckDb(Clock, c.priority)) * AudioMix.Levels.Linear(AudioBus.Sfx);
            if (delay > 0f) src.PlayDelayed(delay); else src.Play();
            Played++;
            if (recordTimeline) Timeline.Add(new Shot { t = Clock + delay, clip = clip.name, volume = vol, pan = pan, key = c.key, priority = c.priority });
            return true;
        }
    }
}
