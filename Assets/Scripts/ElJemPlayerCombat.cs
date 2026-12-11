using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using ElJem.Characters.Player;
using ElJem.Characters.Timeline;

namespace ElJem
{
    public sealed class ElJemPlayerCombat : MonoBehaviour
    {
        [SerializeField] private float attackRange = 2.9f;
        [SerializeField] private float attackAngle = 105f;
        [SerializeField] private float attackDamage = 42f;
        [SerializeField] private float attackCooldown = 0.30f;
        [SerializeField] private float dodgeCooldown = 0.60f;
        [SerializeField] private float dodgeDistance = 4.0f;
        [SerializeField] private float dodgeDuration = 0.27f;

        private ThirdPersonCharacterController characterController;
        private ThirdPersonCameraRig cameraRig;
        private PlayerAppearanceController appearanceController;
        private ElJemCombatant combatant;

        private float nextAttackTime;
        private float nextDodgeTime;
        private bool isHitStopping;
        private float hitStopUntil;
        private GameObject gladiusProp;
        private GameObject shieldProp;

        private readonly Collider[] hitBuffer = new Collider[24];

        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int BlockHash = Animator.StringToHash("Block");
        private static readonly int DodgeHash = Animator.StringToHash("Dodge");
        private static readonly int HitHash = Animator.StringToHash("Hit");
        private static readonly int DieHash = Animator.StringToHash("Die");
        private static readonly int ReviveHash = Animator.StringToHash("Revive");

        public bool CombatEnabled { get; set; } = true;
        public bool WeaponsAllowed { get; set; } = true;
        public float DodgeCooldownProgress => Mathf.Clamp01(1f - Mathf.Max(0f, nextDodgeTime - Time.time) / dodgeCooldown);
        public System.Action<int, Vector3> OnHitLanded;
        public System.Action OnDodged;

        public void Initialize(ThirdPersonCameraRig rig)
        {
            cameraRig = rig;
            AttachSwordIfNeeded();
        }

        private void Awake()
        {
            characterController = GetComponent<ThirdPersonCharacterController>();
            appearanceController = GetComponent<PlayerAppearanceController>();
            combatant = GetComponent<ElJemCombatant>();

            if (appearanceController != null)
                appearanceController.OnAppearanceChanged += HandleAppearanceChanged;

            if (combatant != null)
            {
                combatant.OnDamaged += HandleDamaged;
                combatant.OnBlocked += HandleBlocked;
                combatant.OnDied += HandleDied;
            }
        }

        private void Start()
        {
            AttachSwordIfNeeded();
        }

        private void Update()
        {
            if (isHitStopping && Time.unscaledTime >= hitStopUntil)
                isHitStopping = false;

            if (!CombatEnabled || Time.timeScale <= 0.01f)
            {
                SetBlocking(false);
                return;
            }

            if (characterController != null && characterController.IsMovementLocked)
            {
                SetBlocking(false);
                return;
            }

            if (combatant != null && combatant.IsDead)
            {
                SetBlocking(false);
                return;
            }

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            bool blockHeld = (mouse != null && mouse.rightButton.isPressed)
                          || (kb != null && kb.qKey.isPressed);
            SetBlocking(blockHeld);

            bool heavyAttackPressed = blockHeld &&
                ((mouse != null && mouse.leftButton.wasPressedThisFrame) || (kb != null && kb.fKey.wasPressedThisFrame));
            if (heavyAttackPressed && Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + attackCooldown * 1.35f;
                StartCoroutine(PerformAttackRoutine(true));
                return;
            }

            if ((kb != null && (kb.spaceKey.wasPressedThisFrame || kb.vKey.wasPressedThisFrame))
                && Time.time >= nextDodgeTime)
            {
                PerformDodge();
                return;
            }

            bool attackPressed = (mouse != null && mouse.leftButton.wasPressedThisFrame)
                              || (kb != null && kb.fKey.wasPressedThisFrame);

            if (attackPressed && !blockHeld && Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + attackCooldown;
                StartCoroutine(PerformAttackRoutine(false));
            }
        }

        private void SetBlocking(bool blocking)
        {
            if (combatant != null)
                combatant.SetBlocking(blocking);
            if (characterController != null)
                characterController.SetBlockingMovement(blocking);
            Animator anim = appearanceController != null ? appearanceController.ActiveAnimator : null;
            if (anim != null)
                anim.SetBool(BlockHash, blocking);
        }

