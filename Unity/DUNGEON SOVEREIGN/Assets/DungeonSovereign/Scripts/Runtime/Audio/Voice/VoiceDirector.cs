using System;
using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.Combat;
using UnityEngine;

namespace DungeonSovereign.Audio.Voice
{
    /// <summary>
    /// Roadmap AUD-01: event-driven speech for the running game. Listens to the real combat events of the active
    /// encounter (start, boss phase, summon, enrage, victory, wipe), arbitrates them with <see cref="VoiceDirectorCore"/>
    /// and plays one line at a time on the Dialogue bus with music ducking. Exposes what is being said (speaker, subtitle,
    /// playback progress, loudness) to the HUD Talking Head and the portrait studio; subtitles follow the AudioSource
    /// lifecycle, so they never outlive or cut the clip. Owns a real-time clock that stops while the game is paused.
    /// </summary>
    public sealed class VoiceDirector : MonoBehaviour
    {
        [Serializable] sealed class LineDto { public string id, speaker, trigger, clipEN, clipPL, en, pl, interrupt; public int priority = 1, context = -1; public float ttl = 4, cooldown = 20; }
        [Serializable] sealed class SpeakerDto { public string id, name, unit, hero, portrait; }
        [Serializable] sealed class FileDto { public List<SpeakerDto> speakers = new(); public List<LineDto> lines = new(); }

        public static VoiceDirector Instance { get; private set; }
        public TextAsset linesJson;
        public VoiceBank bank;
        public bool polish = true;
        public Architect.View.PartyRunner runner;
        [Range(0, 1)] public float volume = 1f;

        public VoiceDirectorCore Core { get; private set; }
        public float Clock { get; private set; }
        float Dt;
        /// <summary>The line being spoken (null = silent).</summary>
        public VoiceRequest Current => Core?.Current;
        public string SpeakerName { get; private set; }
        public string Subtitle { get; private set; }
        /// <summary>Combatant id of the speaker in the current encounter (-1 = not in the fight).</summary>
        public int SpeakerCombatant { get; private set; } = -1;
        public string SpeakerUnit { get; private set; }
        public float Progress => duration > 0 ? Mathf.Clamp01(elapsed / duration) : 0;
        /// <summary>Smoothed RMS of the playing clip (0..1), for jaw/head motion; 0 without a clip.</summary>
        public float Loudness { get; private set; }
        public bool HasClip => source && source.clip && current != null;
        public event Action<VoiceRequest> LineStarted, LineEnded;

        readonly Dictionary<string, SpeakerDto> speakers = new();
        AudioSource source;
        CombatSim sim;
        int seen;
        VoiceRequest current;
        float elapsed, duration;
        bool ducked;
        readonly float[] rms = new float[256];

        void Awake()
        {
            Instance = this;
            if (!linesJson) linesJson = Resources.Load<TextAsset>("Voice/necropolis_lines");
            if (!bank) bank = Resources.Load<VoiceBank>("Voice/VB_Necropolis");
            if (!runner) runner = FindAnyObjectByType<Architect.View.PartyRunner>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 0; source.priority = 0;
            Load(linesJson ? linesJson.text : "{}");
        }

        void OnDestroy() { if (Instance == this) Instance = null; if (ducked) Duck(false); }

        /// <summary>Parses the line file (string enums, PL/EN text). Public for tests.</summary>
        public void Load(string json)
        {
            var f = JsonUtility.FromJson<FileDto>(json) ?? new FileDto();
            speakers.Clear();
            foreach (var s in f.speakers) speakers[s.id] = s;
            var lines = new List<VoiceLine>();
            foreach (var d in f.lines)
            {
                if (!Enum.TryParse(d.trigger, out VoiceEvent ev)) { Debug.LogWarning($"VoiceDirector: unknown trigger {d.trigger} in {d.id}"); continue; }
                lines.Add(new VoiceLine
                {
                    id = d.id, speaker = d.speaker, speakerName = speakers.TryGetValue(d.speaker, out var sp) ? sp.name : d.speaker,
                    trigger = ev, clipEN = d.clipEN, clipPL = d.clipPL, en = d.en, pl = d.pl, priority = d.priority,
                    ttl = d.ttl, cooldown = d.cooldown, context = d.context,
                    interrupt = d.interrupt == "ByHigherPriority" ? Interrupt.ByHigherPriority : Interrupt.Never,
                });
            }
            Core = new VoiceDirectorCore(lines);
        }

        public string SpeakerForUnit(string unitId) => speakers.Values.FirstOrDefault(s => s.unit == unitId)?.id;
        public string SpeakerForHero(string heroName) => speakers.Values.FirstOrDefault(s => !string.IsNullOrEmpty(s.hero) && heroName != null && heroName.StartsWith(s.hero))?.id;

        void Update()
        {
            // real seconds of game progress: stops when paused, ignores the 1/2/4 speed-up (speech is not sped up),
            // and follows Time.captureFramerate in recordings, so subtitles and muxed clips stay frame-accurate
            Dt = Time.timeScale > 0 ? Time.deltaTime / Time.timeScale : 0f;
            Clock += Dt;
            if (Time.timeScale == 0 && source.isPlaying) source.Pause();
            else if (Time.timeScale > 0 && current != null && source.clip && !source.isPlaying && elapsed < duration - 0.05f) source.UnPause();
            Bridge();
            Advance();
        }

