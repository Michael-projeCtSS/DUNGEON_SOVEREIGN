using System.Collections.Generic;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Combat;
using UnityEngine;

namespace DungeonSovereign.Audio.Ambience
{
    /// <summary>AUD-07 ambience (U09 CP037): room ambience on the Ambient bus. Follows <see cref="NecropolisWorld.Current"/> (the room
    /// the atmosphere follows), glides each layer to the room's profile (<see cref="AmbienceProfiles"/>), ducks under a fight,
    /// and plays every loop on two alternating sources with an equal-power overlap, so a loop's seam is never heard.</summary>
    public sealed class AmbienceDirector : MonoBehaviour
    {
        public AmbienceBank bank;
        public PartyRunner runner;
        public NecropolisWorld world;
        public static AmbienceDirector Instance { get; private set; }
        public readonly AmbienceCore core = new();
        /// <summary>Layers playing right now and loop handovers done (evidence for probes).</summary>
        public int Playing { get; private set; }
        public int Handovers { get; private set; }

        sealed class Layer { public AudioClip clip; public float volume; public AudioSource[] src; public int cur; }
        readonly Dictionary<string, Layer> layers = new();

        void Awake()
        {
            Instance = this;
            if (!bank) bank = Resources.Load<AmbienceBank>("Audio/AMB_Necropolis");
            if (!runner) runner = FindAnyObjectByType<PartyRunner>();
            if (!world) world = runner && runner.world ? runner.world : FindAnyObjectByType<NecropolisWorld>();
            if (!bank) return;
            foreach (var k in AmbienceProfiles.Keys)
            {
                var e = bank.Get(k); if (e == null || !e.clip) continue;
                var l = new Layer { clip = e.clip, volume = e.volume, src = new AudioSource[2] };
                for (int i = 0; i < 2; i++)
                {
                    var go = new GameObject($"Amb {k} {i}"); go.transform.SetParent(transform, false);
                    var s = go.AddComponent<AudioSource>();
                    s.playOnAwake = false; s.loop = false; s.spatialBlend = 0f; s.clip = e.clip; s.volume = 0f; s.priority = 200;
                    l.src[i] = s;
                }
                layers[k] = l;
            }
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            var e = runner ? runner.encounter : null;
            bool fight = e && e.Sim != null && e.Sim.outcome == CombatOutcome.Running;
            core.Step(world && world.Current != null ? world.Current.name : null, fight, Time.unscaledDeltaTime);
            float bus = AudioMix.Levels.Linear(AudioBus.Ambient);
            int playing = 0;
            foreach (var kv in layers)
            {
                var l = kv.Value; float g = core.Gain(kv.Key) * l.volume * bus;
                var a = l.src[l.cur]; var b = l.src[1 - l.cur];
                if (g < 0.0005f) { if (a.isPlaying) a.Stop(); if (b.isPlaying) b.Stop(); continue; }
                if (b.isPlaying && (!a.isPlaying || a.time >= l.clip.length - 0.02f))
                {   // the incoming source took over: it becomes the current one
                    a.Stop(); l.cur = 1 - l.cur; a = l.src[l.cur]; b = l.src[1 - l.cur];
                }
                if (!a.isPlaying)
                {
                    // first start: a random point of the loop, so layers do not line up their seams
                    a.time = Random.Range(0f, Mathf.Max(0f, l.clip.length - core.crossfade * 2f)); a.Play();
                }
                var (outG, inG) = AmbienceCore.LoopCrossfade(a.time, l.clip.length, core.crossfade);
                if (inG > 0f && !b.isPlaying) { b.time = 0f; b.Play(); Handovers++; }
                a.volume = g * outG; b.volume = b.isPlaying ? g * inG : 0f;
                playing++;
            }
            Playing = playing;
        }
    }
}
