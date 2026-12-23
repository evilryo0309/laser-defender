using System.Collections.Generic;

namespace Kit
{
    public sealed class Sound
    {
        public readonly float Seconds;
        public readonly IReadOnlyList<Note> Notes;

        public Sound(float seconds, params Note[] notes)
        {
            Seconds = seconds;
            Notes = notes;
        }
    }
}
