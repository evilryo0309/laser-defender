namespace Kit
{
    /// <summary>A number that follows its target along the site's curve.</summary>
    public sealed class Glide
    {
        private readonly float seconds;
        private float from, to, age;

        public Glide(float seconds) => this.seconds = seconds;

        public float Now => Curve.Mix(from, to, Curve.Out(age / seconds));

        public void To(float target)
        {
            if (target == to) return;
            from = Now;
            to = target;
            age = 0f;
        }

        public void Tick(float dt) => age += dt;
    }
}
