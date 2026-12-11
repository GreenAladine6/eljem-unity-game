using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ElJem.Audio;
using ElJem.Characters.Data;
using ElJem.Characters.Dialogue;
using ElJem.Characters.Interaction;
using ElJem.Characters.NPC;
using ElJem.Characters.Player;
using ElJem.Characters.Timeline;
using ElJem.Crowd;
using ElJem.Discovery;

namespace ElJem
{
    public sealed class ElJemGameFlow : MonoBehaviour
    {
        public enum FlowStage
        {
            Title,
            ArenaCombat,
            FreeExplore,
            FlashbackCinematic,
            Paused,
            Victory,
            Defeat
        }

        private FlowStage stage = FlowStage.Title;
        private FlowStage stageBeforePause = FlowStage.FreeExplore;

        private ThirdPersonCharacterController playerController;
        private ThirdPersonCameraRig cameraRig;
        private ElJemSite romanSite;
        private ElJemSite presentSite;
        private ElJemSite activeSite;
        private ElJemGameplayHud hud;
        private ElJemVisualEnhancer visuals;
        private ElJemCombatant playerCombatant;
        private ElJemPlayerCombat playerCombat;
        private ElJemCharacterCatalog catalog;

        private int score;
        private int kills;
        private float runTimer;
        private bool isComparisonScene;
        private bool arenaTransitionTriggered;

        private readonly List<ElJemCombatant> activeEnemies = new List<ElJemCombatant>();
        private readonly List<GameObject> spawnedCast = new List<GameObject>();
        private readonly List<GameObject> spawnedProps = new List<GameObject>();

        private GameObject caveaElderObject;
        private GameObject arenaBeaconObject;
        private GameObject elderMarkerRing;
        private ElJemDiscoveryManager discoveryManager;
        private AncientExplorationManager ancientManager;
        private ElJemFootsteps playerFootsteps;
        private GameObject activeLionObject;
        private GameObject eraChoicePanel;

        private Canvas menuCanvas;
        private GameObject menuPanel;
        private Text titleText;
        private Text subtitleText;
        private Text promptHintText;
        private Button primaryButton;
        private Button secondaryButton;
        private Button tertiaryButton;
        private GameObject settingsRow;
        private Slider voiceSlider;
        private Slider musicSlider;
        private Slider sfxSlider;
        private Image fadeCurtain;

        private GameObject cinematicOverlay;
        private Text cinematicHeaderText;
        private Text cinematicCaptionText;
        private Text cinematicTimerText;

        public FlowStage CurrentStage => stage;

        public void Initialize(
            ThirdPersonCharacterController controller,
            ThirdPersonCameraRig rig,
            ElJemSite roman,
            ElJemSite present,
            ElJemSite initialSite,
            ElJemGameplayHud gameplayHud,
            ElJemVisualEnhancer visualEnhancer,
            ElJemCharacterCatalog characterCatalog)
        {
            playerController = controller;
            cameraRig = rig;
            romanSite = roman;
            presentSite = present;
            activeSite = initialSite;
            hud = gameplayHud;
            visuals = visualEnhancer;
            catalog = characterCatalog;
            isComparisonScene = roman != null && present != null;

            EnsureEventSystemExists();
            ElJemAudioManager.EnsureExists();
            NarratorAudioController.EnsureExists();
            CrowdAudioController.EnsureExists();
            CrowdReactionController.EnsureExists();
            DialogueUIController.OnDialogueConcludedFlashback += HandleDialogueConcludedFlashback;
            ElJemStoryState.OnDiscoveryProgressChanged += UpdateExplorationRadarTarget;

            playerCombatant = playerController.gameObject.GetComponent<ElJemCombatant>()
                           ?? playerController.gameObject.AddComponent<ElJemCombatant>();
            playerCombatant.Configure(CombatTeam.Player, 100f);
            playerCombatant.OnHealthChanged += HandlePlayerHealthChanged;
            playerCombatant.OnDamaged += HandlePlayerDamaged;
            playerCombatant.OnDied += HandlePlayerDied;

            if (playerController.GetComponent<ElJemHitFeedback>() == null)
                playerController.gameObject.AddComponent<ElJemHitFeedback>();

            playerFootsteps = playerController.gameObject.GetComponent<ElJemFootsteps>()
                           ?? playerController.gameObject.AddComponent<ElJemFootsteps>();

            playerCombat = playerController.gameObject.GetComponent<ElJemPlayerCombat>()
                        ?? playerController.gameObject.AddComponent<ElJemPlayerCombat>();
            playerCombat.Initialize(cameraRig);
            playerCombat.CombatEnabled = false;
            playerCombat.OnHitLanded += HandlePlayerHitLanded;
            playerCombat.OnDodged += HandlePlayerDodged;

            hud.SetHealth(100f);
            hud.SetVisible(false);

            BuildMenu();
            BuildEraChoiceModal();
            BuildCinematicOverlay();

            if (isComparisonScene)
            {
                PopulateActiveSiteCast();
                hud.SetControlHints(false);
                ShowTitleScreen();
                return;
            }

            ElJemStoryState story = ElJemStoryState.EnsureExists();
            if (activeSite != null && activeSite.presentDay)
            {
                BeginPresentDayExperience(story);
            }
            else
            {
                if (story.RomanMode == RomanSceneMode.Flashback || story.Phase == ElJemStoryPhase.Roman_Flashback_Cinematic)
                    BeginRomanFlashbackCinematic();
                else if (story.RomanMode == RomanSceneMode.AncientExploration)
                    BeginAncientExplorationMode();
                else
                    BeginRomanGladiatorMission();
            }
        }

        private void BeginPresentDayExperience(ElJemStoryState story)
        {
            stage = FlowStage.FreeExplore;
            menuCanvas.enabled = false;
            menuPanel.SetActive(false);

            ElJemAudioManager.Instance?.SetSceneAmbienceMode(true);
            CrowdAudioController.Instance?.SetCrowdState(ArenaCrowdState.Silent);
            playerFootsteps?.SetArenaSandMode(false);

            discoveryManager = gameObject.GetComponent<ElJemDiscoveryManager>() ?? gameObject.AddComponent<ElJemDiscoveryManager>();
            discoveryManager.Initialize(hud);

            PopulatePresentDaySceneObjects();

            hud.SetVisible(true);
            hud.SetWave(0, 1);
            hud.SetControlHints(false);
            hud.SetScore(0);
            cameraRig?.SetMenuOrbit(false);
            SetGameplayInputLocked(false);
            playerCombat.CombatEnabled = false;
            var interaction = playerController.GetComponent<PlayerInteractionController>();
            if (interaction != null) interaction.enabled = true;

            if (story.Phase == ElJemStoryPhase.PresentDay_WalkToArena)
            {
                if (elderMarkerRing != null) elderMarkerRing.SetActive(false);
                CreateArenaDescentBeacon();
                hud.SetRadarVisible(true, "ARENA OBJECTIVE");
                hud.SetTrackedTarget(arenaBeaconObject != null ? arenaBeaconObject.transform : null);
                hud.ShowMilestoneBanner("WALK TO THE ARENA");
                NarratorAudioController.Instance?.PlayNarratorClip(
                    "NAR_WALK_TO_ARENA",
                    "You have returned to the present-day monument. Descend the cavea stairway onto the sunlit arena sand when you are ready to enter the historical reconstruction.",
                    "Documentary Narrator");
            }
            else if (story.Phase == ElJemStoryPhase.Mission_Complete)
            {
                if (elderMarkerRing != null) elderMarkerRing.SetActive(false);
                hud.SetRadarVisible(true, "EXPLORATION MAP");
                UpdateExplorationRadarTarget();

                if (story.PendingPostVictoryEraChoice)
                {
                    story.PendingPostVictoryEraChoice = false;
                    ShowEraChoiceModal();
                }
                else
                {
                    hud.ShowMilestoneBanner("THYSDRUS DISCOVERED");
                    NarratorAudioController.Instance?.PlayNarratorClip(
                        "NAR_EPILOGUE",
                        "Returning to modern El Jem, the amphitheatre stands quiet under the Tunisian sky. Feel free to explore any remaining locations or press Tab to review your Field Journal.",
                        "Documentary Narrator");
                }
            }
            else
            {
                hud.SetRadarVisible(true, "EXPLORATION MAP");
                UpdateExplorationRadarTarget();
                if (!story.HasSpokenToEntranceGuide)
                {
                    NarratorAudioController.Instance?.PlayNarratorClip(
                        "NAR_OPENING",
                        "El Jem, Tunisia. Rising above the Sahel plain stands the largest Roman amphitheatre in North Africa — ancient Thysdrus. Approach your local guide ahead to begin your exploration.",
                        "Documentary Narrator");
                }
            }

            discoveryManager.RefreshProgressUI();
        }

        private void UpdateExplorationRadarTarget()
        {
            if (stage != FlowStage.FreeExplore || activeSite == null || !activeSite.presentDay || discoveryManager == null)
                return;
            ElJemStoryState story = ElJemStoryState.EnsureExists();
            Transform target = discoveryManager.GetRecommendedObjectiveTarget(
                story.Phase,
                caveaElderObject != null ? caveaElderObject.transform : null,
                arenaBeaconObject != null ? arenaBeaconObject.transform : null);
            hud?.SetTrackedTarget(target);
        }

        private void BeginAncientExplorationMode()
        {
            stage = FlowStage.FreeExplore;
            menuCanvas.enabled = false;
            menuPanel.SetActive(false);
            if (eraChoicePanel != null) eraChoicePanel.SetActive(false);

            ElJemAudioManager.Instance?.SetSceneAmbienceMode(false);
            CrowdAudioController.EnsureExists().SetCrowdState(ArenaCrowdState.AncientAmbience);
            playerFootsteps?.SetArenaSandMode(true);

            visuals?.Initialize(presentDay: false, activeSite != null ? activeSite.transform : null, activeSite != null ? activeSite.destinations : null);

            if (HistoricalTimelineManager.Instance != null)
                HistoricalTimelineManager.Instance.ApplyPeriodImmediate(HistoricalPeriod.Roman238AD);
            else
                playerController?.GetComponent<PlayerAppearanceController>()?.ApplyPeriodImmediate(HistoricalPeriod.Roman238AD);

            ClearEnemies();
            playerCombat.WeaponsAllowed = false;
            playerCombat.CombatEnabled = false;
            playerCombat.DetachWeapons();
            playerCombat.Revive();

            var interaction = playerController != null ? playerController.GetComponent<PlayerInteractionController>() : null;
            if (interaction != null) interaction.enabled = true;

            ancientManager = gameObject.GetComponent<AncientExplorationManager>() ?? gameObject.AddComponent<AncientExplorationManager>();
            ancientManager.Initialize(hud);

            PopulateAncientExplorationCast();

            hud.SetVisible(true);
            hud.SetWave(0, 1);
            hud.SetControlHints(false);
            hud.SetScore(0);
            hud.SetRadarVisible(true, "THYSDRUS · 238 AD");
            hud.SetTrackedTarget(null);
            hud.ShowMilestoneBanner("ANCIENT THYSDRUS — FREE EXPLORATION");
            ancientManager.RefreshHud();

            cameraRig?.SetMenuOrbit(false);
            SetGameplayInputLocked(false);

            NarratorAudioController.EnsureExists().PlayNarratorClip(
                "NAR_ANCIENT_EXPLORE",
                "Thysdrus stands alive before you in 238 AD. Walk freely across the arena sand, climb to the cavea tiers, or descend into the hypogeum to speak with guides and citizens.",
                "Documentary Narrator");
        }

