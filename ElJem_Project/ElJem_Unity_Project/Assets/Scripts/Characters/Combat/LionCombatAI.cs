using System;
using System.Collections;
using UnityEngine;

namespace ElJem.Characters.Combat
{
    public sealed class LionCombatAI : MonoBehaviour
    {
        public enum LionState { Idle, Approach, Attack, Recover, Defeated }

        [SerializeField] private float approachSpeed = 1.7f;
        [SerializeField] private float attackRange = 2.15f;
        [SerializeField] private float attackDamage = 20f;

        private Transform target;
        private CombatantHealth targetHealth;
        private CombatantHealth health;
        private LionProceduralAnimator proceduralAnimator;
        private LionState state = LionState.Idle;
        private float stateUntil;
        private float nextAttackAt;
        private float pressure;
        private Coroutine attackRoutine;

        public LionState State => state;
        public CombatantHealth Health => health;
        public event Action AttackResolved;

        private void Awake()
        {
            health = GetComponent<CombatantHealth>();
            proceduralAnimator = GetComponent<LionProceduralAnimator>();
            if (health == null)
                health = gameObject.AddComponent<CombatantHealth>();
            health.Defeated += HandleDefeated;
            health.Damaged += HandleDamaged;
        }

        private void OnDestroy()
        {
            if (health != null)
                health.Defeated -= HandleDefeated;
                health.Damaged -= HandleDamaged;
        }

        public void Configure(Transform player, CombatantHealth playerHealth)
        {
            target = player;
            targetHealth = playerHealth;
            state = LionState.Idle;
            stateUntil = Time.time + 0.65f;
            nextAttackAt = Time.time + 1f;
        }

        public void SetPressure(float value)
        {
            pressure = Mathf.Clamp01(value);
        }

        public void ResetCombat(Vector3 position, Quaternion rotation)
        {
            if (attackRoutine != null)
                StopCoroutine(attackRoutine);
            attackRoutine = null;
            transform.SetPositionAndRotation(position, rotation);
            health.Restore();
            state = LionState.Idle;
            stateUntil = Time.time + 0.65f;
            nextAttackAt = Time.time + 1f;
            pressure = 0f;
            enabled = true;
        }

        private void Update()
        {
            if (target == null || state == LionState.Defeated || state == LionState.Attack)
                return;

            if (state == LionState.Idle)
            {
                if (Time.time >= stateUntil)
                    state = LionState.Approach;
                return;
            }

            if (state == LionState.Recover)
            {
                if (Time.time >= stateUntil)
                    state = LionState.Approach;
                else
                {
                    FaceTarget();
                    return;
                }
            }

            float distance = FlatDistance(transform.position, target.position);
            if (distance <= attackRange && Time.time >= nextAttackAt)
            {
                attackRoutine = StartCoroutine(AttackRoutine());
                return;
            }

            MoveTowardTarget();
        }

        private IEnumerator AttackRoutine()
        {
            state = LionState.Attack;
            FaceTarget();
            proceduralAnimator?.PlayAttack();

            // A readable wind-up gives the player time to dodge or raise their guard.
            yield return new WaitForSeconds(0.78f);

            if (target != null)
            {
                Vector3 toTarget = target.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.01f)
                {
                    Vector3 direction = toTarget.normalized;
                    transform.position += direction * 0.55f;
                    transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
                }

                if (targetHealth != null && FlatDistance(transform.position, target.position) <= attackRange + 0.45f)
                    targetHealth.ApplyDamage(attackDamage);
            }

            AttackResolved?.Invoke();
            float recovery = Mathf.Lerp(1.75f, 1.25f, pressure);
            nextAttackAt = Time.time + recovery;
            stateUntil = Time.time + recovery;
            state = LionState.Recover;
            attackRoutine = null;
        }

        private void MoveTowardTarget()
        {
            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;
            if (distance < 0.001f)
                return;

            Vector3 direction = toTarget / distance;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 5f);
            float stoppingDistance = attackRange * 0.82f;
            if (distance > stoppingDistance)
                transform.position += direction * (approachSpeed + pressure * 0.25f) * Time.deltaTime;
        }

        private void FaceTarget()
        {
            if (target == null)
                return;
            Vector3 direction = target.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }

        private void HandleDamaged(float amount)
        {
            proceduralAnimator?.PlayHit();
        }

        private void HandleDefeated()
        {
            if (attackRoutine != null)
                StopCoroutine(attackRoutine);
            attackRoutine = null;
            state = LionState.Defeated;
            proceduralAnimator?.PlayDefeat();
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}

