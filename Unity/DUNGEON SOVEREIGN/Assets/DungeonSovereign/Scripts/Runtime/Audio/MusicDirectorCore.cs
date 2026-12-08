using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Audio
{
    /// <summary>Music decisions without Unity objects, so they are testable and deterministic: which context wins,
    /// which take plays next (shuffle bag per context, no immediate repeats), when to crossfade, how far to duck
    /// under dialogue. <see cref="MusicDirector"/> only mirrors this state onto two AudioSources.</summary>
    public sealed class MusicDirectorCore
    {
        public readonly struct Take
        {
            public readonly MusicTags tags; public readonly float gainDb; public readonly float duration; public readonly bool playable;
            public Take(MusicTags tags, float gainDb, float duration, bool playable) { this.tags = tags; this.gainDb = gainDb; this.duration = duration; this.playable = playable; }
        }

        struct Req { public MusicContext ctx; public int priority; public long order; }

        readonly List<Take> takes;
        readonly ulong seed;
        readonly Dictionary<MusicContext, (List<int> idx, ShuffleBag bag)> bags = new();
        readonly Dictionary<string, Req> requests = new();
        long order;
        float fade = 1f, fadeDuration;
        int ducks;

        public float crossfadeSeconds = 3f, urgentCrossfadeSeconds = 1.2f;
        public float duckDepthDb = -10f, duckAttackSeconds = 0.15f, duckReleaseSeconds = 0.6f;

        public MusicContext Active { get; private set; } = MusicContext.Silence;
        public int Current { get; private set; } = -1;
        public int Previous { get; private set; } = -1;
        public float DuckDb { get; private set; }
        public float FadeProgress => fade;
        public int StartedCount { get; private set; }
        public readonly List<int> History = new();

        public MusicDirectorCore(IEnumerable<Take> takes, ulong seed)
        {
            this.takes = new List<Take>(takes);
            this.seed = seed;
        }

        public Take this[int i] => takes[i];

        /// <summary>Ask for music. Several owners may ask; the highest priority wins, the latest on a tie.</summary>
        public void Request(string owner, MusicContext ctx, int priority = int.MinValue)
            => requests[owner] = new Req { ctx = ctx, priority = priority == int.MinValue ? MusicContexts.DefaultPriority(ctx) : priority, order = ++order };

        public void Release(string owner) => requests.Remove(owner);
        public void PushDuck() => ducks++;
        public void PopDuck() => ducks = Math.Max(0, ducks - 1);
        public bool Ducking => ducks > 0;

        MusicContext Resolve()
        {
            Req best = default; bool any = false;
            foreach (var r in requests.Values)
                if (!any || r.priority > best.priority || (r.priority == best.priority && r.order > best.order)) { best = r; any = true; }
            return any ? best.ctx : MusicContext.Silence;
        }

        (List<int> idx, ShuffleBag bag) Bag(MusicContext c)
        {
            if (bags.TryGetValue(c, out var b)) return b;
            var tag = MusicContexts.Tag(c);
            var idx = new List<int>();
            for (int i = 0; i < takes.Count; i++) if (takes[i].playable && (takes[i].tags & tag) != 0) idx.Add(i);
            b = (idx, new ShuffleBag(idx.Count, seed ^ ((ulong)c * 0x9E3779B97F4A7C15UL), Math.Max(1, idx.Count / 2)));
            bags[c] = b;
            return b;
        }

        int Pick(MusicContext c)
        {
            var (idx, bag) = Bag(c);
            if (idx.Count == 0) return -1;
            int t = idx[bag.Next()];
            if (t == Current && idx.Count > 1) t = idx[bag.Next()];
            return t;
        }

        void Start(int take, bool urgent)
        {
            Previous = Current;
            Current = take;
            fadeDuration = urgent ? urgentCrossfadeSeconds : crossfadeSeconds;
            fade = fadeDuration <= 0 ? 1f : 0f;
            if (take >= 0) { StartedCount++; History.Add(take); }
        }

        /// <summary>Advance by <paramref name="dt"/>. <paramref name="playhead"/> is the current take's playback time.
        /// Returns true when a new take (or silence, Current = -1) must start on the free voice.</summary>
        public bool Tick(float dt, float playhead)
        {
            bool started = false;
            var want = Resolve();
            bool urgent = MusicContexts.DefaultPriority(want) >= MusicContexts.DefaultPriority(MusicContext.Boss);
            if (want != Active)
            {
                Active = want;
                if (want == MusicContext.Silence) { if (Current >= 0) { Start(-1, false); started = true; } }
                else if (Current < 0 || (takes[Current].tags & MusicContexts.Tag(want)) == 0)
                {
                    int t = Pick(want);
                    if (t != Current) { Start(t, urgent); started = true; }
                }
            }
            else if (Active != MusicContext.Silence && Current < 0)
            {
                int t = Pick(Active);
                if (t >= 0) { Start(t, false); started = true; }
            }
            else if (Current >= 0 && fade >= 1f && takes[Current].duration - playhead <= crossfadeSeconds)
            {
                int t = Pick(Active);
                if (t >= 0) { Start(t, false); started = true; }
            }

            if (fade < 1f) fade = Mathf.Min(1f, fade + dt / Mathf.Max(0.001f, fadeDuration));
            if (fade >= 1f) Previous = -1;

            float target = ducks > 0 ? duckDepthDb : 0f;
            float rate = Mathf.Abs(duckDepthDb) / Mathf.Max(0.001f, ducks > 0 ? duckAttackSeconds : duckReleaseSeconds);
            DuckDb = Mathf.MoveTowards(DuckDb, target, rate * dt);
            return started;
        }

        /// <summary>Equal-power crossfade gains (linear) for the current and the previous voice.</summary>
        public float CurrentGain(AudioBusLevels levels)
            => Current < 0 ? 0f : Mathf.Sin(fade * Mathf.PI * 0.5f) * AudioBusLevels.DbToLinear(takes[Current].gainDb + DuckDb) * levels.Linear(AudioBus.Music);

        public float PreviousGain(AudioBusLevels levels)
            => Previous < 0 ? 0f : Mathf.Cos(fade * Mathf.PI * 0.5f) * AudioBusLevels.DbToLinear(takes[Previous].gainDb + DuckDb) * levels.Linear(AudioBus.Music);
    }
}
