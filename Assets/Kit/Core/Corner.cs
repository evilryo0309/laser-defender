namespace Kit
{
    public enum CornerButton { Sound, Pause }

    /// <summary>The round buttons side by side in the top right corner. Every look draws them here, so a press finds them.</summary>
    public static class Corner
    {
        private const float Inset = 30f, Reach = 28f;

        public static float X(in View view, CornerButton button) => view.Right - (Inset + (int)button * Reach * 2f) * view.Unit;
        public static float Y(in View view) => view.Top + Inset * view.Unit;
        public static float Size(in View view) => Reach * 2f * view.Unit;

        /// <param name="canPause">False on a screen without a pause button.</param>
        public static CornerButton? At(in View view, float x, float y, bool canPause)
        {
            if (Holds(view, CornerButton.Sound, x, y)) return CornerButton.Sound;
            if (canPause && Holds(view, CornerButton.Pause, x, y)) return CornerButton.Pause;
            return null;
        }

        private static bool Holds(in View view, CornerButton button, float x, float y)
        {
            float dx = x - X(view, button), dy = y - Y(view), reach = Size(view) / 2f;
            return dx * dx + dy * dy < reach * reach;
        }
    }
}
