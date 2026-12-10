using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using ElJem;
using ElJem.Characters.Data;
using ElJem.Characters.NPC;
using ElJem.Characters.Player;
using ElJem.Characters.Timeline;

namespace ElJem.Characters.Combat
{
    /// <summary>Owns the one playable historical event and its restart/return lifecycle.</summary>
    public sealed class CombatMissionManager : MonoBehaviour
    {
        private enum MissionState { Inactive, Playing, Victory, Defeat }

        private HistoricalTimelineManager timeline;
        private ThirdPersonCharacterController player;
        private CombatantHealth playerHealth;
        private CombatAnimationPlayer playerAnimations;
        private GladiatorCombatController controls;
        private LionCombatAI lion;
        private ElJemSite romanSite;
        private Vector3 playerStartPosition;
        private Quaternion playerStartRotation;
        private Vector3 lionStartPosition;
        private Quaternion lionStartRotation;
        private MissionState state;
        private int stage;
        private float finishAt;
        private string feedback;
        private float feedbackUntil;

        public bool CanPlayerAttack => state == MissionState.Playing && stage >= 2 && lion != null && lion.State == LionCombatAI.LionState.Recover;

        private void Start()
        {
            timeline = HistoricalTimelineManager.Instance;
            if (timeline == null)
            {
                enabled = false;
                return;
            }
            timeline.OnFlashbackStarted += HandleFlashbackStarted;
            timeline.OnFlashbackEnded += HandleFlashbackEnded;
        }

        private void OnDestroy()
        {
            if (timeline != null)
            {
                timeline.OnFlashbackStarted -= HandleFlashbackStarted;
                timeline.OnFlashbackEnded -= HandleFlashbackEnded;
            }
            if (playerHealth != null)
            {
                playerHealth.Defeated -= HandlePlayerDefeated;
                playerHealth.Damaged -= HandlePlayerDamaged;
            }
            if (lion != null)
                lion.AttackResolved -= HandleLionAttackResolved;
        }

        private void HandleFlashbackStarted(HistoricalObjectData data)
        {
            if (data == null || !data.triggersFlashback)
                return;

            player = FindFirstObjectByType<ThirdPersonCharacterController>();
            if (player == null)
            {
                Debug.LogError("The gladiator flashback requires the existing third-person player.");
                return;
            }

            romanSite = ElJemArchitectureBootstrap.Instance != null
                ? ElJemArchitectureBootstrap.Instance.EnsureSiteLoaded(HistoricalPeriod.Roman238AD)
                : null;
            if (romanSite == null)
            {
                Debug.LogError("The gladiator flashback could not load the Roman arena.");
                return;
            }
            romanSite.gameObject.SetActive(true);
            romanSite.Prepare();
            WalkDestination arena = FindArena(romanSite);
            if (arena == null)
            {
                Debug.LogError("The Roman site has no Arena walk destination.");
                return;
            }

            Vector3 forward = Horizontal(arena.facing);
            playerStartPosition = arena.floor - forward * 3.2f + Vector3.up * 0.08f;
            playerStartRotation = Quaternion.LookRotation(forward, Vector3.up);
            player.TeleportTo(playerStartPosition, playerStartRotation);
            player.SetCameraRelativeMovement(true);

            playerHealth = player.GetComponent<CombatantHealth>();
            if (playerHealth == null)
                playerHealth = player.gameObject.AddComponent<CombatantHealth>();
            playerHealth.Initialize(100f);
            playerHealth.Defeated += HandlePlayerDefeated;
            playerHealth.Damaged += HandlePlayerDamaged;

            playerAnimations = player.GetComponent<CombatAnimationPlayer>();
            if (playerAnimations == null)
                playerAnimations = player.gameObject.AddComponent<CombatAnimationPlayer>();
            Animator animator = FindRomanAnimator(player);
            playerAnimations.Bind(animator, Resources.Load<CombatAnimationSet>("ElJemCombatAnimations"));

            playerStartPosition = player.transform.position;
            playerStartRotation = player.transform.rotation;
            lionStartPosition = arena.floor + forward * 8f + Vector3.up * 0.05f;
            lionStartRotation = Quaternion.LookRotation(-forward, Vector3.up);
            GameObject lionObject = LionAssetFactory.Create(romanSite.transform, lionStartPosition, lionStartRotation);
            if (lionObject == null)
                return;
            lion = lionObject.GetComponent<LionCombatAI>();
            lion.Configure(player.transform, playerHealth);
            lion.AttackResolved += HandleLionAttackResolved;

            controls = player.GetComponent<GladiatorCombatController>();
            if (controls == null)
                controls = player.gameObject.AddComponent<GladiatorCombatController>();
            controls.Configure(player, playerHealth, lion, this, playerAnimations);
            state = MissionState.Playing;
            stage = 1;
            feedback = "Dodge with Left Shift. Hold right mouse to block.";
            feedbackUntil = Time.time + 6f;
            playerHealth.Defeated -= HandlePlayerDefeated;
            playerHealth.Damaged -= HandlePlayerDamaged;
            playerHealth.Defeated += HandlePlayerDefeated;
            playerHealth.Damaged += HandlePlayerDamaged;
        }

