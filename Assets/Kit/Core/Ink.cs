using System;

namespace Kit
{
    /// <summary>An sRGB color with opacity, as the style sheet writes it.</summary>
    public readonly struct Ink
    {
        public readonly byte R, G, B, A;

        public Ink(byte r, byte g, byte b, byte a = 255)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        public static Ink Hex(string hex)
        {
            var value = Convert.ToInt32(hex.TrimStart('#'), 16);
            return new Ink((byte)(value >> 16), (byte)(value >> 8), (byte)value);
        }

        public Ink Fade(float share) => new Ink(R, G, B, (byte)(A * Curve.Clamp01(share) + 0.5f));
    }
}
