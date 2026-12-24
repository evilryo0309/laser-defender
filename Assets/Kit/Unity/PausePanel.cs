using UnityEngine;

namespace Kit
{
    /// <summary>Draws the buttons in the corner and the pause screen, in the dial look.</summary>
    public readonly struct PausePanel
    {
        // Letters of the wide English font look larger than Chinese ones of the same size.
        private const float EnglishSize = 0.8f, LabelSize = 22f;

        private readonly Painter painter;
        private readonly Font title, body;
        private readonly bool chinese;

        private Shapes Shapes => painter.Shapes;
        private View View => painter.View;

        /// <param name="title">The font of the headlines in the language of the page.</param>
        /// <param name="body">The font of small text.</param>
        public PausePanel(Painter painter, Font title, Font body, bool chinese)
        {
            this.painter = painter;
            this.title = title;
            this.body = body;
            this.chinese = chinese;
        }

        /// <summary>Night over the level, the words, and the buttons.</summary>
        /// <param name="down">The button a finger is on.</param>
        public void Screen(in PauseScreen screen, PauseChoice? down)
        {
            // Edges fade out over a pixel, so the night reaches past the screen.
            var past = 9f * View.Unit;
            float left = View.Left - past, top = View.Top - past, right = View.Right + past, bottom = View.Bottom + past;
            Shapes.Poly(DialInk.Night.Fade(0.88f), left, top, right, top, right, bottom, left, bottom);

            Headline(screen.Title, screen.X, screen.TitleY, PauseScreen.TitleSize * View.Unit, DialInk.Light);
            if (screen.Line != null) painter.Text(body, screen.Line, screen.X, screen.LineY, PauseScreen.LineSize * View.Unit, DialInk.Light);
            foreach (var button in screen.Buttons) Button(button, button.Choice == down);
        }

        /// <summary>The sound button in the top right corner.</summary>
        public void SoundButton(bool muted)
        {
            var ink = DialInk.Light.Fade(0.75f);
            Shapes.Push(Corner.X(View, CornerButton.Sound), Corner.Y(View), 0f, View.Unit);
            Shapes.Poly(ink, -10f, -4f, -5f, -4f, 1f, -9f, 1f, 9f, -5f, 4f, -10f, 4f);
            if (muted) Shapes.Line(-11f, 11f, 11f, -11f, 2f, ink);
            else
            {
                Shapes.Arc(1f, 0f, 6f, -0.8f, 0.8f, 2f, ink);
                Shapes.Arc(1f, 0f, 11f, -0.8f, 0.8f, 2f, ink);
            }
            Shapes.Pop();
        }

        /// <summary>The pause button to the left of it.</summary>
        public void PauseButton()
        {
            var ink = DialInk.Light.Fade(0.75f);
            Shapes.Push(Corner.X(View, CornerButton.Pause), Corner.Y(View), 0f, View.Unit);
            Shapes.Line(-4.5f, -9f, -4.5f, 9f, 4f, ink);
            Shapes.Line(4.5f, -9f, 4.5f, 9f, 4f, ink);
            Shapes.Pop();
        }

        private void Button(in Button<PauseChoice> button, bool down)
        {
            var zone = button.Zone;
            var reach = (zone.Width - zone.Height) / 2f;
            var edge = button.Main ? down ? DialInk.Light : DialInk.Now : down ? DialInk.Then : DialInk.Tick;
            Shapes.Pill(zone.X - reach, zone.Y, zone.X + reach, zone.Y, zone.Height, edge);
            if (!button.Main) Shapes.Pill(zone.X - reach, zone.Y, zone.X + reach, zone.Y, zone.Height - 3f * View.Unit, down ? DialInk.ThenDark : DialInk.Disc);

            var size = LabelSize * View.Unit;
            Headline(button.Label, zone.X, zone.Y + size * (chinese ? 0.36f : 0.29f), size, button.Main ? DialInk.OnNow : DialInk.Light, zone.Width - zone.Height * 0.6f);
        }

        private void Headline(string text, float x, float baseline, float size, Ink ink, float widest = float.MaxValue)
        {
            if (!chinese) size *= EnglishSize;
            painter.Text(title, text, x, baseline, size * Mathf.Min(1f, widest / painter.Measure(title, text, size)), ink);
        }
    }
}
