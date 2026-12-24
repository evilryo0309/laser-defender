using System.Collections.Generic;

namespace Kit
{
    public struct Moment<T>
    {
        public T What;
        /// <summary>Counts up from 0, so an effect can vary from one moment to the next.</summary>
        public int Number;
        public float Age;
    }

    /// <summary>What just happened, with its age, for effects that play out over time.</summary>
    public sealed class Moments<T>
    {
        private readonly float keepFor;
        private readonly List<Moment<T>> all = new List<Moment<T>>();
        private int count;

        public IReadOnlyList<Moment<T>> All => all;

        public Moments(float keepFor) => this.keepFor = keepFor;

        public void Add(T what) => all.Add(new Moment<T> { What = what, Number = count++ });

        public void Clear() => all.Clear();

        public void Tick(float dt)
        {
            for (var i = all.Count - 1; i >= 0; i--)
            {
                var moment = all[i];
                moment.Age += dt;
                if (moment.Age > keepFor) all.RemoveAt(i);
                else all[i] = moment;
            }
        }
    }
}
