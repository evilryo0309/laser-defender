namespace Kit
{
    /// <summary>One thing the player can choose on the screen.</summary>
    public readonly struct Button<T> where T : struct
    {
        public readonly T Choice;
        public readonly string Label;
        public readonly Zone Zone;
        /// <summary>True for the amber button. The others stay dark.</summary>
        public readonly bool Main;

        public Button(T choice, string label, in Zone zone, bool main = false)
        {
            Choice = choice;
            Label = label;
            Zone = zone;
            Main = main;
        }
    }
}
