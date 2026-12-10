using System;

namespace Technolithic
{
    public static class ViewRandom
    {
        private static readonly Random random = new Random();

        public static int Range(int min, int max)
        {
            return random.Next(min, max);
        }

        public static int Range(int maxValue)
        {
            return random.Next(maxValue);
        }

        public static float NextFloat()
        {
            return (float)random.NextDouble();
        }
    }
}
