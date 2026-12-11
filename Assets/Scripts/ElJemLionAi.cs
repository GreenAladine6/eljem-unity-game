using System.Collections;
using UnityEngine;
using ElJem.Audio;

namespace ElJem
{
    /// <summary>
    /// Quadruped AI & procedural skeletal animation for the Numidian Lion boss in Roman_ElJem.
    /// Integrates with ElJemCombatant, ElJemEnemyHealthBar, and ElJemHitFeedback.
    /// </summary>
    public sealed class ElJemLionAi : MonoBehaviour
    {
        private enum LionState
        {
            IntroRoar,
            Stalk,
            WindupPounce,
            Pounce,
            BiteAttack,
            Recover,
            Stagger,
            Dead
        }

        [SerializeField] private float stalkSpeed = 4.2f;
        [SerializeField] private float pounceSpeed = 11.5f;
        [SerializeField] private float pounceTriggerRange = 7.5f;
        [SerializeField] private float biteRange = 2.45f;
        [SerializeField] private float pounceDamage = 22f;
        [SerializeField] private float biteDamage = 15f;
        [SerializeField] private float attackCooldown = 1.75f;

        private Transform player;
        private ElJemCombatant playerCombatant;
        private ElJemCombatant selfCombatant;
        private CharacterController controller;

        private Transform bodyPivot;
        private Transform headPivot;
        private Transform jawPivot;
        private Transform tailPivot;
        private Transform frontLeftLeg;
        private Transform frontRightLeg;
        private Transform backLeftLeg;
        private Transform backRightLeg;

        private LionState state = LionState.IntroRoar;
        private float stateTimer;
        private float nextAttackTime;
        private float verticalVelocity;
        private float gaitPhase;
        private float roarJawOpen;
        private int strafeSign = 1;
        private Vector3 pounceDir;
        private bool pounceHitDealt;
        private bool cinematicMode;

        public void Initialize(Transform playerTarget, ElJemCombatant playerStats, bool nonPlayableCinematic = false)
        {
            player = playerTarget;
            playerCombatant = playerStats;
            cinematicMode = nonPlayableCinematic;

            selfCombatant = GetComponent<ElJemCombatant>();
            controller = GetComponent<CharacterController>();
            if (controller == null)
            {
                controller = gameObject.AddComponent<CharacterController>();
                controller.height = 1.25f;
                controller.radius = 0.65f;
                controller.center = new Vector3(0f, 0.72f, 0f);
                controller.slopeLimit = 45f;
                controller.stepOffset = 0.3f;
                controller.skinWidth = 0.04f;
            }

            BindRigPivots();
            strafeSign = Random.value > 0.5f ? 1 : -1;

            if (selfCombatant != null)
            {
                selfCombatant.OnDamaged += HandleDamaged;
                selfCombatant.OnDied += HandleDeath;
            }

            SnapToGround();

            state = LionState.IntroRoar;
            stateTimer = 1.4f;
            nextAttackTime = Time.time + 1.6f;

            if (!cinematicMode)
                ElJemAudioManager.Instance?.PlayLionRoar();
        }

        private void BindRigPivots()
        {
            bodyPivot = transform.Find("BodyPivot");
            if (bodyPivot != null)
            {
                headPivot = bodyPivot.Find("HeadPivot");
                if (headPivot != null)
                    jawPivot = headPivot.Find("JawPivot");
                tailPivot = bodyPivot.Find("TailPivot");
                frontLeftLeg = bodyPivot.Find("FrontLeftLegPivot");
                frontRightLeg = bodyPivot.Find("FrontRightLegPivot");
                backLeftLeg = bodyPivot.Find("BackLeftLegPivot");
                backRightLeg = bodyPivot.Find("BackRightLegPivot");
            }
        }

        private void SnapToGround()
        {
            if (Physics.Raycast(transform.position + Vector3.up * 2.5f, Vector3.down, out RaycastHit hit, 10f, 1, QueryTriggerInteraction.Ignore))
            {
                if (controller != null) controller.enabled = false;
                transform.position = hit.point;
                if (controller != null) controller.enabled = true;
            }
        }

