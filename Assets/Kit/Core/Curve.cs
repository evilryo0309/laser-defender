using System;

namespace Kit
{
    /// <summary>The motion shared by every remake. Out and Iris are the two curves of the portfolio site.</summary>
    public static class Curve
    {
        public static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;

        public static float Mix(float from, float to, float share) => from + (to - from) * share;

        /// <summary>How far <paramref name="time"/> is through the span, from 0 to 1.</summary>
        public static float Seg(float time, float start, float end) => Clamp01((time - start) / (end - start));

        public static float Smooth(float share)
        {
            var k = Clamp01(share);
            return k * k * (3f - 2f * k);
        }

        public static float Out(float share) => Bezier(0.16f, 1f, 0.3f, 1f, share);

        public static float Iris(float share) => Bezier(0.65f, 0f, 0.2f, 1f, share);

        /// <summary>A stable number from 0 to 1 for item <paramref name="index"/>, for scattering stars and debris.</summary>
        public static float Scatter(int index, int salt = 0)
        {
            var value = Math.Sin((index + 1) * 127.1 + salt * 311.7) * 43758.5453;
            return (float)(value - Math.Floor(value));
        }

        // The same reading as CSS cubic-bezier: solve x for the share of time, then return y.
        private static float Bezier(float x1, float y1, float x2, float y2, float share)
        {
            if (share <= 0f) return 0f;
            if (share >= 1f) return 1f;
            float low = 0f, high = 1f, u = share;
            for (var i = 0; i < 20; i++)
            {
                u = (low + high) / 2f;
                if (Along(x1, x2, u) < share) low = u;
                else high = u;
            }
            return Along(y1, y2, u);
        }

        private static float Along(float a, float b, float u)
        {
            var v = 1f - u;
            return 3f * a * u * v * v + 3f * b * u * u * v + u * u * u;
        }
    }
}
