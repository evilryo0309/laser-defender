using UnityEngine;

namespace Kit
{
    /// <summary>
    /// Reads what the player chooses on the pause screen, from a finger, the mouse or the keys. It follows the last finger
    /// that landed, so a thumb that still rests where it steered is not in the way.
    /// </summary>
    public sealed class PauseControls
    {
        private readonly Taps<PauseChoice> taps = new Taps<PauseChoice>();
        private int finger = -1;

        /// <summary>The button a finger is on.</summary>
        public PauseChoice? Down => taps.Down;

        /// <summary>True in the frame that asks for a pause with a key.</summary>
        public static bool Asked => Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);

        /// <summary>Call every frame while the pause is on. Null until the player has chosen.</summary>
        public PauseChoice? Read(Pause pause, in PauseScreen screen, in View view)
        {
            var (began, held, at) = ReadPress();
            view.ToField(at.x, at.y, out var x, out var y);
            return taps.Follow(began, held, x, y, screen.Buttons) ?? ReadKeys(pause);
        }

        private static PauseChoice? ReadKeys(Pause pause)
        {
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) pause.Move(1);
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) pause.Move(-1);
            if (Asked && pause.Step == PauseStep.Menu) return PauseChoice.GoOn;
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) ? pause.Picked : null;
        }

        private (bool began, bool held, Vector2 at) ReadPress()
        {
            if (Input.touchCount == 0) return (Input.GetMouseButtonDown(0), Input.GetMouseButton(0), Input.mousePosition);
            var began = false;
            for (var i = 0; i < Input.touchCount; i++)
            {
                if (Input.GetTouch(i).phase != TouchPhase.Began) continue;
                finger = Input.GetTouch(i).fingerId;
                began = true;
            }
            for (var i = 0; i < Input.touchCount; i++)
            {
                var touch = Input.GetTouch(i);
                if (touch.fingerId == finger) return (began, touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled, touch.position);
            }
            return (false, false, Vector2.zero);
        }
    }
}
