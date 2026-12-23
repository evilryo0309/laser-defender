namespace Kit
{
    public sealed class ScoreBoard
    {
        public int Now { get; private set; }
        public int Best { get; private set; }
        /// <summary>True once this game has beaten the best score.</summary>
        public bool IsRecord { get; private set; }

        public ScoreBoard(int best) => Best = best;

        public void Add(int points)
        {
            Now += points;
            if (Now <= Best) return;
            Best = Now;
            IsRecord = true;
        }

        public void ReturnTo(int score)
        {
            Now = score;
            IsRecord = false;
        }
    }
}
