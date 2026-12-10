using UnityEngine;
using UnityEngine.InputSystem;

namespace ElJem.Characters.Player
{
    /// <summary>
    /// Smooth third-person orbit camera with shoulder offset, wall collision sphere-cast,
    /// menu idle orbit, hit screenshake, and automatic framing during dialogue/inspection.
    /// </summary>
    public class ThirdPersonCameraRig : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 pivotOffset = new Vector3(0.48f, 1.52f, 0f);

        [Header("Orbit & Distance")]
        [SerializeField] private float defaultDistance = 3.55f;
        [SerializeField] private float dialogueDistance = 2.35f;
        [SerializeField] private float minDistance = 0.75f;
        [SerializeField] private float mouseSensitivity = 0.24f;
        [SerializeField] private float gamepadSensitivity = 135f;
        [SerializeField] private float minPitch = -28f;
        [SerializeField] private float maxPitch = 62f;
        [SerializeField] private float rotationSmoothTime = 0.065f;
        [SerializeField] private float positionSmoothSpeed = 20f;

        [Header("Collision")]
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField] private float collisionRadius = 0.22f;

        [Header("Input")]
        [SerializeField] private InputActionReference lookAction;

        private float _yaw;
        private float _pitch = 14f;
        private float _currentYaw;
        private float _currentPitch = 14f;
        private float _yawVelocity;
        private float _pitchVelocity;
        private float _currentDistance;
        private bool _dialogueFraming;
        private bool _inputLocked;
        private bool _menuOrbit;

        private float _shakeAmplitude;
        private float _shakeDuration;
        private float _shakeTimer;

        public float Yaw => _currentYaw;

        private void Start()
        {
            _currentDistance = defaultDistance;
            if (target != null)
            {
                _yaw = target.eulerAngles.y;
                _currentYaw = _yaw;
            }

            if (lookAction != null && lookAction.action != null)
                lookAction.action.Enable();

            // Cursor ownership follows the flow's input lock. The title screen sets this
            // before Start; locking unconditionally here steals the cursor from menu UI.
            SetCursorLocked(!_inputLocked);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }

            SetCursorLocked(!_inputLocked);
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target != null)
            {
                _yaw = target.eulerAngles.y;
                _currentYaw = _yaw;
            }
        }

        public void SetInputLocked(bool locked)
        {
            _inputLocked = locked;
            SetCursorLocked(!locked);
        }

        public void SetMenuOrbit(bool enabled)
        {
            _menuOrbit = enabled;
        }

        public void SetDialogueFraming(bool enabled)
        {
            _dialogueFraming = enabled;
        }

        public void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void TriggerShake(float amplitude, float duration)
        {
            _shakeAmplitude = Mathf.Max(_shakeAmplitude, amplitude);
            _shakeDuration = Mathf.Max(0.05f, duration);
            _shakeTimer = _shakeDuration;
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            if (_menuOrbit)
            {
                _yaw += 5.5f * Time.unscaledDeltaTime;
                _pitch = 16f;
            }
            else if (!_inputLocked)
            {
                Vector2 lookDelta = ReadLookInput();
                _yaw += lookDelta.x;
                _pitch -= lookDelta.y;
                _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);
            }

            _currentYaw = Mathf.SmoothDampAngle(_currentYaw, _yaw, ref _yawVelocity, rotationSmoothTime);
            _currentPitch = Mathf.SmoothDampAngle(_currentPitch, _pitch, ref _pitchVelocity, rotationSmoothTime);

            Quaternion rot = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
            Vector3 pivotWorld = target.position + rot * new Vector3(pivotOffset.x, 0f, 0f) + Vector3.up * pivotOffset.y;

            float targetDist = _menuOrbit ? 6.2f : (_dialogueFraming ? dialogueDistance : defaultDistance);
            Vector3 desiredDir = -(rot * Vector3.forward);

            if (Physics.SphereCast(pivotWorld, collisionRadius, desiredDir, out RaycastHit hit, targetDist, collisionMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform != target && !hit.transform.IsChildOf(target))
                    targetDist = Mathf.Clamp(hit.distance - 0.08f, minDistance, targetDist);
            }

            _currentDistance = Mathf.Lerp(_currentDistance, targetDist, Time.unscaledDeltaTime * positionSmoothSpeed);
            Vector3 desiredPos = pivotWorld + desiredDir * _currentDistance;

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                float fade = Mathf.Clamp01(_shakeTimer / _shakeDuration);
                Vector3 shakeOffset = Random.insideUnitSphere * (_shakeAmplitude * fade);
                desiredPos += shakeOffset;
                if (_shakeTimer <= 0f)
                    _shakeAmplitude = 0f;
            }

            transform.position = Vector3.Lerp(transform.position, desiredPos, Time.unscaledDeltaTime * positionSmoothSpeed);
            transform.LookAt(pivotWorld);
        }

        private Vector2 ReadLookInput()
        {
            if (lookAction != null && lookAction.action != null)
            {
                Vector2 val = lookAction.action.ReadValue<Vector2>();
                bool isMouse = lookAction.action.activeControl?.device is Mouse || lookAction.action.activeControl?.device is Pointer;
                if (isMouse)
                    return val * mouseSensitivity;
                if (lookAction.action.enabled)
                    return val * gamepadSensitivity * Time.deltaTime;
            }

            if (Mouse.current != null)
                return Mouse.current.delta.ReadValue() * mouseSensitivity;

            return Vector2.zero;
        }
    }
}