        private void BeginRomanFlashbackCinematic()
        {
            stage = FlowStage.FlashbackCinematic;
            menuCanvas.enabled = false;
            menuPanel.SetActive(false);
            if (eraChoicePanel != null) eraChoicePanel.SetActive(false);
            hud.SetVisible(false);

            ElJemAudioManager.Instance?.SetSceneAmbienceMode(false);
            CrowdAudioController.EnsureExists().SetCrowdState(ArenaCrowdState.GladiatorEntrance);

            PopulateRomanCast(includeGladiatorShowcase: true);

            SetGameplayInputLocked(true);
            playerCombat.WeaponsAllowed = false;
            playerCombat.CombatEnabled = false;
            playerCombat.DetachWeapons();
            if (playerController != null)
                playerController.gameObject.SetActive(false);

            StartCoroutine(RunRomanFlashbackCinematicRoutine());
        }

        private IEnumerator RunRomanFlashbackCinematicRoutine()
        {
            if (cameraRig != null)
                cameraRig.enabled = false;

            Camera cam = cameraRig != null ? cameraRig.GetComponent<Camera>() : Camera.main;
            cinematicOverlay.SetActive(true);

            NarratorAudioController.EnsureExists().PlayNarratorClip(
                "NAR_FLASHBACK",
                "Thysdrus, 238 AD. Thirty thousand voices echo across the limestone tiers as gladiators salute and beasts prowl the sunlit sand.",
                "Documentary Narrator");
            CrowdReactionController.Instance?.TriggerWaveReaction(0.75f, cheerStrong: true);

            // 12.0 second non-playable historical spectacle sequence (3 x 4s shots)
            const float totalDuration = 12.0f;
            float elapsed = 0f;
            bool playedRoar = false;
            int lastShot = -1;

            while (elapsed < totalDuration)
            {
                elapsed += Time.deltaTime;
                float remaining = Mathf.Max(0f, totalDuration - elapsed);
                if (cinematicTimerText != null)
                    cinematicTimerText.text = $"HISTORICAL FLASHBACK  ·  {remaining:F1}s";

                if (cam != null)
                {
                    int shot = elapsed < 4.0f ? 0 : (elapsed < 8.0f ? 1 : 2);
                    if (shot == 0)
                    {
                        float t = elapsed / 4.0f;
                        cinematicHeaderText.text = "THYSDRUS — 238 AD";
                        cinematicCaptionText.text = "Thirty thousand spectators fill the limestone cavea as the afternoon games begin.";
                        Vector3 pos = Vector3.Lerp(new Vector3(-28f, 16f, 38f), new Vector3(14f, 14f, 34f), t);
                        Vector3 look = Vector3.Lerp(new Vector3(0f, 3f, 4f), new Vector3(0f, 1.5f, 0f), t);
                        cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
                    }
                    else if (shot == 1)
                    {
                        float t = (elapsed - 4.0f) / 4.0f;
                        cinematicHeaderText.text = "GUARDS & GLADIATORS";
                        cinematicCaptionText.text = "Armed guards line the podium while gladiators salute the proconsul on the sunlit sand.";
                        Vector3 pos = Vector3.Lerp(new Vector3(-16f, 2.4f, -11f), new Vector3(12f, 2.6f, -9f), t);
                        Vector3 look = new Vector3(0f, 1.4f, 1f);
                        cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
                    }
                    else
                    {
                        if (!playedRoar)
                        {
                            playedRoar = true;
                            ElJemAudioManager.Instance?.PlayLionRoar();
                            CrowdAudioController.Instance?.SetCrowdState(ArenaCrowdState.LionEntrance);
                            CrowdReactionController.Instance?.TriggerWaveReaction(0.88f, cheerStrong: true);
                        }
                        float t = (elapsed - 8.0f) / 4.0f;
                        cinematicHeaderText.text = "THE VENATIONES";
                        cinematicCaptionText.text = "A fierce Numidian lion prowls the arena floor — a glimpse of the Roman spectacles.";
                        Vector3 pos = Vector3.Lerp(new Vector3(16f, 3.2f, 8f), new Vector3(4f, 4.2f, -12f), t);
                        Vector3 look = new Vector3(6f, 1.0f, 0f);
                        cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
                    }

                    if (shot != lastShot)
                    {
                        lastShot = shot;
                        CrowdReactionController.Instance?.ForceRefreshLods();
                    }
                }

                yield return null;
            }

            cinematicOverlay.SetActive(false);
            ElJemStoryState.EnsureExists().ReturnToCaveaAfterFlashback();
        }

        private void BeginRomanGladiatorMission()
        {
            stage = FlowStage.FlashbackCinematic;
            menuCanvas.enabled = false;
            menuPanel.SetActive(false);
            if (eraChoicePanel != null) eraChoicePanel.SetActive(false);

            ElJemAudioManager.Instance?.SetSceneAmbienceMode(false);
            playerFootsteps?.SetArenaSandMode(true);
            CrowdAudioController.EnsureExists().SetCrowdState(ArenaCrowdState.PreCombatMurmur);

            var appearance = playerController.GetComponent<PlayerAppearanceController>();
            if (appearance != null)
                appearance.ApplyPeriodImmediate(HistoricalPeriod.Roman238AD);

            ClearEnemies();
            PopulateRomanCast(includeGladiatorShowcase: false);

            score = 0;
            kills = 0;
            runTimer = 0f;
            playerCombat.WeaponsAllowed = true;
            playerCombat.Revive();
            playerCombat.AttachSwordIfNeeded();
            playerCombat.CombatEnabled = false;
            var interaction = playerController.GetComponent<PlayerInteractionController>();
            if (interaction != null) interaction.enabled = false;

            // Place player at west gladiator entry facing east
            if (playerController != null)
                playerController.TeleportTo(SnapToFloor(new Vector3(-9.5f, 0.08f, 0f)) + Vector3.up * 0.05f, Quaternion.LookRotation(Vector3.right));

            SetGameplayInputLocked(true);
            hud.SetVisible(false);

            StartCoroutine(RunPreFightIntroRoutine());
        }

        private IEnumerator RunPreFightIntroRoutine()
        {
            if (cameraRig != null)
                cameraRig.enabled = false;

            Camera cam = cameraRig != null ? cameraRig.GetComponent<Camera>() : Camera.main;
            cinematicOverlay.SetActive(true);

            // Spawn lion in dramatic preview idle at east gate
            SpawnNumidianLion(startPaused: true);
            if (activeLionObject != null)
            {
                var ai = activeLionObject.GetComponent<ElJemLionAi>();
                if (ai != null) ai.enabled = false;
                activeLionObject.transform.position = SnapToFloor(new Vector3(13.5f, 0.2f, 0f));
                activeLionObject.transform.rotation = Quaternion.LookRotation(Vector3.left);
            }

            NarratorAudioController.EnsureExists().PlayNarratorClip(
                "NAR_FIGHT_INTRO",
                "Representing a Roman venatio, a gladiator steps onto the sand of Thysdrus before a roaring crowd.",
                "Documentary Narrator");

            // Shot 1 (0 - 2.6s): Packed Cavea & Gladiator Entry
            CrowdAudioController.Instance?.SetCrowdState(ArenaCrowdState.GladiatorEntrance);
            CrowdReactionController.Instance?.TriggerWaveReaction(0.65f, cheerStrong: true);
            float t = 0f;
            while (t < 2.6f)
            {
                t += Time.deltaTime;
                float u = t / 2.6f;
                if (cinematicTimerText != null) cinematicTimerText.text = "ARENA RECONSTRUCTION · 238 AD";
                if (cinematicHeaderText != null) cinematicHeaderText.text = "THE CROWD AWAKENS";
                if (cinematicCaptionText != null) cinematicCaptionText.text = "Spectators fill the limestone tiers as you step onto the sunlit sand.";
                if (cam != null && playerController != null)
                {
                    Vector3 pos = Vector3.Lerp(new Vector3(-22f, 9.5f, -15f), new Vector3(-13.5f, 2.6f, -5.5f), u);
                    Vector3 look = playerController.transform.position + Vector3.up * 1.3f;
                    cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
                }
                yield return null;
            }

            // Shot 2 (2.6 - 5.2s): Lion Gate Entry & Roar
            CrowdAudioController.Instance?.SetCrowdState(ArenaCrowdState.LionEntrance);
            ElJemAudioManager.Instance?.PlayLionRoar();
            CrowdReactionController.Instance?.TriggerWaveReaction(0.85f, cheerStrong: true);
            t = 0f;
            while (t < 2.6f)
            {
                t += Time.deltaTime;
                float u = t / 2.6f;
                if (cinematicHeaderText != null) cinematicHeaderText.text = "THE NUMIDIAN LION";
                if (cinematicCaptionText != null) cinematicCaptionText.text = "From the eastern beast gate emerges a fierce North African lion.";
                if (activeLionObject != null)
                    activeLionObject.transform.position = Vector3.Lerp(SnapToFloor(new Vector3(13.5f, 0.2f, 0f)), SnapToFloor(new Vector3(8.5f, 0.2f, 0f)), u);
                if (cam != null && activeLionObject != null)
                {
                    Vector3 pos = Vector3.Lerp(new Vector3(17f, 3.0f, 6.5f), new Vector3(4.5f, 2.4f, -6.5f), u);
                    Vector3 look = activeLionObject.transform.position + Vector3.up * 0.9f;
                    cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
                }
                yield return null;
            }

            // Brief face-off pause (1.1s)
            if (cinematicHeaderText != null) cinematicHeaderText.text = "STAND READY";
            if (cinematicCaptionText != null) cinematicCaptionText.text = "Raise your shield [RMB/Q], dodge [Space], and strike [LMB/F].";
            yield return new WaitForSeconds(1.1f);

            cinematicOverlay.SetActive(false);
            if (cameraRig != null)
            {
                cameraRig.enabled = true;
                cameraRig.SetTarget(playerController.transform);
            }

            if (activeLionObject != null)
            {
                var ai = activeLionObject.GetComponent<ElJemLionAi>();
                if (ai != null) ai.enabled = true;
                var hb = activeLionObject.GetComponent<ElJemEnemyHealthBar>();
                if (hb != null) hb.SetVisible(true);
            }

            stage = FlowStage.ArenaCombat;
            CrowdAudioController.Instance?.SetCrowdState(ArenaCrowdState.ActiveCombat);
            playerCombat.CombatEnabled = true;
            hud.SetVisible(true);
            hud.SetWave(1, 1);
            hud.SetControlHints(true);
            hud.SetRadarVisible(true, "ARENA RADAR");
            hud.SetHealth(playerCombatant.MaxHealth);
            hud.SetScore(0);
            if (activeLionObject != null) hud.SetTrackedTarget(activeLionObject.transform);

            cameraRig?.SetMenuOrbit(false);
            SetGameplayInputLocked(false);

            hud.ShowMilestoneBanner("FACE THE LION!");
            hud.SetObjectiveText("Defeat the Numidian Lion! [LMB/F] Strike  [RMB/Q] Block  [Space] Dodge");
        }

