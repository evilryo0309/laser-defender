using System;
using System.Collections.Generic;

namespace Kit
{
    /// <summary>The pause and the buttons on the screen as JSON, so a script can press them in a real browser.</summary>
    public static class PauseProbe
    {
        /// <returns>Two members of a JSON object. A button is its middle and its size, in pixels of the page.</returns>
        public static string Describe(Pause pause, PauseWords words, in View view, bool canPause)
        {
            var size = Corner.Size(view);
            var buttons = new List<string> { Button("Sound", new Zone(Corner.X(view, CornerButton.Sound), Corner.Y(view), size, size), view) };
            if (canPause && !pause.IsOn) buttons.Add(Button("Pause", new Zone(Corner.X(view, CornerButton.Pause), Corner.Y(view), size, size), view));
            foreach (var button in PauseScreen.Lay(pause, words, view).Buttons) buttons.Add(Button(button.Choice.ToString(), button.Zone, view));
            var paused = pause.IsOn ? $"\"{pause.Step}\"" : "null";
            return $"\"paused\":{paused},\"buttons\":{{{string.Join(",", buttons)}}}";
        }

        private static string Button(string name, in Zone zone, in View view)
        {
            float x = (zone.X - view.Left) / view.Pixel, y = (zone.Y - view.Top) / view.Pixel;
            return FormattableString.Invariant($"\"{name}\":[{x:0},{y:0},{zone.Width / view.Pixel:0},{zone.Height / view.Pixel:0}]");
        }
    }
}
