namespace Kit
{
    /// <summary>The pause and the buttons on the screen as JSON, so a script can press them in a real browser.</summary>
    public static class PauseProbe
    {
        /// <returns>Two members of a JSON object. A button is its middle and its size, in pixels of the page.</returns>
        public static string Describe(Pause pause, PauseWords words, in View view, bool canPause) => "";
    }
}
