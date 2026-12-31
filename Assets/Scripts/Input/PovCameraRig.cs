using UnityEngine;
using Tp1Fc.Core;

namespace Tp1Fc.InputSystem
{
    /// <summary>
    /// Lightweight camera rig for verifying M1-05 input handling:
    /// attach to Main Camera to drag-look in POV mode and press Tab/V to toggle overview.
    /// </summary>
    public class PovCameraRig : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EntityPoolManager poolManager;
        [SerializeField] private MonoBehaviour inputSource; // Must implement IGameInput

        [Header("Angles")]
        [SerializeField] private float minPitch = -35f;
        [SerializeField] private float maxPitch = 45f;
        [SerializeField] private int defaultPovHomeIndex = 5; // Home_06 (central midfielder)

        private IGameInput _input;
        private float _yaw;
        private float _pitch;
        private bool _isOverview;

        private void Awake()
        {
            _input = inputSource as IGameInput;
            if (_input == null)
            {
                _input = GetComponent<IGameInput>();
            }
        }

        private void Start()
        {
            if (poolManager != null)
            {
                poolManager.BindPovCamera(defaultPovHomeIndex);
                SnapToPov();
            }
        }

        private void Update()
        {
            if (_input == null) return;

            if (_input.IsToggleViewPressed())
            {
                _isOverview = !_isOverview;
                if (_isOverview) SnapToOverview();
                else SnapToPov();
            }

            if (!_isOverview)
            {
                Vector2 look = _input.GetLookDelta();
                if (look.sqrMagnitude > 0.0001f)
                {
                    _yaw += look.x;
                    _pitch = Mathf.Clamp(_pitch - look.y, minPitch, maxPitch);
                    transform.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);
                }
            }

            if (_input is PCGameInput pcInput)
            {
                float snapYaw = pcInput.GetSnapYawDelta();
                if (Mathf.Abs(snapYaw) > 0.01f)
                {
                    AddYawOffset(snapYaw);
                }
            }

            int option = _input.GetSelectedOptionIndex();
            if (option >= 0)
            {
                Debug.Log($"[M1-05 Input Test] Selected Option Index: {option} (Key {option + 1})");
            }
        }

        public void AddYawOffset(float deltaDegrees)
        {
            _yaw += deltaDegrees;
            if (poolManager != null && poolManager.PovCameraRoot != null && transform.parent == poolManager.PovCameraRoot)
            {
                transform.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);
            }
        }

        public void SetOverviewMode(bool overview)
        {
            _isOverview = overview;
            if (_isOverview) SnapToOverview();
            else SnapToPov();
        }

        private void SnapToPov()
        {
            if (poolManager == null || poolManager.PovCameraRoot == null) return;
            transform.SetParent(poolManager.PovCameraRoot, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        private void SnapToOverview()
        {
            if (poolManager == null || poolManager.OverviewCameraMount == null) return;
            transform.SetParent(poolManager.OverviewCameraMount, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }
    }
}
