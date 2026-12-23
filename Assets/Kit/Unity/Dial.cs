using System;
using UnityEngine;

namespace Kit
{
    /// <summary>The nine colors of the dial look, from its style sheet.</summary>
    public static class DialInk
    {
        public static readonly Ink Night = Ink.Hex("#0F0915");
        public static readonly Ink Disc = Ink.Hex("#23182F");
        public static readonly Ink Orbit = Ink.Hex("#433653");
        public static readonly Ink Tick = Ink.Hex("#6C5984");
        public static readonly Ink Then = Ink.Hex("#C79EFA");
        public static readonly Ink ThenDark = Ink.Hex("#49375F");
        public static readonly Ink Now = Ink.Hex("#E9A546");
        public static readonly Ink Light = Ink.Hex("#F7F3EB");
        public static readonly Ink OnNow = Ink.Hex("#1A0C00");
    }

    /// <summary>The parts every game in the dial look shares: rolling digits, the clock's ticks, the hit and the iris.</summary>
    public static class Dial
    {
        public const float Turn = Mathf.PI * 2f;
        public const float Up = -Mathf.PI / 2f;
        public const float IrisFor = 0.6f;

        /// <summary>Height of a capital letter in Anybody, as a share of the font size.</summary>
        private const float Cap = 0.71f;

        /// <summary>Digits around a center, all the same width, each rolling on its own.</summary>
        /// <param name="cap">Height of the digits.</param>
        public static void Digits(Painter painter, Font font, Odometer number, float x, float y, float cap, float widest, Ink ink)
        {
            var shapes = painter.Shapes;
            var places = Math.Max(number.Before, number.Now).ToString().Length;
            var cell = painter.Measure(font, "0", cap / Cap);
            var shrink = Math.Min(1f, widest / (cell * places));
            cap *= shrink;
            cell *= shrink;
            float size = cap / Cap, baseline = y + cap / 2f, share = number.Share;
            var length = Curve.Mix(number.Before.ToString().Length, number.Now.ToString().Length, share);
            var place = 0;
            foreach (var (before, now) in number.Digits)
            {
                var at = x + ((length - 1f) / 2f - place++) * cell;
                if (before == now || share >= 1f)
                {
                    painter.Text(font, now.ToString(), at, baseline, size, ink);
                    continue;
                }
                shapes.Clip(0f, 1f, -(y - cap * 0.64f));
                shapes.Clip(0f, -1f, y + cap * 0.64f);
                painter.Text(font, now.ToString(), at, baseline + (1f - share) * cap * 1.3f, size, ink);
                painter.Text(font, before.ToString(), at, baseline - share * cap * 1.3f, size, ink);
                shapes.Unclip();
                shapes.Unclip();
            }
        }

        /// <summary>One short line across the rim of a circle.</summary>
        public static void TickMark(Shapes shapes, float x, float y, float angle, float from, float to, float width, Ink ink)
        {
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            shapes.Line(x + cos * from, y + sin * from, x + cos * to, y + sin * to, width, ink);
        }

        /// <summary>A hit that does not break its target: one ring, opening.</summary>
        public static void Hit(Shapes shapes, float x, float y, float age)
        {
            var share = age / 0.35f;
            if (share < 1f) shapes.Ring(x, y, 16f + 34f * Curve.Out(share), 5f * (1f - share), DialInk.Light);
        }

        /// <summary>The disc that opens where something broke, hollows out, and pushes the clock's ticks away.</summary>
        public static void Burst(Shapes shapes, float x, float y, float age, float scale, Ink ink)
        {
            shapes.Push(x, y, 0f, scale);
            float open = Curve.Out(age / 0.55f) * 80f, hole = Curve.Out(Curve.Seg(age, 0.09f, 0.75f)) * 81f;
            if (hole <= 0f) shapes.Disc(0f, 0f, open, ink);
            else if (open > hole) shapes.Ring(0f, 0f, (open + hole) / 2f, open - hole, ink);
            if (age < 0.6f)
            {
                var go = Curve.Out(age / 0.7f);
                for (var i = 0; i < 12; i++)
                    TickMark(shapes, 0f, 0f, i / 12f * Turn, Curve.Mix(40f, 128f, go), Curve.Mix(70f, 132f, go), 4f, DialInk.Light);
            }
            shapes.Pop();
        }

        /// <summary>The flash and the slices that fly out, drawn over everything else.</summary>
        public static void Shards(Shapes shapes, float x, float y, float age, int number, float radius, float scale, Ink ink)
        {
            if (age > 1f) return;
            shapes.Push(x, y, 0f, scale);
            if (age < 0.07f) shapes.Disc(0f, 0f, 46f, DialInk.Light);
            var size = 1f - Curve.Smooth(Curve.Seg(age, 0.35f, 1f));
            for (var i = 0; i < 6; i++)
            {
                var angle = i / 6f * Turn + 0.4f;
                var far = 118f * Curve.Out(age / 0.9f) * (0.7f + Curve.Scatter(i, number) * 0.6f);
                shapes.Push(Mathf.Cos(angle) * far, Mathf.Sin(angle) * far + 60f * age * age, angle + age * 7f * (i % 2 == 1 ? 1f : -1f), size);
                shapes.Pie(0f, 0f, radius * 0.8f, -0.5f, 0.5f, i % 2 == 1 ? ink : DialInk.Light);
                shapes.Pop();
            }
            shapes.Pop();
        }

        /// <summary>Night over the whole view with a round hole that opens from a point, like the site between two pages.</summary>
        public static void Iris(Painter painter, float x, float y, float share)
        {
            if (share >= 1f) return;
            var view = painter.View;
            var reach = Mathf.Sqrt(Mathf.Pow(view.Right - view.Left, 2f) + Mathf.Pow(view.Bottom - view.Top, 2f));
            var hole = Curve.Iris(share) * reach;
            painter.Shapes.Ring(x, y, hole + reach, reach * 2f, DialInk.Night);
            if (share > 0f) painter.Shapes.Ring(x, y, hole, 2f, DialInk.Tick);
        }
    }
}
