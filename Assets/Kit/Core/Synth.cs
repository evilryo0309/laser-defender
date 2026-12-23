using System;
using System.Collections.Generic;

namespace Kit
{
    public enum Timbre { Sine, Triangle, Square, Noise }

    public readonly struct Note
    {
        public readonly Timbre Timbre;
        public readonly float Start, Length, From, To, Volume;

        /// <param name="from">Pitch in hertz. A noise note uses it as how often the noise changes.</param>
        /// <param name="to">Pitch at the end, for a glide. 0 keeps the first pitch.</param>
        public Note(Timbre timbre, float start, float length, float from, float to = 0f, float volume = 0.3f)
        {
            Timbre = timbre;
            Start = start;
            Length = length;
            From = from;
            To = to > 0f ? to : from;
            Volume = volume;
        }
    }

    /// <summary>Turns notes into sound, so a game needs no sound files.</summary>
    public static class Synth
    {
        public const int Rate = 22050;
        private const float Attack = 0.004f;

        /// <param name="loop">Folds a tail that runs past the end back onto the start.</param>
        public static float[] Render(IEnumerable<Note> notes, float seconds, bool loop = false)
        {
            var sound = new float[(int)(seconds * Rate)];
            foreach (var note in notes) Mix(note, sound, loop);
            for (var i = 0; i < sound.Length; i++) sound[i] = (float)Math.Tanh(sound[i]);
            return sound;
        }

        private static void Mix(in Note note, float[] sound, bool loop)
        {
            var first = (int)(note.Start * Rate);
            var count = (int)(note.Length * Rate);
            var dice = new Dice((uint)first + 1);
            double phase = 0;
            float noise = 0f;
            for (var i = 0; i < count; i++)
            {
                var at = first + i;
                if (at >= sound.Length)
                {
                    if (!loop) return;
                    at %= sound.Length;
                }
                var way = i / (float)count;
                var before = phase;
                phase += Curve.Mix(note.From, note.To, way) / Rate;
                if (i == 0 || Math.Floor(phase) > Math.Floor(before)) noise = dice.Next() * 2f - 1f;
                var fade = (1f - way) * (1f - way) * Math.Min(1f, i / (Attack * Rate));
                sound[at] += Shape(note.Timbre, phase - Math.Floor(phase), noise) * fade * note.Volume;
            }
        }

        private static float Shape(Timbre timbre, double phase, float noise)
        {
            switch (timbre)
            {
                case Timbre.Sine: return (float)Math.Sin(phase * Math.PI * 2.0);
                case Timbre.Triangle: return (float)(phase < 0.25 ? phase * 4 : phase < 0.75 ? 2 - phase * 4 : phase * 4 - 4);
                case Timbre.Square: return phase < 0.5 ? 0.6f : -0.6f;
                default: return noise;
            }
        }
    }
}
