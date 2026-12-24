namespace LaserDefender
{
    public enum EnemyKind { Guard, Boss }

    public sealed class Enemy
    {
        public readonly EnemyKind Kind;
        public readonly float Radius;
        public readonly int Hits;
        /// <summary>Its place in the arriving order. Looks use it to keep neighbours out of step.</summary>
        public readonly int Index;

        public float X { get; internal set; }
        public float Y { get; internal set; }
        public int HitsLeft { get; internal set; }
        /// <summary>0 before it arrives, 1 once it is in its place.</summary>
        public float Born { get; internal set; }
        public float SinceHit { get; internal set; } = 99f;
        /// <summary>Seconds into the dive. Below 0 it shivers before it lets go. Null while it holds its place.</summary>
        public float? Dive { get; internal set; }

        internal float DiveFromX, DiveFromY, DiveToX;

        public bool Alive => HitsLeft > 0;
        public bool IsDiving => Dive != null;
        /// <summary>In its place and able to act.</summary>
        public bool Ready => Alive && Born >= 1f && !IsDiving;

        internal Enemy(EnemyKind kind, int index, float radius, int hits)
        {
            Kind = kind;
            Index = index;
            Radius = radius;
            Hits = HitsLeft = hits;
        }

        internal void TakeOver(Enemy other)
        {
            HitsLeft = other.HitsLeft;
            SinceHit = other.SinceHit;
        }
    }

    /// <summary>A laser of the player. Y is its tip.</summary>
    public struct Shot
    {
        public float X, Y;
    }

    public struct Bolt
    {
        public const float Radius = 7f;
        public float X, Y, VX, VY;
        public bool Aimed;
    }
}
