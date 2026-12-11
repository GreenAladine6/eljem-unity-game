using UnityEngine;
using ElJem.Characters.Interaction;

namespace ElJem.Characters.NPC
{
    /// <summary>
    /// Purposeful waypoint path walker for Ancient Exploration NPCs.
    /// Features smooth turning, pause-at-waypoint behavior, forward wall/player avoidance,
    /// ground height snapping, and automatic pause/resume during dialogue.
    /// </summary>
    public sealed class RomanWaypointWalker : MonoBehaviour
    {
        [SerializeField] private Vector3[] waypoints;
        [SerializeField] private float walkSpeed = 1.45f;
        [SerializeField] private float turnSpeed = 5.5f;
        [SerializeField] private float waitMinSeconds = 2.2f;
        [SerializeField] private float waitMaxSeconds = 4.8f;
        [SerializeField] private bool loop = true;

        private Animator animator;
        private NPCBehaviorController behavior;
        private Transform playerTransform;
        private int waypointIndex;
        private int directionSign = 1;
        private float waitTimer;
        private float currentSpeed;
        private bool pausedForDialogue;
        private float nextAvoidCheckTime;
        private bool obstacleAhead;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int LookAroundHash = Animator.StringToHash("LookAround");

        public void Configure(Vector3[] worldWaypoints, float speed = 1.45f, bool loopCircuit = true)
        {
            waypoints = worldWaypoints;
            walkSpeed = Mathf.Clamp(speed, 0.9f, 2.1f);
            loop = loopCircuit;
            waypointIndex = 0;
            directionSign = 1;
            waitTimer = Random.Range(0f, 1.2f);
        }

        public void SetPausedForDialogue(bool paused)
        {
            pausedForDialogue = paused;
            if (paused && animator != null)
                animator.SetFloat(SpeedHash, 0f);
        }

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            behavior = GetComponent<NPCBehaviorController>();
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullCompletely;
            }
        }

        private void Start()
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
            if (animator != null) animator.SetBool(IsGroundedHash, true);
        }

        private void Update()
        {
            if (waypoints == null || waypoints.Length < 2)
                return;

            bool globalMove = NPCMovementManager.Instance == null || NPCMovementManager.Instance.IsMovementEnabled;
            if (pausedForDialogue || !globalMove || (behavior != null && !behavior.enabled))
            {
                SetAnimSpeed(0f);
                return;
            }

            // Pause if player is standing right in front or interacting nearby
            if (playerTransform != null)
            {
                Vector3 toPlayer = playerTransform.position - transform.position;
                toPlayer.y = 0f;
                float pSqr = toPlayer.sqrMagnitude;
                if (pSqr < 1.35f * 1.35f && Vector3.Dot(transform.forward, toPlayer.normalized) > 0.2f)
                {
                    SetAnimSpeed(0f);
                    return;
                }
            }

            if (waitTimer > 0f)
            {
                waitTimer -= Time.deltaTime;
                SetAnimSpeed(0f);
                return;
            }

            Vector3 target = waypoints[waypointIndex];
            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;

            if (toTarget.sqrMagnitude <= 0.45f * 0.45f)
            {
                waitTimer = Random.Range(waitMinSeconds, waitMaxSeconds);
                AdvanceWaypoint();
                if (animator != null && Random.value < 0.45f)
                    animator.SetTrigger(LookAroundHash);
                SetAnimSpeed(0f);
                return;
            }

            Vector3 moveDir = toTarget.normalized;

            // Lightweight forward obstacle check every 0.18s so NPCs never walk through walls/props
            if (Time.time >= nextAvoidCheckTime)
            {
                nextAvoidCheckTime = Time.time + 0.18f;
                Vector3 origin = transform.position + Vector3.up * 0.9f;
                obstacleAhead = Physics.SphereCast(origin, 0.28f, moveDir, out RaycastHit hit, 1.05f, ~0, QueryTriggerInteraction.Ignore)
                                && !hit.transform.IsChildOf(transform);
            }

            if (obstacleAhead)
            {
                // Steer gently tangent or wait briefly
                Vector3 side = Vector3.Cross(Vector3.up, moveDir);
                if (!Physics.Raycast(transform.position + Vector3.up * 0.9f, side, 1.1f, ~0, QueryTriggerInteraction.Ignore))
                    moveDir = (moveDir * 0.4f + side * 0.9f).normalized;
                else
                {
                    SetAnimSpeed(0f);
                    return;
                }
            }

            currentSpeed = Mathf.MoveTowards(currentSpeed, walkSpeed, Time.deltaTime * 4.5f);
            Vector3 nextPos = transform.position + moveDir * (currentSpeed * Time.deltaTime);

            // Keep feet cleanly grounded on arena sand, slopes, and gallery floors
            if (Physics.Raycast(nextPos + Vector3.up * 1.2f, Vector3.down, out RaycastHit groundHit, 2.8f, 1, QueryTriggerInteraction.Ignore))
                nextPos.y = groundHit.point.y;

            transform.position = nextPos;
            Quaternion goalRot = Quaternion.LookRotation(moveDir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, goalRot, Time.deltaTime * turnSpeed);
            SetAnimSpeed(currentSpeed);
        }

        private void AdvanceWaypoint()
        {
            if (loop)
            {
                waypointIndex = (waypointIndex + 1) % waypoints.Length;
                return;
            }

            int next = waypointIndex + directionSign;
            if (next >= waypoints.Length || next < 0)
            {
                directionSign = -directionSign;
                next = Mathf.Clamp(waypointIndex + directionSign, 0, waypoints.Length - 1);
            }
            waypointIndex = next;
        }

        private void SetAnimSpeed(float speed)
        {
            currentSpeed = Mathf.MoveTowards(currentSpeed, speed, Time.deltaTime * 6f);
            if (animator != null && animator.enabled)
                animator.SetFloat(SpeedHash, currentSpeed, 0.12f, Time.deltaTime);
        }
    }
}
