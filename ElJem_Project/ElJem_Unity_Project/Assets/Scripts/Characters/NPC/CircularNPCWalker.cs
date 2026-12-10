using UnityEngine;
using ElJem.Characters.Data;

namespace ElJem.Characters.NPC
{
    /// <summary>
    /// Moves a background NPC smoothly along a configurable circular or elliptical path
    /// around a central point, rotating naturally toward the movement tangent and driving
    /// the Animator Speed blend parameter without sliding or teleporting.
    /// </summary>
    public class CircularNPCWalker : MonoBehaviour
    {
        [Header("Movement Toggle")]
        [SerializeField] private bool movementEnabled = true;

        [Header("Path Geometry")]
        [SerializeField] private Transform centerTransform;
        [SerializeField] private Vector3 centerPosition = Vector3.zero;
        [SerializeField] private float radiusX = 12f;
        [SerializeField] private float radiusZ = 12f;
        [SerializeField] private bool clockwise = true;
        [Range(0f, 360f)]
        [SerializeField] private float startingAngleDeg = 0f;

        [Header("Speed & Idle Rhythm")]
        [Range(0.7f, 2.2f)]
        [SerializeField] private float walkingSpeed = 1.45f;
        [SerializeField] private float rotationSpeed = 6f;
        [Tooltip("Seconds to walk before pausing. Set 0 for continuous walking.")]
        [SerializeField] private float walkSegmentDuration = 0f;
        [SerializeField] private float idleDuration = 2.5f;

        [Header("Animator")]
        [SerializeField] private Animator animator;
        [SerializeField] private string speedParameter = "Speed";
        [SerializeField] private string groundedParameter = "IsGrounded";

        private float _angleRad;
        private float _currentSpeed;
        private float _segmentTimer;
        private bool _isIdling;
        private bool _isPausedForDialogue;
        private int _speedHash;
        private int _groundedHash;

        public bool MovementEnabled
        {
            get => movementEnabled;
            set => movementEnabled = value;
        }

        public void Configure(
            Vector3 center,
            float rx,
            float rz,
            float speed,
            bool isClockwise,
            float startAngleDegrees,
            float walkSegmentSec = 0f,
            float idleSec = 2.5f)
        {
            centerPosition = center;
            centerTransform = null;
            radiusX = Mathf.Max(1.5f, rx);
            radiusZ = Mathf.Max(1.5f, rz);
            walkingSpeed = Mathf.Clamp(speed, 0.7f, 2.2f);
            clockwise = isClockwise;
            startingAngleDeg = startAngleDegrees;
            walkSegmentDuration = Mathf.Max(0f, walkSegmentSec);
            idleDuration = Mathf.Max(0.5f, idleSec);
            _angleRad = startingAngleDeg * Mathf.Deg2Rad;
            SnapToInitialPoint();
        }

        public void SetPausedForDialogue(bool paused)
        {
            _isPausedForDialogue = paused;
        }

        private void Awake()
        {
            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            _speedHash = Animator.StringToHash(speedParameter);
            _groundedHash = Animator.StringToHash(groundedParameter);
            _angleRad = startingAngleDeg * Mathf.Deg2Rad;
        }

        private void Start()
        {
            if (animator != null)
                animator.SetBool(_groundedHash, true);

            SnapToInitialPoint();
        }

        private void Update()
        {
            if (animator == null)
                return;

            animator.SetBool(_groundedHash, true);

            bool globalEnabled = NPCMovementManager.Instance == null || NPCMovementManager.Instance.IsMovementEnabled;
            if (!movementEnabled || !globalEnabled || _isPausedForDialogue)
            {
                _currentSpeed = Mathf.MoveTowards(_currentSpeed, 0f, Time.deltaTime * 5f);
                animator.SetFloat(_speedHash, _currentSpeed);
                return;
            }

            if (walkSegmentDuration > 0f)
            {
                _segmentTimer += Time.deltaTime;
                if (_isIdling)
                {
                    _currentSpeed = Mathf.MoveTowards(_currentSpeed, 0f, Time.deltaTime * 4f);
                    animator.SetFloat(_speedHash, _currentSpeed);
                    if (_segmentTimer >= idleDuration)
                    {
                        _segmentTimer = 0f;
                        _isIdling = false;
                    }
                    return;
                }
                else if (_segmentTimer >= walkSegmentDuration)
                {
                    _segmentTimer = 0f;
                    _isIdling = true;
                    return;
                }
            }

            Vector3 center = centerTransform != null ? centerTransform.position : centerPosition;
            float dirSign = clockwise ? -1f : 1f;

            // Tangent vector of ellipse (rx*cos(a), rz*sin(a)) wrt angle
            float dxdA = -radiusX * Mathf.Sin(_angleRad) * dirSign;
            float dzdA = radiusZ * Mathf.Cos(_angleRad) * dirSign;
            float arcStepPerRad = Mathf.Sqrt(dxdA * dxdA + dzdA * dzdA);

            if (arcStepPerRad > 0.001f)
            {
                _currentSpeed = Mathf.MoveTowards(_currentSpeed, walkingSpeed, Time.deltaTime * 4.5f);
                float angularVel = _currentSpeed / arcStepPerRad;
                _angleRad += dirSign * angularVel * Time.deltaTime;
            }

            Vector3 targetPos = new Vector3(
                center.x + radiusX * Mathf.Cos(_angleRad),
                transform.position.y,
                center.z + radiusZ * Mathf.Sin(_angleRad));

            Vector3 moveDelta = targetPos - transform.position;
            moveDelta.y = 0f;

            transform.position = targetPos;

            if (moveDelta.sqrMagnitude > 0.000001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDelta.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotationSpeed);
            }

            animator.SetFloat(_speedHash, _currentSpeed);
        }

        private void SnapToInitialPoint()
        {
            Vector3 center = centerTransform != null ? centerTransform.position : centerPosition;
            float dirSign = clockwise ? -1f : 1f;
            Vector3 pos = new Vector3(
                center.x + radiusX * Mathf.Cos(_angleRad),
                transform.position.y,
                center.z + radiusZ * Mathf.Sin(_angleRad));

            transform.position = pos;

            Vector3 tangent = new Vector3(
                -radiusX * Mathf.Sin(_angleRad) * dirSign,
                0f,
                radiusZ * Mathf.Cos(_angleRad) * dirSign);

            if (tangent.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(tangent.normalized, Vector3.up);
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 center = centerTransform != null ? centerTransform.position : centerPosition;
            Gizmos.color = clockwise ? new Color(0.85f, 0.55f, 0.25f, 0.7f) : new Color(0.3f, 0.75f, 0.65f, 0.7f);
            const int segments = 48;
            Vector3 prev = Vector3.zero;
            for (int i = 0; i <= segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                Vector3 pt = new Vector3(center.x + radiusX * Mathf.Cos(a), transform.position.y + 0.05f, center.z + radiusZ * Mathf.Sin(a));
                if (i > 0) Gizmos.DrawLine(prev, pt);
                prev = pt;
            }
        }
    }
}
