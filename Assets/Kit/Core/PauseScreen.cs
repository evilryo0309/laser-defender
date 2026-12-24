using System.Collections.Generic;

namespace Kit
{
    /// <summary>
    /// Where the pause screen puts its words and buttons, in the middle of any view. It is laid out in the unit for
    /// words, so it stays easy to read over a level that the turned screen shows very small.
    /// </summary>
    public readonly struct PauseScreen
    {
        public const float TitleSize = 34f, LineSize = 16f;
        private const float TitleHeight = 26f, LineHeight = 30f, UnderWords = 20f;
        private const float ButtonWidth = 240f, ButtonHeight = 48f, Between = 10f;

        public readonly string Title;
        /// <summary>One line under the title, or null.</summary>
        public readonly string Line;
        public readonly float X, TitleY, LineY;
        public readonly IReadOnlyList<Button<PauseChoice>> Buttons;

        private PauseScreen(string title, string line, float x, float titleY, float lineY, IReadOnlyList<Button<PauseChoice>> buttons)
        {
            Title = title;
            Line = line;
            X = x;
            TitleY = titleY;
            LineY = lineY;
            Buttons = buttons;
        }

        public static PauseScreen Lay(Pause pause, PauseWords words, in View view)
        {
            var turned = pause.Step == PauseStep.Turned;
            var unit = view.Unit;
            var count = pause.Choices.Count;
            var wordsHeight = TitleHeight + (turned ? LineHeight : 0f);
            var height = wordsHeight + UnderWords + count * ButtonHeight + (count - 1) * Between;
            float x = (view.Left + view.Right) / 2f, top = (view.Top + view.Bottom) / 2f - height / 2f * unit;

            var buttons = new Button<PauseChoice>[count];
            for (var i = 0; i < count; i++)
            {
                var y = top + (wordsHeight + UnderWords + i * (ButtonHeight + Between) + ButtonHeight / 2f) * unit;
                var choice = pause.Choices[i];
                buttons[i] = new Button<PauseChoice>(choice, words.For(choice, turned), new Zone(x, y, ButtonWidth * unit, ButtonHeight * unit), choice == pause.Picked);
            }
            return new PauseScreen(turned ? words.Turned : words.Paused, turned ? words.TurnBack : null, x, top + TitleHeight * unit, top + wordsHeight * unit, buttons);
        }
    }
}
