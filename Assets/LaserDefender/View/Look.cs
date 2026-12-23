using Kit;
using UnityEngine;

namespace LaserDefender
{
    /// <summary>
    /// How the game looks. To swap the look, write another one, make an asset of it, and assign it to the Game
    /// component in the scene. The rules, the sound and the controls do not change.
    /// </summary>
    public abstract class Look : ScriptableObject
    {
        /// <summary>Draws one frame from nothing. It keeps no state, because one frame can be drawn twice.</summary>
        public abstract void Draw(Painter painter, Stage stage);
    }
}
