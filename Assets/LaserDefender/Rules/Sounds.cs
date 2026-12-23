using System.Collections.Generic;
using Kit;

namespace LaserDefender
{
    /// <summary>All sound in the game, written as notes. No sound file is needed.</summary>
    public static class Sounds
    {
        private static readonly IReadOnlyDictionary<What, Sound> All = new Dictionary<What, Sound>
        {
            [What.ShotFired] = new Sound(0.1f, new Note(Timbre.Triangle, 0f, 0.09f, 980f, 340f, 0.16f)),
            [What.EnemyHit] = new Sound(0.1f,
                new Note(Timbre.Noise, 0f, 0.04f, 6000f, volume: 0.22f),
                new Note(Timbre.Triangle, 0f, 0.09f, 520f, 390f, 0.24f)),
            [What.EnemyDown] = new Sound(0.45f,
                new Note(Timbre.Sine, 0f, 0.24f, 210f, 55f, 0.5f),
                new Note(Timbre.Noise, 0f, 0.12f, 3200f, 900f, 0.22f),
                new Note(Timbre.Triangle, 0.03f, 0.3f, 659.3f, volume: 0.14f),
                new Note(Timbre.Triangle, 0.09f, 0.34f, 880f, volume: 0.14f)),
            [What.BoltFired] = new Sound(0.13f, new Note(Timbre.Triangle, 0f, 0.12f, 310f, 170f, 0.12f)),
            [What.FanFired] = new Sound(0.3f,
                new Note(Timbre.Square, 0f, 0.28f, 180f, 90f, 0.14f),
                new Note(Timbre.Noise, 0f, 0.1f, 2200f, volume: 0.1f)),
            [What.AimedBolt] = new Sound(0.24f, new Note(Timbre.Square, 0f, 0.22f, 1250f, 210f, 0.18f)),
            [What.Dived] = new Sound(0.62f, new Note(Timbre.Triangle, 0f, 0.6f, 720f, 190f, 0.2f)),
            [What.ShipHit] = new Sound(0.4f,
                new Note(Timbre.Noise, 0f, 0.28f, 1100f, 300f, 0.4f),
                new Note(Timbre.Sine, 0f, 0.38f, 170f, 48f, 0.55f)),
            [What.ShipDown] = new Sound(1f,
                new Note(Timbre.Noise, 0f, 0.8f, 900f, 90f, 0.45f),
                new Note(Timbre.Sine, 0f, 0.95f, 220f, 32f, 0.6f)),
            [What.LevelStarted] = new Sound(0.6f,
                new Note(Timbre.Triangle, 0f, 0.12f, 440f, volume: 0.18f),
                new Note(Timbre.Triangle, 0.12f, 0.12f, 440f, volume: 0.18f),
                new Note(Timbre.Triangle, 0.24f, 0.34f, 659.3f, volume: 0.22f)),
            [What.LevelCleared] = new Sound(1.1f,
                new Note(Timbre.Triangle, 0f, 0.3f, 440f, volume: 0.2f),
                new Note(Timbre.Triangle, 0.1f, 0.3f, 523.3f, volume: 0.2f),
                new Note(Timbre.Triangle, 0.2f, 0.3f, 659.3f, volume: 0.2f),
                new Note(Timbre.Triangle, 0.3f, 0.8f, 880f, volume: 0.26f),
                new Note(Timbre.Sine, 0.3f, 0.8f, 440f, volume: 0.2f)),
            [What.LevelLost] = new Sound(1.4f,
                new Note(Timbre.Triangle, 0.3f, 0.35f, 392f, volume: 0.2f),
                new Note(Timbre.Triangle, 0.5f, 0.35f, 329.6f, volume: 0.2f),
                new Note(Timbre.Triangle, 0.7f, 0.68f, 220f, volume: 0.26f)),
        };

        public static readonly Sound Music = Compose();

        public static Sound For(What what) => All[what];

        /// <summary>Eight bars at 120 beats a minute, over the tick of a clock.</summary>
        private static Sound Compose()
        {
            const float beat = 0.5f, sixteenth = beat / 4f;
            const string bassSteps = "x.....x.x...x.x.";
            // Am F C G Am F Dm E, as the bass note and three notes above it.
            var chords = new[]
            {
                new[] { 110f, 440f, 523.3f, 659.3f }, new[] { 87.3f, 349.2f, 440f, 523.3f },
                new[] { 130.8f, 392f, 523.3f, 659.3f }, new[] { 98f, 392f, 493.9f, 587.3f },
                new[] { 110f, 440f, 523.3f, 659.3f }, new[] { 87.3f, 349.2f, 440f, 698.5f },
                new[] { 146.8f, 349.2f, 440f, 587.3f }, new[] { 82.4f, 329.6f, 415.3f, 493.9f },
            };
            var climb = new[] { 1, 2, 3, 2 };
            var notes = new List<Note>();
            for (var bar = 0; bar < chords.Length; bar++)
            for (var step = 0; step < 16; step++)
            {
                var at = (bar * 16 + step) * sixteenth;
                var chord = chords[bar];
                if (bassSteps[step] == 'x') notes.Add(new Note(Timbre.Triangle, at, 0.24f, chord[0], volume: 0.34f));
                if (step % 8 == 0) notes.Add(new Note(Timbre.Sine, at, 0.16f, 130f, 42f, 0.42f));
                if (step % 2 == 0) notes.Add(new Note(Timbre.Noise, at, 0.025f, step % 4 == 0 ? 7000f : 4200f, volume: 0.09f));
                var octave = step >= 8 && bar % 2 == 1 ? 2f : 1f;
                notes.Add(new Note(Timbre.Sine, at, 0.2f, chord[climb[step % 4]] * octave, volume: step % 4 == 0 ? 0.13f : 0.08f));
            }
            return new Sound(chords.Length * 4 * beat, notes.ToArray());
        }
    }
}
