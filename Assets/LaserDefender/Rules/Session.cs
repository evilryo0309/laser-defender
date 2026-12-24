using System;
using System.Collections.Generic;
using Kit;

namespace LaserDefender
{
    /// <summary>A whole visit: the title, the levels in order, the score, and the pause after each hit.</summary>
    public sealed class Session
    {
        public const int PointsPerHitLeft = 300;

        private const float Step = 1f / 120f;
        private const float LongestFrame = 0.1f;
        private const float HoldOnHit = 0.03f, HoldOnKill = 0.08f;

        private readonly IReadOnlyList<Level> levels;
        private readonly Dice dice;
        private readonly bool calm;
        private readonly HitStop hitStop = new HitStop();
        private readonly List<Happening> happenings = new List<Happening>();

        private Field field;
        private float owed;
        private int scoreAtStart;

        public LevelFlow Flow { get; }
        public ScoreBoard Score { get; }
        public Battle Battle { get; private set; }
        public Pause Pause { get; } = new Pause();
        /// <summary>True during a level, and on the screen that says it was cleared.</summary>
        public bool CanPause => Flow.Step == FlowStep.Playing || Flow.Step == FlowStep.Cleared;

        /// <summary>Seconds of real time since the battle began. The battle's own clock falls behind it at each hit.</summary>
        public float Time { get; private set; }

        /// <summary>What happened during the last <see cref="Advance"/>.</summary>
        public IReadOnlyList<Happening> Happenings => happenings;

        /// <param name="calm">True when the player asked the system for reduced motion.</param>
        public Session(IReadOnlyList<Level> levels, Field field, uint seed, int best, bool calm)
        {
            this.levels = levels;
            this.field = field;
            this.calm = calm;
            dice = new Dice(seed);
            Flow = new LevelFlow(levels.Count);
            Score = new ScoreBoard(best);
            Open(Levels.Parade);
        }

        /// <summary>Opens the pause screen, when there is something to hold still.</summary>
        public void Halt()
        {
            if (CanPause) Pause.Open();
        }

        /// <summary>
        /// A battle keeps its field to the end, so a turned phone cannot move the walls during a fight. The fight stops
        /// until the phone is turned back, or the level starts again in the new shape. With no fight on, the screen takes
        /// the new shape at once.
        /// </summary>
        public void Resize(Field next)
        {
            field = next;
            if (Flow.Step == FlowStep.Title) Open(Levels.Parade);
            else if (Flow.Step != FlowStep.Playing) Battle = Battle.MovedTo(next);
            Pause.Turn(Flow.Step == FlowStep.Playing && Battle.Field.Tall != next.Tall);
        }

        /// <param name="choice">What the player chose on the pause screen in this frame.</param>
        public void Advance(float dt, in Controls controls, bool press, PauseChoice? choice = null)
        {
            dt = Math.Min(dt, LongestFrame);
            happenings.Clear();
            if (Pause.IsOn && !Resume(choice)) return;
            var before = Flow.Step;
            Flow.Tick(dt);
            if (press) Flow.Press();
            if (Flow.Step != before) Enter();
            Time += dt;
            Fight(dt, controls);
        }

        /// <returns>False while the player has not chosen yet.</returns>
        private bool Resume(PauseChoice? choice)
        {
            if (!(choice is PauseChoice chosen) || !Pause.Take(chosen)) return false;
            if (chosen == PauseChoice.GoOn) return true;
            Score.ReturnTo(scoreAtStart);
            if (chosen == PauseChoice.StartAgain) Flow.Restart();
            else Flow.Leave();
            Enter();
            return true;
        }

        private void Enter()
        {
            if (Flow.Step == FlowStep.Title)
            {
                Open(Levels.Parade);
                return;
            }
            if (Flow.Step != FlowStep.Playing) return;
            if (Flow.Level == 0) Score.ReturnTo(0);
            else if (Battle.Outcome == Outcome.Lost) Score.ReturnTo(scoreAtStart);
            scoreAtStart = Score.Now;
            Open(levels[Flow.Level]);
            happenings.Add(new Happening(What.LevelStarted));
        }

        private void Open(Level level)
        {
            Battle = new Battle(level, field, dice);
            Time = 0f;
            owed = 0f;
        }

        private void Fight(float dt, in Controls controls)
        {
            // Off the playing screens the ship keeps still and the wave marches on.
            var steer = Flow.Step == FlowStep.Playing || Flow.Step == FlowStep.Cleared ? controls : default;
            owed += hitStop.Pass(dt);
            while (owed >= Step)
            {
                owed -= Step;
                var from = happenings.Count;
                Battle.Step(Step, steer, happenings);
                for (var i = from; i < happenings.Count; i++) Answer(happenings[i]);
                if (Flow.Step == FlowStep.Playing) Judge();
            }
        }

        private void Answer(in Happening happening)
        {
            Score.Add(happening.Points);
            if (calm) return;
            if (happening.What == What.EnemyHit) hitStop.Hold(HoldOnHit);
            if (happening.What == What.EnemyDown || happening.What == What.ShipHit || happening.What == What.ShipDown) hitStop.Hold(HoldOnKill);
        }

        private void Judge()
        {
            if (Battle.Outcome == Outcome.Lost)
            {
                Flow.Lose();
                happenings.Add(new Happening(What.LevelLost));
            }
            else if (Battle.Outcome == Outcome.Cleared)
            {
                Flow.Clear();
                var bonus = Battle.Ship.HitsLeft * PointsPerHitLeft;
                Score.Add(bonus);
                happenings.Add(new Happening(What.LevelCleared, points: bonus));
            }
        }
    }
}
