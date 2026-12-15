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
    /// <see cref="Timeline"/> lists every played clip in game seconds for frame-accurate recordings.
    /// </summary>
    public sealed class SfxDirector : MonoBehaviour
    {
        public struct Shot { public float t; public string clip; public float volume; public float pan; public string key; }

        public static SfxDirector Instance { get; private set; }
        public SfxBank bank;
        public Architect.View.PartyRunner runner;
        [Range(0, 1)] public float volume = 0.9f;
        [Tooltip("Share of 3D positioning: the strategic camera is 12-60 m away, so effects stay audible.")]
        [Range(0, 1)] public float spatial = 0.55f;
        public float strideHeavy = 1.5f, strideLight = 1.2f;
        public bool recordTimeline;

        public SfxDirectorCore Core { get; } = new();
        public float Clock { get; private set; }
        public readonly List<Shot> Timeline = new();
        public int Played { get; private set; }

        AudioSource[] pool;
        int next;
        CombatSim sim;
        int seen;
        readonly Dictionary<string, ShuffleBag> bags = new();
        readonly Dictionary<int, Vector3> lastPos = new();
        readonly Dictionary<int, float> walked = new();
        readonly List<SfxCue> cues = new();
        DeterministicRandom rng = new(0xA0D07);

        void Awake()
        {
            Instance = this;
            if (!bank) bank = Resources.Load<SfxBank>("Audio/SFX_Necropolis");
            if (!runner) runner = FindAnyObjectByType<Architect.View.PartyRunner>();
            pool = new AudioSource[SfxDirectorCore.MaxVoices];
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
            Bridge();
            Footsteps();
        }

        Transform At(int id) => runner && runner.encounter && runner.encounter.actors.TryGetValue(id, out var a) && a.t ? a.t : null;

        void Bridge()
        {
            var s = runner && runner.encounter ? runner.encounter.Sim : null;
            if (s != sim)
            {
                sim = s; seen = 0; lastPos.Clear(); walked.Clear();
                if (sim == null) return;
                int first = -1; foreach (var h in sim.Party) { first = h.id; break; }
                Play(new SfxCue("sfx.encounter.start", first, SfxDirectorCore.PBoss));
                Play(new SfxCue("sfx.encounter.ready", -1, SfxDirectorCore.PBoss));
            }
            if (sim == null) return;
            for (; seen < sim.events.Count; seen++)
            {
                var e = sim.events[seen];
                cues.Clear();
                SfxDirectorCore.Map(e, sim.Get(e.source), sim.Get(e.target), cues);
                foreach (var c in cues) Play(c);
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
                    bool heavy = a.c.isBoss || a.c.isElite || a.c.role == HeroRole.Tank;
                    if (walked.TryGetValue(kv.Key, out var sum) && sum >= (heavy ? strideHeavy : strideLight))
                    { walked[kv.Key] = 0; Play(new SfxCue(heavy ? "sfx.foot.heavy.stone" : "sfx.foot.light.stone", kv.Key, SfxDirectorCore.PFoot)); }
                }
                lastPos[kv.Key] = p;
            }
        }

        public bool Play(SfxCue c)
        {
            var entry = bank ? bank.Get(c.key) : null;
            if (entry == null || entry.clips.Count == 0) return false;
            if (!bags.TryGetValue(c.key, out var bag)) bags[c.key] = bag = new ShuffleBag(entry.clips.Count, (ulong)c.key.GetHashCode() & 0xffffffffUL);
            var clip = entry.clips[bag.Next()];
            if (!clip || !Core.Admit(c, Clock, clip.length)) return false;
            var src = pool[next]; next = (next + 1) % pool.Length;
            var t = c.at >= 0 ? At(c.at) : null;
            var cam = Camera.main ? Camera.main.transform : null;
            src.transform.position = t ? t.position + Vector3.up : cam ? cam.position : Vector3.zero;
            src.spatialBlend = t ? spatial : 0f;
            float pitch = entry.jitter ? Mathf.Pow(2f, Mathf.Lerp(-2f, 2f, rng.Value()) / 12f) : 1f;
            float vol = entry.volume * volume * (entry.jitter ? AudioBusLevels.DbToLinear(Mathf.Lerp(-1.5f, 1.5f, rng.Value())) : 1f);
            src.pitch = pitch; src.clip = clip;
            src.volume = vol * AudioMix.Levels.Linear(AudioBus.Sfx);
            src.Play();
            Played++;
            if (recordTimeline)
            {
                float pan = 0f;
                if (t && cam) { var local = cam.InverseTransformPoint(t.position); pan = Mathf.Clamp(local.x / Mathf.Max(8f, local.z), -1f, 1f) * spatial; }
                Timeline.Add(new Shot { t = Clock, clip = clip.name, volume = vol, pan = pan, key = c.key });
            }
            return true;
        }
    }
}