        private void PerformDodge()
        {
            nextDodgeTime = Time.time + dodgeCooldown;
            SetBlocking(false);

            Animator anim = appearanceController != null ? appearanceController.ActiveAnimator : null;
            if (anim != null)
                anim.SetTrigger(DodgeHash);

            ElJemAudioManager.Instance?.PlayDodge();
            OnDodged?.Invoke();

            Vector3 dir = characterController != null
                ? characterController.GetDesiredMoveDirection()
                : transform.forward;

            if (characterController != null)
                characterController.TriggerDodgeDash(dir, dodgeDistance, dodgeDuration);

            StartCoroutine(InvulnerabilityWindow(dodgeDuration + 0.08f));
        }

        private IEnumerator InvulnerabilityWindow(float seconds)
        {
            if (combatant != null)
                combatant.SetInvulnerable(true);
            yield return new WaitForSeconds(seconds);
            if (combatant != null)
                combatant.SetInvulnerable(false);
        }

        private IEnumerator PerformAttackRoutine(bool heavyAttack)
        {
            Animator anim = appearanceController != null ? appearanceController.ActiveAnimator : null;
            if (anim != null)
                anim.SetTrigger(AttackHash);

            ElJemAudioManager.Instance?.PlaySwordSwing();

            // Face camera forward slightly on swing for crisp responsiveness.
            if (cameraRig != null)
            {
                Vector3 camForward = Quaternion.Euler(0f, cameraRig.Yaw, 0f) * Vector3.forward;
                if (camForward.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(camForward), 0.7f);
            }

            // Active hit frame slightly after windup start.
            yield return new WaitForSeconds(heavyAttack ? 0.16f : 0.035f);
            if (combatant != null && combatant.IsDead)
                yield break;

            int hitCount = ExecuteMeleeHitCheck(heavyAttack ? attackDamage * 1.8f : attackDamage, heavyAttack ? attackAngle * 0.8f : attackAngle);
            if (hitCount > 0)
            {
                ElJemAudioManager.Instance?.PlaySwordHit();
                cameraRig?.TriggerShake(0.11f, 0.14f);
                if (!isHitStopping)
                    StartCoroutine(HitStopRoutine(0.035f));
            }
        }

        private int ExecuteMeleeHitCheck(float damage, float angleLimit)
        {
            Vector3 center = transform.position + transform.forward * 1.15f + Vector3.up * 1.0f;
            int count = Physics.OverlapSphereNonAlloc(center, attackRange, hitBuffer, ~0, QueryTriggerInteraction.Collide);

            int hitTargets = 0;
            for (int i = 0; i < count; i++)
            {
                Collider col = hitBuffer[i];
                if (col == null || col.transform.IsChildOf(transform))
                    continue;

                ElJemCombatant target = col.GetComponentInParent<ElJemCombatant>();
                if (target == null || target.Team != CombatTeam.Enemy || target.IsDead)
                    continue;

                Vector3 toEnemy = target.transform.position - transform.position;
                toEnemy.y = 0f;
                if (toEnemy.sqrMagnitude > 0.001f)
                {
                    float angle = Vector3.Angle(transform.forward, toEnemy.normalized);
                    if (angle > angleLimit)
                        continue;
                }

                float dmg = damage + Random.Range(-3f, 5f);
                int rounded = Mathf.RoundToInt(dmg);
                target.ApplyDamage(rounded);
                OnHitLanded?.Invoke(rounded, target.transform.position + Vector3.up * 1.4f);
                hitTargets++;
            }

            return hitTargets;
        }

        private IEnumerator HitStopRoutine(float duration)
        {
            isHitStopping = true;
            hitStopUntil = Time.unscaledTime + duration;
            float prevScale = Time.timeScale;
            if (prevScale > 0.1f)
                Time.timeScale = 0.24f;
            yield return new WaitForSecondsRealtime(duration);
            if (Time.timeScale > 0f && Time.timeScale <= 0.25f)
                Time.timeScale = 1f;
            isHitStopping = false;
        }

        private void HandleDamaged(ElJemCombatant _, float __)
        {
            Animator anim = appearanceController != null ? appearanceController.ActiveAnimator : null;
            if (anim != null)
                anim.SetTrigger(HitHash);
            ElJemAudioManager.Instance?.PlayPlayerHurt();
            cameraRig?.TriggerShake(0.16f, 0.18f);
        }

        private void HandleBlocked(ElJemCombatant _, float __)
        {
            ElJemAudioManager.Instance?.PlayShieldBlock();
            cameraRig?.TriggerShake(0.08f, 0.10f);
        }

        private void HandleDied(ElJemCombatant _)
        {
            Animator anim = appearanceController != null ? appearanceController.ActiveAnimator : null;
            if (anim != null)
                anim.SetTrigger(DieHash);
        }

        public void Revive()
        {
            if (combatant != null)
                combatant.Configure(CombatTeam.Player, combatant.MaxHealth);
            Animator anim = appearanceController != null ? appearanceController.ActiveAnimator : null;
            if (anim != null)
                anim.SetTrigger(ReviveHash);
        }

