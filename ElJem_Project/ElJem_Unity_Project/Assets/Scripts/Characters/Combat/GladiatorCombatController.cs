using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using ElJem.Characters.Player;

namespace ElJem.Characters.Combat
{
    public sealed class GladiatorCombatController : MonoBehaviour
    {
        [SerializeField] private float attackDamage = 27f;
        [SerializeField] private float attackReach = 2.35f;
        [SerializeField] private float dodgeDistance = 2.7f;
        [SerializeField] private float dodgeCooldown = 1.05f;

        private ThirdPersonCharacterController movement;
        private CharacterController body;
        private CombatantHealth health;
        private LionCombatAI lion;
        private CombatMissionManager mission;
        private CombatAnimationPlayer animations;
        private bool combatActive;
        private float nextDodgeAt;
        private float nextAttackAt;

        public void Configure(ThirdPersonCharacterController playerMovement, CombatantHealth playerHealth,
                              LionCombatAI targetLion, CombatMissionManager missionManager,
                              CombatAnimationPlayer animationPlayer)
        {
            movement = playerMovement;
            body = GetComponent<CharacterController>();
            health = playerHealth;
            lion = targetLion;
            mission = missionManager;
            animations = animationPlayer;
            combatActive = true;
            nextAttackAt = Time.time;
            nextDodgeAt = Time.time;
        }

        public void SetCombatActive(bool active)
        {
            combatActive = active;
            if (!active && health != null)
                health.SetBlocking(false);
            animations?.SetBlocking(false);
        }

        private void Update()
        {
            if (!combatActive || health == null || health.IsDefeated ||
                HistoricalTimelineManager.Instance == null || HistoricalTimelineManager.Instance.IsTransitioning)
                return;

            bool blocking = Mouse.current != null && Mouse.current.rightButton.isPressed;
            health.SetBlocking(blocking);
            animations?.SetBlocking(blocking);

            if (Keyboard.current != null && Keyboard.current.leftShiftKey.wasPressedThisFrame && Time.time >= nextDodgeAt)
                StartCoroutine(DodgeRoutine());

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Time.time >= nextAttackAt)
                StartCoroutine(AttackRoutine());
        }

        private IEnumerator DodgeRoutine()
        {
            nextDodgeAt = Time.time + dodgeCooldown;
            health.BeginDodgeWindow(0.58f);
            animations?.PlayDodge();

            Vector3 direction = transform.forward;
            if (Keyboard.current != null && (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed))
                direction = -transform.right;
            else if (Keyboard.current != null && (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed))
                direction = transform.right;

            if (body != null)
                body.Move(direction.normalized * dodgeDistance);
            else
                transform.position += direction.normalized * dodgeDistance;

            yield return null;
        }

        private IEnumerator AttackRoutine()
        {
            if (lion == null || mission == null || !mission.CanPlayerAttack)
                yield break;

            nextAttackAt = Time.time + 0.65f;
            if (movement != null)
                movement.SetMovementLocked(true);
            animations?.PlayAttack();

            yield return new WaitForSeconds(0.30f);
            bool hit = false;
            if (lion != null && lion.State == LionCombatAI.LionState.Recover)
            {
                Vector3 toLion = lion.transform.position - transform.position;
                toLion.y = 0f;
                if (toLion.magnitude <= attackReach && Vector3.Dot(transform.forward, toLion.normalized) >= -0.1f)
                    hit = lion.Health.ApplyDamage(attackDamage) > 0f;
            }

            if (hit)
                mission.RegisterCounterAttack();

            yield return new WaitForSeconds(0.27f);
            if (movement != null && HistoricalTimelineManager.Instance != null &&
                !HistoricalTimelineManager.Instance.IsTransitioning && !health.IsDefeated)
                movement.SetMovementLocked(false);
        }
    }
}