        // ------------------------------------------------------------------ combat events → voice events
        void Bridge()
        {
            var s = runner && runner.encounter ? runner.encounter.Sim : null;
            if (s != sim)
            {
                sim = s; seen = 0;
                if (sim == null) return;
                Core.BeginEncounter(Clock);
                var boss = sim.Enemies.FirstOrDefault(e => e.isBoss);
                var bossSpeaker = boss != null ? SpeakerForUnit(boss.unitId) : null;
                if (bossSpeaker != null) Core.Raise(VoiceEvent.EncounterStart, bossSpeaker, Clock);
                else foreach (var h in sim.Party) { var sp = SpeakerForHero(h.name); if (sp != null) { Core.Raise(VoiceEvent.EncounterStart, sp, Clock); break; } }
            }
            if (sim == null) return;
            for (; seen < sim.events.Count; seen++)
            {
                var e = sim.events[seen];
                var src = e.source >= 0 ? sim.all.FirstOrDefault(c => c.id == e.source) : null;
                var tgt = e.target >= 0 ? sim.all.FirstOrDefault(c => c.id == e.target) : null;
                string bossSp = src != null && src.isBoss ? SpeakerForUnit(src.unitId) : null;
                switch (e.kind)
                {
                    case CombatEventKind.Phase when bossSp != null: Core.Raise(VoiceEvent.BossPhase, bossSp, Clock, (int)e.amount); break;
                    case CombatEventKind.Summon when bossSp != null: Core.Raise(VoiceEvent.BossSummon, bossSp, Clock, -1, $"summon:{bossSp}:{(int)(e.t / 6f)}:g{Core.Generation}"); break;
                    case CombatEventKind.Enrage when bossSp != null: Core.Raise(VoiceEvent.BossEnrage, bossSp, Clock); break;
                    case CombatEventKind.Death when tgt != null && tgt.isBoss: { var sp = SpeakerForUnit(tgt.unitId); if (sp != null) Core.Raise(VoiceEvent.Victory, sp, Clock); break; }
                    case CombatEventKind.Wipe: { var b = sim.Enemies.FirstOrDefault(x => x.isBoss && x.Alive); var sp = b != null ? SpeakerForUnit(b.unitId) : null; if (sp != null) Core.Raise(VoiceEvent.Wipe, sp, Clock); break; }
                    case CombatEventKind.Victory:
                        foreach (var h in sim.Party) { var sp = SpeakerForHero(h.name); if (h.Alive && sp != null) { Core.Raise(VoiceEvent.Victory, sp, Clock); break; } }
                        break;
                }
            }
        }

        // ------------------------------------------------------------------ playback
        void Advance()
        {
            if (current != null)
            {
                elapsed += Dt;
                // the subtitle lives exactly as long as the clip (same unscaled clock, both stop while paused)
                if (elapsed >= duration) Stop(false);
                else if (Core.ShouldInterrupt(Clock)) Stop(true);
            }
            if (current == null && Time.timeScale > 0)
            {
                var next = Core.Next(Clock);
                if (next != null) Play(next);
            }
            Loudness = Mathf.Lerp(Loudness, MeasureRms(), 1 - Mathf.Exp(-18f * Mathf.Max(Dt, 0.001f)));
        }

        void Play(VoiceRequest r)
        {
            current = r;
            var clip = bank ? bank.Get(r.line.Clip(polish)) : null;
            SpeakerName = r.line.speakerName;
            Subtitle = r.line.Text(polish);
            var sp = speakers.TryGetValue(r.line.speaker, out var dto) ? dto : null;
            SpeakerUnit = sp?.unit;
            SpeakerCombatant = -1;
            if (sim != null && sp != null)
            {
                var c = !string.IsNullOrEmpty(sp.unit) ? sim.all.FirstOrDefault(x => x.unitId == sp.unit) : sim.Party.FirstOrDefault(x => !string.IsNullOrEmpty(sp.hero) && x.name.StartsWith(sp.hero));
                if (c != null) SpeakerCombatant = c.id;
            }
            elapsed = 0;
            if (clip)
            {
                source.clip = clip; source.volume = volume * AudioMix.Levels.Linear(AudioBus.Dialogue); source.Play();
                duration = clip.length;
            }
            else { source.clip = null; duration = Mathf.Clamp(Subtitle.Length * 0.065f, 2.5f, 8f); }
            Duck(true);
            LineStarted?.Invoke(r);
        }

        void Stop(bool interrupted)
        {
            var r = current;
            source.Stop(); source.clip = null;
            current = null; Subtitle = null; SpeakerName = null; SpeakerCombatant = -1; SpeakerUnit = null;
            Core.Finished(Clock, interrupted);
            Duck(false);
            LineEnded?.Invoke(r);
        }

        float MeasureRms()
        {
            if (!source.isPlaying) return 0;
            source.GetOutputData(rms, 0);
            float s = 0; for (int i = 0; i < rms.Length; i++) s += rms[i] * rms[i];
            return Mathf.Clamp01(Mathf.Sqrt(s / rms.Length) * 4f);
        }

        void Duck(bool on)
        {
            if (on == ducked) return;
            ducked = on;
            var m = MusicDirector.Instance;
            if (!m) return;
            if (on) m.PushDuck(); else m.PopDuck();
        }
    }
}
