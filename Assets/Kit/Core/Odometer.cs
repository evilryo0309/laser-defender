using System;
using System.Collections.Generic;

namespace Kit
{
    /// <summary>A number whose digits roll to their next value, like the year on the portfolio's disc.</summary>
    public sealed class Odometer
    {
        public const float RollFor = 0.34f;

        private float age = RollFor;

        public int Before { get; private set; }
        public int Now { get; private set; }

        /// <summary>How far the roll is, from 0 to 1, along the site's curve.</summary>
        public float Share => Curve.Out(age / RollFor);

        public Odometer(int number) => Before = Now = number;

        public void Show(int number)
        {
            if (number == Now) return;
            Before = Now;
            Now = number;
            age = 0f;
        }

        public void Tick(float dt) => age += dt;

        /// <summary>Each place from the ones up. A space stands for no digit.</summary>
        public IEnumerable<(char Before, char Now)> Digits
        {
            get
            {
                string before = Before.ToString(), now = Now.ToString();
                for (var place = 1; place <= Math.Max(before.Length, now.Length); place++)
                    yield return (place <= before.Length ? before[^place] : ' ', place <= now.Length ? now[^place] : ' ');
            }
        }
    }
}
