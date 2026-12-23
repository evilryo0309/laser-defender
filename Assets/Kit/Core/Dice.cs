namespace Kit
{
    /// <summary>Random numbers that a test can repeat. The game picks the seed.</summary>
    public sealed class Dice
    {
        private uint state;

        // Zero is the one state xorshift never leaves, so the seed is mixed first.
        public Dice(uint seed) => state = seed * 2654435769u ^ 0x9E3779B9u | 1u;

        public float Next()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state >> 8) / 16777216f;
        }

        public bool Chance(float probability) => Next() < probability;

        public int Pick(int count) => (int)(Next() * count);
    }
}
