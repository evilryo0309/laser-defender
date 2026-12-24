using System;

namespace LaserDefender
{
    /// <summary>The size of the playing field, in the units of the style sheet: 960 x 540 on a desktop, 390 x 844 on a phone. Y points down.</summary>
    public sealed class Field
    {
        private const float WideHeight = 540f, NarrowestWide = 760f, WidestWide = 1200f;
        private const float TallWidth = 390f, ShortestTall = 760f;
        internal const float TallestTall = 844f;

        public readonly bool Tall;
        /// <summary>True for a phone held sideways, which is wide and has little height.</summary>
        public readonly bool Low;
        public readonly float Width, Height;

        /// <summary>Height of the ship in the middle, on top of the planet.</summary>
        public readonly float ShipLine;
        public readonly float PlanetRadius;
        public readonly float EnemyRadius, BossRadius;
        public readonly float ShotSpeed;
        /// <summary>Bolts fly faster on the tall field, because they have further to go.</summary>
        public readonly float BoltPace;

        public float ShipMin => Ship.HalfWidth + 2f;
        public float ShipMax => Width - ShipMin;

        private Field(bool tall, float width, float height)
        {
            Tall = tall;
            Width = width;
            Height = height;
            ShipLine = height - (tall ? 180f : 132f);
            PlanetRadius = tall ? width * 560f / TallWidth : 1250f;
            EnemyRadius = tall ? 31f : 30f;
            BossRadius = tall ? 64f : 68f;
            ShotSpeed = tall ? 760f : 560f;
            BoltPace = tall ? 1.35f : 1f;
        }

        /// <summary>The field that fills a window of this shape, or comes closest to it.</summary>
        public static Field Fit(float pixelWidth, float pixelHeight)
        {
            var shape = pixelWidth / pixelHeight;
            if (shape >= 1f) return new Field(false, Math.Clamp(WideHeight * shape, NarrowestWide, WidestWide), WideHeight);
            var height = Math.Clamp(TallWidth / shape, ShortestTall, TallestTall);
            return new Field(true, Math.Max(TallWidth, height * shape), height);
        }

        /// <summary>The planet falls away to the sides, and the ship follows it.</summary>
        public float ShipY(float x)
        {
            var side = x - Width / 2f;
            return ShipLine + PlanetRadius - (float)Math.Sqrt(PlanetRadius * PlanetRadius - side * side);
        }
    }
}
