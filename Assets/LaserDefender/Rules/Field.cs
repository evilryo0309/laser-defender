using System;

namespace LaserDefender
{
    /// <summary>
    /// The size of the playing field, in the units of the style sheet: 960 x 540 on a desktop, 390 x 844 on a phone, and
    /// about 844 x 346 on a phone held sideways. Y points down.
    /// </summary>
    public sealed class Field
    {
        private enum Shape { Wide, Tall, Low }

        private const float WideHeight = 540f, NarrowestWide = 760f, WidestWide = 1200f;
        private const float TallWidth = 390f, ShortestTall = 760f;
        internal const float TallestTall = 844f;
        // A unit of the low field is about one pixel. A window of less height than LowUnder gets it.
        private const float LowUnder = 480f, LowestLow = 320f, HighestLow = 400f, NarrowestLow = 620f;

        /// <summary>How far a bolt falls on the wide field, from the lowest row to the ship.</summary>
        private const float WideFall = 226f;
        /// <summary>The lower edge of the lowest row on the low field.</summary>
        public const float LowWaveEnds = 133f;

        public readonly bool Tall;
        /// <summary>True for a phone held sideways, which is wide and has little height.</summary>
        public readonly bool Low;
        public readonly float Width, Height;

        /// <summary>Height of the ship in the middle, on top of the planet.</summary>
        public readonly float ShipLine;
        public readonly float PlanetRadius;
        public readonly float EnemyRadius, BossRadius;
        public readonly float ShotSpeed;
        /// <summary>Bolts fly faster on the tall field, because they have further to go, and slower on the low one.</summary>
        public readonly float BoltPace;
        /// <summary>The same for the bolt that is aimed at a ship that stands still.</summary>
        public readonly float AimedPace;

        /// <summary>The boss is close on the low field, so its fan opens wider to leave the same gaps on the ground.</summary>
        public readonly float FanSpread;
        /// <summary>Seconds a diver takes to the bottom of the field.</summary>
        public readonly float DiveFor;

        public float ShipMin => Ship.HalfWidth + 2f;
        public float ShipMax => Width - ShipMin;

        private Field(Shape shape, float width, float height)
        {
            Tall = shape == Shape.Tall;
            Low = shape == Shape.Low;
            Width = width;
            Height = height;
            AimedPace = 1f;
            FanSpread = 1f;
            DiveFor = 1.6f;
            switch (shape)
            {
                case Shape.Tall:
                    ShipLine = height - 180f;
                    PlanetRadius = width * 560f / TallWidth;
                    (EnemyRadius, BossRadius) = (31f, 64f);
                    ShotSpeed = 760f;
                    BoltPace = 1.35f;
                    break;
                case Shape.Low:
                    ShipLine = height - 84f;
                    PlanetRadius = 1900f;
                    (EnemyRadius, BossRadius) = (21f, 36f);
                    ShotSpeed = 400f;
                    // A bolt takes as long to land as on the wide field, so there is as much time to get away.
                    BoltPace = AimedPace = (ShipLine - LowWaveEnds) / WideFall;
                    FanSpread = 1.4f;
                    DiveFor = 1.25f;
                    break;
                default:
                    ShipLine = height - 132f;
                    PlanetRadius = 1250f;
                    (EnemyRadius, BossRadius) = (30f, 68f);
                    ShotSpeed = 560f;
                    BoltPace = 1f;
                    break;
            }
        }

        /// <summary>The field that fills a window of this size, or comes closest to it.</summary>
        /// <param name="width">In pixels of the page, not of the screen: a phone packs two or three of those into one.</param>
        public static Field Fit(float width, float height)
        {
            var shape = width / height;
            if (shape < 1f)
            {
                var tall = Math.Clamp(TallWidth / shape, ShortestTall, TallestTall);
                return new Field(Shape.Tall, Math.Max(TallWidth, tall * shape), tall);
            }
            if (height >= LowUnder) return new Field(Shape.Wide, Math.Clamp(WideHeight * shape, NarrowestWide, WidestWide), WideHeight);
            var low = Math.Clamp(height, LowestLow, HighestLow);
            return new Field(Shape.Low, Math.Clamp(low * shape, NarrowestLow, WidestWide), low);
        }

        /// <summary>The planet falls away to the sides, and the ship follows it.</summary>
        public float ShipY(float x)
        {
            var side = x - Width / 2f;
            return ShipLine + PlanetRadius - (float)Math.Sqrt(PlanetRadius * PlanetRadius - side * side);
        }
    }
}