        private void Update()
        {
            if (state == LionState.Dead || (selfCombatant != null && selfCombatant.IsDead))
            {
                ApplyGravity(Vector3.zero, 0f);
                AnimateDead();
                return;
            }

            if (cinematicMode)
            {
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    stateTimer = 2.4f;
                    roarJawOpen = 1f;
                }
                ApplyGravity(transform.forward, 1.4f);
                AnimateQuadruped(1.4f, roarJawOpen > 0.1f);
                roarJawOpen = Mathf.MoveTowards(roarJawOpen, 0f, Time.deltaTime * 0.8f);
                return;
            }

            if (player == null || playerCombatant == null || playerCombatant.IsDead)
            {
                ApplyGravity(Vector3.zero, 0f);
                AnimateQuadruped(0f, false);
                return;
            }

            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            Vector3 dir = dist > 0.01f ? toPlayer / dist : transform.forward;

            stateTimer -= Time.deltaTime;

            switch (state)
            {
                case LionState.IntroRoar:
                    FaceDirection(dir, 6f);
                    ApplyGravity(Vector3.zero, 0f);
                    AnimateQuadruped(0f, true, crouchWeight: -0.25f);
                    if (stateTimer <= 0f)
                        state = LionState.Stalk;
                    break;

                case LionState.Stagger:
                    FaceDirection(dir, 5f);
                    ApplyGravity(-dir, 1.4f);
                    AnimateQuadruped(0.5f, false, crouchWeight: -0.15f);
                    if (stateTimer <= 0f)
                        state = LionState.Stalk;
                    break;

                case LionState.Stalk:
                    FaceDirection(dir, 8f);
                    if (dist <= biteRange && Time.time >= nextAttackTime)
                    {
                        state = LionState.BiteAttack;
                        stateTimer = 0.55f;
                        pounceHitDealt = false;
                        nextAttackTime = Time.time + attackCooldown;
                        ElJemAudioManager.Instance?.PlayLionRoar();
                    }
                    else if (dist <= pounceTriggerRange && dist > biteRange + 0.8f && Time.time >= nextAttackTime)
                    {
                        state = LionState.WindupPounce;
                        stateTimer = 0.65f;
                        pounceDir = dir;
                        ElJemAudioManager.Instance?.PlayLionRoar();
                        CrowdAudioController.Instance?.TriggerLionAttackReaction();
                    }
                    else if (dist > biteRange * 0.9f)
                    {
                        // Circle slightly as it closes in
                        Vector3 tangent = Vector3.Cross(Vector3.up, dir) * strafeSign;
                        Vector3 move = (dir * 0.85f + tangent * 0.35f).normalized;
                        ApplyGravity(move, stalkSpeed);
                        AnimateQuadruped(stalkSpeed, false);
                    }
                    else
                    {
                        Vector3 tangent = Vector3.Cross(Vector3.up, dir) * strafeSign;
                        ApplyGravity(tangent, stalkSpeed * 0.45f);
                        AnimateQuadruped(stalkSpeed * 0.45f, false);
                    }
                    break;

                case LionState.WindupPounce:
                    FaceDirection(dir, 10f);
                    pounceDir = dir;
                    ApplyGravity(Vector3.zero, 0f);
                    AnimateQuadruped(0f, true, crouchWeight: 1f);
                    if (stateTimer <= 0f)
                    {
                        state = LionState.Pounce;
                        stateTimer = 0.42f;
                        pounceHitDealt = false;
                        nextAttackTime = Time.time + attackCooldown;
                    }
                    break;

                case LionState.Pounce:
                    FaceDirection(pounceDir, 12f);
                    ApplyGravity(pounceDir, pounceSpeed);
                    AnimateQuadruped(pounceSpeed, true, crouchWeight: -0.45f);
                    if (!pounceHitDealt && dist <= biteRange + 0.35f)
                    {
                        pounceHitDealt = true;
                        playerCombatant.ApplyDamage(pounceDamage);
                    }
                    if (stateTimer <= 0f)
                    {
                        state = LionState.Recover;
                        stateTimer = 0.55f;
                        strafeSign = -strafeSign;
                    }
                    break;

                case LionState.BiteAttack:
                    FaceDirection(dir, 12f);
                    ApplyGravity(dir, 2.2f);
                    AnimateQuadruped(2.2f, true, crouchWeight: -0.2f);
                    if (!pounceHitDealt && stateTimer <= 0.28f)
                    {
                        pounceHitDealt = true;
                        if (dist <= biteRange + 0.55f)
                            playerCombatant.ApplyDamage(biteDamage);
                    }
                    if (stateTimer <= 0f)
                    {
                        state = LionState.Recover;
                        stateTimer = 0.45f;
                    }
                    break;

                case LionState.Recover:
                    FaceDirection(dir, 6f);
                    Vector3 backSide = Vector3.Cross(Vector3.up, dir) * strafeSign * 0.6f;
                    ApplyGravity(backSide, 1.5f);
                    AnimateQuadruped(1.5f, false);
                    if (stateTimer <= 0f)
                        state = LionState.Stalk;
                    break;
            }
        }

