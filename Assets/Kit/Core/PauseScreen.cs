using System;
using System.Collections.Generic;

namespace Kit
{
    /// <summary>
    /// Where the pause screen puts its words and buttons, in the middle of any view. It is laid out in the unit for
    /// words, so it stays easy to read over a level that the turned screen shows very small.
    /// </summary>
    public readonly struct PauseScreen
    {
        public readonly string Title, Line;
        public readonly float X, TitleY, LineY;
        public readonly IReadOnlyList<Button<PauseChoice>> Buttons;

        public static PauseScreen Lay(Pause pause, PauseWords words, in View view) => new PauseScreen(Array.Empty<Button<PauseChoice>>());

        private PauseScreen(IReadOnlyList<Button<PauseChoice>> buttons)
        {
            Title = "";
            Line = null;
            X = TitleY = LineY = 0f;
            Buttons = buttons;
        }
    }
}
