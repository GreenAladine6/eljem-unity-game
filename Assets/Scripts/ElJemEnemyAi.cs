using System.Collections;
using UnityEngine;

namespace ElJem
{
    public enum GladiatorArchetype
    {
        Thraex,
        Retiarius,
        Murmillo
    }

    public sealed class ElJemEnemyAi : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 2.6f;
        [SerializeField] private float attackRange = 1.95f;
        [SerializeField] private float attackDamage = 12f;
        [SerializeField] private float attackCooldown = 1.45f;
        [SerializeField] private float windupDuration = 0.34f;

        private Transform player;
        private ElJemCombatant playerCombatant;
        private ElJemCombatant selfCombatant;
        private CharacterController controller;
        private Animator animator;

        private float nextAttackTime;
        private float verticalVelocity;
        private bool isWindingUp;
        private float hitStaggerUntil;
        private int strafeSign = 1;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int HitHash = Animator.StringToHash("Hit");
        private static readonly int DieHash = Animator.StringToHash("Die");

        public void Initialize(Transform playerTarget, ElJemCombatant playerStats, GladiatorArchetype archetype = GladiatorArchetype.Thraex)
        {
            player = playerTarget;
            playerCombatant = playerStats;
            selfCombatant = GetComponent<ElJemCombatant>();
            animator = GetComponentInChildren<Animator>();

            if (animator != null)
                animator.applyRootMotion = false;

            controller = GetComponent<CharacterController>();
            if (controller == null)
            {
                controller = gameObject.AddComponent<CharacterController>();
                controller.height = 1.8f;
                controller.radius = 0.32f;
                controller.center = new Vector3(0f, 0.9f, 0f);
                controller.slopeLimit = 45f;
                controller.stepOffset = 0.3f;
                controller.skinWidth = 0.04f;
            }

            // Disable redundant NPC trigger/interaction scripts while acting as a gladiator enemy.
            var npcBehavior = GetComponentInChildren<ElJem.Characters.NPC.NPCBehaviorController>();
            if (npcBehavior != null) npcBehavior.enabled = false;
            var npcInteractable = GetComponentInChildren<ElJem.Characters.Interaction.NPCInteractable>();
            if (npcInteractable != null) npcInteractable.enabled = false;
            var walker = GetComponentInChildren<ElJem.Characters.NPC.CircularNPCWalker>();
            if (walker != null) walker.enabled = false;

            switch (archetype)
            {
                case GladiatorArchetype.Retiarius:
                    moveSpeed = 3.25f;
                    attackRange = 2.2f;
                    attackDamage = 11f;
                    attackCooldown = 1.2f;
                    break;
                case GladiatorArchetype.Murmillo:
                    moveSpeed = 2.25f;
                    attackRange = 2.0f;
                    attackDamage = 17f;
                    attackCooldown = 1.65f;
                    break;
                default: // Thraex
                    moveSpeed = 2.75f;
                    attackRange = 1.95f;
                    attackDamage = 12f;
                    attackCooldown = 1.4f;
                    break;
            }

            strafeSign = Random.value > 0.5f ? 1 : -1;

            if (selfCombatant != null)
            {
                selfCombatant.OnDamaged += HandleDamaged;
                selfCombatant.OnDied += HandleDeath;
            }

            SnapToGround();
        }

        private void SnapToGround()
        {
            if (Physics.Raycast(transform.position + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 10f, 1, QueryTriggerInteraction.Ignore))
            {
                if (controller != null) controller.enabled = false;
                transform.position = hit.point;
                if (controller != null) controller.enabled = true;
            }
        }

        private void Update()
        {
            if (animator != null)
                animator.SetBool(IsGroundedHash, true);

            if (selfCombatant != null && selfCombatant.IsDead)
            {
                ApplyGravity(Vector3.zero, 0f);
                return;
            }

            if (player == null || playerCombatant == null || playerCombatant.IsDead)
            {
                ApplyGravity(Vector3.zero, 0f);
                SetAnimSpeed(0f);
                return;
            }

            if (Time.time < hitStaggerUntil || isWindingUp)
            {
                FacePlayer();
                ApplyGravity(Vector3.zero, 0f);
                SetAnimSpeed(0f);
                return;
            }

            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;

            if (distance > attackRange)
            {
                Vector3 dir = toPlayer.normalized;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 7f);
                ApplyGravity(dir, moveSpeed);
                SetAnimSpeed(moveSpeed);
                return;
            }

            FacePlayer();
            if (Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + attackCooldown;
                StartCoroutine(AttackRoutine());
                return;
            }

            // Subtle combat circling while waiting for cooldown.
            Vector3 tangent = Vector3.Cross(Vector3.up, toPlayer.normalized) * strafeSign;
            ApplyGravity(tangent, moveSpeed * 0.4f);
            SetAnimSpeed(moveSpeed * 0.4f);
        }

        private void FacePlayer()
        {
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer.normalized), Time.deltaTime * 10f);
        }

        private void ApplyGravity(Vector3 horizontalDir, float speed)
        {
            if (controller == null || !controller.enabled)
                return;

            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            verticalVelocity -= 19.6f * Time.deltaTime;

            Vector3 motion = horizontalDir * (speed * Time.deltaTime);
            motion.y = verticalVelocity * Time.deltaTime;
            controller.Move(motion);
        }

        private void SetAnimSpeed(float speed)
        {
            if (animator != null)
                animator.SetFloat(SpeedHash, speed, 0.1f, Time.deltaTime);
        }

        private IEnumerator AttackRoutine()
        {
            isWindingUp = true;
            SetAnimSpeed(0f);
            if (animator != null)
                animator.SetTrigger(AttackHash);

            yield return new WaitForSeconds(windupDuration);
            isWindingUp = false;

            if (selfCombatant != null && selfCombatant.IsDead)
                yield break;
            if (player == null || playerCombatant == null || playerCombatant.IsDead)
                yield break;

            Vector3 delta = player.position - transform.position;
            delta.y = 0f;
            if (delta.magnitude <= attackRange + 0.55f)
                playerCombatant.ApplyDamage(attackDamage);
        }

        private void HandleDamaged(ElJemCombatant _, float __)
        {
            hitStaggerUntil = Time.time + 0.22f;
            if (animator != null)
                animator.SetTrigger(HitHash);
        }

        private void HandleDeath(ElJemCombatant _)
        {
            StopAllCoroutines();
            isWindingUp = false;
            SetAnimSpeed(0f);
            if (animator != null)
                animator.SetTrigger(DieHash);
            if (controller != null)
                controller.enabled = false;
            foreach (var col in GetComponentsInChildren<Collider>())
                col.enabled = false;
            Destroy(gameObject, 1.8f);
        }

        private void OnDestroy()
        {
            if (selfCombatant != null)
            {
                selfCombatant.OnDamaged -= HandleDamaged;
                selfCombatant.OnDied -= HandleDeath;
            }
        }
    }
}
