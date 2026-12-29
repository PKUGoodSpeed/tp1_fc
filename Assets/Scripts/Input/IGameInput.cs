using UnityEngine;

namespace Tp1Fc.InputSystem
{
    /// <summary>
    /// Cross-platform input abstraction layer implemented by PC (mouse/keyboard)
    /// and mobile (touch/gyro) input providers.
    /// </summary>
    public interface IGameInput
    {
        /// <summary>
        /// Look delta for the current frame (x: yaw, y: pitch).
        /// Returns non-zero values only during active drag or swipe gestures.
        /// </summary>
        Vector2 GetLookDelta();

        /// <summary>
        /// Returns the 0-based option index selected this frame (e.g. Key 1 -> 0),
        /// or -1 if no option was selected.
        /// </summary>
        int GetSelectedOptionIndex();

        /// <summary>
        /// Returns true if the player requested toggling between POV and overview cameras
        /// this frame (e.g. Tab or V).
        /// </summary>
        bool IsToggleViewPressed();

        /// <summary>
        /// Enables or disables look/input handling (e.g. disabled on summary screens).
        /// </summary>
        bool InputEnabled { get; set; }

        /// <summary>
        /// Returns true if the player pressed the continue/confirm key this frame (e.g. Enter or Space).
        /// </summary>
        bool IsConfirmPressed();
    }
}