        private void FaceDirection(Vector3 dir, float rate)
        {
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * rate);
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

        private void AnimateQuadruped(float speed, bool roaring, float crouchWeight = 0f)
        {
            if (bodyPivot == null)
                return;

            bool moving = speed > 0.25f;
            if (moving)
                gaitPhase += Time.deltaTime * Mathf.Clamp(speed * 2.2f, 4f, 14f);

            float legSwing = moving ? Mathf.Sin(gaitPhase) * Mathf.Lerp(16f, 38f, Mathf.Clamp01(speed / pounceSpeed)) : 0f;
            float legOpp = -legSwing;

            if (frontLeftLeg != null) frontLeftLeg.localRotation = Quaternion.Euler(legSwing, 0f, 0f);
            if (backRightLeg != null) backRightLeg.localRotation = Quaternion.Euler(legSwing * 0.9f, 0f, 0f);
            if (frontRightLeg != null) frontRightLeg.localRotation = Quaternion.Euler(legOpp, 0f, 0f);
            if (backLeftLeg != null) backLeftLeg.localRotation = Quaternion.Euler(legOpp * 0.9f, 0f, 0f);

            float bob = moving ? Mathf.Abs(Mathf.Cos(gaitPhase)) * 0.07f : Mathf.Sin(Time.time * 2.4f) * 0.015f;
            float crouchOffset = crouchWeight * -0.18f;
            bodyPivot.localPosition = Vector3.Lerp(bodyPivot.localPosition, new Vector3(0f, 0.72f + bob + crouchOffset, 0f), Time.deltaTime * 10f);
            float targetPitch = crouchWeight * 16f + (moving ? Mathf.Sin(gaitPhase) * 4f : 0f);
            bodyPivot.localRotation = Quaternion.Slerp(bodyPivot.localRotation, Quaternion.Euler(targetPitch, 0f, 0f), Time.deltaTime * 10f);

            if (headPivot != null)
            {
                float headPitch = roaring ? -16f : (crouchWeight > 0.2f ? -12f : Mathf.Sin(Time.time * 2f) * 3f);
                headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation, Quaternion.Euler(headPitch, 0f, 0f), Time.deltaTime * 10f);
            }

            if (jawPivot != null)
            {
                float jawAngle = roaring ? 34f : 3f;
                jawPivot.localRotation = Quaternion.Slerp(jawPivot.localRotation, Quaternion.Euler(jawAngle, 0f, 0f), Time.deltaTime * 14f);
            }

            if (tailPivot != null)
            {
                float tailYaw = Mathf.Sin(Time.time * (moving ? 7f : 3.2f)) * 22f;
                tailPivot.localRotation = Quaternion.Euler(-22f, tailYaw, 0f);
            }
        }

        private void AnimateDead()
        {
            if (bodyPivot == null) return;
            bodyPivot.localPosition = Vector3.Lerp(bodyPivot.localPosition, new Vector3(0f, 0.30f, 0f), Time.deltaTime * 6f);
            bodyPivot.localRotation = Quaternion.Slerp(bodyPivot.localRotation, Quaternion.Euler(0f, 0f, 84f), Time.deltaTime * 6f);
            if (jawPivot != null)
                jawPivot.localRotation = Quaternion.Slerp(jawPivot.localRotation, Quaternion.Euler(14f, 0f, 0f), Time.deltaTime * 6f);
        }

        private void HandleDamaged(ElJemCombatant _, float __)
        {
            if (state == LionState.Dead) return;
            if (state != LionState.Pounce)
            {
                state = LionState.Stagger;
                stateTimer = 0.24f;
            }
        }

        private void HandleDeath(ElJemCombatant _)
        {
            state = LionState.Dead;
            StopAllCoroutines();
            if (controller != null)
                controller.enabled = false;
            foreach (var col in GetComponentsInChildren<Collider>())
                col.enabled = false;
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
