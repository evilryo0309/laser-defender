using System;
using System.Collections.Generic;

namespace LaserDefender
{
    /// <summary>Where each enemy of a wave belongs at any moment. A pure function of time.</summary>
    internal sealed class Formation
    {
        private const float Edge = 10f;

        private readonly struct Place
        {
            public readonly float X, Y;
            public readonly int Row;
            /// <summary>Position on the circle around the boss, in turns.</summary>
            public readonly float Turn;

            public Place(float x, float y, int row, float turn = 0f)
            {
                X = x;
                Y = y;
                Row = row;
                Turn = turn;
            }
        }

        private readonly Field field;
        private readonly Wave wave;
        private readonly float speed;
        private readonly List<Place> places = new List<Place>();
        private readonly float[] reach;

        public int Count => places.Count;
        public bool HasBoss => wave.March == March.Orbit;

        public Formation(Wave wave, Field field, float speed)
        {
            this.wave = wave;
            this.field = field;
            this.speed = speed;
            // A shorter phone starts the wave closer to the top edge.
            var raise = field.Tall ? (Field.TallestTall - field.Height) * 0.7f : 0f;
            if (HasBoss)
            {
                places.Add(new Place(0f, field.Tall ? 236f - raise : field.Low ? 104f : 150f, 0));
                for (var i = 0; i < wave.Escorts; i++) places.Add(new Place(0f, 0f, 0, i / (float)wave.Escorts));
                reach = new[] { Room(OrbitX) };
                return;
            }

            var rows = field.Tall ? wave.Tall : field.Low ? wave.Low : wave.Wide;
            var (gapX, gapY, top) = field.Tall ? (98f, 82f, 150f - raise) : field.Low ? (80f, 50f, 62f) : (112f, 78f, 74f);
            reach = new float[rows.Length];
            var shared = float.MaxValue;
            for (var r = 0; r < rows.Length; r++)
            {
                var widest = 0f;
                for (var i = 0; i < rows[r].Count; i++)
                {
                    var x = (i - (rows[r].Count - 1) / 2f + rows[r].Shift) * gapX;
                    widest = Math.Max(widest, Math.Abs(x));
                    places.Add(new Place(x, top + r * gapY, r));
                }
                reach[r] = Room(widest);
                shared = Math.Min(shared, reach[r]);
            }
            if (wave.March == March.Together) Array.Fill(reach, shared);
        }

        // Flat on a desktop, so the lowest escort keeps its distance from the ship.
        private float OrbitX => field.Tall ? 122f : 200f;
        private float OrbitY => field.Tall ? 122f : field.Low ? 48f : 106f;

        private float Room(float halfSpan) => field.Width / 2f - halfSpan - field.EnemyRadius - Edge;

        public void At(int index, float time, out float x, out float y)
        {
            var place = places[index];
            var way = wave.March == March.Crossing && place.Row % 2 == 1 ? 1f : -1f;
            x = field.Width / 2f + place.X + way * Slide(time, reach[place.Row]);
            y = place.Y;
            if (!HasBoss || index == 0) return;
            var angle = (place.Turn + time * speed / 600f) * 2.0 * Math.PI;
            x += (float)Math.Cos(angle) * OrbitX;
            y = places[0].Y + (float)Math.Sin(angle) * OrbitY;
        }

        /// <summary>From the middle to one edge, to the other, and back, at a steady speed.</summary>
        private float Slide(float time, float reach)
        {
            if (reach <= 0f) return 0f;
            var way = time * (HasBoss ? speed / 3f : speed) / reach % 4f;
            return reach * (way < 1f ? way : way < 3f ? 2f - way : way - 4f);
        }
    }
}
