using System;

namespace Kit
{
    /// <summary>Holds the world still for a moment after a hit.</summary>
    public sealed class HitStop
    {
        private float left;

        public void Hold(float seconds) => left = Math.Max(left, seconds);

        /// <summary>Takes real time and returns the part of it that reaches the world.</summary>
        public float Pass(float dt)
        {
            var held = Math.Min(left, dt);
            left -= held;
            return dt - held;
        }
    }
}
