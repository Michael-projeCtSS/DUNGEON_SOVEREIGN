namespace DungeonSovereign.Characters
{
    /// <summary>
    /// SplitMix64: tiny, platform-independent PRNG. UnityEngine.Random and System.Random are avoided so a stored
    /// seed reproduces the same hero on every machine and Unity version.
    /// </summary>
    public struct DeterministicRandom
    {
        ulong state;

        public DeterministicRandom(ulong seed) { state = seed; }

        public ulong NextULong()
        {
            ulong z = state += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        /// <summary>Uniform integer in [0, count).</summary>
        public int Range(int count) => count <= 0 ? 0 : (int)(NextULong() % (ulong)count);

        /// <summary>Uniform float in [0, 1).</summary>
        public float Value() => (NextULong() >> 40) / (float)(1UL << 24);
    }
}
