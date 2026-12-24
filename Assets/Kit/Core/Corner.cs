namespace Kit
{
    public enum CornerButton { Sound, Pause }

    /// <summary>The round buttons side by side in the top right corner. Every look draws them here, so a press finds them.</summary>
    public static class Corner
    {
        public static float X(in View view, CornerButton button) => 0f;
        public static float Y(in View view) => 0f;

        /// <param name="canPause">False on a screen without a pause button.</param>
        public static CornerButton? At(in View view, float x, float y, bool canPause) => null;
    }
}
