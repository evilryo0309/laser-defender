namespace Kit
{
    /// <summary>Every text on the pause screen. tools/fonts.py reads this file too, so the fonts hold its characters.</summary>
    public sealed class PauseWords
    {
        public string Paused, GoOn, StartAgain, Title;
        public string Turned, TurnBack, StartThisWay;

        /// <summary>True when the words are Chinese and need the Chinese title font.</summary>
        public bool Chinese;

        /// <param name="turned">True when starting again also means playing in the new shape of the screen.</param>
        public string For(PauseChoice choice, bool turned)
        {
            switch (choice)
            {
                case PauseChoice.GoOn: return GoOn;
                case PauseChoice.StartAgain: return turned ? StartThisWay : StartAgain;
                default: return Title;
            }
        }

        public static readonly PauseWords Zh = new PauseWords
        {
            Chinese = true,
            Paused = "暫停",
            GoOn = "繼續",
            StartAgain = "這關重來",
            Title = "回到標題",
            Turned = "螢幕轉向了",
            TurnBack = "轉回來就能繼續這一關",
            StartThisWay = "這樣拿，這關重來",
        };

        public static readonly PauseWords En = new PauseWords
        {
            Paused = "PAUSED",
            GoOn = "Go on",
            StartAgain = "Start again",
            Title = "Back to title",
            Turned = "SCREEN TURNED",
            TurnBack = "Turn it back to go on with this level",
            StartThisWay = "Start again this way",
        };
    }
}
