using System.Collections.Generic;
using DungeonSovereign.Characters;

namespace DungeonSovereign.Audio
{
    /// <summary>Deterministic shuffle bag: every item plays once per cycle, and none of the last <c>avoidRecent</c>
    /// picks comes again straight away, including across the boundary where the bag refills.</summary>
    public sealed class ShuffleBag
    {
        readonly int count;
        readonly int avoid;
        readonly List<int> pool = new();
        readonly List<int> recent = new();
        DeterministicRandom rng;

        public ShuffleBag(int count, ulong seed, int avoidRecent = 1)
        {
            this.count = count;
            avoid = System.Math.Max(0, System.Math.Min(avoidRecent, count - 1));
            rng = new DeterministicRandom(seed);
        }

        public int Count => count;

        public int Next()
        {
            if (count <= 0) return -1;
            if (pool.Count == 0) for (int i = 0; i < count; i++) pool.Add(i);
            var candidates = pool.FindAll(i => !recent.Contains(i));
            if (candidates.Count == 0)
            {
                // Only recent items are left in this cycle: start the next cycle early rather than repeat one.
                for (int i = 0; i < count; i++) if (!pool.Contains(i)) pool.Add(i);
                candidates = pool.FindAll(i => !recent.Contains(i));
            }
            int pick = candidates[rng.Range(candidates.Count)];
            pool.Remove(pick);
            recent.Add(pick);
            if (recent.Count > avoid) recent.RemoveAt(0);
            return pick;
        }
    }
}
