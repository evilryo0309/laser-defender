using System;

namespace Kit
{
    /// <summary>The part of the world the screen shows, in field units, with Y down. It always holds the whole field, in the middle.</summary>
    public readonly struct View
    {
        public readonly float Left, Top, Right, Bottom;
        /// <summary>Screen pixels for each field unit.</summary>
        public readonly float Scale;
        /// <summary>Field units in one pixel of the page, which is two or three screen pixels on a phone.</summary>
        public readonly float Pixel;

        /// <summary>
        /// The unit for words and buttons. It is a field unit, or a pixel of the page where a field unit is smaller, so
        /// a size of 16 units is never drawn smaller than 16 pixels.
        /// </summary>
        public float Unit => Math.Max(1f, Pixel);

        private View(float left, float top, float right, float bottom, float scale, float pixel)
        {
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
            Scale = scale;
            Pixel = pixel;
        }

        /// <param name="pixelRatio">Screen pixels in one pixel of the page.</param>
        public static View Fit(float pixelWidth, float pixelHeight, float fieldWidth, float fieldHeight, float pixelRatio = 1f)
        {
            var scale = Math.Min(pixelWidth / fieldWidth, pixelHeight / fieldHeight);
            float sides = (pixelWidth / scale - fieldWidth) / 2f, ends = (pixelHeight / scale - fieldHeight) / 2f;
            return new View(-sides, -ends, fieldWidth + sides, fieldHeight + ends, scale, pixelRatio / scale);
        }

        /// <summary>A size in field units that is never drawn smaller than a number of pixels of the page.</summary>
        public float AtLeast(float units, float pixels) => Math.Max(units, pixels * Pixel);

        /// <param name="pixelY">Counted from the bottom, as Unity does.</param>
        public void ToField(float pixelX, float pixelY, out float x, out float y)
        {
            x = Left + pixelX / Scale;
            y = Bottom - pixelY / Scale;
        }
    }
}
