using System;

namespace Kit
{
    /// <summary>The part of the world the screen shows, in field units, with Y down. It always holds the whole field, in the middle.</summary>
    public readonly struct View
    {
        public readonly float Left, Top, Right, Bottom;
        /// <summary>Pixels for each field unit.</summary>
        public readonly float Scale;

        private View(float left, float top, float right, float bottom, float scale)
        {
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
            Scale = scale;
        }

        public static View Fit(float pixelWidth, float pixelHeight, float fieldWidth, float fieldHeight)
        {
            var scale = Math.Min(pixelWidth / fieldWidth, pixelHeight / fieldHeight);
            float sides = (pixelWidth / scale - fieldWidth) / 2f, ends = (pixelHeight / scale - fieldHeight) / 2f;
            return new View(-sides, -ends, fieldWidth + sides, fieldHeight + ends, scale);
        }

        /// <param name="pixelY">Counted from the bottom, as Unity does.</param>
        public void ToField(float pixelX, float pixelY, out float x, out float y)
        {
            x = Left + pixelX / Scale;
            y = Bottom - pixelY / Scale;
        }
    }
}