        private void SpawnNumidianLion(bool startPaused = false)
        {
            GameObject template = Resources.Load<GameObject>("ElJemCharacters/ElJem_Lion");
            if (template == null)
            {
                Debug.LogError("Missing ElJem_Lion prefab at Resources/ElJemCharacters/ElJem_Lion");
                return;
            }

            Vector3 spawnPos = SnapToFloor(new Vector3(10f, 0.2f, 0f));
            Vector3 lookDir = playerController != null ? playerController.transform.position - spawnPos : Vector3.left;
            lookDir.y = 0f;
            Quaternion rot = lookDir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(lookDir.normalized) : Quaternion.LookRotation(Vector3.left);

            GameObject lionObj = Instantiate(template, spawnPos, rot);
            lionObj.name = "Numidian_Lion_Boss";
            activeLionObject = lionObj;

            ElJemCombatant combatant = lionObj.GetComponent<ElJemCombatant>() ?? lionObj.AddComponent<ElJemCombatant>();
            combatant.Configure(CombatTeam.Enemy, 220f);
            combatant.OnDied += HandleLionDied;
            activeEnemies.Add(combatant);

            if (lionObj.GetComponent<ElJemHitFeedback>() == null)
                lionObj.AddComponent<ElJemHitFeedback>();

            var healthBar = lionObj.GetComponent<ElJemEnemyHealthBar>() ?? lionObj.AddComponent<ElJemEnemyHealthBar>();
            healthBar.Initialize(combatant, Camera.main, "NUMIDIAN LION");
            if (startPaused) healthBar.SetVisible(false);

            var lionAi = lionObj.GetComponent<ElJemLionAi>() ?? lionObj.AddComponent<ElJemLionAi>();
            lionAi.Initialize(playerController != null ? playerController.transform : null, playerCombatant, nonPlayableCinematic: false);
            if (startPaused) lionAi.enabled = false;

            hud?.SetTrackedTarget(lionObj.transform);
        }

        private void HandleLionDied(ElJemCombatant lion)
        {
            if (lion != null)
                lion.OnDied -= HandleLionDied;

            kills++;
            score += 500;
            hud?.SetScore(score);
            if (lion != null)
                hud?.SpawnWorldPopup("+500 VICTOR!", lion.transform.position + Vector3.up * 1.8f, new Color(0.98f, 0.84f, 0.42f, 1f));

            ElJemAudioManager.Instance?.PlayCrowdCheer();
            CompleteVictory();
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;

            if (stage == FlowStage.FlashbackCinematic)
                return;

            if (stage == FlowStage.Title)
            {
                if (promptHintText != null)
                {
                    float a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3.8f);
                    Color c = promptHintText.color;
                    c.a = a;
                    promptHintText.color = c;
                }

                if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                    StartArenaBattle();
                return;
            }

            if (stage == FlowStage.Victory || stage == FlowStage.Defeat)
            {
                if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                {
                    if (isComparisonScene) StartArenaBattle();
                    else BeginRomanGladiatorMission();
                }
                return;
            }

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (eraChoicePanel != null && eraChoicePanel.activeSelf)
                {
                    CloseEraChoiceToPresentDay();
                    return;
                }
                if (stage == FlowStage.Paused)
                    ResumeFromPause();
                else if (stage == FlowStage.ArenaCombat || stage == FlowStage.FreeExplore)
                    EnterPause();
                return;
            }

            if (kb != null && kb.f9Key.wasPressedThisFrame && stage == FlowStage.FreeExplore)
            {
                if (isComparisonScene)
                {
                    SwitchHistoricalEra();
                    return;
                }
                if (ElJemStoryState.EnsureExists().HasCompletedGladiatorMission)
                {
                    ShowEraChoiceModal();
                    return;
                }
            }

