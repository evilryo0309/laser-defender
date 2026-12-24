using System;

namespace LaserDefender
{
    public sealed class Ship
    {
        public const float Speed = 620f;
        public const float HalfWidth = 29f;
        /// <summary>Smaller than the drawing, so a near miss is a miss.</summary>
        public const float HitRadius = 16f;
        public const int Hits = 3;
        public const float SafeAfterHit = 1.2f;
        public const float FireEvery = 0.2f;

        private readonly Field field;

        public float X { get; private set; }
        public float Y => field.ShipY(X);
        /// <summary>Share of full speed, from -1 to 1.</summary>
        public float Drift { get; private set; }
        public int HitsLeft { get; private set; } = Hits;
        public float SafeFor { get; private set; }
        public float SinceShot { get; private set; } = 99f;
        public bool Alive => HitsLeft > 0;

        public Ship(Field field)
        {
            this.field = field;
            X = field.Width / 2f;
        }

        /// <summary>The same ship at the same share of the way across another field.</summary>
        internal Ship(Ship other, Field field)
        {
            this.field = field;
            X = Math.Clamp(other.X / other.field.Width * field.Width, field.ShipMin, field.ShipMax);
            HitsLeft = other.HitsLeft;
            SafeFor = other.SafeFor;
        }

        internal void Move(float dt, in Controls controls)
        {
            SafeFor = Math.Max(0f, SafeFor - dt);
            var reach = Speed * dt;
            var way = controls.Target is float target
                ? Math.Clamp(target - X, -reach, reach)
                : Math.Clamp(controls.Steer, -1f, 1f) * reach;
            var before = X;
            X = Math.Clamp(X + way, field.ShipMin, field.ShipMax);
            Drift = (X - before) / reach;
        }

        internal bool Shoots(float dt, bool fire)
        {
            SinceShot += dt;
            if (!fire || SinceShot < FireEvery - dt * 0.5f) return false;
            SinceShot = 0f;
            return true;
        }

        internal bool Touches(float x, float y, float radius)
        {
            float dx = x - X, dy = y - Y, near = radius + HitRadius * field.Small;
            return Alive && SafeFor <= 0f && dx * dx + dy * dy < near * near;
        }

        internal void TakeHit()
        {
            HitsLeft--;
            SafeFor = SafeAfterHit;
        }
    }
}
