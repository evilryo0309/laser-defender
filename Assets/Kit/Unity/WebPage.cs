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

        public static bool ReducedMotion => KitReducedMotion() != 0;

        /// <summary>True on a phone or a tablet. False on a computer, also on one whose screen takes touches.</summary>
        public static bool FingerFirst => KitFingerFirst() != 0;

        /// <summary>Sets window.gameState, for a script that plays the game.</summary>
        public static void ShareState(string json) => KitShareState(json);

        public static void SleepWhenHidden() => KitSleepWhenHidden();
#else
        public static bool ReducedMotion => false;
        public static bool FingerFirst => false;
        public static void ShareState(string json) { }
        public static void SleepWhenHidden() { }
#endif
    }
}
