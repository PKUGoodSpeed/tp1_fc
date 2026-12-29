using UnityEngine;
using UnityEngine.InputSystem;

namespace Tp1Fc.InputSystem
{
    /// <summary>
    /// PC input implementation: hold left/right mouse button and drag to look around
    /// (shoulder check), press 1-4 to select an option, Tab/V to toggle camera view.
    /// </summary>
    public class PCGameInput : MonoBehaviour, IGameInput
    {
        [Header("Look Settings")]
        [SerializeField] private float mouseSensitivity = 0.18f;
        [SerializeField] private bool allowLeftDrag = true;
        [SerializeField] private bool allowRightDrag = true;

        public bool InputEnabled { get; set; } = true;

        public Vector2 GetLookDelta()
        {
            if (!InputEnabled || Mouse.current == null) return Vector2.zero;

            bool isDragging =
                (allowLeftDrag && Mouse.current.leftButton.isPressed) ||
                (allowRightDrag && Mouse.current.rightButton.isPressed);

            if (!isDragging) return Vector2.zero;

            Vector2 delta = Mouse.current.delta.ReadValue();
            return delta * mouseSensitivity;
        }

        public int GetSelectedOptionIndex()
        {
            if (!InputEnabled || Keyboard.current == null) return -1;

            if (Keyboard.current.digit1Key.wasPressedThisFrame) return 0;
            if (Keyboard.current.digit2Key.wasPressedThisFrame) return 1;
            if (Keyboard.current.digit3Key.wasPressedThisFrame) return 2;
            if (Keyboard.current.digit4Key.wasPressedThisFrame) return 3;

            return -1;
        }

        public bool IsToggleViewPressed()
        {
            if (!InputEnabled || Keyboard.current == null) return false;

            return Keyboard.current.tabKey.wasPressedThisFrame ||
                   Keyboard.current.vKey.wasPressedThisFrame;
        }

        public bool IsConfirmPressed()
        {
            if (Keyboard.current == null) return false;

            return Keyboard.current.enterKey.wasPressedThisFrame ||
                   Keyboard.current.numpadEnterKey.wasPressedThisFrame ||
                   Keyboard.current.spaceKey.wasPressedThisFrame;
        }
    }
}
