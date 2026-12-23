namespace Game.Domain
{
    /// <summary>시드가 같으면 어느 플랫폼에서나 같은 순서를 내는 난수 (SplitMix64).</summary>
    public sealed class SeededRandom
    {
        private ulong _state;

        public SeededRandom(ulong seed)
        {
            _state = seed;
        }

        /// <summary>0 이상 1 미만.</summary>
        public double NextDouble() => (NextUInt64() >> 11) * (1.0 / (1UL << 53));

        /// <summary>0 이상 max 미만.</summary>
        public int NextInt(int max) => (int)(NextDouble() * max);

        public double Range(double min, double max) => min + NextDouble() * (max - min);

        private ulong NextUInt64()
        {
            unchecked
            {
                var z = _state += 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }
    }
}
