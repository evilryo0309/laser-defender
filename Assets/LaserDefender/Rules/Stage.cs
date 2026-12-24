using System.Collections.Generic;
using Kit;

namespace LaserDefender
{
    /// <summary>All a look needs to draw one frame: the session, and what recent hits still show.</summary>
    public sealed class Stage
    {
        /// <summary>The year of the first version. The dial shows it on the title.</summary>
        public const int FirstYear = 2018;

        private const float KeepEffects = 1.7f, ProgressFor = 0.7f, ShakeFor = 0.28f;

        private readonly Moments<Happening> effects = new Moments<Happening>(KeepEffects);
        private readonly Glide progress = new Glide(ProgressFor);
        private float sinceShock = ShakeFor;
        private Field field;

        public readonly Session Session;
        public readonly Words Words;
        /// <summary>True when the player asked the system for reduced motion.</summary>
        public readonly bool Calm;

        public readonly Odometer Digits = new Odometer(FirstYear);

        /// <summary>Seconds since the page opened. It never stops for a hit.</summary>
        public float Clock { get; private set; }

        /// <summary>True for a player who uses a finger, false for one with keys or a mouse.</summary>
        public bool Touch { get; set; }
        /// <summary>The line that explains the controls this player has.</summary>
        public string HowTo => Touch ? Words.HowToTouch : Words.HowToKeys;
        public bool Muted { get; set; }
        /// <summary>The button on the pause screen that a finger is on.</summary>
        public PauseChoice? PauseDown { get; set; }

        public IReadOnlyList<Moment<Happening>> Effects => effects.All;

        /// <summary>Share of the level's enemies that are down, from 0 to 1.</summary>
        public float Progress => progress.Now;

        /// <summary>1 right after a big hit, 0 once the screen is still again.</summary>
        public float Shake
        {
            get
            {
                var left = Calm ? 0f : 1f - Curve.Clamp01(sinceShock / ShakeFor);
                return left * left;
            }
        }

        public Stage(Session session, Words words, bool calm)
        {
            Session = session;
            Words = words;
            Calm = calm;
            field = session.Battle.Field;
        }

        public void Advance(float dt, in Controls controls, bool press, PauseChoice? choice = null)
        {
            Session.Advance(dt, controls, press, choice);
            // The places of the hits so far mean nothing on another field.
            if (Session.Battle.Field != field) ForgetHits();
            field = Session.Battle.Field;
            if (Session.Pause.IsOn) return;

            Clock += dt;
            sinceShock += dt;
            effects.Tick(dt);
            progress.Tick(dt);
            Digits.Tick(dt);
            if (choice == PauseChoice.StartAgain || choice == PauseChoice.Title) ForgetHits();

            foreach (var happening in Session.Happenings)
            {
                effects.Add(happening);
                if (happening.What == What.EnemyDown || happening.What == What.ShipHit || happening.What == What.ShipDown) sinceShock = 0f;
            }
            progress.To(Session.Battle.Down / (float)Session.Battle.Total);
            Digits.Show(Session.Flow.Step == FlowStep.Title ? FirstYear : Session.Score.Now);
        }

        private void ForgetHits()
        {
            effects.Clear();
            sinceShock = ShakeFor;
        }
    }
}
