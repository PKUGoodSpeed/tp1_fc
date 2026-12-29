using UnityEngine;
using UnityEngine.InputSystem;

namespace Tp1Fc.InputSystem
{
    /// <summary>
    /// PC input implementation: drag mouse or hold Q/E/Left/Right to shoulder-check,
    /// press Z/C for quick +/-45 deg glances, 1-4 to select an option, Tab/V to toggle view.
    /// </summary>
    public class PCGameInput : MonoBehaviour, IGameInput
    {
        [Header("Look Settings")]
        [SerializeField] private float mouseSensitivity = 0.18f;
        [SerializeField] private bool allowLeftDrag = true;
        [SerializeField] private bool allowRightDrag = true;

        [Header("Keyboard Shoulder Check")]
        [SerializeField] private float keyLookSpeedDegPerSec = 140f;
        [SerializeField] private float snapGlanceAngle = 45f;

        public bool InputEnabled { get; set; } = true;

        public Vector2 GetLookDelta()
        {
            if (!InputEnabled) return Vector2.zero;

            Vector2 delta = Vector2.zero;

            if (Mouse.current != null)
            {
                bool isDragging =
                    (allowLeftDrag && Mouse.current.leftButton.isPressed) ||
                    (allowRightDrag && Mouse.current.rightButton.isPressed);

                if (isDragging)
                {
                    delta += Mouse.current.delta.ReadValue() * mouseSensitivity;
                }
            }

            if (Keyboard.current != null)
            {
                float keyDir = 0f;
                if (Keyboard.current.qKey.isPressed || Keyboard.current.leftArrowKey.isPressed) keyDir -= 1f;
                if (Keyboard.current.eKey.isPressed || Keyboard.current.rightArrowKey.isPressed) keyDir += 1f;

                if (Mathf.Abs(keyDir) > 0.01f)
                {
                    delta.x += keyDir * keyLookSpeedDegPerSec * Time.deltaTime;
                }
            }

            return delta;
        }

        public float GetSnapYawDelta()
        {
            if (!InputEnabled || Keyboard.current == null) return 0f;
            if (Keyboard.current.zKey.wasPressedThisFrame) return -snapGlanceAngle;
            if (Keyboard.current.cKey.wasPressedThisFrame) return snapGlanceAngle;
            return 0f;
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
