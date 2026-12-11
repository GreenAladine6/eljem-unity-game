using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElJem.Characters.Player
{
    /// <summary>
    /// Realistic third-person character controller.
    /// Controls: Arrow keys (or WASD) = Move | Shift/R (hold) = Run | J = Jump | P = Pick Up | C = Crouch
    /// T = Talk (handled by PlayerInteractionController, but movement-lock is wired here)
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ThirdPersonCharacterController : MonoBehaviour
    {
        [Header("Movement Speeds (m/s)")]
        [SerializeField] private float walkSpeed    = 2.2f;
        [SerializeField] private float runSpeed     = 5.2f;
        [SerializeField] private float crouchSpeed  = 1.0f;
        [SerializeField] private float acceleration = 12f;
        [SerializeField] private float deceleration = 16f;
        [SerializeField] private float turnSpeed = 720f;

        [Header("Movement Reference")]
        [Tooltip("Off: arrows move along world axes. On: movement is relative to the assigned camera rig's yaw.")]
        [SerializeField] private bool useCameraRelativeMovement = true;

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpHeight          = 1.05f;
        [SerializeField] private float gravity             = -19.6f;
        [SerializeField] private float groundedStickForce  = -3.0f;

        [Header("Pick-Up Lock")]
        [SerializeField] private float pickUpLockDuration = 1.4f;

        [Header("References")]
        [SerializeField] private PlayerAppearanceController appearanceController;
        [SerializeField] private ThirdPersonCameraRig        cameraRig;

        [Header("Input Actions (optional)")]
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference runAction;
        [SerializeField] private InputActionReference jumpAction;
        [SerializeField] private InputActionReference crouchAction;
        [SerializeField] private InputActionReference pickUpAction;

        private CharacterController _controller;
        private float _currentSpeed;
        private float _verticalVelocity;
        private Vector3 _horizontalVelocity;
        private Vector3 _lastMoveDir = Vector3.forward;
        private bool  _isCrouching;
        private bool  _movementLocked;
        private bool  _isJumping;
        private bool  _pickUpPending;
        private bool  _isDodging;
        private bool  _isBlocking;
        private float _lastGroundedTime = -10f;
        private float _jumpBufferedUntil = -10f;

        private float _standingHeight;
        private Vector3 _standingCenter;
        private bool _isGrounded;
        private int _groundCheckMask = ~0;

        private static readonly int SpeedHash            = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash       = Animator.StringToHash("IsGrounded");
        private static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");
        private static readonly int JumpHash             = Animator.StringToHash("Jump");
        private static readonly int PickUpHash           = Animator.StringToHash("PickUp");
        private static readonly int VictoryHash          = Animator.StringToHash("Victory");

        public bool IsMovementLocked => _movementLocked;
        public bool IsGrounded       => _isGrounded;
        public float CurrentSpeed    => _currentSpeed;
        public Vector3 LastMoveDir   => _lastMoveDir;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (appearanceController == null)
                appearanceController = GetComponent<PlayerAppearanceController>();

            _lastMoveDir = transform.forward;
            _standingHeight = _controller.height;
            _standingCenter = _controller.center;

            int ignoreMask = (1 << 2);
            int crowdLayer = LayerMask.NameToLayer("Crowd");
            if (crowdLayer >= 0) ignoreMask |= (1 << crowdLayer);
            _groundCheckMask = ~ignoreMask;
        }

        private void OnEnable()
        {
            EnableAction(moveAction);
            EnableAction(runAction);
            EnableAction(jumpAction);
            EnableAction(crouchAction);
            EnableAction(pickUpAction);
        }

        public void ConfigureCameraRig(ThirdPersonCameraRig rig, bool cameraRelative)
        {
            cameraRig = rig;
            useCameraRelativeMovement = cameraRelative;
        }

        public void SetBlockingMovement(bool blocking)
        {
            _isBlocking = blocking;
        }

        public Vector3 GetDesiredMoveDirection()
        {
            Vector2 moveInput = ReadMoveInput();
            if (moveInput.sqrMagnitude < 0.01f)
                return transform.forward;
            float refYaw = useCameraRelativeMovement && cameraRig != null ? cameraRig.Yaw : 0f;
            float targetYaw = Mathf.Atan2(moveInput.x, moveInput.y) * Mathf.Rad2Deg + refYaw;
            return (Quaternion.Euler(0f, targetYaw, 0f) * Vector3.forward).normalized;
        }

        public void TriggerDodgeDash(Vector3 worldDir, float distance, float duration)
        {
            if (_isDodging || _movementLocked)
                return;
            StartCoroutine(DodgeDashRoutine(worldDir, distance, duration));
        }

        private IEnumerator DodgeDashRoutine(Vector3 worldDir, float distance, float duration)
        {
            _isDodging = true;
            worldDir.y = 0f;
            if (worldDir.sqrMagnitude < 0.001f)
                worldDir = transform.forward;
            worldDir.Normalize();
            transform.rotation = Quaternion.LookRotation(worldDir);

            float speed = distance / Mathf.Max(0.05f, duration);
            _horizontalVelocity = worldDir * speed;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                if (_controller.isGrounded && _verticalVelocity < 0f)
                    _verticalVelocity = groundedStickForce;
                _verticalVelocity += gravity * Time.deltaTime;

                Vector3 motion = worldDir * (speed * Time.deltaTime);
                motion.y = _verticalVelocity * Time.deltaTime;
                _controller.Move(motion);
                yield return null;
            }
            _horizontalVelocity = worldDir * Mathf.Min(runSpeed * 0.45f, speed * 0.18f);
            _isDodging = false;
        }

        private void Update()
        {
            if (_movementLocked || _isDodging)
            {
                if (!_isDodging)
                    _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, Vector3.zero, deceleration * Time.deltaTime);
                _currentSpeed = _horizontalVelocity.magnitude;
                if (!_isDodging)
                    ApplyGravityAndMove();
                _isGrounded = ComputeGrounded();
                UpdateAnimatorParameters();
                return;
            }

            if (ReadCrouchPressed())
                ToggleCrouch();

            if (!_pickUpPending && ReadPickUpPressed())
            {
                StartCoroutine(PickUpRoutine());
                return;
            }

            _isGrounded = ComputeGrounded();
            if (_isGrounded)
                _lastGroundedTime = Time.time;

            if (ReadJumpPressed())
                _jumpBufferedUntil = Time.time + 0.16f;

            bool canJump = _isGrounded || Time.time - _lastGroundedTime < 0.12f;
            if (_jumpBufferedUntil >= Time.time && canJump && !_isJumping)
            {
                _jumpBufferedUntil = -10f;
                StartCoroutine(JumpRoutine());
            }

            Vector2 moveInput  = ReadMoveInput();
            bool    runHeld    = ReadRunInput();
            float   inputMag   = Mathf.Clamp01(moveInput.magnitude);
            bool    hasInput   = inputMag > 0.05f;

            if (hasInput)
            {
                float refYaw = useCameraRelativeMovement && cameraRig != null ? cameraRig.Yaw : 0f;
                float targetYaw = Mathf.Atan2(moveInput.x, moveInput.y) * Mathf.Rad2Deg + refYaw;
                Vector3 desiredDirection = Quaternion.Euler(0f, targetYaw, 0f) * Vector3.forward;
                float maxTurnRadians = turnSpeed * Mathf.Deg2Rad * Time.deltaTime;
                _lastMoveDir = Vector3.RotateTowards(_lastMoveDir, desiredDirection, maxTurnRadians, 0f).normalized;
                transform.rotation = Quaternion.LookRotation(_lastMoveDir, Vector3.up);
            }

            float targetMax = _isBlocking || _isCrouching ? crouchSpeed : runHeld ? runSpeed : walkSpeed;
            Vector3 targetVelocity = hasInput ? _lastMoveDir * (inputMag * targetMax) : Vector3.zero;
            bool changingDirection = hasInput && _horizontalVelocity.sqrMagnitude > 0.05f
                && Vector3.Dot(_horizontalVelocity.normalized, targetVelocity.normalized) < 0.25f;
            float accelRate = hasInput
                ? (changingDirection ? acceleration * 1.8f : acceleration)
                : deceleration;
            if (!_isGrounded)
                accelRate *= 0.45f;

            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, targetVelocity, accelRate * Time.deltaTime);
            _currentSpeed = _horizontalVelocity.magnitude;
            if (!hasInput && _currentSpeed < 0.06f)
            {
                _horizontalVelocity = Vector3.zero;
                _currentSpeed = 0f;
            }

            ApplyGravityAndMove();
            _isGrounded = ComputeGrounded();
            UpdateAnimatorParameters();
        }

        private bool ComputeGrounded()
        {
            if (_controller.isGrounded)
                return true;
            if (_verticalVelocity > 0.6f)
                return false;

            float probeRadius = Mathf.Max(0.18f, _controller.radius * 0.8f);
            Vector3 origin = transform.position + Vector3.up * (probeRadius + 0.12f);
            return Physics.SphereCast(origin, probeRadius, Vector3.down, out _, 0.22f, _groundCheckMask, QueryTriggerInteraction.Ignore);
        }

        private void ApplyGravityAndMove()
        {
            if (_controller.isGrounded && _verticalVelocity < 0f)
                _verticalVelocity = groundedStickForce;

            if (_controller.isGrounded)
                _lastGroundedTime = Time.time;

            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 motion = _horizontalVelocity * Time.deltaTime;
            motion.y = _verticalVelocity * Time.deltaTime;
            _controller.Move(motion);
        }

        private IEnumerator JumpRoutine()
        {
            _isJumping = true;
            _isGrounded = false;
            _verticalVelocity = Mathf.Sqrt(-2f * gravity * jumpHeight);
            TriggerAnim(JumpHash);

            yield return new WaitForSeconds(0.10f);
            float timeout = 0f;
            while (!ComputeGrounded() && timeout < 4.0f)
            {
                timeout += Time.deltaTime;
                yield return null;
            }
            _isJumping = false;
        }

        private IEnumerator PickUpRoutine()
        {
            _pickUpPending = true;
            SetMovementLocked(true);
            TriggerAnim(PickUpHash);
            yield return new WaitForSeconds(pickUpLockDuration);
            SetMovementLocked(false);
            _pickUpPending = false;
        }

        private void UpdateAnimatorParameters()
        {
            Animator anim = appearanceController != null ? appearanceController.ActiveAnimator : null;
            if (anim == null) return;

            float animSpeed = _currentSpeed < 0.08f ? 0f : _currentSpeed;
            anim.SetFloat(SpeedHash, animSpeed, 0.08f, Time.deltaTime);
            anim.SetBool(IsGroundedHash, _isGrounded);
            anim.SetFloat(VerticalVelocityHash, _verticalVelocity);
            if (_isGrounded && !_isJumping)
                anim.ResetTrigger(JumpHash);
        }

        public void TriggerVictoryAnimation()
        {
            TriggerAnim(VictoryHash);
        }

        private void TriggerAnim(int hash)
        {
            Animator anim = appearanceController != null ? appearanceController.ActiveAnimator : null;
            if (anim != null) anim.SetTrigger(hash);
        }

        public void SetMovementLocked(bool locked)
        {
            _movementLocked = locked;
            if (cameraRig != null) cameraRig.SetInputLocked(locked);
        }

        public void SetCrouch(bool crouch)
        {
            _isCrouching = crouch;
            _controller.height = crouch ? _standingHeight * 0.65f : _standingHeight;
            _controller.center = crouch
                ? new Vector3(_standingCenter.x, _standingCenter.y * 0.65f, _standingCenter.z)
                : _standingCenter;
        }

        public void ToggleCrouch() => SetCrouch(!_isCrouching);

        public void TriggerAnimation(string triggerName)
        {
            Animator anim = appearanceController != null ? appearanceController.ActiveAnimator : null;
            if (anim != null && !string.IsNullOrEmpty(triggerName))
                anim.SetTrigger(triggerName);
        }

        public void SetLookTarget(Transform target)
        {
            var ik = appearanceController?.ActiveIKController;
            ik?.SetLookTarget(target);
        }

        public void ClearLookTarget()
        {
            var ik = appearanceController?.ActiveIKController;
            ik?.ClearLookTarget();
        }

        public Coroutine SmoothFaceTarget(Transform target, float duration = 0.25f)
            => StartCoroutine(FaceTargetRoutine(target, duration));

        private IEnumerator FaceTargetRoutine(Transform target, float duration)
        {
            if (target == null) yield break;
            Vector3 dir = target.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) yield break;

            Quaternion startRot = transform.rotation;
            Quaternion endRot   = Quaternion.LookRotation(dir.normalized);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                transform.rotation = Quaternion.Slerp(startRot, endRot, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            transform.rotation = endRot;
        }

        public void TeleportTo(Vector3 position, Quaternion rotation)
        {
            bool prevEnabled = _controller.enabled;
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _lastMoveDir = rotation * Vector3.forward;
            _verticalVelocity = 0f;
            _currentSpeed = 0f;
            _horizontalVelocity = Vector3.zero;
            _controller.enabled = prevEnabled;
            Physics.SyncTransforms();
        }

        private Vector2 ReadMoveInput()
        {
            // An assigned action that is disabled or unbound must not silence the
            // keyboard fallback. This also makes the controller resilient when a
            // scene is opened without its PlayerInput component enabled.
            if (moveAction?.action != null && moveAction.action.enabled)
                return moveAction.action.ReadValue<Vector2>();

            Keyboard kb = Keyboard.current;
            if (kb == null) return Vector2.zero;
            float x = ((kb.rightArrowKey.isPressed || kb.dKey.isPressed) ? 1f : 0f)
                    - ((kb.leftArrowKey.isPressed  || kb.aKey.isPressed) ? 1f : 0f);
            float y = ((kb.upArrowKey.isPressed    || kb.wKey.isPressed) ? 1f : 0f)
                    - ((kb.downArrowKey.isPressed  || kb.sKey.isPressed) ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }

        private bool ReadRunInput()
        {
            if (runAction?.action != null && runAction.action.enabled)
                return runAction.action.IsPressed();
            return Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rKey.isPressed);
        }

        private bool ReadJumpPressed()
        {
            if (jumpAction?.action != null && jumpAction.action.enabled)
                return jumpAction.action.WasPressedThisFrame();
            return Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame;
        }

        private bool ReadCrouchPressed()
        {
            if (crouchAction?.action != null && crouchAction.action.enabled)
                return crouchAction.action.WasPressedThisFrame();
            return Keyboard.current != null && Keyboard.current.leftCtrlKey.wasPressedThisFrame;
        }

        private bool ReadPickUpPressed()
        {
            if (pickUpAction?.action != null && pickUpAction.action.enabled)
                return pickUpAction.action.WasPressedThisFrame();
            return Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame;
        }

        private static void EnableAction(InputActionReference reference)
        {
            if (reference != null && reference.action != null && !reference.action.enabled)
                reference.action.Enable();
        }
    }
}
