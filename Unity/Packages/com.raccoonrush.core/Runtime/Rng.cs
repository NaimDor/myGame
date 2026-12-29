namespace RaccoonRush.Core
{
    /// <summary>Seeded generator (SplitMix64), so a match can be replayed from its seed and inputs.</summary>
    public sealed class Rng
    {
        ulong _s;
        public Rng(ulong seed) { _s = seed; }
        public ulong Next()
        {
            ulong z = _s += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
        public int Range(int maxExclusive) => (int)(Next() % (ulong)maxExclusive);
        public float Value() => (Next() >> 40) / 16777216f;
        public float Range(float min, float max) => min + (max - min) * Value();
    }
}
