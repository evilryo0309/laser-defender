namespace LaserDefender
{
    /// <summary>What the player asks for in one moment: a direction from the keys, or a place from a finger.</summary>
    public readonly struct Controls
    {
        public readonly float Steer;
        public readonly float? Target;
        public readonly bool Fire;

        public Controls(float steer = 0f, float? target = null, bool fire = false)
        {
            Steer = steer;
            Target = target;
            Fire = fire;
        }
    }
}
