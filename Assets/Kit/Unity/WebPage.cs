using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Kit
{
    /// <summary>What the game asks of the page around it. Outside a browser it gives plain defaults.</summary>
    public static class WebPage
    {
        /// <summary>The value of <paramref name="name"/> in the page's address, or null.</summary>
        public static string Query(string name) => UrlQuery.Value(Application.absoluteURL ?? "", name);

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int KitReducedMotion();
        [DllImport("__Internal")] private static extern int KitFingerFirst();
        [DllImport("__Internal")] private static extern void KitShareState(string json);
        [DllImport("__Internal")] private static extern void KitSleepWhenHidden();
        [DllImport("__Internal")] private static extern int KitWasLeft();
        [DllImport("__Internal")] private static extern float KitPixelRatio();

        public static bool ReducedMotion => KitReducedMotion() != 0;

        /// <summary>True on a phone or a tablet. False on a computer, also on one whose screen takes touches.</summary>
        public static bool FingerFirst => KitFingerFirst() != 0;

        /// <summary>Sets window.gameState, for a script that plays the game.</summary>
        public static void ShareState(string json) => KitShareState(json);

        public static void SleepWhenHidden() => KitSleepWhenHidden();

        /// <summary>True once after the player left the page and came back. It needs <see cref="SleepWhenHidden"/>.</summary>
        public static bool WasLeft() => KitWasLeft() != 0;

        /// <summary>Screen pixels in one pixel of the page.</summary>
        public static float PixelRatio => KitPixelRatio();
#else
        public static bool ReducedMotion => false;
        public static bool FingerFirst => false;
        public static void ShareState(string json) { }
        public static void SleepWhenHidden() { }
        public static bool WasLeft() => false;
        public static float PixelRatio => 1f;
#endif
    }
}
