using System.Collections.Generic;
using Kit;

namespace LaserDefender
{
    /// <summary>Every text on screen. After a change here, run tools/fonts.py so the fonts hold the new characters.</summary>
    public sealed class Words
    {
        public string Subtitle, Start, HowToTouch, HowToKeys;
        public string Level, Cleared, Lost, Won;
        public string Best, Record, TryAgain, PlayAgain, KeepMoving;
        public IReadOnlyList<string> LevelNames;
        public PauseWords Pause;

        /// <summary>True when the words are Chinese and need the Chinese title font.</summary>
        public bool Chinese;

        public const string Name = "LASER DEFENDER";
        public static readonly IReadOnlyList<string> NameLines = Name.Split(' ');

        public static readonly Words Zh = new Words
        {
            Chinese = true,
            Pause = PauseWords.Zh,
            Subtitle = "2018 年的練習作，2026 年重做",
            Start = "按一下開始",
            HowToTouch = "按住發射 左右拖曳移動",
            HowToKeys = "← → 移動 按住空白鍵發射",
            Level = "第 {0} 關",
            LevelNames = new[] { "隊形", "交錯", "俯衝", "大轉盤" },
            Cleared = "過關",
            Lost = "遊戲結束",
            Won = "全部擊落",
            Best = "最高分",
            Record = "新紀錄",
            TryAgain = "再試一次",
            PlayAgain = "再玩一次",
            KeepMoving = "別停",
        };

        public static readonly Words En = new Words
        {
            Pause = PauseWords.En,
            Subtitle = "A 2018 practice game, remade in 2026",
            Start = "Press to start",
            HowToTouch = "Hold to fire, drag to move",
            HowToKeys = "← → to move, hold space to fire",
            Level = "LEVEL {0}",
            LevelNames = new[] { "Formation", "Crossing", "Dive", "The dial" },
            Cleared = "CLEARED",
            Lost = "GAME OVER",
            Won = "ALL DOWN",
            Best = "Best",
            Record = "New best",
            TryAgain = "Try again",
            PlayAgain = "Play again",
            KeepMoving = "Keep moving",
        };
    }
}
