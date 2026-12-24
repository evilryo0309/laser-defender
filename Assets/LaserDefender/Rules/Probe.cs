using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kit;

namespace LaserDefender
{
    /// <summary>Writes the game as JSON, so tools/play.mjs can play it in a real browser.</summary>
    public static class Probe
    {
        public static string Describe(Stage stage, in View view)
        {
            var session = stage.Session;
            var battle = session.Battle;
            var ship = battle.Ship;
            var enemies = battle.Enemies.Where(e => e.Alive).Select(e => Numbers(e.X, e.Y));
            var bolts = battle.Bolts.Select(b => Numbers(b.X, b.Y, b.VX, b.VY));
            return FormattableString.Invariant($"{{\"step\":\"{session.Flow.Step}\",\"howTo\":\"{stage.HowTo}\",\"level\":{session.Flow.Level},\"score\":{session.Score.Now},\"hits\":{ship.HitsLeft},") +
                   FormattableString.Invariant($"\"x\":{ship.X:0.0},\"y\":{ship.Y:0.0},\"width\":{battle.Field.Width:0.0},\"height\":{battle.Field.Height:0.0},") +
                   $"{PauseProbe.Describe(session.Pause, stage.Words.Pause, view, session.CanPause)}," +
                   $"\"enemies\":{List(enemies)},\"bolts\":{List(bolts)}}}";
        }

        private static string Numbers(params float[] values) => List(values.Select(v => v.ToString("0.0", CultureInfo.InvariantCulture)));

        private static string List(IEnumerable<string> items) => "[" + string.Join(",", items) + "]";
    }
}
