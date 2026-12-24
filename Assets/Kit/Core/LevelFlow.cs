namespace Kit
{
    public enum FlowStep { Title, Playing, Cleared, Lost, Won }

    /// <summary>Which screen the game is on and which level it plays. A call that does not fit the step does nothing.</summary>
    public sealed class LevelFlow
    {
        /// <summary>How long the cleared screen stays before the next level starts.</summary>
        public const float ClearedFor = 2.2f;

        /// <summary>How long an end screen ignores presses, so a finger that was still firing does not skip it.</summary>
        public const float EndRest = 0.8f;

        private readonly int levels;

        public FlowStep Step { get; private set; } = FlowStep.Title;
        public int Level { get; private set; }

        /// <summary>Seconds since this step began.</summary>
        public float Age { get; private set; }

        public LevelFlow(int levels) => this.levels = levels;

        public bool Press()
        {
            switch (Step)
            {
                case FlowStep.Title:
                    Level = 0;
                    return Enter(FlowStep.Playing);
                case FlowStep.Lost when Age >= EndRest:
                    return Enter(FlowStep.Playing);
                case FlowStep.Won when Age >= EndRest:
                    return Enter(FlowStep.Title);
                default:
                    return false;
            }
        }

        public void Clear()
        {
            if (Step == FlowStep.Playing) Enter(Level == levels - 1 ? FlowStep.Won : FlowStep.Cleared);
        }

        public void Lose()
        {
            if (Step == FlowStep.Playing) Enter(FlowStep.Lost);
        }

        /// <summary>Starts the level on the screen from its beginning.</summary>
        public void Restart()
        {
            if (Step == FlowStep.Playing || Step == FlowStep.Cleared) Enter(FlowStep.Playing);
        }

        /// <summary>Leaves the level for the title.</summary>
        public void Leave()
        {
            if (Step == FlowStep.Playing || Step == FlowStep.Cleared) Enter(FlowStep.Title);
        }

        public void Tick(float dt)
        {
            Age += dt;
            if (Step != FlowStep.Cleared || Age < ClearedFor) return;
            Level++;
            Enter(FlowStep.Playing);
        }

        private bool Enter(FlowStep step)
        {
            Step = step;
            Age = 0f;
            return true;
        }
    }
}
