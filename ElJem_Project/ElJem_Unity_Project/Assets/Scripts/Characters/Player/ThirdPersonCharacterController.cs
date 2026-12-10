using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElJem.Characters.Player
{
    /// <summary>
    /// Realistic third-person character controller.
    /// Controls: Arrow keys (or WASD) = Move | R (hold) = Run | J = Jump | P = Pick Up | C = Crouch
    /// T = Talk (handled by PlayerInteractionController, but movement-lock is wired here)
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ThirdPersonCharacterController : MonoBehaviour
    {
        [Header("Movement Speeds (m/s)")]
        [SerializeField] private float walkSpeed    = 1.75f;
        [SerializeField] private float runSpeed     = 4.6f;
        [SerializeField] private float crouchSpeed  = 1.25f;
        [SerializeField] private float acceleration = 9f;
        [SerializeField] private float deceleration = 11f;
        [SerializeField] private float turnSmoothTime = 0.14f;
        [Tooltip("Speed multiplier applied when the character must turn 180° (scales up to 1 as it faces the travel direction).")]
        [SerializeField, Range(0.1f, 1f)] private float minTurnSpeedFactor = 0.35f;

        [Header("Movement Reference")]
        [Tooltip("Off: arrows move along world axes. On: movement is relative to the assigned camera rig's yaw.")]
        [SerializeField] private bool useCameraRelativeMovement = false;

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpHeight          = 1.05f;
        [SerializeField] private float gravity             = -19.6f;
        [SerializeField] private float groundedStickForce  = -3.0f;

        [Header("Pick-Up Lock")]
        [SerializeField] private float pickUpLockDuration = 1.4f;   // seconds to lock movement

        [Header("References")]
        [SerializeField] private PlayerAppearanceController appearanceController;
        [SerializeField] private ThirdPersonCameraRig        cameraRig;

        // ── optional InputAction references (assigned via Inspector if using Input Actions asset) ──
        [Header("Input Actions (optional)")]
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference runAction;
        [SerializeField] private InputActionReference jumpAction;
        [SerializeField] private InputActionReference crouchAction;
        [SerializeField] private InputActionReference pickUpAction;

        // ── private state ──
        private CharacterController _controller;
        private float _currentSpeed;
        private float _verticalVelocity;
        private float _turnVelocity;
        private Vector3 _lastMoveDir = Vector3.forward;
        private float _smoothedTurnAngle;
        private bool  _isCrouching;
        private bool  _movementLocked;
        private bool  _isJumping;
        private bool  _pickUpPending;

        private float _standingHeight;
        private Vector3 _standingCenter;

        // ── animator hashes ──
        private static readonly int SpeedHash      = Animator.StringToHash("Speed");
        private static readonly int TurnAngleHash  = Animator.StringToHash("TurnAngle");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsCrouchHash   = Animator.StringToHash("IsCrouching");
        private static readonly int JumpHash       = Animator.StringToHash("Jump");
        private static readonly int PickUpHash     = Animator.StringToHash("PickUp");

        // ── public accessors ──
        public bool IsMovementLocked => _movementLocked;
        public float CurrentSpeed    => _currentSpeed;

        public void SetCameraRelativeMovement(bool enabled)
        {
            useCameraRelativeMovement = enabled;
        }

        // ─────────────────────────────────────────────────────────────────────
        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (appearanceController == null)
                appearanceController = GetComponent<PlayerAppearanceController>();

            _standingHeight = _controller.height;
            _standingCenter = _controller.center;
        }

        private void OnEnable()
        {
            EnableAction(moveAction);
            EnableAction(runAction);
            EnableAction(jumpAction);
            EnableAction(crouchAction);
            EnableAction(pickUpAction);
        }

        private void Update()
        {
            // ── Crouch toggle (C) ──
            if (ReadCrouchPressed())
                ToggleCrouch();

            // ── Pick Up (P) ──
            if (!_pickUpPending && ReadPickUpPressed() && !_movementLocked)
            {
                StartCoroutine(PickUpRoutine());
                return;
            }

            if (_movementLocked)
            {
                _currentSpeed = Mathf.MoveTowards(_currentSpeed, 0f, deceleration * Time.deltaTime);
                ApplyGravityAndMove(Vector3.zero);
                UpdateAnimatorParameters(0f);
                return;
            }

            // ── Jump (J) ──
            if (ReadJumpPressed() && _controller.isGrounded && !_isJumping)
                StartCoroutine(JumpRoutine());

            // ── Locomotion ──
            Vector2 moveInput  = ReadMoveInput();
            bool    runHeld    = ReadRunInput();
            float   inputMag   = Mathf.Clamp01(moveInput.magnitude);
            bool    hasInput   = inputMag > 0.05f;

            float   turnDelta = 0f;
            float   alignment = 1f;

            if (hasInput)
            {
                // World-relative by default; camera-relative only when explicitly enabled and a rig is assigned.
                float refYaw = useCameraRelativeMovement && cameraRig != null ? cameraRig.Yaw : 0f;
                float targetYaw = Mathf.Atan2(moveInput.x, moveInput.y) * Mathf.Rad2Deg + refYaw;
                float currentYaw = transform.eulerAngles.y;
                turnDelta = Mathf.DeltaAngle(currentYaw, targetYaw);

                float smoothYaw = Mathf.SmoothDampAngle(currentYaw, targetYaw, ref _turnVelocity, turnSmoothTime);
                transform.rotation = Quaternion.Euler(0f, smoothYaw, 0f);

                // Travel along the requested direction; slow down while the body is still turning toward it.
                _lastMoveDir = Quaternion.Euler(0f, targetYaw, 0f) * Vector3.forward;
                alignment = Mathf.Lerp(minTurnSpeedFactor, 1f, 1f - Mathf.Abs(turnDelta) / 180f);
            }

            float targetMax;
            if (_isCrouching)
                targetMax = crouchSpeed;
            else if (runHeld && hasInput)
                targetMax = runSpeed;
            else
                targetMax = walkSpeed;

            float targetSpeed = hasInput ? inputMag * targetMax * alignment : 0f;
            float accelRate   = targetSpeed > _currentSpeed ? acceleration : deceleration;
            _currentSpeed     = Mathf.MoveTowards(_currentSpeed, targetSpeed, accelRate * Time.deltaTime);

            // Keep gliding along the last direction while decelerating so the stop is smooth.
            Vector3 moveDir = _currentSpeed > 0.001f ? _lastMoveDir : Vector3.zero;

            ApplyGravityAndMove(moveDir);
            UpdateAnimatorParameters(turnDelta);
        }

        // ── Physics ──────────────────────────────────────────────────────────
        private void ApplyGravityAndMove(Vector3 horizontalDir)
        {
            if (_controller.isGrounded && _verticalVelocity < 0f)
                _verticalVelocity = groundedStickForce;

            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 motion = horizontalDir * (_currentSpeed * Time.deltaTime);
            motion.y = _verticalVelocity * Time.deltaTime;
            _controller.Move(motion);
        }

        // ── Jump coroutine ────────────────────────────────────────────────────
        private IEnumerator JumpRoutine()
        {
            _isJumping = true;
            _verticalVelocity = Mathf.Sqrt(-2f * gravity * jumpHeight);
            TriggerAnim(JumpHash);

            // Wait until grounded again (with a tiny initial delay so isGrounded doesn't fire immediately)
            yield return new WaitForSeconds(0.15f);
            yield return new WaitUntil(() => _controller.isGrounded);
            _isJumping = false;
        }

        // ── Pick-Up coroutine ─────────────────────────────────────────────────
        private IEnumerator PickUpRoutine()
        {
            _pickUpPending = true;
            SetMovementLocked(true);
            TriggerAnim(PickUpHash);
            yield return new WaitForSeconds(pickUpLockDuration);
            SetMovementLocked(false);
            _pickUpPending = false;
        }

        // ── Animator ──────────────────────────────────────────────────────────
        private void UpdateAnimatorParameters(float turnDelta)
        {
            Animator anim = appearanceController != null ? appearanceController.ActiveAnimator : null;
            if (anim == null) return;

            _smoothedTurnAngle = Mathf.Lerp(
                _smoothedTurnAngle,
                Mathf.Clamp(turnDelta / 90f, -1f, 1f),
                Time.deltaTime * 10f);

            anim.SetFloat(SpeedHash,      _currentSpeed);
            anim.SetBool(IsGroundedHash,  _controller.isGrounded);
        }

        private void TriggerAnim(int hash)
        {
            Animator anim = appearanceController != null ? appearanceController.ActiveAnimator : null;
            if (anim != null) anim.SetTrigger(hash);
        }

        // ── Public API ────────────────────────────────────────────────────────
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
            _verticalVelocity = 0f;
            _currentSpeed = 0f;
            _controller.enabled = prevEnabled;
        }

        // ── Input Readers ─────────────────────────────────────────────────────
        private Vector2 ReadMoveInput()
        {
            if (moveAction?.action != null)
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
            if (runAction?.action != null)
                return runAction.action.IsPressed();
            return Keyboard.current != null && Keyboard.current.rKey.isPressed;
        }

        private bool ReadJumpPressed()
        {
            if (jumpAction?.action != null)
                return jumpAction.action.WasPressedThisFrame();
            return Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame;
        }

        private bool ReadCrouchPressed()
        {
            if (crouchAction?.action != null)
                return crouchAction.action.WasPressedThisFrame();
            return Keyboard.current != null && Keyboard.current.leftCtrlKey.wasPressedThisFrame;
        }

        private bool ReadPickUpPressed()
        {
            if (pickUpAction?.action != null)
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