            if (stage == FlowStage.ArenaCombat)
            {
                runTimer += Time.deltaTime;
                UpdateNearestEnemyRadar();
            }
            else if (stage == FlowStage.FreeExplore && activeSite != null && activeSite.presentDay)
            {
                ElJemStoryState story = ElJemStoryState.EnsureExists();
                if (!arenaTransitionTriggered &&
                    story.Phase == ElJemStoryPhase.PresentDay_WalkToArena &&
                    arenaBeaconObject != null &&
                    playerController != null &&
                    !story.IsTransitioning)
                {
                    Vector3 p = playerController.transform.position;
                    Vector3 b = arenaBeaconObject.transform.position;
                    float flatDist = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(b.x, b.z));
                    if (flatDist <= 4.2f && Mathf.Abs(p.y - b.y) <= 1.5f)
                    {
                        arenaTransitionTriggered = true;
                        SetGameplayInputLocked(true);
                        story.BeginGladiatorLionMission();
                    }
                }
            }
        }

        private void HandleDialogueConcludedFlashback(DialogueData finished)
        {
            if (stage != FlowStage.FreeExplore || activeSite == null || !activeSite.presentDay)
                return;
            if (playerController == null)
                return;

            ElJemStoryState.EnsureExists().BeginRomanFlashbackFromCavea(
                playerController.transform.position,
                playerController.transform.rotation);
        }

        private void PopulatePresentDaySceneObjects()
        {
            ClearCastAndProps();

            // 8 Historical Storytelling Locations across Present-Day El Jem
            SpawnStoryNpc("ElJemCharacters/NPC_Mod_LocalGuide", new Vector3(-36.5f, 0.05f, -5.8f), new Vector3(-52f, 0f, -4f), "Mod_LocalGuide", "LOC_ENTRANCE");
            SpawnStoryNpc("ElJemCharacters/NPC_Mod_MaleArchaeologist", new Vector3(-22.5f, 0.05f, -7.2f), new Vector3(-26f, 0f, -7.5f), "Mod_MaleArchaeologist", "LOC_STONEWORK");
            SpawnStoryNpc("ElJemCharacters/NPC_Mod_MuseumResearcher", new Vector3(-15.5f, 0.05f, -27.5f), new Vector3(-10f, 0f, -34f), "Mod_MuseumResearcher", "LOC_ARCHES");
            SpawnStoryNpc("ElJemCharacters/NPC_Mod_Visitor_Male", new Vector3(14.5f, 0.05f, -14.5f), new Vector3(0f, 6f, -34f), "Mod_Visitor_Male", "LOC_SOUTH_FACADE");
            SpawnStoryNpc("ElJemCharacters/NPC_Mod_FemaleArchaeologist", new Vector3(-7.5f, 0.05f, 5.0f), new Vector3(0f, 0f, 0f), "Mod_FemaleArchaeologist", "LOC_ARENA");
            SpawnStoryNpc("ElJemCharacters/NPC_Mod_UndergroundGuide", new Vector3(2.2f, -4.0f, 0.2f), new Vector3(-4f, -4f, 0f), "Mod_UndergroundGuide", "LOC_UNDERGROUND");
            SpawnStoryNpc("ElJemCharacters/NPC_Mod_Visitor_Female", new Vector3(11.8f, 0.05f, 7.6f), new Vector3(7.5f, 0f, 8.5f), "Mod_Visitor_Female", "LOC_MOSAIC_LEGACY");

            // Older Male Storyteller in the Cavea (Hajj Amor Khelifi)
            caveaElderObject = SpawnStoryNpc("ElJemCharacters/NPC_Mod_CaveaElder", new Vector3(0f, 5.1f, 24.6f), new Vector3(0f, 0f, 0f), "Mod_CaveaElder_HajjAmor", "LOC_CAVEA");
            if (caveaElderObject != null)
            {
                elderMarkerRing = CreateBeaconVisual(caveaElderObject.transform.position + Vector3.up * 2.55f, new Color(0.98f, 0.78f, 0.28f, 0.9f), 0.30f);
                elderMarkerRing.name = "CaveaElderBeacon";
                spawnedProps.Add(elderMarkerRing);
            }

            // 3 Historical Artifacts on limestone pedestals along the exploration route.
            SpawnArtifactPedestal("Data/HistoricalObjects/Artifact_ClaySeal", "Artifact_ClaySeal", new Vector3(-26f, 0.05f, -7.5f), new Color(0.76f, 0.42f, 0.22f));
            SpawnArtifactPedestal("Data/HistoricalObjects/Artifact_RomanCoin", "Artifact_RomanCoin", new Vector3(-10f, 0.05f, -29.5f), new Color(0.84f, 0.68f, 0.24f));
            SpawnArtifactPedestal("Data/HistoricalObjects/Artifact_MosaicFragment", "Artifact_MosaicFragment", new Vector3(7.5f, 0.05f, 8.5f), new Color(0.32f, 0.62f, 0.72f));
        }

        private GameObject SpawnStoryNpc(string resourcePath, Vector3 approxPos, Vector3 lookTarget, string instanceName, string locationId)
        {
            GameObject npc = SpawnNamedNpc(resourcePath, approxPos, lookTarget, instanceName);
            if (npc != null && discoveryManager != null)
            {
                var storyLoc = npc.GetComponent<NPCStoryLocation>() ?? npc.AddComponent<NPCStoryLocation>();
                discoveryManager.RegisterStoryNpc(locationId, storyLoc);
            }
            return npc;
        }

        private void SpawnArtifactPedestal(string resourceOrAssetName, string artifactAssetName, Vector3 approxPos, Color accentColor)
        {
            Vector3 floorPos = SnapToFloor(approxPos);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            var root = new GameObject(artifactAssetName + "_Pedestal");
            root.transform.position = floorPos;
            root.tag = "Artifact";

            var plinth = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plinth.name = "StonePlinth";
            plinth.transform.SetParent(root.transform, false);
            plinth.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            plinth.transform.localScale = new Vector3(0.65f, 0.42f, 0.65f);
            if (lit != null)
            {
                var plinthMat = new Material(lit);
                SetMatColor(plinthMat, new Color(0.78f, 0.70f, 0.58f));
                plinth.GetComponent<Renderer>().sharedMaterial = plinthMat;
            }

            var relic = GameObject.CreatePrimitive(PrimitiveType.Cube);
            relic.name = "RelicMesh";
            Destroy(relic.GetComponent<Collider>());
            relic.transform.SetParent(root.transform, false);
            relic.transform.localPosition = new Vector3(0f, 0.96f, 0f);
            relic.transform.localRotation = Quaternion.Euler(18f, 35f, 12f);
            relic.transform.localScale = new Vector3(0.28f, 0.16f, 0.28f);
            if (lit != null)
            {
                var relicMat = new Material(lit);
                SetMatColor(relicMat, accentColor);
                relic.GetComponent<Renderer>().sharedMaterial = relicMat;
            }

            var trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.65f;
            trigger.center = new Vector3(0f, 0.9f, 0f);

            var interactable = root.AddComponent<ArchaeologicalArtifactInteractable>();
            HistoricalObjectData data = LoadArtifactByName(artifactAssetName);
            if (data != null)
                interactable.Configure(data);

            spawnedProps.Add(root);
        }

        private HistoricalObjectData LoadArtifactByName(string assetName)
        {
            if (catalog != null && catalog.artifacts != null)
            {
                foreach (var a in catalog.artifacts)
                    if (a != null && a.name == assetName) return a;
            }
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<HistoricalObjectData>($"Assets/Data/HistoricalObjects/{assetName}.asset");
#else
            return null;
#endif
        }

        private DialogueData LoadDialogueByName(string assetName)
        {
            if (string.IsNullOrEmpty(assetName)) return null;
            if (catalog != null && catalog.dialogues != null)
            {
                foreach (var d in catalog.dialogues)
                    if (d != null && d.name == assetName) return d;
            }
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<DialogueData>($"Assets/Data/Dialogue/{assetName}.asset");
#else
            return null;
#endif
        }

        private void CreateArenaDescentBeacon()
        {
            if (arenaBeaconObject != null)
                Destroy(arenaBeaconObject);

            Vector3 floorPos = SnapToFloor(new Vector3(0f, 0.1f, -5.6f));
            arenaBeaconObject = new GameObject("ArenaMissionPortal");
            arenaBeaconObject.transform.position = floorPos;

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "GoldenRing";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(arenaBeaconObject.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            ring.transform.localScale = new Vector3(4.6f, 0.04f, 4.6f);
            if (unlit != null)
            {
                var mat = new Material(unlit);
                SetMatColor(mat, new Color(0.95f, 0.72f, 0.20f, 0.85f));
                ring.GetComponent<Renderer>().sharedMaterial = mat;
            }

            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "LightBeam";
            Destroy(pillar.GetComponent<Collider>());
            pillar.transform.SetParent(arenaBeaconObject.transform, false);
            pillar.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            pillar.transform.localScale = new Vector3(0.45f, 2.5f, 0.45f);
            if (unlit != null)
            {
                var mat = new Material(unlit);
                SetMatColor(mat, new Color(0.98f, 0.82f, 0.34f, 0.55f));
                pillar.GetComponent<Renderer>().sharedMaterial = mat;
            }

            spawnedProps.Add(arenaBeaconObject);
        }

        private void PopulateRomanCast(bool includeGladiatorShowcase)
        {
            ClearCastAndProps();
            CrowdReactionController.EnsureExists().Clear();

            // 1. Dense multi-tier Roman Audience across the entire Cavea (~180 spectators, keeping stair aisles clear)
            string[] spectatorResources =
            {
                "ElJemCharacters/CH2_CROWD_01",
                "ElJemCharacters/CH2_CROWD_02",
                "ElJemCharacters/CH2_CROWD_03",
                "ElJemCharacters/CH2_CROWD_04",
                "ElJemCharacters/CH2_CROWD_05",
                "ElJemCharacters/CH2_CROWD_06",
                "ElJemCharacters/CH2_CROWD_07",
                "ElJemCharacters/CH2_CROWD_08",
                "ElJemCharacters/CH2_CROWD_09",
                "ElJemCharacters/CH2_CROWD_10",
                "ElJemCharacters/CH2_ORDINARY_SPEC",
                "ElJemCharacters/CH2_SPECTATOR",
                "ElJemCharacters/CH2_SPEC_ELDER",
                "ElJemCharacters/CH2_SPEC_F1",
                "ElJemCharacters/CH2_SPEC_M2",
                "ElJemCharacters/CH2_GAIUS",
                "ElJemCharacters/CH2_OFFICIAL",
                "ElJemCharacters/CH2_VENDOR",
                "ElJemCharacters/CH2_WATER_CARRIER"
            };
            SpawnCaveaSpectatorTiers(spectatorResources);

            // 2. Roman Guards & Arena Attendants around the podium perimeter & gates (clear of combat zone)
            SpawnNamedNpc("ElJemCharacters/NPC_Rom_Guard", new Vector3(-27.5f, 0.1f, -3.5f), Vector3.zero, "Rom_Guard_West");
            SpawnNamedNpc("ElJemCharacters/NPC_Rom_Guard", new Vector3(27.5f, 0.1f, 3.5f), Vector3.zero, "Rom_Guard_East");
            SpawnNamedNpc("ElJemCharacters/NPC_Rom_Guard", new Vector3(-2.5f, 0.1f, 17.2f), Vector3.zero, "Rom_Guard_North");
            SpawnNamedNpc("ElJemCharacters/NPC_Rom_Guard", new Vector3(2.5f, 0.1f, -17.2f), Vector3.zero, "Rom_Guard_South");
            SpawnNamedNpc("ElJemCharacters/CH2_ATTENDANT", new Vector3(-26.5f, 0.1f, 3.5f), Vector3.zero, "Rom_Attendant_West");
            SpawnNamedNpc("ElJemCharacters/CH2_ATTENDANT", new Vector3(26.5f, 0.1f, -3.5f), Vector3.zero, "Rom_Usher_East");
            SpawnNamedNpc("ElJemCharacters/CH2_OFFICIAL", new Vector3(0f, 3.6f, 21.0f), Vector3.zero, "Rom_PodiumOfficial");

            // 3. Roman Citizens & Merchants in the Galleries
            Vector3 galleries = activeSite != null && activeSite.destinations != null && activeSite.destinations.Length > 1
                ? activeSite.transform.TransformPoint(activeSite.destinations[1].floor)
                : new Vector3(43f, 0f, 1f);
            string[] citizenResources =
            {
                "ElJemCharacters/NPC_Rom_MaleCitizen",
                "ElJemCharacters/NPC_Rom_FemaleCitizen_1",
                "ElJemCharacters/NPC_Rom_FemaleCitizen_2",
                "ElJemCharacters/NPC_Rom_Merchant",
                "ElJemCharacters/NPC_Rom_Craftsman",
                "ElJemCharacters/NPC_Rom_ElderCitizen"
            };
            SpawnRingCastFromPaths(citizenResources, galleries, 3.8f, 6, "RomGalleryCitizen");

            // 4. Roman Workers in the Underground / Hypogeum
            Vector3 underground = activeSite != null && activeSite.destinations != null && activeSite.destinations.Length > 2
                ? activeSite.transform.TransformPoint(activeSite.destinations[2].floor)
                : new Vector3(-9f, -4f, 0.15f);
            string[] workerResources =
            {
                "ElJemCharacters/CH3_FELIX",
                "ElJemCharacters/CH3_WORKER_CRATE",
                "ElJemCharacters/CH3_WORKER_MECH",
                "ElJemCharacters/NPC_Rom_AmphitheatreWorker"
            };
            SpawnRingCastFromPaths(workerResources, underground, 2.8f, 4, "RomHypogeumWorker");

            // 5. During the 12s Flashback Cinematic, showcase Gladiators & the Lion in the Arena!
            if (includeGladiatorShowcase)
            {
                SpawnNamedNpc("ElJemCharacters/CH2_GLAD_MURMILLO", new Vector3(-5f, 0.1f, -2f), new Vector3(6f, 0f, 0f), "Flashback_Gladiator_Murmillo");
                SpawnNamedNpc("ElJemCharacters/CH2_GLAD_THRAEX", new Vector3(-4f, 0.1f, 3.5f), new Vector3(6f, 0f, 0f), "Flashback_Gladiator_Thraex");
                SpawnNamedNpc("ElJemCharacters/CH2_GLAD_RETIARIUS", new Vector3(-7f, 0.1f, 1f), new Vector3(6f, 0f, 0f), "Flashback_Gladiator_Retiarius");

                GameObject lionTemplate = Resources.Load<GameObject>("ElJemCharacters/ElJem_Lion");
                if (lionTemplate != null)
                {
                    Vector3 lionPos = SnapToFloor(new Vector3(6.5f, 0.1f, 0f));
                    GameObject lion = Instantiate(lionTemplate, lionPos, Quaternion.LookRotation(Vector3.left));
                    lion.name = "Flashback_Lion";
                    var ai = lion.GetComponent<ElJemLionAi>() ?? lion.AddComponent<ElJemLionAi>();
                    ai.Initialize(null, null, nonPlayableCinematic: true);
                    spawnedCast.Add(lion);
                }
            }
        }

        private void PopulateAncientExplorationCast()
        {
            ClearCastAndProps();
            CrowdReactionController.EnsureExists().Clear();

            // 1. Lighter off-game Roman audience (~38 LOD-managed spectators in the cavea so the stands feel inhabited without combat crush)
            string[] spectatorResources =
            {
                "ElJemCharacters/CH2_CROWD_01",
                "ElJemCharacters/CH2_CROWD_03",
                "ElJemCharacters/CH2_CROWD_05",
                "ElJemCharacters/CH2_CROWD_06",
                "ElJemCharacters/CH2_CROWD_07",
                "ElJemCharacters/CH2_CROWD_09",
                "ElJemCharacters/CH2_SPEC_ELDER",
                "ElJemCharacters/CH2_SPEC_F1",
                "ElJemCharacters/CH2_OFFICIAL",
                "ElJemCharacters/CH2_VENDOR"
            };
            SpawnCaveaSpectatorTiers(spectatorResources, stepStride: 6);
            CrowdReactionController.Instance?.SetReactionState(CrowdReactionState.Watching);

            // 2. Stationary Ancient Guides & Storytellers positioned near key architectural zones
            ConfigureAncientGuideNpc(
                SpawnNamedNpc("ElJemCharacters/CH2_OFFICIAL", new Vector3(-7.5f, 0.1f, -6.5f), new Vector3(0f, 0.1f, -6.5f), "Anc_ArenaGuide"),
                "Sextus Julius", "Arena Official", "Ancient Thysdrus arena official overseeing off-day maintenance and visitor tours.",
                "DLG_ANC_ARENA_GUIDE", "ANC_OBJ_ARENA");

            ConfigureAncientGuideNpc(
                SpawnNamedNpc("ElJemCharacters/CH2_ATTENDANT", new Vector3(3.5f, 0.1f, 15.8f), new Vector3(0f, 0.1f, 6f), "Anc_CaveaUsher"),
                "Cassius", "Cavea Usher", "Amphitheatre seating marshal guiding spectators along the stone vomitoria.",
                "DLG_ANC_CAVEA_USHER", "ANC_OBJ_CAVEA");

            ConfigureAncientGuideNpc(
                SpawnNamedNpc("ElJemCharacters/CH3_FELIX", new Vector3(-5.5f, -4.0f, 0.4f), new Vector3(6f, -4.0f, 0.4f), "Anc_HypogeumWorker"),
                "Felix", "Hypogeum Machinist", "Underground stage technician maintaining capstans, trapdoors, and beast lifts.",
                "DLG_ANC_HYPOGEUM_WORKER", "ANC_OBJ_HYPOGEUM");

            ConfigureAncientGuideNpc(
                SpawnNamedNpc("ElJemCharacters/NPC_Rom_Craftsman", new Vector3(-24.5f, 0.1f, -3.5f), new Vector3(-12f, 0.1f, 0f), "Anc_Craftsman"),
                "Marcus Flavius", "Arena Craftsman", "Limestone mason and timberwright repairing podium blocks and sand barricades.",
                "DLG_ANC_CRAFTSMAN", "ANC_OBJ_WORKERS");

            ConfigureAncientGuideNpc(
                SpawnNamedNpc("ElJemCharacters/NPC_Rom_Merchant", new Vector3(40.5f, 0.1f, 2.5f), new Vector3(35f, 0.1f, 0f), "Anc_Merchant"),
                "Lucius Sempronius", "Amphitheatre Merchant", "Vendor selling pressed olive cakes, figs, and clay oil lamps beneath the vaulted arcades.",
                "DLG_ANC_MERCHANT", "ANC_OBJ_DAILY_LIFE");

            ConfigureAncientGuideNpc(
                SpawnNamedNpc("ElJemCharacters/NPC_Rom_ElderCitizen", new Vector3(14.5f, 0.1f, 10.5f), new Vector3(4f, 0.1f, 4f), "Anc_ElderCitizen"),
                "Quintus Aurelius", "Thysdrus Elder", "Longtime resident recounting Thysdrus's olive oil prosperity and civic pride.",
                "DLG_ANC_ELDER", "ANC_OBJ_DAILY_LIFE");

            ConfigureAncientGuideNpc(
                SpawnNamedNpc("ElJemCharacters/NPC_Rom_Guard", new Vector3(22.5f, 0.1f, 4.5f), new Vector3(12f, 0.1f, 0f), "Anc_GateGuard"),
                "Centurion Valerius", "East Gate Watchman", "Senior watch commander supervising the eastern porticus and subterranean ramps.",
                "DLG_ANC_GATE_GUARD", "ANC_OBJ_OPERATIONS");

            // 3. Purposeful Waypoint-Roaming Citizens & Workers (avoiding walls, stairs pit, and overlap)
            SpawnAncientWalkerNpc(
                "ElJemCharacters/NPC_Rom_MaleCitizen",
                "AncWalker_SouthCitizen",
                "DLG_ROM_CITIZEN_01",
                1.42f,
                new[]
                {
                    new Vector3(-14.0f, 0.1f, -8.5f),
                    new Vector3(0.0f, 0.1f, -12.0f),
                    new Vector3(15.0f, 0.1f, -8.5f),
                    new Vector3(4.0f, 0.1f, -7.5f)
                });

            SpawnAncientWalkerNpc(
                "ElJemCharacters/NPC_Rom_FemaleCitizen_1",
                "AncWalker_NorthCitizen",
                "DLG_ROM_CITIZEN_01",
                1.35f,
                new[]
                {
                    new Vector3(14.0f, 0.1f, 8.5f),
                    new Vector3(0.0f, 0.1f, 12.2f),
                    new Vector3(-15.0f, 0.1f, 8.5f),
                    new Vector3(-4.0f, 0.1f, 7.8f)
                });

            SpawnAncientWalkerNpc(
                "ElJemCharacters/NPC_Rom_FemaleCitizen_2",
                "AncWalker_WestPerimeter",
                "DLG_ROM_CITIZEN_01",
                1.30f,
                new[]
                {
                    new Vector3(-21.5f, 0.1f, -6.5f),
                    new Vector3(-26.0f, 0.1f, 0.0f),
                    new Vector3(-21.5f, 0.1f, 6.5f),
                    new Vector3(-17.0f, 0.1f, 0.0f)
                });

            SpawnAncientWalkerNpc(
                "ElJemCharacters/NPC_Rom_AmphitheatreWorker",
                "AncWalker_EastArenaWorker",
                "DLG_ROM_WORKER_01",
                1.48f,
                new[]
                {
                    new Vector3(18.5f, 0.1f, -4.5f),
                    new Vector3(25.5f, 0.1f, -1.5f),
                    new Vector3(25.5f, 0.1f, 2.0f),
                    new Vector3(18.5f, 0.1f, 4.5f)
                });

            SpawnAncientWalkerNpc(
                "ElJemCharacters/NPC_Rom_PorterWorker",
                "AncWalker_GalleryPorter",
                "DLG_ROM_WORKER_01",
                1.40f,
                new[]
                {
                    new Vector3(38.5f, 0.1f, -6.5f),
                    new Vector3(42.5f, 0.1f, -2.5f),
                    new Vector3(42.5f, 0.1f, 3.5f),
                    new Vector3(38.5f, 0.1f, 6.5f)
                });

            SpawnAncientWalkerNpc(
                "ElJemCharacters/CH2_WATER_CARRIER",
                "AncWalker_GalleryVendor",
                "DLG_ANC_MERCHANT",
                1.32f,
                new[]
                {
                    new Vector3(41.5f, 0.1f, 5.5f),
                    new Vector3(37.5f, 0.1f, 2.0f),
                    new Vector3(37.5f, 0.1f, -3.5f),
                    new Vector3(41.5f, 0.1f, -5.0f)
                });

            SpawnAncientWalkerNpc(
                "ElJemCharacters/CH3_WORKER_CRATE",
                "AncWalker_HypogeumCrate",
                "DLG_ANC_HYPOGEUM_WORKER",
                1.36f,
                new[]
                {
                    new Vector3(-8.5f, -4.0f, -0.8f),
                    new Vector3(2.5f, -4.0f, -0.8f),
                    new Vector3(11.0f, -4.0f, 0.0f),
                    new Vector3(2.5f, -4.0f, 0.9f),
                    new Vector3(-8.5f, -4.0f, 0.9f)
                });

            SpawnAncientWalkerNpc(
                "ElJemCharacters/CH3_WORKER_MECH",
                "AncWalker_HypogeumMachinist",
                "DLG_ROM_WORKER_01",
                1.30f,
                new[]
                {
                    new Vector3(10.0f, -4.0f, 0.7f),
                    new Vector3(0.0f, -4.0f, 0.7f),
                    new Vector3(-7.0f, -4.0f, -0.6f),
                    new Vector3(4.0f, -4.0f, -0.6f)
                });
        }

        private void ConfigureAncientGuideNpc(GameObject npc, string displayName, string roleTitle, string bio, string dialogueAssetName, string objectiveId)
        {
            if (npc == null) return;

            var beh = npc.GetComponent<NPCBehaviorController>() ?? npc.AddComponent<NPCBehaviorController>();
            var inter = npc.GetComponent<NPCInteractable>() ?? npc.AddComponent<NPCInteractable>();
            beh.enabled = true;

            DialogueData dlg = LoadDialogueByName(dialogueAssetName);
            CharacterIdentityData id = inter.Identity != null ? Instantiate(inter.Identity) : ScriptableObject.CreateInstance<CharacterIdentityData>();
            id.displayName = displayName;
            id.roleTitle = roleTitle;
            id.historicalPeriod = HistoricalPeriod.Roman238AD;
            id.historicalContextBio = bio;
            id.idleBehavior = NPCIdleBehavior.Observing;
            inter.Configure(id, dlg != null ? dlg : inter.Dialogue);

            if (npc.GetComponent<Collider>() == null)
            {
                var col = npc.AddComponent<CapsuleCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 0.9f, 0f);
                col.radius = 0.42f;
                col.height = 1.8f;
            }

            if (!string.IsNullOrEmpty(objectiveId))
                (npc.GetComponent<AncientStoryObjective>() ?? npc.AddComponent<AncientStoryObjective>()).Configure(objectiveId);
        }

        private void SpawnAncientWalkerNpc(string resourcePath, string instanceName, string dialogueAssetName, float walkSpeed, Vector3[] rawWaypoints)
        {
            if (rawWaypoints == null || rawWaypoints.Length < 2) return;
            Vector3[] snapped = new Vector3[rawWaypoints.Length];
            for (int i = 0; i < rawWaypoints.Length; i++)
                snapped[i] = SnapToFloor(rawWaypoints[i]);

            GameObject npc = SpawnNamedNpc(resourcePath, snapped[0], snapped[1], instanceName);
            if (npc == null) return;

            var beh = npc.GetComponent<NPCBehaviorController>() ?? npc.AddComponent<NPCBehaviorController>();
            var inter = npc.GetComponent<NPCInteractable>() ?? npc.AddComponent<NPCInteractable>();
            beh.enabled = true;

            DialogueData dlg = LoadDialogueByName(dialogueAssetName);
            if (dlg != null)
            {
                CharacterIdentityData id = inter.Identity != null ? inter.Identity : ScriptableObject.CreateInstance<CharacterIdentityData>();
                if (id.historicalPeriod != HistoricalPeriod.Roman238AD)
                {
                    id = Instantiate(id);
                    id.historicalPeriod = HistoricalPeriod.Roman238AD;
                }
                inter.Configure(id, dlg);
            }

            if (npc.GetComponent<Collider>() == null)
            {
                var col = npc.AddComponent<CapsuleCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 0.9f, 0f);
                col.radius = 0.40f;
                col.height = 1.8f;
            }

            var circular = npc.GetComponent<CircularNPCWalker>();
            if (circular != null) circular.enabled = false;

            var walker = npc.GetComponent<RomanWaypointWalker>() ?? npc.AddComponent<RomanWaypointWalker>();
            walker.Configure(snapped, walkSpeed, loopCircuit: true);
        }

        private void SpawnCaveaSpectatorTiers(string[] resourcePaths, int stepStride = 1)
        {
            var templates = new List<GameObject>();
            foreach (string path in resourcePaths)
            {
                var t = Resources.Load<GameObject>(path);
                if (t != null) templates.Add(t);
            }
            if (templates.Count == 0) return;

            var crowdRoot = new GameObject("Roman_Cavea_Spectators");
            spawnedProps.Add(crowdRoot);
            CrowdReactionController crowdCtrl = CrowdReactionController.EnsureExists();

            // 7 concentric elliptical cavea tiers outward from arena (a=32, b=19.5)
            float[] tierOffsets = { 3.6f, 7.6f, 11.8f, 16.0f, 20.4f, 25.0f, 29.8f };
            int[] tierCounts = { 36, 40, 44, 46, 44, 40, 36 };
            var rng = new System.Random(2380);
            int spawnedTotal = 0;

            for (int tier = 0; tier < tierOffsets.Length; tier++)
            {
                float d = tierOffsets[tier];
                int count = tierCounts[tier];
                for (int i = 0; i < count; i += Mathf.Max(1, stepStride))
                {
                    // Skip narrow radial stair aisles every 30 degrees
                    float deg = (360f / count) * i + (tier * 7.5f) + (float)(rng.NextDouble() * 3.0 - 1.5);
                    float mod30 = Mathf.Repeat(deg, 30f);
                    if (mod30 < 2.2f || mod30 > 27.8f) continue;

                    float rad = deg * Mathf.Deg2Rad;
                    float cos = Mathf.Cos(rad);
                    float sin = Mathf.Sin(rad);
                    float jitter = (float)(rng.NextDouble() * 1.4 - 0.7);
                    float rx = 32.0f + d + jitter;
                    float rz = 19.5f + d + jitter;
                    Vector3 probe = new Vector3(cos * rx, 34f, sin * rz);

                    if (Physics.Raycast(probe, Vector3.down, out RaycastHit hit, 36f, 1, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.point.y < 3.2f || hit.normal.y < 0.70f) continue;

                        GameObject template = templates[rng.Next(templates.Count)];
                        Vector3 lookDir = -hit.point;
                        lookDir.y = 0f;
                        float yawJitter = (float)(rng.NextDouble() * 16.0 - 8.0);
                        Quaternion rot = lookDir.sqrMagnitude > 0.01f
                            ? Quaternion.LookRotation(lookDir.normalized) * Quaternion.Euler(0f, yawJitter, 0f)
                            : Quaternion.identity;

                        GameObject npc = Instantiate(template, hit.point, rot, crowdRoot.transform);
                        spawnedTotal++;
                        npc.name = $"Spec_T{tier + 1}_{spawnedTotal}_{template.name}";

                        // Mix seated spectators on lower/mid tiers with standing spectators in upper tiers
                        bool seated = tier <= 2 && rng.NextDouble() < 0.68;
                        crowdCtrl.RegisterSpectator(npc, seated, template.name);
                    }
                }
            }

            crowdCtrl.ForceRefreshLods();
        }

        private GameObject SpawnNamedNpc(string resourcePath, Vector3 approxPos, Vector3 lookTarget, string instanceName)
        {
            GameObject template = Resources.Load<GameObject>(resourcePath);
            if (template == null)
                return null;

            Vector3 floorPos = SnapToFloor(approxPos);
            Vector3 dir = lookTarget - floorPos;
            dir.y = 0f;
            Quaternion rot = dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir.normalized) : Quaternion.identity;

            GameObject npc = Instantiate(template, floorPos, rot);
            npc.name = instanceName;
            spawnedCast.Add(npc);
            return npc;
        }

        private void SpawnRingCastFromPaths(string[] paths, Vector3 center, float radius, int count, string prefix)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject template = Resources.Load<GameObject>(paths[i % paths.Length]);
                if (template == null) continue;
                float angle = (360f / count) * i + 15f;
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                Vector3 pos = SnapToFloor(center + offset);
                Vector3 lookDir = center - pos;
                lookDir.y = 0f;
                Quaternion rot = lookDir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(lookDir.normalized) : Quaternion.identity;
                GameObject npc = Instantiate(template, pos, rot);
                npc.name = $"{prefix}_{i + 1}_{template.name}";
                spawnedCast.Add(npc);
            }
        }

        public void StartArenaBattle()
        {
            if (isComparisonScene)
            {
                ElJemStoryState.EnsureExists().BeginGladiatorLionMission();
                return;
            }
            BeginRomanGladiatorMission();
        }

        public void StartFreeExplore()
        {
            ElJemAudioManager.Instance?.PlayUiClick();
            Time.timeScale = 1f;
            ElJemAudioManager.Instance?.SetDucked(false);
            stage = FlowStage.FreeExplore;
            menuCanvas.enabled = false;
            menuPanel.SetActive(false);
            hud.SetVisible(true);
            hud.SetControlHints(false);
            cameraRig?.SetMenuOrbit(false);
            SetGameplayInputLocked(false);
            playerCombat.CombatEnabled = false;
        }

        private void PopulateActiveSiteCast(bool arenaCrowd = false)
        {
            if (activeSite == null) return;
            if (activeSite.presentDay) PopulatePresentDaySceneObjects();
            else PopulateRomanCast(false);
        }

        private void HandlePlayerHitLanded(int damage, Vector3 worldPos)
        {
            score += damage;
            hud.SetScore(score);
            hud.SpawnWorldPopup("-" + damage, worldPos, new Color(0.98f, 0.80f, 0.34f, 1f));
            CrowdAudioController.Instance?.TriggerPlayerHitReaction();
            CrowdReactionController.Instance?.TriggerWaveReaction(0.45f, cheerStrong: true);
        }

        private void HandlePlayerDodged()
        {
            CrowdAudioController.Instance?.TriggerPlayerDodgeReaction();
            CrowdReactionController.Instance?.TriggerWaveReaction(0.32f, cheerStrong: false);
        }

        private void HandlePlayerDamaged(ElJemCombatant _, float damage)
        {
            hud?.ApplyDamageFlash();
            if (playerController != null)
                hud?.SpawnWorldPopup("-" + Mathf.RoundToInt(damage), playerController.transform.position + Vector3.up * 1.8f, new Color(0.95f, 0.25f, 0.20f, 1f));
        }

        private void HandlePlayerHealthChanged(ElJemCombatant _, float value, float maxValue)
        {
            if (hud == null) return;
            hud.SetHealth(maxValue <= 0f ? 0f : Mathf.Clamp01(value / maxValue) * hud.MaxHealthValue);
        }

        private void HandlePlayerDied(ElJemCombatant _)
        {
            if (stage == FlowStage.Defeat) return;

            stage = FlowStage.Defeat;
            playerCombat.CombatEnabled = false;
            SetGameplayInputLocked(true);
            cameraRig?.SetMenuOrbit(true);
            hud.SetVisible(false);
            CrowdAudioController.Instance?.SetCrowdState(ArenaCrowdState.Defeat);

            ShowOverlayScreen(
                "FALLEN IN THE ARENA",
                $"Defeated by the Numidian Lion  ·  Time: {runTimer:F1}s",
                "Fight Lion Again",
                "Return to El Jem",
                "Restart Scene",
                BeginRomanGladiatorMission,
                () => ElJemStoryState.EnsureExists().ReturnToPresentDayEntrance(),
                RestartScene,
                showVolumeSliders: false,
                hint: "Press Enter to fight again");
        }

        private void CompleteVictory()
        {
            if (stage == FlowStage.Victory) return;

            stage = FlowStage.Victory;
            playerCombat.CombatEnabled = false;
            playerController?.TriggerVictoryAnimation();
            hud.ShowMilestoneBanner("VICTOR OF THYSDRUS!");
            ElJemStoryState.EnsureExists().MarkGladiatorMissionCompleted();
            CrowdAudioController.Instance?.SetCrowdState(ArenaCrowdState.Victory);
            CrowdReactionController.Instance?.SetReactionState(CrowdReactionState.CelebratingVictory);
            StartCoroutine(ShowVictoryAfterDelay());
        }

        private IEnumerator ShowVictoryAfterDelay()
        {
            SetGameplayInputLocked(true);
            hud.SetVisible(false);
            if (cameraRig != null) cameraRig.enabled = false;
            Camera cam = cameraRig != null ? cameraRig.GetComponent<Camera>() : Camera.main;

            cinematicOverlay.SetActive(true);
            if (cinematicTimerText != null) cinematicTimerText.text = "HISTORICAL CONCLUSION · THYSDRUS";
            if (cinematicHeaderText != null) cinematicHeaderText.text = "VICTOR OF THE ARENA";
            if (cinematicCaptionText != null) cinematicCaptionText.text = "Thirty thousand spectators erupt across the limestone tiers of Thysdrus.";

            NarratorAudioController.EnsureExists().PlayNarratorClip(
                "NAR_VICTORY",
                "The arena falls silent once more. Though this duel represents a Roman venatio rather than a recorded match at El Jem, the monument itself endures—testimony to the civic ambition and engineering of ancient Thysdrus.",
                "Documentary Narrator");

            Vector3 focus = playerController != null ? playerController.transform.position + Vector3.up * 1.2f : Vector3.up * 1.2f;
            float elapsed = 0f;
            const float victoryCinematicSeconds = 6.4f;
            while (elapsed < victoryCinematicSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                if (elapsed > 3.0f && cinematicCaptionText != null)
                    cinematicCaptionText.text = "Returning to present-day El Jem to choose your next historical exploration...";

                if (cam != null)
                {
                    float ang = elapsed * 26f * Mathf.Deg2Rad;
                    Vector3 offset = new Vector3(Mathf.Cos(ang) * 6.8f, 2.6f + elapsed * 0.22f, Mathf.Sin(ang) * 6.8f);
                    Vector3 pos = focus + offset;
                    cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(focus - pos));
                }
                yield return null;
            }

            cinematicOverlay.SetActive(false);

            if (!isComparisonScene)
            {
                ElJemStoryState.EnsureExists().ReturnToPresentAfterVictory();
                yield break;
            }

            if (cameraRig != null)
            {
                cameraRig.enabled = true;
                cameraRig.SetMenuOrbit(true);
            }

            ShowOverlayScreen(
                "VICTOR OF THYSDRUS",
                $"Representative Venatio Complete  ·  Score: {score}  ·  Time: {runTimer:F1}s",
                "Return to El Jem (2026)",
                "Fight Lion Again",
                "Watch Flashback Again",
                () => ElJemStoryState.EnsureExists().ReturnToPresentAfterVictory(),
                BeginRomanGladiatorMission,
                () => ElJemStoryState.EnsureExists().BeginRomanFlashbackFromCavea(Vector3.zero, Quaternion.identity),
                showVolumeSliders: false,
                hint: "Return to present-day El Jem or fight again");
        }

        private void ShowTitleScreen()
        {
            stage = FlowStage.Title;
            SetGameplayInputLocked(true);
            cameraRig?.SetMenuOrbit(true);
            playerCombat.CombatEnabled = false;
            hud.SetVisible(false);

            ShowOverlayScreen(
                "EL JEM — HISTORICAL COMPARISON",
                "Explore the present-day monument or jump directly into the Roman arena.",
                "Present Day (2026)",
                "Roman Gladiator vs Lion",
                "Switch Era",
                StartFreeExplore,
                StartArenaBattle,
                SwitchEraFromMenu,
                showVolumeSliders: false,
                hint: "Press Space / Enter for Arena Combat");
        }

        private void EnterPause()
        {
            stageBeforePause = stage;
            stage = FlowStage.Paused;
            Time.timeScale = 0f;
            ElJemAudioManager.Instance?.SetDucked(true);
            NarratorAudioController.Instance?.PauseVoice();
            SetGameplayInputLocked(true);
            playerCombat.CombatEnabled = false;

            ElJemStoryState story = ElJemStoryState.EnsureExists();
            bool isPresent = activeSite != null && activeSite.presentDay;
            bool inAncientExplore = !isPresent && story.RomanMode == RomanSceneMode.AncientExploration;

            string secondaryLabel;
            UnityEngine.Events.UnityAction secondaryAction;

            if (inAncientExplore)
            {
                secondaryLabel = "Switch Era (Present Day)";
                secondaryAction = () =>
                {
                    Time.timeScale = 1f;
                    story.ReturnToPresentDayEntrance(showEraChoice: false);
                };
            }
            else if (isPresent && story.HasCompletedGladiatorMission)
            {
                secondaryLabel = "Explore Ancient Thysdrus";
                secondaryAction = () =>
                {
                    Time.timeScale = 1f;
                    story.BeginAncientExploration();
                };
            }
            else if (isPresent)
            {
                secondaryLabel = "Jump to Roman Gladiator Mission";
                secondaryAction = () =>
                {
                    Time.timeScale = 1f;
                    story.BeginGladiatorLionMission();
                };
            }
            else
            {
                secondaryLabel = "Return to Present-Day El Jem";
                secondaryAction = () =>
                {
                    Time.timeScale = 1f;
                    story.ReturnToPresentDayEntrance();
                };
            }

            ShowOverlayScreen(
                "PAUSED",
                isPresent ? "Current Scene: PresentDay_ElJem (2026)"
                          : (inAncientExplore ? "Current Mode: Ancient Thysdrus Exploration (238 AD)" : "Current Scene: Roman_ElJem (238 AD)"),
                "Resume",
                secondaryLabel,
                story.HasCompletedGladiatorMission ? "Choose Era" : "Restart Scene",
                ResumeFromPause,
                secondaryAction,
                story.HasCompletedGladiatorMission
                    ? (UnityEngine.Events.UnityAction)(() =>
                    {
                        Time.timeScale = 1f;
                        ElJemAudioManager.Instance?.SetDucked(false);
                        NarratorAudioController.Instance?.ResumeVoice();
                        menuPanel.SetActive(false);
                        stage = stageBeforePause;
                        ShowEraChoiceModal();
                    })
                    : RestartScene,
                showVolumeSliders: true,
                hint: "Press Esc to resume");
        }

        private void ResumeFromPause()
        {
            ElJemAudioManager.Instance?.PlayUiClick();
            Time.timeScale = 1f;
            ElJemAudioManager.Instance?.SetDucked(false);
            NarratorAudioController.Instance?.ResumeVoice();
            stage = stageBeforePause;
            menuCanvas.enabled = false;
            menuPanel.SetActive(false);
            SetGameplayInputLocked(false);
            playerCombat.CombatEnabled = stage == FlowStage.ArenaCombat;
        }

        private void SwitchEraFromMenu()
        {
            SwitchHistoricalEra();
            ShowTitleScreen();
        }

        private void SwitchHistoricalEra()
        {
            ElJemAudioManager.Instance?.PlayUiClick();
            ElJemSite target = activeSite == romanSite && presentSite != null ? presentSite : romanSite;
            if (target == null) return;
            ActivateSite(target);
            TeleportPlayerToSiteDestination(0);
        }

        private void ActivateSite(ElJemSite target)
        {
            if (romanSite != null) romanSite.gameObject.SetActive(target == romanSite);
            if (presentSite != null) presentSite.gameObject.SetActive(target == presentSite);
            activeSite = target;
            activeSite.Prepare();
            hud?.SetSite(activeSite);
            visuals?.Initialize(activeSite.presentDay, activeSite.transform, activeSite.destinations);
            var appearance = playerController.GetComponent<PlayerAppearanceController>();
            if (appearance != null)
                appearance.ApplyPeriodImmediate(activeSite.presentDay ? HistoricalPeriod.Modern2026 : HistoricalPeriod.Roman238AD);
            PopulateActiveSiteCast();
        }

        private void TeleportPlayerToSiteDestination(int index)
        {
            if (activeSite == null || activeSite.destinations == null || activeSite.destinations.Length == 0)
                return;
            index = Mathf.Clamp(index, 0, activeSite.destinations.Length - 1);
            WalkDestination dest = activeSite.destinations[index];
            activeSite.ShowDestination(dest);

            Vector3 floor = SnapToFloor(activeSite.transform.TransformPoint(dest.floor)) + Vector3.up * 0.08f;
            Vector3 facing = activeSite.transform.TransformDirection(dest.facing);
            facing.y = 0f;
            Quaternion rot = facing.sqrMagnitude > 0.001f ? Quaternion.LookRotation(facing.normalized) : Quaternion.identity;
            playerController.TeleportTo(floor, rot);
            cameraRig?.SetTarget(playerController.transform);
        }

        private void UpdateNearestEnemyRadar()
        {
            Transform nearest = null;
            float bestDist = float.MaxValue;
            Vector3 p = playerController.transform.position;
            for (int i = 0; i < activeEnemies.Count; i++)
            {
                ElJemCombatant e = activeEnemies[i];
                if (e == null || e.IsDead) continue;
                float d = (e.transform.position - p).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    nearest = e.transform;
                }
            }
            hud?.SetTrackedTarget(nearest);
        }

        private static Vector3 SnapToFloor(Vector3 pos)
        {
            // Probe from +1.6m above pos first so NPCs under vaulted gallery roofs don't snap onto the ceiling above them
            if (Physics.Raycast(pos + Vector3.up * 1.6f, Vector3.down, out RaycastHit hit, 14f, 1, QueryTriggerInteraction.Ignore))
                return hit.point;
            if (pos.y >= -1.0f && Physics.Raycast(pos + Vector3.up * 4.0f, Vector3.down, out hit, 14f, 1, QueryTriggerInteraction.Ignore))
                return hit.point;
            return pos;
        }

        private static GameObject CreateBeaconVisual(Vector3 pos, Color color, float scale)
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(marker.GetComponent<Collider>());
            marker.transform.position = pos;
            marker.transform.localScale = Vector3.one * scale;
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
            if (unlit != null)
            {
                var mat = new Material(unlit);
                SetMatColor(mat, color);
                marker.GetComponent<Renderer>().sharedMaterial = mat;
            }
            return marker;
        }

        private static void SetMatColor(Material mat, Color color)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            else mat.color = color;
        }

        private void ClearEnemies()
        {
            for (int i = 0; i < activeEnemies.Count; i++)
            {
                if (activeEnemies[i] != null)
                {
                    activeEnemies[i].OnDied -= HandleLionDied;
                    Destroy(activeEnemies[i].gameObject);
                }
            }
            activeEnemies.Clear();
        }

        private void ClearCastAndProps()
        {
            for (int i = 0; i < spawnedCast.Count; i++)
                if (spawnedCast[i] != null) Destroy(spawnedCast[i]);
            spawnedCast.Clear();

            for (int i = 0; i < spawnedProps.Count; i++)
                if (spawnedProps[i] != null) Destroy(spawnedProps[i]);
            spawnedProps.Clear();
        }

        private void RestartScene()
        {
            ElJemAudioManager.Instance?.PlayUiClick();
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void SetGameplayInputLocked(bool locked)
        {
            if (playerController != null)
                playerController.SetMovementLocked(locked);
            if (cameraRig != null)
                cameraRig.SetInputLocked(locked);
        }

        private static void EnsureEventSystemExists()
        {
            EventSystem[] systems = FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
            if (systems != null && systems.Length > 0)
            {
                for (int i = 1; i < systems.Length; i++)
                    Destroy(systems[i].gameObject);
                return;
            }
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildCinematicOverlay()
        {
            Sprite sprite = ElJemEnemyHealthBar.GetWhiteSprite();
            cinematicOverlay = new GameObject("CinematicOverlay");
            cinematicOverlay.transform.SetParent(menuCanvas.transform, false);
            var rt = cinematicOverlay.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var bottomBar = CreateRect(cinematicOverlay.transform, "BottomLetterbox", Vector2.zero, new Vector2(0f, 155f));
            bottomBar.anchorMin = new Vector2(0f, 0f);
            bottomBar.anchorMax = new Vector2(1f, 0f);
            bottomBar.pivot = new Vector2(0.5f, 0f);
            bottomBar.anchoredPosition = Vector2.zero;
            var barImg = bottomBar.gameObject.AddComponent<Image>();
            barImg.sprite = sprite;
            barImg.color = new Color(0.05f, 0.04f, 0.03f, 0.86f);

            cinematicHeaderText = CreateText(bottomBar, "CinHeader", "THYSDRUS — 238 AD", new Vector2(0f, 34f), 26, FontStyle.Bold, new Color(0.95f, 0.78f, 0.38f, 1f));
            cinematicCaptionText = CreateText(bottomBar, "CinCaption", "", new Vector2(0f, -12f), 20, FontStyle.Normal, new Color(0.96f, 0.93f, 0.86f, 1f));
            cinematicCaptionText.rectTransform.sizeDelta = new Vector2(1280f, 52f);
            cinematicCaptionText.horizontalOverflow = HorizontalWrapMode.Wrap;

            cinematicTimerText = CreateText(cinematicOverlay.transform, "CinTimer", "HISTORICAL FLASHBACK", new Vector2(0f, 470f), 16, FontStyle.Bold, new Color(0.95f, 0.84f, 0.56f, 0.95f));
            cinematicOverlay.SetActive(false);
        }

        private void BuildMenu()
        {
            Sprite sprite = ElJemEnemyHealthBar.GetWhiteSprite();
            GameObject canvasObject = new GameObject("Game Flow Canvas");
            canvasObject.transform.SetParent(transform, false);
            menuCanvas = canvasObject.AddComponent<Canvas>();
            menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            menuCanvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            RectTransform panel = CreateRect(canvasObject.transform, "MenuPanel", Vector2.zero, new Vector2(780f, 440f));
            menuPanel = panel.gameObject;
            Image panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = sprite;
            panelImage.color = new Color(0.10f, 0.08f, 0.06f, 0.90f);

            titleText = CreateText(panel, "Title", string.Empty, new Vector2(0f, 145f), 42, FontStyle.Bold, new Color(0.93f, 0.74f, 0.36f, 1f));
            subtitleText = CreateText(panel, "Subtitle", string.Empty, new Vector2(0f, 75f), 20, FontStyle.Normal, new Color(0.95f, 0.91f, 0.84f, 1f));
            subtitleText.rectTransform.sizeDelta = new Vector2(680f, 70f);
            subtitleText.horizontalOverflow = HorizontalWrapMode.Wrap;

            primaryButton = CreateButton(panel, "PrimaryButton", new Vector2(-230f, -35f), new Vector2(220f, 54f), "Start", new Color(0.62f, 0.28f, 0.14f, 0.98f));
            secondaryButton = CreateButton(panel, "SecondaryButton", new Vector2(0f, -35f), new Vector2(220f, 54f), "Explore", new Color(0.24f, 0.21f, 0.17f, 0.96f));
            tertiaryButton = CreateButton(panel, "TertiaryButton", new Vector2(230f, -35f), new Vector2(220f, 54f), "Restart", new Color(0.24f, 0.21f, 0.17f, 0.96f));

            settingsRow = new GameObject("SettingsRow");
            settingsRow.transform.SetParent(panel, false);
            var settingsRect = settingsRow.AddComponent<RectTransform>();
            settingsRect.anchoredPosition = new Vector2(0f, -120f);
            settingsRect.sizeDelta = new Vector2(720f, 70f);
            voiceSlider = CreateLabeledSlider(settingsRect, "Voice Vol", new Vector2(-235f, 0f), ElJemAudioManager.EnsureExists().VoiceVolume, v => ElJemAudioManager.Instance?.SetVoiceVolume(v));
            musicSlider = CreateLabeledSlider(settingsRect, "Ambience Vol", new Vector2(0f, 0f), ElJemAudioManager.EnsureExists().AmbienceVolume, v => ElJemAudioManager.Instance?.SetAmbienceVolume(v));
            sfxSlider = CreateLabeledSlider(settingsRect, "SFX Vol", new Vector2(235f, 0f), ElJemAudioManager.EnsureExists().SfxVolume, v => ElJemAudioManager.Instance?.SetSfxVolume(v));

            promptHintText = CreateText(panel, "PromptHint", string.Empty, new Vector2(0f, -180f), 16, FontStyle.Bold, new Color(0.91f, 0.78f, 0.52f, 1f));

            RectTransform curtainRect = CreateRect(canvasObject.transform, "FadeCurtain", Vector2.zero, Vector2.zero);
            curtainRect.anchorMin = Vector2.zero;
            curtainRect.anchorMax = Vector2.one;
            curtainRect.offsetMin = Vector2.zero;
            curtainRect.offsetMax = Vector2.zero;
            fadeCurtain = curtainRect.gameObject.AddComponent<Image>();
            fadeCurtain.sprite = sprite;
            fadeCurtain.color = new Color(0.06f, 0.04f, 0.03f, 0f);
            fadeCurtain.raycastTarget = false;
        }

        private void BuildEraChoiceModal()
        {
            if (menuCanvas == null) return;
            Sprite sprite = ElJemEnemyHealthBar.GetWhiteSprite();

            RectTransform card = CreateRect(menuCanvas.transform, "EraChoicePanel", Vector2.zero, new Vector2(880f, 430f));
            eraChoicePanel = card.gameObject;
            Image cardBg = eraChoicePanel.AddComponent<Image>();
            cardBg.sprite = sprite;
            cardBg.color = new Color(0.09f, 0.07f, 0.05f, 0.95f);

            Text header = CreateText(card, "EraChoiceTitle", "Would you like to continue exploring El Jem?", new Vector2(0f, 152f), 30, FontStyle.Bold, new Color(0.95f, 0.78f, 0.40f, 1f));
            header.rectTransform.sizeDelta = new Vector2(800f, 46f);

            Text sub = CreateText(card, "EraChoiceSubtitle", "Your gladiator triumph is recorded. Choose which era of the amphitheatre to explore freely:", new Vector2(0f, 102f), 17, FontStyle.Normal, new Color(0.92f, 0.89f, 0.82f, 1f));
            sub.rectTransform.sizeDelta = new Vector2(780f, 36f);

            // Option 1: Present Day
            RectTransform presentCard = CreateRect(card, "PresentDayOption", new Vector2(-210f, -18f), new Vector2(380f, 165f));
            Image pImg = presentCard.gameObject.AddComponent<Image>();
            pImg.sprite = sprite;
            pImg.color = new Color(0.17f, 0.15f, 0.13f, 0.96f);
            CreateText(presentCard, "Title", "Present Day", new Vector2(0f, 48f), 22, FontStyle.Bold, new Color(0.94f, 0.85f, 0.62f, 1f));
            Text pDesc = CreateText(presentCard, "Desc", "Explore the archaeological monument as it exists today.", new Vector2(0f, -8f), 15, FontStyle.Normal, new Color(0.90f, 0.88f, 0.84f, 1f));
            pDesc.rectTransform.sizeDelta = new Vector2(330f, 64f);
            pDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            Button pBtn = CreateButton(presentCard, "ChoosePresentBtn", new Vector2(0f, -54f), new Vector2(280f, 42f), "Explore Present-Day El Jem", new Color(0.28f, 0.36f, 0.42f, 1f));
            pBtn.onClick.AddListener(CloseEraChoiceToPresentDay);

            // Option 2: Ancient Thysdrus
            RectTransform ancientCard = CreateRect(card, "AncientOption", new Vector2(210f, -18f), new Vector2(380f, 165f));
            Image aImg = ancientCard.gameObject.AddComponent<Image>();
            aImg.sprite = sprite;
            aImg.color = new Color(0.22f, 0.14f, 0.10f, 0.96f);
            CreateText(ancientCard, "Title", "Ancient Thysdrus", new Vector2(0f, 48f), 22, FontStyle.Bold, new Color(0.97f, 0.78f, 0.38f, 1f));
            Text aDesc = CreateText(ancientCard, "Desc", "Experience a reconstructed Roman-period amphitheatre and discover how people lived and worked there.", new Vector2(0f, -8f), 15, FontStyle.Normal, new Color(0.94f, 0.90f, 0.84f, 1f));
            aDesc.rectTransform.sizeDelta = new Vector2(330f, 64f);
            aDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            Button aBtn = CreateButton(ancientCard, "ChooseAncientBtn", new Vector2(0f, -54f), new Vector2(280f, 42f), "Explore Ancient El Jem", new Color(0.68f, 0.32f, 0.14f, 1f));
            aBtn.onClick.AddListener(ChooseAncientExploration);

            CreateText(card, "EraChoiceHint", "You can revisit your Field Journal (Tab) or switch back via the Pause menu (Esc) anytime.", new Vector2(0f, -155f), 14, FontStyle.Italic, new Color(0.84f, 0.78f, 0.66f, 0.95f));
            eraChoicePanel.SetActive(false);
        }

        public void ShowEraChoiceModal()
        {
            if (eraChoicePanel == null) BuildEraChoiceModal();
            if (eraChoicePanel == null) return;

            stage = FlowStage.Paused;
            stageBeforePause = FlowStage.FreeExplore;
            menuCanvas.enabled = true;
            if (menuPanel != null) menuPanel.SetActive(false);
            eraChoicePanel.SetActive(true);
            SetGameplayInputLocked(true);
        }

        private void CloseEraChoiceToPresentDay()
        {
            ElJemAudioManager.Instance?.PlayUiClick();
            if (eraChoicePanel != null) eraChoicePanel.SetActive(false);
            menuCanvas.enabled = false;
            stage = FlowStage.FreeExplore;
            SetGameplayInputLocked(false);
            cameraRig?.SetMenuOrbit(false);
            hud?.ShowMilestoneBanner("PRESENT-DAY EL JEM — FREE EXPLORATION");
            NarratorAudioController.Instance?.PlayNarratorClip(
                "NAR_EPILOGUE",
                "Returning to modern El Jem, the amphitheatre stands quiet under the Tunisian sky. Feel free to explore any remaining locations or press Tab to review your Field Journal.",
                "Documentary Narrator");
        }

        private void ChooseAncientExploration()
        {
            ElJemAudioManager.Instance?.PlayUiClick();
            if (eraChoicePanel != null) eraChoicePanel.SetActive(false);
            menuCanvas.enabled = false;
            ElJemStoryState.EnsureExists().BeginAncientExploration();
        }

        private void ShowOverlayScreen(
            string title,
            string subtitle,
            string primaryLabel,
            string secondaryLabel,
            string tertiaryLabel,
            UnityEngine.Events.UnityAction primaryAction,
            UnityEngine.Events.UnityAction secondaryAction,
            UnityEngine.Events.UnityAction tertiaryAction,
            bool showVolumeSliders,
            string hint)
        {
            menuCanvas.enabled = true;
            menuPanel.SetActive(true);
            titleText.text = title;
            subtitleText.text = subtitle;
            promptHintText.text = hint ?? string.Empty;

            BindButton(primaryButton, primaryLabel, primaryAction);
            BindButton(secondaryButton, secondaryLabel, secondaryAction);
            BindButton(tertiaryButton, tertiaryLabel, tertiaryAction);

            if (settingsRow != null)
            {
                settingsRow.SetActive(showVolumeSliders);
                if (showVolumeSliders && ElJemAudioManager.Instance != null)
                {
                    voiceSlider?.SetValueWithoutNotify(ElJemAudioManager.Instance.VoiceVolume);
                    musicSlider.SetValueWithoutNotify(ElJemAudioManager.Instance.AmbienceVolume);
                    sfxSlider.SetValueWithoutNotify(ElJemAudioManager.Instance.SfxVolume);
                }
            }
        }

        private static void BindButton(Button btn, string label, UnityEngine.Events.UnityAction action)
        {
            btn.gameObject.SetActive(action != null);
            if (action == null) return;
            Text txt = btn.GetComponentInChildren<Text>();
            if (txt != null) txt.text = label;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }

        private static Slider CreateLabeledSlider(Transform parent, string label, Vector2 pos, float initialValue, UnityEngine.Events.UnityAction<float> onChanged)
        {
            Sprite sprite = ElJemEnemyHealthBar.GetWhiteSprite();
            RectTransform root = CreateRect(parent, label + "_Group", pos, new Vector2(260f, 54f));
            CreateText(root, "Label", label, new Vector2(0f, 16f), 15, FontStyle.Bold, new Color(0.95f, 0.90f, 0.80f, 1f));

            RectTransform sliderRect = CreateRect(root, "Slider", new Vector2(0f, -10f), new Vector2(240f, 20f));
            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;

            RectTransform bg = CreateRect(sliderRect, "Bg", Vector2.zero, Vector2.zero);
            bg.anchorMin = Vector2.zero;
            bg.anchorMax = Vector2.one;
            bg.offsetMin = Vector2.zero;
            bg.offsetMax = Vector2.zero;
            var bgImg = bg.gameObject.AddComponent<Image>();
            bgImg.sprite = sprite;
            bgImg.color = new Color(0.22f, 0.18f, 0.14f, 1f);

            RectTransform fillArea = CreateRect(sliderRect, "FillArea", Vector2.zero, Vector2.zero);
            fillArea.anchorMin = Vector2.zero;
            fillArea.anchorMax = Vector2.one;
            fillArea.offsetMin = Vector2.zero;
            fillArea.offsetMax = Vector2.zero;
            RectTransform fill = CreateRect(fillArea, "Fill", Vector2.zero, Vector2.zero);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            var fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.sprite = sprite;
            fillImg.color = new Color(0.86f, 0.62f, 0.24f, 1f);
            slider.fillRect = fill;

            RectTransform handle = CreateRect(sliderRect, "Handle", Vector2.zero, new Vector2(18f, 24f));
            var handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.sprite = sprite;
            handleImg.color = new Color(0.98f, 0.94f, 0.86f, 1f);
            slider.handleRect = handle;
            slider.targetGraphic = handleImg;

            slider.SetValueWithoutNotify(initialValue);
            slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        private static Button CreateButton(Transform parent, string name, Vector2 anchoredPos, Vector2 size, string label, Color bg)
        {
            RectTransform rect = CreateRect(parent, name, anchoredPos, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = ElJemEnemyHealthBar.GetWhiteSprite();
            image.color = bg;

            Button button = rect.gameObject.AddComponent<Button>();
            ColorBlock cb = button.colors;
            cb.highlightedColor = bg * 1.25f;
            cb.pressedColor = bg * 0.8f;
            button.colors = cb;

            Text text = CreateText(rect, name + "Text", label, Vector2.zero, 17, FontStyle.Bold, Color.white);
            text.rectTransform.sizeDelta = size - new Vector2(16f, 8f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            return button;
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 anchoredPos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
            return rect;
        }

        private static Text CreateText(Transform parent, string name, string content, Vector2 anchoredPos, int fontSize, FontStyle style, Color color)
        {
            RectTransform rect = CreateRect(parent, name, anchoredPos, new Vector2(680f, 60f));
            Text text = rect.gameObject.AddComponent<Text>();
            text.text = content;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = color;
            return text;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            DialogueUIController.OnDialogueConcludedFlashback -= HandleDialogueConcludedFlashback;
            ElJemStoryState.OnDiscoveryProgressChanged -= UpdateExplorationRadarTarget;
            if (playerCombatant != null)
            {
                playerCombatant.OnHealthChanged -= HandlePlayerHealthChanged;
                playerCombatant.OnDamaged -= HandlePlayerDamaged;
                playerCombatant.OnDied -= HandlePlayerDied;
            }
            if (playerCombat != null)
            {
                playerCombat.OnHitLanded -= HandlePlayerHitLanded;
                playerCombat.OnDodged -= HandlePlayerDodged;
            }
        }
    }
}
