namespace Fanus.Simulation
{
    /// <summary>
    /// Small xorshift64* generator whose whole state lives in the tank,
    /// so the client and the server produce the same result from the same save.
    /// </summary>
    public static class DeterministicRandom
    {
        public static ulong NextULong(TankState tank)
        {
            ulong x = tank.rngState;
            if (x == 0) x = 0x9E3779B97F4A7C15UL;
            x ^= x >> 12;
            x ^= x << 25;
            x ^= x >> 27;
            tank.rngState = x;
            return x * 0x2545F4914F6CDD1DUL;
        }

        /// <summary>Uniform double in [0, 1).</summary>
        public static double NextDouble(TankState tank)
        {
            return (NextULong(tank) >> 11) * (1.0 / 9007199254740992.0);
        }

        /// <summary>Uniform int in [minInclusive, maxInclusive].</summary>
        public static int Range(TankState tank, int minInclusive, int maxInclusive)
        {
            int span = maxInclusive - minInclusive + 1;
            return minInclusive + (int)(NextDouble(tank) * span);
        }
    }
}
