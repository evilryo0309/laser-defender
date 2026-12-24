using System;
using System.Collections.Generic;

namespace LaserDefender
{
    public enum March
    {
        /// <summary>The whole formation slides from edge to edge, as in 2018.</summary>
        Together,
        /// <summary>Every second row slides the other way.</summary>
        Crossing,
        /// <summary>The escorts circle the boss like the hands of a clock.</summary>
        Orbit,
    }

    /// <summary>Enemies side by side. The shift is in enemy spacings.</summary>
    public readonly struct Row
    {
        public readonly int Count;
        public readonly float Shift;

        public Row(int count, float shift = 0f)
        {
            Count = count;
            Shift = shift;
        }
    }

    public sealed class Wave
    {
        public readonly Row[] Wide, Tall, Low;
        public readonly March March;
        public readonly int Escorts;

        /// <param name="tall">The rows for a phone, where fewer enemies fit side by side. Null uses the same rows.</param>
        /// <param name="low">The rows for a phone held sideways, which has room for two. Null uses the wide ones.</param>
        public Wave(Row[] wide, Row[] tall = null, March march = March.Together, int escorts = 0, Row[] low = null)
        {
            Wide = wide;
            Tall = tall ?? wide;
            Low = low ?? wide;
            March = march;
            Escorts = escorts;
        }

        public static Wave Boss(int escorts) => new Wave(Array.Empty<Row>(), march: March.Orbit, escorts: escorts);
    }

    public sealed class Level
    {
        public readonly IReadOnlyList<Wave> Waves;
        /// <summary>Units a second.</summary>
        public readonly float MarchSpeed, BoltSpeed;
        /// <summary>For each enemy.</summary>
        public readonly float ShotsPerSecond;
        /// <summary>Seconds between dives. 0 for none.</summary>
        public readonly float DiveEvery;
        /// <summary>Whether the wave takes aim at a ship that stands still.</summary>
        public readonly bool Watches;

        public Level(Wave[] waves, float marchSpeed, float shotsPerSecond, float boltSpeed = 240f, float diveEvery = 0f, bool watches = true)
        {
            Waves = waves;
            MarchSpeed = marchSpeed;
            BoltSpeed = boltSpeed;
            ShotsPerSecond = shotsPerSecond;
            DiveEvery = diveEvery;
            Watches = watches;
        }
    }

    public static class Levels
    {
        // The zigzag of six from the 2018 game.
        private static readonly Row[] Zigzag = { new Row(3, -0.25f), new Row(3, 0.25f) };

        public static readonly IReadOnlyList<Level> All = new[]
        {
            new Level(new[]
            {
                new Wave(Zigzag),
                new Wave(new[] { new Row(4), new Row(3) }, new[] { new Row(3), new Row(2), new Row(2, 0.5f) }),
                new Wave(new[] { new Row(5), new Row(4) }, new[] { new Row(3), new Row(2), new Row(3) }),
            }, marchSpeed: 70f, shotsPerSecond: 0.2f, boltSpeed: 230f),

            new Level(new[]
            {
                new Wave(new[] { new Row(4), new Row(4) }, new[] { new Row(2), new Row(2), new Row(2) }, March.Crossing),
                new Wave(new[] { new Row(3), new Row(3), new Row(3) }, new[] { new Row(2), new Row(3), new Row(2) }, March.Crossing,
                    low: new[] { new Row(5), new Row(4) }),
                new Wave(new[] { new Row(5), new Row(4), new Row(3) }, new[] { new Row(2), new Row(2), new Row(2), new Row(2) }, March.Crossing,
                    low: new[] { new Row(6), new Row(6) }),
            }, marchSpeed: 120f, shotsPerSecond: 0.17f, boltSpeed: 260f),

            new Level(new[]
            {
                new Wave(new[] { new Row(5), new Row(4) }, new[] { new Row(3), new Row(2), new Row(3) }),
                new Wave(new[] { new Row(4), new Row(5) }, new[] { new Row(2), new Row(3), new Row(2) }),
                new Wave(new[] { new Row(5), new Row(4), new Row(5) }, new[] { new Row(3), new Row(2), new Row(3), new Row(2) },
                    low: new[] { new Row(6), new Row(5) }),
            }, marchSpeed: 90f, shotsPerSecond: 0.1f, boltSpeed: 270f, diveEvery: 1.7f),

            new Level(new[] { Wave.Boss(escorts: 6) }, marchSpeed: 80f, shotsPerSecond: 0.12f, boltSpeed: 250f),
        };

        /// <summary>The wave behind the title. It marches and does nothing else.</summary>
        public static readonly Level Parade = new Level(new[] { new Wave(Zigzag) }, marchSpeed: 50f, shotsPerSecond: 0f, watches: false);
    }
}
