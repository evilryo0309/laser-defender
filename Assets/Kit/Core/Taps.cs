using System.Collections.Generic;

namespace Kit
{
    /// <summary>Follows one finger and tells when it lands and lifts on the same button.</summary>
    public sealed class Taps<T> where T : struct
    {
        private T? landed;

        /// <summary>The button a finger is on, for as long as lifting it there would choose it.</summary>
        public T? Down { get; private set; }

        /// <returns>The choice on the frame the finger lifts, null on every other frame.</returns>
        public T? Follow(bool began, bool held, float x, float y, IReadOnlyList<Button<T>> buttons)
        {
            if (began) landed = Under(x, y, buttons);
            if (began || held) Down = landed != null && Equals(Under(x, y, buttons), landed) ? landed : null;
            if (held) return null;
            var tapped = Down;
            landed = Down = null;
            return tapped;
        }

        private static T? Under(float x, float y, IReadOnlyList<Button<T>> buttons)
        {
            foreach (var button in buttons)
                if (button.Zone.Holds(x, y)) return button.Choice;
            return null;
        }
    }
}
