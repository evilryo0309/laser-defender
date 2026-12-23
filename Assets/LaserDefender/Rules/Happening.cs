namespace LaserDefender
{
    public enum What
    {
        ShotFired,
        EnemyHit,
        EnemyDown,
        BoltFired,
        FanFired,
        AimedBolt,
        Dived,
        ShipHit,
        ShipDown,
        LevelStarted,
        LevelCleared,
        LevelLost,
    }

    /// <summary>One thing that happened in the battle, for the sounds and the effects to answer.</summary>
    public readonly struct Happening
    {
        public readonly What What;
        public readonly float X, Y;
        public readonly int Points;

        public Happening(What what, float x = 0f, float y = 0f, int points = 0)
        {
            What = what;
            X = x;
            Y = y;
            Points = points;
        }
    }
}
