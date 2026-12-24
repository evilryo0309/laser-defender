using System;
using System.Collections.Generic;

namespace Kit
{
    public enum PauseStep
    {
        /// <summary>The game runs.</summary>
        Off,
        Menu,
        /// <summary>The phone was turned during a level, which cannot go on in the new shape.</summary>
        Turned,
    }

    public enum PauseChoice { GoOn, StartAgain, Title }

    /// <summary>Whether the game waits, why, and what the player can choose. It knows nothing about the game behind it.</summary>
    public sealed class Pause
    {
        private static readonly IReadOnlyList<PauseChoice> Nothing = Array.Empty<PauseChoice>();

        public PauseStep Step { get; private set; }
        public bool IsOn => Step != PauseStep.Off;
        public IReadOnlyList<PauseChoice> Choices => Nothing;
        /// <summary>The choice that the arrow keys are on.</summary>
        public PauseChoice Picked => PauseChoice.GoOn;

        public void Open() { }

        /// <param name="away">True while the screen has another shape than the level, false once it fits again.</param>
        public void Turn(bool away) { }

        /// <summary>Goes up or down the choices, and round at the ends.</summary>
        public void Move(int way) { }

        /// <summary>Ends the pause. False when the choice is not on the screen.</summary>
        public bool Take(PauseChoice choice) => false;
    }
}
