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
        private static readonly IReadOnlyDictionary<PauseStep, IReadOnlyList<PauseChoice>> Offered = new Dictionary<PauseStep, IReadOnlyList<PauseChoice>>
        {
            [PauseStep.Off] = Array.Empty<PauseChoice>(),
            [PauseStep.Menu] = new[] { PauseChoice.GoOn, PauseChoice.StartAgain, PauseChoice.Title },
            [PauseStep.Turned] = new[] { PauseChoice.StartAgain },
        };

        private int picked;

        public PauseStep Step { get; private set; }
        public bool IsOn => Step != PauseStep.Off;
        public IReadOnlyList<PauseChoice> Choices => Offered[Step];

        /// <summary>The choice that the arrow keys are on, or null while the game runs.</summary>
        public PauseChoice? Picked => IsOn ? Choices[picked] : (PauseChoice?)null;

        public void Open()
        {
            if (!IsOn) Enter(PauseStep.Menu);
        }

        /// <param name="away">True while the screen has another shape than the level, false once it fits again.</param>
        public void Turn(bool away)
        {
            if (away) Enter(PauseStep.Turned);
            else if (Step == PauseStep.Turned) Enter(PauseStep.Menu);
        }

        /// <summary>Goes up or down the choices, and round at the ends.</summary>
        public void Move(int way)
        {
            if (IsOn) picked = (picked + way + Choices.Count) % Choices.Count;
        }

        /// <summary>Ends the pause. False when the choice is not on the screen.</summary>
        public bool Take(PauseChoice choice)
        {
            foreach (var offered in Choices)
            {
                if (offered != choice) continue;
                Enter(PauseStep.Off);
                return true;
            }
            return false;
        }

        private void Enter(PauseStep step)
        {
            Step = step;
            picked = 0;
        }
    }
}
