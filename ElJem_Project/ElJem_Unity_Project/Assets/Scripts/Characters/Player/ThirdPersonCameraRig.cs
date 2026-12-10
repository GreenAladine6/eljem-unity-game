using UnityEngine;
using UnityEngine.InputSystem;

namespace ElJem.Characters.Player
{
    /// <summary>
    /// Smooth third-person orbit camera with Assassin's Creed-style shoulder offset,
    /// wall collision sphere-cast, and automatic framing during dialogue/inspection.
    /// </summary>
    public class ThirdPersonCameraRig : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 pivotOffset = new Vector3(0.32f, 1.48f, 0f);

        [Header("Orbit & Distance")]
        [SerializeField] private float defaultDistance = 3.2f;
        [SerializeField] private float dialogueDistance = 2.35f;
        [SerializeField] private float minDistance = 0.75f;
        [SerializeField] private float mouseSensitivity = 0.14f;
        [SerializeField] private float gamepadSensitivity = 135f;
        [SerializeField] private float minPitch = -28f;
        [SerializeField] private float maxPitch = 62f;
        [SerializeField] private float rotationSmoothTime = 0.06f;
        [SerializeField] private float positionSmoothSpeed = 14f;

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

            SetCursorLocked(true);
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        public void SetInputLocked(bool locked)
        {
            _inputLocked = locked;
            SetCursorLocked(!locked);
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

        private void LateUpdate()
        {
            if (target == null)
                return;

            if (!_inputLocked)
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

            float targetDist = _dialogueFraming ? dialogueDistance : defaultDistance;
            Vector3 desiredDir = -(rot * Vector3.forward);

            if (Physics.SphereCast(pivotWorld, collisionRadius, desiredDir, out RaycastHit hit, targetDist, collisionMask, QueryTriggerInteraction.Ignore))
            {
                // Ignore the player collider itself if hit
                if (hit.transform != target && !hit.transform.IsChildOf(target))
                    targetDist = Mathf.Clamp(hit.distance - 0.08f, minDistance, targetDist);
            }

            _currentDistance = Mathf.Lerp(_currentDistance, targetDist, Time.deltaTime * positionSmoothSpeed);
            Vector3 desiredPos = pivotWorld + desiredDir * _currentDistance;

            transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * positionSmoothSpeed);
            transform.LookAt(pivotWorld);
        }

        private Vector2 ReadLookInput()
        {
            if (lookAction != null && lookAction.action != null)
            {
                Vector2 val = lookAction.action.ReadValue<Vector2>();
                bool isMouse = lookAction.action.activeControl?.device is Mouse || lookAction.action.activeControl?.device is Pointer;
                return isMouse ? val * mouseSensitivity : val * gamepadSensitivity * Time.deltaTime;
            }

            if (Mouse.current != null)
                return Mouse.current.delta.ReadValue() * mouseSensitivity;

            return Vector2.zero;
        }
    }
}
