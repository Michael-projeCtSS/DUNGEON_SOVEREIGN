using System;
using System.Collections.Generic;

namespace DungeonSovereign.Audio.Voice
{
    /// <summary>What happened in the game that may deserve a spoken line (roadmap AUD-01). Produced only by real events.</summary>
    public enum VoiceEvent { EncounterStart, BossPhase, BossSummon, BossEnrage, BossLowHealth, HeroDeath, Victory, Wipe, PartyEnters }

    /// <summary>What may happen to a line that is already speaking when a new one arrives.</summary>
    public enum Interrupt { Never, ByHigherPriority }

    /// <summary>One authored line (data, not UI): speaker, the event it answers, priority, time to live in the queue,
    /// cooldown, interruption policy, subtitles PL/EN and a clip key resolved by the playback layer.</summary>
    [Serializable]
    public sealed class VoiceLine
    {
        public string id, speaker, speakerName, clipEN, clipPL, en, pl;
        public VoiceEvent trigger;
        public int priority = 1;
        public float ttl = 4f, cooldown = 20f;
        public Interrupt interrupt = Interrupt.Never;
        /// <summary>Optional filter on the event context (e.g. phase index); -1 = any.</summary>
        public int context = -1;
        public string Text(bool polish) => polish && !string.IsNullOrEmpty(pl) ? pl : en;
        public string Clip(bool polish) => polish && !string.IsNullOrEmpty(clipPL) ? clipPL : clipEN;
    }

    /// <summary>A pending utterance: the line chosen for an event, the encounter generation it belongs to and when it expires.</summary>
    public sealed class VoiceRequest
    {
        public VoiceLine line;
        public int generation;
        public float queuedAt, expiresAt;
        public string dedupKey;
        public override string ToString() => $"{line.id}@g{generation}";
    }

    /// <summary>
    /// Pure arbitration of speech (no Unity audio): a single queue with priority, TTL, per-line and per-speaker cooldowns,
    /// deduplication of repeated events, encounter generations (lines of a finished fight are dropped) and explicit
    /// interruption. Time is supplied by the caller (simulation or unscaled clock), so tests run with a fake clock.
    /// The playback layer calls <see cref="Next"/> when the channel is free and <see cref="Finished"/> when the clip ends.
    /// </summary>
    public sealed class VoiceDirectorCore
    {
        readonly List<VoiceLine> lines = new();
        readonly List<VoiceRequest> queue = new();
        readonly Dictionary<string, float> lineReadyAt = new(), speakerReadyAt = new();
        readonly HashSet<string> recentKeys = new();
        readonly Random rng;
        public int Generation { get; private set; }
        public VoiceRequest Current { get; private set; }
        /// <summary>Gap between two lines of the same speaker (s).</summary>
        public float speakerGap = 1.5f;
        public readonly List<string> log = new();
        public int QueueCount => queue.Count;

        public VoiceDirectorCore(IEnumerable<VoiceLine> lines, int seed = 7)
        {
            this.lines.AddRange(lines);
            rng = new Random(seed);
        }

        /// <summary>A new encounter (or restart): pending lines of the previous one become stale.</summary>
        public void BeginEncounter(float now)
        {
            Generation++;
            int dropped = queue.RemoveAll(r => r.generation != Generation);
            recentKeys.Clear();
            if (dropped > 0) log.Add($"{now:0.0} drop {dropped} stale (new encounter g{Generation})");
        }

        /// <summary>Reports an event. Returns the queued request or null (no line, cooldown, duplicate).</summary>
        public VoiceRequest Raise(VoiceEvent ev, string speaker, float now, int context = -1, string dedupKey = null)
        {
            dedupKey ??= $"{ev}:{speaker}:{context}:g{Generation}";
            if (recentKeys.Contains(dedupKey)) { log.Add($"{now:0.0} dedup {dedupKey}"); return null; }
            var options = new List<VoiceLine>();
            foreach (var l in lines)
                if (l.trigger == ev && (speaker == null || l.speaker == speaker) && (l.context < 0 || l.context == context)
                    && (!lineReadyAt.TryGetValue(l.id, out var t) || now >= t))
                    options.Add(l);
            if (options.Count == 0) { log.Add($"{now:0.0} none {ev} {speaker}"); return null; }
            var line = options[rng.Next(options.Count)];      // variants of the same event only
            recentKeys.Add(dedupKey);
            var req = new VoiceRequest { line = line, generation = Generation, queuedAt = now, expiresAt = now + line.ttl, dedupKey = dedupKey };
            queue.Add(req);
            queue.Sort((a, b) => b.line.priority != a.line.priority ? b.line.priority.CompareTo(a.line.priority) : a.queuedAt.CompareTo(b.queuedAt));
            log.Add($"{now:0.0} queue {req} p{line.priority}");
            return req;
        }

        /// <summary>Should the playing line yield to a waiting one? Only by explicit policy.</summary>
        public bool ShouldInterrupt(float now)
        {
            Expire(now);
            if (Current == null || queue.Count == 0) return false;
            var top = queue[0];
            return Current.line.interrupt == Interrupt.ByHigherPriority && top.line.priority > Current.line.priority;
        }

        /// <summary>Takes the next playable request when the channel is free (or after an allowed interruption).</summary>
        public VoiceRequest Next(float now)
        {
            Expire(now);
            for (int i = 0; i < queue.Count; i++)
            {
                var r = queue[i];
                if (speakerReadyAt.TryGetValue(r.line.speaker, out var s) && now < s) continue;
                queue.RemoveAt(i);
                if (Current != null) log.Add($"{now:0.0} interrupt {Current} by {r}");
                Current = r;
                lineReadyAt[r.line.id] = now + r.line.cooldown;
                log.Add($"{now:0.0} play {r}");
                return r;
            }
            return null;
        }

        /// <summary>The clip ended (or was cut by an allowed interruption: no speaker gap then). Frees the channel.</summary>
        public void Finished(float now, bool interrupted = false)
        {
            if (Current == null) return;
            speakerReadyAt[Current.line.speaker] = now + (interrupted ? 0f : speakerGap);
            log.Add($"{now:0.0} {(interrupted ? "cut" : "end")} {Current}");
            Current = null;
        }

        void Expire(float now)
        {
            for (int i = queue.Count - 1; i >= 0; i--)
                if (queue[i].expiresAt < now || queue[i].generation != Generation)
                {
                    log.Add($"{now:0.0} expire {queue[i]}");
                    queue.RemoveAt(i);
                }
        }
    }
}
