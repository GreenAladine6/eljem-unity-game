using UnityEngine;

namespace ElJem.Characters.Player
{
    /// <summary>
    /// Handles Humanoid Foot IK (ground adaptation on stairs/sand) and Head/Chest LookAt IK
    /// when inspecting archaeological objects or conversing with NPCs.
    /// Must live on the GameObject with the Animator component, or be driven via Animator callbacks.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CharacterIKController : MonoBehaviour
    {
        [Header("Foot IK")]
        [SerializeField] private bool enableFootIK = true;
        [SerializeField] private LayerMask groundLayers = ~0;
        [SerializeField, Range(0f, 0.35f)] private float footRayStartOffset = 0.25f;
        [SerializeField, Range(0.1f, 0.8f)] private float footRayDistance = 0.55f;
        [SerializeField, Range(-0.05f, 0.12f)] private float footSoleOffset = 0.02f;
        [SerializeField, Range(0f, 1f)] private float maxFootIKWeight = 0.85f;
        [SerializeField] private float footBlendSpeed = 10f;

        [Header("Look-At IK")]
        [SerializeField] private bool enableLookAtIK = true;
        [SerializeField, Range(0f, 1f)] private float lookAtWeight = 0.85f;
        [SerializeField, Range(0f, 1f)] private float bodyLookWeight = 0.25f;
        [SerializeField, Range(0f, 1f)] private float headLookWeight = 0.8f;
        [SerializeField, Range(0f, 1f)] private float eyesLookWeight = 0.9f;
        [SerializeField] private float lookBlendSpeed = 6f;

        private Animator _animator;
        private Transform _lookTarget;
        private Vector3 _smoothedLookPosition;
        private float _currentLookWeight;
        private float _currentFootWeight;
        private float _pelvisOffset;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int GroundedHash = Animator.StringToHash("IsGrounded");

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            int crowdLayer = LayerMask.NameToLayer("Crowd");
            if (crowdLayer >= 0)
                groundLayers &= ~(1 << crowdLayer);
            int ignoreLayer = LayerMask.NameToLayer("Ignore Raycast");
            if (ignoreLayer >= 0)
                groundLayers &= ~(1 << ignoreLayer);
        }

        public void SetLookTarget(Transform target)
        {
            _lookTarget = target;
            if (_lookTarget != null && _currentLookWeight < 0.05f)
                _smoothedLookPosition = _lookTarget.position;
        }

        public void ClearLookTarget()
        {
            _lookTarget = null;
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (_animator == null || !_animator.isHuman)
                return;

            if (layerIndex == 0)
            {
                UpdateLookAtIK();
                UpdateFootIK();
            }
        }

        private void UpdateLookAtIK()
        {
            float targetWeight = (enableLookAtIK && _lookTarget != null) ? lookAtWeight : 0f;
            _currentLookWeight = Mathf.MoveTowards(_currentLookWeight, targetWeight, Time.deltaTime * lookBlendSpeed);

            if (_currentLookWeight <= 0.001f)
            {
                _animator.SetLookAtWeight(0f);
                return;
            }

            if (_lookTarget != null)
            {
                _smoothedLookPosition = Vector3.Lerp(_smoothedLookPosition, _lookTarget.position, Time.deltaTime * lookBlendSpeed * 1.5f);
            }

            _animator.SetLookAtWeight(_currentLookWeight, bodyLookWeight, headLookWeight, eyesLookWeight, 0.5f);
            _animator.SetLookAtPosition(_smoothedLookPosition);
        }

        private void UpdateFootIK()
        {
            if (!enableFootIK)
            {
                _animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, 0f);
                _animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, 0f);
                _animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, 0f);
                _animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, 0f);
                return;
            }

            bool isGrounded = true;
            if (HasParameter(GroundedHash))
                isGrounded = _animator.GetBool(GroundedHash);

            float speed = HasParameter(SpeedHash) ? _animator.GetFloat(SpeedHash) : 0f;
            // Fade foot IK softly during fast running or airborne states so strides stay natural.
            float speedFactor = 1f - Mathf.Clamp01((speed - 2.2f) / 2.5f);
            float targetFootWeight = isGrounded ? maxFootIKWeight * speedFactor : 0f;
            _currentFootWeight = Mathf.MoveTowards(_currentFootWeight, targetFootWeight, Time.deltaTime * footBlendSpeed);

            if (_currentFootWeight <= 0.01f)
            {
                _animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, 0f);
                _animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, 0f);
                _animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, 0f);
                _animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, 0f);
                return;
            }

            bool leftHit = SolveFoot(AvatarIKGoal.LeftFoot, out float leftOffsetY);
            bool rightHit = SolveFoot(AvatarIKGoal.RightFoot, out float rightOffsetY);

            float desiredPelvis = 0f;
            if (leftHit && rightHit)
                desiredPelvis = Mathf.Min(leftOffsetY, rightOffsetY);
            else if (leftHit)
                desiredPelvis = leftOffsetY;
            else if (rightHit)
                desiredPelvis = rightOffsetY;

            desiredPelvis = Mathf.Clamp(desiredPelvis, -0.25f, 0.15f);
            _pelvisOffset = Mathf.Lerp(_pelvisOffset, desiredPelvis * _currentFootWeight, Time.deltaTime * footBlendSpeed);

            Vector3 bodyPos = _animator.bodyPosition;
            bodyPos.y += _pelvisOffset;
            _animator.bodyPosition = bodyPos;
        }

        private bool SolveFoot(AvatarIKGoal goal, out float deltaY)
        {
            deltaY = 0f;
            _animator.SetIKPositionWeight(goal, _currentFootWeight);
            _animator.SetIKRotationWeight(goal, _currentFootWeight);

            Vector3 footPos = _animator.GetIKPosition(goal);
            Quaternion footRot = _animator.GetIKRotation(goal);

            Vector3 rayOrigin = footPos + Vector3.up * footRayStartOffset;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, footRayStartOffset + footRayDistance, groundLayers, QueryTriggerInteraction.Ignore))
            {
                Vector3 targetPos = hit.point;
                targetPos.y += footSoleOffset;

                deltaY = targetPos.y - footPos.y;
                Quaternion surfaceAlign = Quaternion.FromToRotation(Vector3.up, hit.normal) * footRot;

                _animator.SetIKPosition(goal, Vector3.Lerp(footPos, targetPos, _currentFootWeight));
                _animator.SetIKRotation(goal, Quaternion.Slerp(footRot, surfaceAlign, _currentFootWeight));
                return true;
            }

            _animator.SetIKPositionWeight(goal, 0f);
            _animator.SetIKRotationWeight(goal, 0f);
            return false;
        }

        private bool HasParameter(int hash)
        {
            foreach (var p in _animator.parameters)
            {
                if (p.nameHash == hash)
                    return true;
            }
            return false;
        }
    }
}