        private void HandleFlashbackEnded()
        {
            if (controls != null)
                controls.SetCombatActive(false);
            if (player != null)
            {
                player.SetMovementLocked(false);
                player.SetCameraRelativeMovement(false);
            }
            if (lion != null)
                lion.gameObject.SetActive(false);
            state = MissionState.Inactive;
        }

        private void HandleLionAttackResolved()
        {
            if (state != MissionState.Playing)
                return;
            if (stage == 1)
            {
                stage = 2;
                feedback = "The lion is recovering. Attack during its opening.";
                feedbackUntil = Time.time + 4f;
            }
        }

        public void RegisterCounterAttack()
        {
            if (state != MissionState.Playing)
                return;
            if (stage == 2)
            {
                stage = 3;
                lion.SetPressure(0.55f);
                feedback = "Good hit. Keep your distance and finish the fight.";
                feedbackUntil = Time.time + 4f;
            }
        }

        private void HandlePlayerDamaged(float amount)
        {
            if (playerAnimations != null)
                playerAnimations.PlayHit();
        }

        private void HandlePlayerDefeated()
        {
            if (state != MissionState.Playing)
                return;
            state = MissionState.Defeat;
            if (controls != null)
                controls.SetCombatActive(false);
            if (player != null)
                player.SetMovementLocked(true);
            feedback = "The gladiator has fallen.";
        }

        private void HandleLionDefeated()
        {
            if (state != MissionState.Playing)
                return;
            state = MissionState.Victory;
            if (controls != null)
                controls.SetCombatActive(false);
            if (player != null)
                player.SetMovementLocked(true);
            playerAnimations?.PlayVictory();
            TriggerCrowdReaction();
            feedback = "Victory in the arena.";
            finishAt = Time.time + 3.5f;
            DiscoveryManager.EnsureExists().MarkCompleted(timeline != null ? timeline.ActiveArtifact : null);
        }

        private void Update()
        {
            if (state == MissionState.Playing && lion != null && lion.Health != null && lion.Health.IsDefeated)
                HandleLionDefeated();
            if (state == MissionState.Victory && Time.time >= finishAt && timeline != null && timeline.IsFlashbackActive && !timeline.IsTransitioning)
                timeline.EndFlashback();
            if (state == MissionState.Defeat && Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
                RestartMission();
        }

        private void RestartMission()
        {
            if (state != MissionState.Defeat || player == null || lion == null)
                return;
            player.TeleportTo(playerStartPosition, playerStartRotation);
            playerHealth.Restore();
            lion.ResetCombat(lionStartPosition, lionStartRotation);
            lion.Configure(player.transform, playerHealth);
            stage = 1;
            state = MissionState.Playing;
            controls.SetCombatActive(true);
            player.SetMovementLocked(false);
            feedback = "Dodge with Left Shift. Hold right mouse to block.";
            feedbackUntil = Time.time + 5f;
        }

        private void OnGUI()
        {
            if (state == MissionState.Inactive)
                return;

            const int width = 390;
            const int height = 142;
            float x = 24f;
            float y = Screen.height - height - 24f;
            GUI.color = new Color(0.08f, 0.055f, 0.035f, 0.88f);
            GUI.Box(new Rect(x, y, width, height), GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(new Rect(x + 16, y + 12, width - 32, 24), "THYSDRUS  |  ARENA TRIAL");
            if (state == MissionState.Playing)
            {
                string objective = stage == 1 ? "Survive the first attack." : stage == 2 ? "Wait for an opening." : "Defeat the lion.";
                GUI.Label(new Rect(x + 16, y + 42, width - 32, 22), objective);
                GUI.Label(new Rect(x + 16, y + 68, width - 32, 20), HealthBar("GLADIATOR", playerHealth));
                GUI.Label(new Rect(x + 16, y + 92, width - 32, 20), HealthBar("LION", lion != null ? lion.Health : null));
                if (Time.time < feedbackUntil)
                    GUI.Label(new Rect(x + 16, y + 116, width - 32, 20), feedback);
            }
            else if (state == MissionState.Defeat)
            {
                GUI.Label(new Rect(x + 16, y + 48, width - 32, 22), "Press Enter to restart the trial.");
            }
            else
            {
                GUI.Label(new Rect(x + 16, y + 50, width - 32, 25), feedback);
            }
        }

        private static string HealthBar(string label, CombatantHealth health)
        {
            if (health == null)
                return label + "  --";
            int filled = Mathf.RoundToInt(12f * health.CurrentHealth / health.MaximumHealth);
            return label + "  [" + new string('#', filled) + new string('-', 12 - filled) + "]  " + Mathf.CeilToInt(health.CurrentHealth);
        }

        private static WalkDestination FindArena(ElJemSite site)
        {
            foreach (WalkDestination destination in site.destinations)
                if (destination.name == "Arena")
                    return destination;
            return null;
        }

        private static Vector3 Horizontal(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
        }

        private static Animator FindRomanAnimator(ThirdPersonCharacterController controller)
        {
            PlayerAppearanceController appearance = controller.GetComponent<PlayerAppearanceController>();
            return appearance != null ? appearance.ActiveAnimator : controller.GetComponentInChildren<Animator>();
        }

        private static void TriggerCrowdReaction()
        {
            foreach (NPCBehaviorController npc in FindObjectsByType<NPCBehaviorController>(FindObjectsSortMode.None))
                npc.PlayAnimationTrigger("Wave");
        }
    }
}




