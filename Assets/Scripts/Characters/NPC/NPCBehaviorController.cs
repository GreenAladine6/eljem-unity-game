using System.Collections;
using UnityEngine;
using ElJem.Characters.Data;
using ElJem.Characters.Player;

namespace ElJem.Characters.NPC
{
    /// <summary>
    /// Reusable behavior controller for all Modern and Roman NPCs.
    /// Drives idle variations, optional waypoint patrolling, seated states,
    /// player-facing interaction turns, talking gestures, and distance culling optimization.
    /// </summary>
    public class NPCBehaviorController : MonoBehaviour
    {
        [Header("Profile")]
        [SerializeField] private CharacterIdentityData identity;

        [Header("References")]
        [SerializeField] private Animator animator;
        [SerializeField] private CharacterIKController ikController;

        [Header("Optional Patrol")]
        [SerializeField] private Transform[] patrolWaypoints;
        [SerializeField] private float waypointWaitSeconds = 3.5f;

        [Header("Performance (RTX 3050 Optimization)")]
        [SerializeField] private float animatorCullDistance = 42f;
        [SerializeField] private float ambientIntervalMin = 7f;
        [SerializeField] private float ambientIntervalMax = 14f;

        private int _waypointIndex;
        private float _waitTimer;
        private float _ambientTimer;
        private bool _isInteracting;
        private Transform _playerTransform;
        private Quaternion _homeRotation;
        private Renderer[] _cachedRenderers;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsSeatedHash = Animator.StringToHash("IsSeated");

        public CharacterIdentityData Identity => identity;

        private void Awake()
        {
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            if (ikController == null && animator != null)
                ikController = animator.GetComponent<CharacterIKController>();

            _homeRotation = transform.rotation;
            _ambientTimer = Random.Range(ambientIntervalMin, ambientIntervalMax);

            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullCompletely;
            }
        }

        private void Start()
        {
            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                _playerTransform = playerObj.transform;

            if (animator != null)
            {
                animator.SetBool(IsGroundedHash, true);
                if (identity != null && identity.idleBehavior == NPCIdleBehavior.Seated)
                    animator.SetBool(IsSeatedHash, true);
                animator.Update(0.05f);
            }
        }

        private void Update()
        {
            if (animator == null)
                return;

            if (_playerTransform != null)
            {
                float cullDist = Mathf.Max(animatorCullDistance, 45f);
                float sqrDist = (_playerTransform.position - transform.position).sqrMagnitude;
                bool withinActiveRange = sqrDist <= cullDist * cullDist;
                if (animator.enabled != withinActiveRange && !_isInteracting)
                    animator.enabled = withinActiveRange;

                if (ikController != null)
                    ikController.enabled = _isInteracting || sqrDist <= 144f;

                if (!withinActiveRange)
                {
                    if (_cachedRenderers == null)
                        _cachedRenderers = GetComponentsInChildren<Renderer>(true);
                    bool hideCompletely = sqrDist > 60f * 60f;
                    for (int i = 0; i < _cachedRenderers.Length; i++)
                    {
                        if (_cachedRenderers[i] != null)
                        {
                            _cachedRenderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                            if (_cachedRenderers[i].enabled == hideCompletely)
                                _cachedRenderers[i].enabled = !hideCompletely;
                        }
                    }
                    return;
                }
                else if (_cachedRenderers != null)
                {
                    bool castShadow = sqrDist <= 28f * 28f;
                    for (int i = 0; i < _cachedRenderers.Length; i++)
                    {
                        if (_cachedRenderers[i] != null)
                        {
                            if (!_cachedRenderers[i].enabled) _cachedRenderers[i].enabled = true;
                            _cachedRenderers[i].shadowCastingMode = castShadow
                                ? UnityEngine.Rendering.ShadowCastingMode.On
                                : UnityEngine.Rendering.ShadowCastingMode.Off;
                        }
                    }
                }
            }

            if (_isInteracting)
            {
                animator.SetFloat(SpeedHash, 0f, 0.12f, Time.deltaTime);
                return;
            }

            bool globalMove = NPCMovementManager.Instance == null || NPCMovementManager.Instance.IsMovementEnabled;
            if (globalMove && identity != null && identity.idleBehavior == NPCIdleBehavior.PatrolWaypoints && patrolWaypoints != null && patrolWaypoints.Length > 1)
            {
                UpdatePatrol();
            }
            else if (GetComponent<CircularNPCWalker>() == null || !GetComponent<CircularNPCWalker>().MovementEnabled || !globalMove)
            {
                animator.SetFloat(SpeedHash, 0f, 0.15f, Time.deltaTime);
                UpdateAmbientAction();
            }
        }

