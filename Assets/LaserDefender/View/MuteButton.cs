using Kit;

namespace LaserDefender
{
    /// <summary>The sound button in the top right corner. Every look draws it here, so a press finds it.</summary>
    public static class MuteButton
    {
        private const float Inset = 30f, Reach = 28f;

        public static float X(in View view) => view.Right - Inset;
        public static float Y(in View view) => view.Top + Inset;

        public static bool Holds(in View view, float x, float y)
        {
            float dx = x - X(view), dy = y - Y(view);
            return dx * dx + dy * dy < Reach * Reach;
        }
    }
}
