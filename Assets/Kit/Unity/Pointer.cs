using UnityEngine;

namespace Kit
{
    /// <summary>One finger or the mouse, whichever the player uses.</summary>
    public readonly struct Pointer
    {
        public readonly bool Began, Held, Touch;
        /// <summary>In screen pixels, counted from the bottom left.</summary>
        public readonly Vector2 At;

        private Pointer(bool began, bool held, bool touch, Vector2 at)
        {
            Began = began;
            Held = held;
            Touch = touch;
            At = at;
        }

        public static Pointer Read()
        {
            // Unity otherwise reports a finger a second time, as a mouse.
            Input.simulateMouseWithTouches = false;
            if (Input.touchCount == 0) return new Pointer(Input.GetMouseButtonDown(0), Input.GetMouseButton(0), false, Input.mousePosition);
            var finger = Input.GetTouch(0);
            var lifted = finger.phase == TouchPhase.Ended || finger.phase == TouchPhase.Canceled;
            return new Pointer(finger.phase == TouchPhase.Began, !lifted, true, finger.position);
        }
    }
}
