namespace Kit
{
    /// <summary>A rectangle in field units, given by its center.</summary>
    public readonly struct Zone
    {
        public readonly float X, Y, Width, Height;

        public Zone(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public float Left => X - Width / 2f;
        public float Right => X + Width / 2f;
        public float Top => Y - Height / 2f;
        public float Bottom => Y + Height / 2f;

        public bool Holds(float x, float y) => x >= Left && x <= Right && y >= Top && y <= Bottom;

        public bool Meets(in Zone other) => Left < other.Right && other.Left < Right && Top < other.Bottom && other.Top < Bottom;
    }
}
