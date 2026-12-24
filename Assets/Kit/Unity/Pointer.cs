using UnityEngine;

namespace Kit
{
    /// <summary>The finger that steers and the last one that pressed, or the mouse.</summary>
    public readonly struct Pointer
    {
        public readonly bool Began, Held, Touch;
        /// <summary>In screen pixels, counted from the bottom left.</summary>
        public readonly Vector2 At, BeganAt;

        private Pointer(bool began, bool held, bool touch, Vector2 at, Vector2 beganAt)
        {
            Began = began;
            Held = held;
            Touch = touch;
            At = at;
            BeganAt = beganAt;
        }

        public static Pointer Read()
        {
            // Unity otherwise reports a finger a second time, as a mouse.
            Input.simulateMouseWithTouches = false;
            Vector2 mouse = Input.mousePosition;
            return Input.touchCount == 0
                ? new Pointer(Input.GetMouseButtonDown(0), Input.GetMouseButton(0), false, mouse, mouse)
                : ReadFingers();
        }

        // One thumb can tap while the other steers.
        private static Pointer ReadFingers()
        {
            var steering = Input.GetTouch(0);
            var pressed = steering;
            for (var i = 1; i < Input.touchCount; i++)
            {
                var finger = Input.GetTouch(i);
                if (finger.phase == TouchPhase.Began) pressed = finger;
                if (Lifted(steering)) steering = finger;
            }
            return new Pointer(pressed.phase == TouchPhase.Began, !Lifted(steering), true, steering.position, pressed.position);
        }

        private static bool Lifted(in Touch finger) => finger.phase == TouchPhase.Ended || finger.phase == TouchPhase.Canceled;
    }
}