        private void UpdatePatrol()
        {
            Transform targetWp = patrolWaypoints[_waypointIndex];
            if (targetWp == null)
                return;

            Vector3 toTarget = targetWp.position - transform.position;
            toTarget.y = 0f;

            if (toTarget.magnitude <= 0.35f)
            {
                animator.SetFloat(SpeedHash, 0f, 0.15f, Time.deltaTime);
                _waitTimer += Time.deltaTime;
                if (_waitTimer >= waypointWaitSeconds)
                {
                    _waitTimer = 0f;
                    _waypointIndex = (_waypointIndex + 1) % patrolWaypoints.Length;
                }
                return;
            }

            Vector3 dir = toTarget.normalized;
            float speed = identity != null ? identity.walkSpeed : 1.45f;
            transform.position += dir * (speed * Time.deltaTime);
            Quaternion lookRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, Time.deltaTime * 5f);
            animator.SetFloat(SpeedHash, speed, 0.15f, Time.deltaTime);
        }

        private void UpdateAmbientAction()
        {
            if (identity == null || identity.idleBehavior == NPCIdleBehavior.Seated)
                return;

            _ambientTimer -= Time.deltaTime;
            if (_ambientTimer <= 0f)
            {
                _ambientTimer = Random.Range(ambientIntervalMin, ambientIntervalMax);
                if (!string.IsNullOrEmpty(identity.ambientActionTrigger))
                    PlayAnimationTrigger(identity.ambientActionTrigger);
            }
        }

        public void BeginInteraction(Transform playerLookPoint)
        {
            _isInteracting = true;
            if (animator != null && !animator.enabled)
                animator.enabled = true;

            if (ikController != null && playerLookPoint != null)
                ikController.SetLookTarget(playerLookPoint);

            if (identity == null || identity.idleBehavior != NPCIdleBehavior.Seated)
                StartCoroutine(SmoothTurnTo(playerLookPoint));

            if (identity != null && !string.IsNullOrEmpty(identity.greetingTrigger))
                PlayAnimationTrigger(identity.greetingTrigger);
        }

        public void EndInteraction()
        {
            _isInteracting = false;
            if (ikController != null)
                ikController.ClearLookTarget();

            if (identity == null || identity.idleBehavior == NPCIdleBehavior.StandingIdle || identity.idleBehavior == NPCIdleBehavior.InspectingOrWorking)
                StartCoroutine(SmoothRestoreRotation());
        }

        public void PlayAnimationTrigger(string triggerName)
        {
            if (animator == null || string.IsNullOrEmpty(triggerName))
                return;

            foreach (var p in animator.parameters)
            {
                if (p.name == triggerName && p.type == AnimatorControllerParameterType.Trigger)
                {
                    animator.SetTrigger(triggerName);
                    return;
                }
            }
        }

        private IEnumerator SmoothTurnTo(Transform target)
        {
            if (target == null)
                yield break;

            Vector3 dir = target.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f)
                yield break;

            Quaternion start = transform.rotation;
            Quaternion goal = Quaternion.LookRotation(dir.normalized);
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.deltaTime;
                transform.rotation = Quaternion.Slerp(start, goal, Mathf.Clamp01(t / 0.35f));
                yield return null;
            }
            transform.rotation = goal;
        }

        private IEnumerator SmoothRestoreRotation()
        {
            Quaternion start = transform.rotation;
            float t = 0f;
            while (t < 0.45f)
            {
                if (_isInteracting) yield break;
                t += Time.deltaTime;
                transform.rotation = Quaternion.Slerp(start, _homeRotation, Mathf.Clamp01(t / 0.45f));
                yield return null;
            }
            if (!_isInteracting)
                transform.rotation = _homeRotation;
        }

        public void Configure(CharacterIdentityData profile)
        {
            identity = profile;
        }
    }
}
