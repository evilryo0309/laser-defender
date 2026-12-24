using System.Collections.Generic;
using UnityEngine;

namespace Kit
{
    /// <summary>Renders each <see cref="Sound"/> once and plays it.</summary>
    public sealed class Speaker
    {
        private readonly AudioSource effects, music;
        private readonly Dictionary<Sound, AudioClip> clips = new Dictionary<Sound, AudioClip>();

        private bool paused;

        public Speaker(GameObject owner)
        {
            effects = owner.AddComponent<AudioSource>();
            music = owner.AddComponent<AudioSource>();
            music.loop = true;
        }

        public bool Muted
        {
            get => AudioListener.volume == 0f;
            set => AudioListener.volume = value ? 0f : 1f;
        }

        /// <summary>Holds the music where it is. A sound that has begun plays to its end.</summary>
        public bool Paused
        {
            get => paused;
            set
            {
                if (paused == value) return;
                paused = value;
                if (paused) music.Pause();
                else music.UnPause();
            }
        }

        public void Play(Sound sound) => effects.PlayOneShot(ClipOf(sound, false));

        public void PlayMusic(Sound sound, float volume)
        {
            if (music.isPlaying) return;
            music.clip = ClipOf(sound, true);
            music.volume = volume;
            music.Play();
        }

        /// <summary>Renders a sound ahead of time, so its first play costs nothing.</summary>
        public void Prepare(Sound sound, bool loop = false) => ClipOf(sound, loop);

        private AudioClip ClipOf(Sound sound, bool loop)
        {
            if (clips.TryGetValue(sound, out var clip)) return clip;
            var samples = Synth.Render(sound.Notes, sound.Seconds, loop);
            clip = AudioClip.Create("Synth", samples.Length, 1, Synth.Rate, false);
            clip.SetData(samples, 0);
            clips.Add(sound, clip);
            return clip;
        }
    }
}