        private void HandleAppearanceChanged(HistoricalPeriod period, Animator _)
        {
            AttachSwordIfNeeded();
        }

        public void DetachWeapons()
        {
            if (gladiusProp != null)
            {
                Destroy(gladiusProp);
                gladiusProp = null;
            }
            if (shieldProp != null)
            {
                Destroy(shieldProp);
                shieldProp = null;
            }
        }

        public void AttachSwordIfNeeded()
        {
            DetachWeapons();

            if (!WeaponsAllowed)
                return;

            if (appearanceController != null && appearanceController.ActivePeriod == HistoricalPeriod.Modern2026)
                return;

            Animator anim = appearanceController != null ? appearanceController.ActiveAnimator : GetComponentInChildren<Animator>();
            if (anim == null || !anim.isHuman)
                return;

            Transform rightHand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            if (rightHand != null)
                gladiusProp = CreateGladiusMesh(rightHand);

            Transform leftForeArm = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm) ?? anim.GetBoneTransform(HumanBodyBones.LeftHand);
            if (leftForeArm != null)
                shieldProp = CreateGladiatorShieldMesh(leftForeArm);
        }

        private static GameObject CreateGladiatorShieldMesh(Transform forearm)
        {
            var root = new GameObject("Player_GladiatorShield");
            root.transform.SetParent(forearm, false);
            root.transform.localPosition = new Vector3(-0.08f, 0.14f, 0.04f);
            root.transform.localRotation = Quaternion.Euler(0f, 0f, 88f);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var rimMat = new Material(urpLit);
            SetMatColor(rimMat, new Color(0.76f, 0.54f, 0.22f), 0.78f, 0.55f);
            var woodMat = new Material(urpLit);
            SetMatColor(woodMat, new Color(0.55f, 0.16f, 0.12f), 0.15f, 0.25f);

            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "ShieldBody";
            Destroy(disc.GetComponent<Collider>());
            disc.transform.SetParent(root.transform, false);
            disc.transform.localScale = new Vector3(0.64f, 0.028f, 0.64f);
            disc.GetComponent<Renderer>().sharedMaterial = woodMat;

            var boss = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            boss.name = "ShieldBoss";
            Destroy(boss.GetComponent<Collider>());
            boss.transform.SetParent(root.transform, false);
            boss.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            boss.transform.localScale = new Vector3(0.20f, 0.10f, 0.20f);
            boss.GetComponent<Renderer>().sharedMaterial = rimMat;

            return root;
        }

        private static GameObject CreateGladiusMesh(Transform hand)
        {
            var root = new GameObject("Player_Gladius");
            root.transform.SetParent(hand, false);
            root.transform.localPosition = new Vector3(0.01f, 0.07f, 0.03f);
            root.transform.localRotation = Quaternion.Euler(82f, 0f, 0f);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            var bladeMat = new Material(urpLit);
            SetMatColor(bladeMat, new Color(0.78f, 0.79f, 0.82f), 0.85f, 0.65f);

            var bronzeMat = new Material(urpLit);
            SetMatColor(bronzeMat, new Color(0.76f, 0.52f, 0.22f), 0.7f, 0.55f);

            var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "Blade";
            Destroy(blade.GetComponent<Collider>());
            blade.transform.SetParent(root.transform, false);
            blade.transform.localPosition = new Vector3(0f, 0.33f, 0f);
            blade.transform.localScale = new Vector3(0.05f, 0.58f, 0.014f);
            blade.GetComponent<Renderer>().sharedMaterial = bladeMat;

            var guard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            guard.name = "Guard";
            Destroy(guard.GetComponent<Collider>());
            guard.transform.SetParent(root.transform, false);
            guard.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            guard.transform.localScale = new Vector3(0.13f, 0.03f, 0.045f);
            guard.GetComponent<Renderer>().sharedMaterial = bronzeMat;

            var grip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            grip.name = "Grip";
            Destroy(grip.GetComponent<Collider>());
            grip.transform.SetParent(root.transform, false);
            grip.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            grip.transform.localScale = new Vector3(0.028f, 0.08f, 0.028f);
            grip.GetComponent<Renderer>().sharedMaterial = bronzeMat;

            return root;
        }

        private static void SetMatColor(Material mat, Color color, float metallic, float smoothness)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        }

        private void OnDestroy()
        {
            if (appearanceController != null)
                appearanceController.OnAppearanceChanged -= HandleAppearanceChanged;
            if (combatant != null)
            {
                combatant.OnDamaged -= HandleDamaged;
                combatant.OnBlocked -= HandleBlocked;
                combatant.OnDied -= HandleDied;
            }
        }
    }
}
