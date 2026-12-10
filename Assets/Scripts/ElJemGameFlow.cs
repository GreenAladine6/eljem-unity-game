using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ElJem.Characters.Player;
using ElJem.Characters.Timeline;

namespace ElJem
{
    public sealed class ElJemGameFlow : MonoBehaviour
    {
        public enum FlowStage
        {
            Title,
            ArenaCombat,
            FreeExplore,
            Paused,
            Victory,
            Defeat
        }

        private FlowStage stage = FlowStage.Title;
        private FlowStage stageBeforePause = FlowStage.ArenaCombat;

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

        private int currentWave;
        private const int TotalWaves = 3;
        private int score;
        private int kills;
        private float runTimer;
        private bool waveTransitionPending;
        private float lastPlayerHealth;

        private readonly List<ElJemCombatant> activeEnemies = new List<ElJemCombatant>();
        private readonly List<GameObject> spawnedCast = new List<GameObject>();
        private readonly List<GameObject> healingOrbs = new List<GameObject>();

        private Canvas menuCanvas;
        private GameObject menuPanel;
        private Text titleText;
        private Text subtitleText;
        private Text promptHintText;
        private Button primaryButton;
        private Button secondaryButton;
        private Button tertiaryButton;
        private GameObject settingsRow;
        private Slider musicSlider;
        private Slider sfxSlider;
        private Image fadeCurtain;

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

            EnsureEventSystemExists();
            ElJemAudioManager.EnsureExists();

            playerCombatant = playerController.gameObject.GetComponent<ElJemCombatant>()
                           ?? playerController.gameObject.AddComponent<ElJemCombatant>();
            playerCombatant.Configure(CombatTeam.Player, 100f);
            playerCombatant.OnHealthChanged += HandlePlayerHealthChanged;
            playerCombatant.OnDamaged += HandlePlayerDamaged;
            playerCombatant.OnDied += HandlePlayerDied;
            lastPlayerHealth = playerCombatant.Health;

            if (playerController.GetComponent<ElJemHitFeedback>() == null)
                playerController.gameObject.AddComponent<ElJemHitFeedback>();

            playerCombat = playerController.gameObject.GetComponent<ElJemPlayerCombat>()
                        ?? playerController.gameObject.AddComponent<ElJemPlayerCombat>();
            playerCombat.Initialize(cameraRig);
            playerCombat.CombatEnabled = false;
            playerCombat.OnHitLanded += HandlePlayerHitLanded;

            PopulateActiveSiteCast();

            hud.SetHealth(100f);
            hud.SetVisible(false);

            BuildMenu();
            hud.SetControlHints(false);
            ShowTitleScreen();
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;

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
                    StartArenaBattle();
                return;
            }

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (stage == FlowStage.Paused)
                    ResumeFromPause();
                else if (stage == FlowStage.ArenaCombat || stage == FlowStage.FreeExplore)
                    EnterPause();
                return;
            }

            if (kb != null && kb.f9Key.wasPressedThisFrame && (stage == FlowStage.ArenaCombat || stage == FlowStage.FreeExplore))
            {
                SwitchHistoricalEra();
                return;
            }

            if (stage == FlowStage.ArenaCombat)
            {
                runTimer += Time.deltaTime;
                UpdateHealingOrbs();
                UpdateNearestEnemyRadar();

                if (!waveTransitionPending && CountAliveEnemies() == 0)
                {
                    if (currentWave < TotalWaves)
                        StartCoroutine(NextWaveRoutine());
                    else
                        CompleteVictory();
                }
            }
            else if (stage == FlowStage.FreeExplore)
            {
                UpdateHealingOrbs();
            }
        }

        public void StartArenaBattle()
        {
            if (stage != FlowStage.Title && stage != FlowStage.Victory && stage != FlowStage.Defeat
                && stage != FlowStage.FreeExplore && stage != FlowStage.Paused)
                return;

            ElJemAudioManager.Instance?.PlayUiClick();
            Time.timeScale = 1f;
            ElJemAudioManager.Instance?.SetDucked(false);
            // Move out of the title state before starting the transition so keyboard input
            // cannot start a second copy while the button callback is still running.
            stage = FlowStage.ArenaCombat;
            menuCanvas.enabled = false;
            menuPanel.SetActive(false);
            SetGameplayInputLocked(true);
            StartCoroutine(TransitionToArenaRoutine());
        }

        public void StartFreeExplore()
        {
            if (stage != FlowStage.Title && stage != FlowStage.Victory && stage != FlowStage.Defeat)
                return;

            ElJemAudioManager.Instance?.PlayUiClick();
            stage = FlowStage.FreeExplore;
            menuCanvas.enabled = false;
            menuPanel.SetActive(false);
            SetGameplayInputLocked(true);
            StartCoroutine(TransitionToExploreRoutine());
        }

        private IEnumerator TransitionToArenaRoutine()
        {
            yield return FadeCurtain(0f, 1f, 0.22f);

            ClearEnemies();
            ClearOrbs();

            if (romanSite != null && activeSite != romanSite)
                ActivateSite(romanSite);

            stage = FlowStage.ArenaCombat;
            currentWave = 0;
            score = 0;
            kills = 0;
            runTimer = 0f;
            waveTransitionPending = false;

            playerCombat.Revive();
            lastPlayerHealth = playerCombatant.Health;
            TeleportPlayerToSiteDestination(0);

            menuCanvas.enabled = false;
            menuPanel.SetActive(false);
            hud.SetVisible(true);
            hud.SetControlHints(true);
            hud.SetHealth(playerCombatant.MaxHealth);
            hud.SetScore(0);
            cameraRig?.SetMenuOrbit(false);
            SetGameplayInputLocked(false);
            playerCombat.CombatEnabled = true;

            yield return FadeCurtain(1f, 0f, 0.25f);
            StartCoroutine(NextWaveRoutine());
        }

        private IEnumerator TransitionToExploreRoutine()
        {
            yield return FadeCurtain(0f, 1f, 0.22f);

            ClearEnemies();
            ClearOrbs();

            stage = FlowStage.FreeExplore;
            menuCanvas.enabled = false;
            menuPanel.SetActive(false);
            hud.SetVisible(true);
            hud.SetControlHints(false);
            hud.SetWave(0, TotalWaves);
            hud.SetTrackedTarget(null);
            hud.SetObjectiveText(activeSite != null && activeSite.presentDay
                ? "Present Day El Jem — Explore & talk with T / E (F9: Roman 238 AD)"
                : "Thysdrus 238 AD — Explore Arena, Galleries & Underground (F9: Present Day)");

            cameraRig?.SetMenuOrbit(false);
            SetGameplayInputLocked(false);
            playerCombat.CombatEnabled = true;

            yield return FadeCurtain(1f, 0f, 0.25f);
        }

        private IEnumerator NextWaveRoutine()
        {
            waveTransitionPending = true;
            currentWave++;
            hud.SetWave(currentWave, TotalWaves);

            if (currentWave > 1)
            {
                score += 150;
                hud.SetScore(score);
                SpawnHealingOrb(playerController.transform.position + playerController.transform.forward * 2.5f);
                hud.ShowMilestoneBanner($"WAVE {currentWave - 1} CLEARED!");
                yield return new WaitForSeconds(0.65f);
            }
            else
            {
                hud.ShowMilestoneBanner("WAVE 1 — ENTER THE ARENA");
                yield return new WaitForSeconds(0.4f);
            }

            if (stage != FlowStage.ArenaCombat)
                yield break;

            SpawnGladiatorWave(currentWave);
            int alive = CountAliveEnemies();
            hud.SetObjectiveText($"Defeat Wave {currentWave}/{TotalWaves} Gladiators ({alive} remaining)");
            waveTransitionPending = false;
        }

        private void SpawnGladiatorWave(int wave)
        {
            ClearEnemies();

            Vector3 center = activeSite != null && activeSite.destinations != null && activeSite.destinations.Length > 0
                ? activeSite.transform.TransformPoint(activeSite.destinations[0].floor)
                : playerController.transform.position;

            GladiatorArchetype[] archetypes;
            switch (wave)
            {
                case 1:
                    archetypes = new[] { GladiatorArchetype.Thraex, GladiatorArchetype.Thraex };
                    break;
                case 2:
                    archetypes = new[] { GladiatorArchetype.Retiarius, GladiatorArchetype.Thraex, GladiatorArchetype.Retiarius };
                    break;
                default:
                    archetypes = new[] { GladiatorArchetype.Murmillo, GladiatorArchetype.Retiarius, GladiatorArchetype.Thraex, GladiatorArchetype.Murmillo };
                    break;
            }

            float radius = 9.5f;
            for (int i = 0; i < archetypes.Length; i++)
            {
                GladiatorArchetype kind = archetypes[i];
                GameObject template = LoadGladiatorTemplate(kind);
                if (template == null)
                    continue;

                float angle = (360f / archetypes.Length) * i + 25f;
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                Vector3 spawnPos = SnapToFloor(center + offset);
                Quaternion rot = Quaternion.LookRotation((center - spawnPos).normalized);

                GameObject enemy = Instantiate(template, spawnPos, rot);
                enemy.name = $"Gladiator_{kind}_{wave}_{i + 1}";

                ElJemCombatant combatant = enemy.GetComponent<ElJemCombatant>() ?? enemy.AddComponent<ElJemCombatant>();
                float hp = kind == GladiatorArchetype.Murmillo ? 115f : (kind == GladiatorArchetype.Retiarius ? 80f : 90f);
                combatant.Configure(CombatTeam.Enemy, hp);
                combatant.OnDied += HandleEnemyDied;
                activeEnemies.Add(combatant);

                if (enemy.GetComponent<ElJemHitFeedback>() == null)
                    enemy.AddComponent<ElJemHitFeedback>();

                var healthBar = enemy.AddComponent<ElJemEnemyHealthBar>();
                healthBar.Initialize(combatant, Camera.main, kind.ToString().ToUpperInvariant());

                var ai = enemy.AddComponent<ElJemEnemyAi>();
                ai.Initialize(playerController.transform, playerCombatant, kind);
            }
        }

        private GameObject LoadGladiatorTemplate(GladiatorArchetype kind)
        {
            if (catalog != null)
            {
                if (kind == GladiatorArchetype.Murmillo && catalog.gladiatorMurmilloPrefab != null) return catalog.gladiatorMurmilloPrefab;
                if (kind == GladiatorArchetype.Retiarius && catalog.gladiatorRetiariusPrefab != null) return catalog.gladiatorRetiariusPrefab;
                if (kind == GladiatorArchetype.Thraex && catalog.gladiatorThraexPrefab != null) return catalog.gladiatorThraexPrefab;
            }

            string resName = kind == GladiatorArchetype.Murmillo ? "CH2_GLAD_MURMILLO"
                           : kind == GladiatorArchetype.Retiarius ? "CH2_GLAD_RETIARIUS"
                           : "CH2_GLAD_THRAEX";
            return Resources.Load<GameObject>("ElJemCharacters/" + resName)
                ?? Resources.Load<GameObject>("ElJemCharacters/NPC_Rom_MaleCitizen");
        }

        private void HandlePlayerHitLanded(int damage, Vector3 worldPos)
        {
            score += damage;
            hud.SetScore(score);
            hud.SpawnWorldPopup("-" + damage, worldPos, new Color(0.98f, 0.80f, 0.34f, 1f));
        }

        private void HandleEnemyDied(ElJemCombatant enemy)
        {
            if (enemy != null)
                enemy.OnDied -= HandleEnemyDied;

            kills++;
            score += 100;
            hud.SetScore(score);
            if (enemy != null)
                hud.SpawnWorldPopup("+100", enemy.transform.position + Vector3.up * 1.6f, new Color(0.55f, 0.96f, 0.62f, 1f));

            int alive = CountAliveEnemies();
            if (alive > 0)
                hud.SetObjectiveText($"Defeat Wave {currentWave}/{TotalWaves} Gladiators ({alive} remaining)");
        }

        private void HandlePlayerDamaged(ElJemCombatant _, float damage)
        {
            hud?.ApplyDamageFlash();
            if (playerController != null)
                hud?.SpawnWorldPopup("-" + Mathf.RoundToInt(damage), playerController.transform.position + Vector3.up * 1.8f, new Color(0.95f, 0.25f, 0.20f, 1f));
        }

        private void HandlePlayerHealthChanged(ElJemCombatant _, float value, float maxValue)
        {
            if (hud == null)
                return;
            hud.SetHealth(maxValue <= 0f ? 0f : Mathf.Clamp01(value / maxValue) * hud.MaxHealthValue);
            lastPlayerHealth = value;
        }

        private void HandlePlayerDied(ElJemCombatant _)
        {
            if (stage == FlowStage.Defeat)
                return;

            stage = FlowStage.Defeat;
            playerCombat.CombatEnabled = false;
            SetGameplayInputLocked(true);
            cameraRig?.SetMenuOrbit(true);
            hud.SetVisible(false);

            ShowOverlayScreen(
                "FALLEN IN THE ARENA",
                $"Wave {currentWave}/{TotalWaves}  ·  Defeated: {kills}  ·  Score: {score}",
                "Fight Again",
                "Explore Site",
                "Restart Scene",
                StartArenaBattle,
                StartFreeExplore,
                RestartScene,
                showVolumeSliders: false,
                hint: "Press Enter to fight again");
        }

        private void CompleteVictory()
        {
            if (stage == FlowStage.Victory)
                return;

            stage = FlowStage.Victory;
            playerCombat.CombatEnabled = false;
            score += 500;
            hud.SetScore(score);
            hud.ShowMilestoneBanner("CHAMPION OF THYSDRUS!");
            StartCoroutine(ShowVictoryAfterDelay());
        }

        private IEnumerator ShowVictoryAfterDelay()
        {
            yield return new WaitForSecondsRealtime(1.6f);
            SetGameplayInputLocked(true);
            cameraRig?.SetMenuOrbit(true);
            hud.SetVisible(false);

            ShowOverlayScreen(
                "CHAMPION OF THYSDRUS",
                $"All 3 Gladiator Waves Defeated  ·  Score: {score}  ·  Time: {runTimer:F1}s",
                "Play Again",
                "Explore El Jem",
                "Restart Scene",
                StartArenaBattle,
                StartFreeExplore,
                RestartScene,
                showVolumeSliders: false,
                hint: "Press Enter to play again");
        }

        private void ShowTitleScreen()
        {
            stage = FlowStage.Title;
            SetGameplayInputLocked(true);
            cameraRig?.SetMenuOrbit(true);
            playerCombat.CombatEnabled = false;
            hud.SetVisible(false);

            ShowOverlayScreen(
                "EL JEM — PRESENT DAY",
                "Explore the modern archaeological site, then step into a Roman arena flashback and fight.",
                "Start at Modern El Jem",
                "Roman Flashback Fight",
                "Switch Era",
                StartFreeExplore,
                StartArenaBattle,
                SwitchEraFromMenu,
                showVolumeSliders: false,
                hint: "EXPLORE PRESENT DAY OR ENTER THE ROMAN ARENA FLASHBACK");
        }

        private void EnterPause()
        {
            stageBeforePause = stage;
            stage = FlowStage.Paused;
            Time.timeScale = 0f;
            ElJemAudioManager.Instance?.SetDucked(true);
            SetGameplayInputLocked(true);
            playerCombat.CombatEnabled = false;

            ShowOverlayScreen(
                "PAUSED",
                activeSite != null && activeSite.presentDay ? "Current Era: Present Day (2026)" : "Current Era: Roman Thysdrus (238 AD)",
                "Resume",
                "Next Landmark (Arena / Galleries / Underground)",
                "Roman Flashback Fight",
                ResumeFromPause,
                CycleDestination,
                StartArenaBattle,
                showVolumeSliders: true,
                hint: "Press Esc to resume");
        }

        private void ResumeFromPause()
        {
            ElJemAudioManager.Instance?.PlayUiClick();
            Time.timeScale = 1f;
            ElJemAudioManager.Instance?.SetDucked(false);
            stage = stageBeforePause;
            menuCanvas.enabled = false;
            SetGameplayInputLocked(false);
            playerCombat.CombatEnabled = true;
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
            if (target == null)
                return;

            bool wasPaused = stage == FlowStage.Paused;
            ActivateSite(target);
            TeleportPlayerToSiteDestination(0);

            if (wasPaused)
                EnterPause();
        }

        private void CycleDestination()
        {
            ElJemAudioManager.Instance?.PlayUiClick();
            if (activeSite == null || activeSite.destinations == null || activeSite.destinations.Length == 0)
                return;

            // Cycle through main monument destinations (Arena, Galleries, Underground).
            int maxMain = Mathf.Min(3, activeSite.destinations.Length);
            int nextIndex = 0;
            float bestDist = float.MaxValue;
            for (int i = 0; i < maxMain; i++)
            {
                Vector3 wp = activeSite.transform.TransformPoint(activeSite.destinations[i].floor);
                float d = Vector3.Distance(playerController.transform.position, wp);
                if (d < bestDist)
                {
                    bestDist = d;
                    nextIndex = (i + 1) % maxMain;
                }
            }
            TeleportPlayerToSiteDestination(nextIndex);
            ResumeFromPause();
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

            PopulateActiveSiteCast(stage == FlowStage.ArenaCombat);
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

        private void PopulateActiveSiteCast(bool arenaCrowd = false)
        {
            for (int i = 0; i < spawnedCast.Count; i++)
                if (spawnedCast[i] != null) Destroy(spawnedCast[i]);
            spawnedCast.Clear();

            if (activeSite == null || activeSite.destinations == null || activeSite.destinations.Length == 0)
                return;

            Vector3 arena = activeSite.transform.TransformPoint(activeSite.destinations[0].floor);
            Vector3 galleries = activeSite.destinations.Length > 1 ? activeSite.transform.TransformPoint(activeSite.destinations[1].floor) : arena;
            Vector3 underground = activeSite.destinations.Length > 2 ? activeSite.transform.TransformPoint(activeSite.destinations[2].floor) : arena;

            if (activeSite.presentDay)
            {
                GameObject[] mods = catalog != null && catalog.modernNpcPrefabs != null && catalog.modernNpcPrefabs.Length > 0
                    ? catalog.modernNpcPrefabs
                    : new[]
                    {
                        Resources.Load<GameObject>("ElJemCharacters/NPC_Mod_LocalGuide"),
                        Resources.Load<GameObject>("ElJemCharacters/NPC_Mod_FemaleArchaeologist")
                    };

                SpawnRingCast(mods, arena, 9.0f, arenaCrowd ? 4 : 2, "ModArena");
                SpawnRingCast(mods, galleries, 3.2f, arenaCrowd ? 2 : 1, "ModGallery");
                SpawnRingCast(mods, underground, 2.5f, arenaCrowd ? 2 : 1, "ModUnderground");
            }
            else
            {
                // Arena perimeter spectators & staff around the Colosseum floor rim.
                if (catalog != null && catalog.romanArenaCastPrefabs != null && catalog.romanArenaCastPrefabs.Length > 0)
                    SpawnRingCast(catalog.romanArenaCastPrefabs, arena, 15.5f, arenaCrowd ? 8 : 3, "ArenaSpectator");

                // Roman merchants & citizens in the galleries.
                GameObject[] citizens = catalog != null && catalog.romanCitizenPrefabs != null && catalog.romanCitizenPrefabs.Length > 0
                    ? catalog.romanCitizenPrefabs
                    : new[]
                    {
                        Resources.Load<GameObject>("ElJemCharacters/NPC_Rom_MaleCitizen"),
                        Resources.Load<GameObject>("ElJemCharacters/NPC_Rom_Merchant")
                    };
                SpawnRingCast(citizens, galleries, 3.4f, arenaCrowd ? 4 : 2, "GalleryCitizen");

                // Chapter 03 underground workers in the hypogeum.
                if (catalog != null && catalog.undergroundWorkerPrefabs != null && catalog.undergroundWorkerPrefabs.Length > 0)
                    SpawnRingCast(catalog.undergroundWorkerPrefabs, underground, 2.6f, arenaCrowd ? 3 : 1, "HypogeumWorker");
            }
        }

        private void SpawnRingCast(GameObject[] templates, Vector3 center, float radius, int count, string prefix)
        {
            if (templates == null || templates.Length == 0)
                return;

            int validIndex = 0;
            for (int i = 0; i < count; i++)
            {
                GameObject template = templates[i % templates.Length];
                if (template == null) continue;

                float angle = (360f / count) * i + 18f;
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                Vector3 pos = SnapToFloor(center + offset);
                Vector3 lookDir = center - pos;
                lookDir.y = 0f;
                Quaternion rot = lookDir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(lookDir.normalized) : Quaternion.identity;

                GameObject npc = Instantiate(template, pos, rot);
                npc.name = $"{prefix}_{validIndex + 1}_{template.name}";
                spawnedCast.Add(npc);
                validIndex++;
            }
        }

        private void SpawnHealingOrb(Vector3 pos)
        {
            Vector3 floorPos = SnapToFloor(pos) + Vector3.up * 0.85f;
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "VitalityOrb";
            orb.transform.position = floorPos;
            orb.transform.localScale = Vector3.one * 0.55f;
            Destroy(orb.GetComponent<Collider>());

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
            if (shader != null)
            {
                var mat = new Material(shader);
                Color gold = new Color(0.98f, 0.82f, 0.32f, 1f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", gold);
                else mat.color = gold;
                orb.GetComponent<Renderer>().sharedMaterial = mat;
            }
            healingOrbs.Add(orb);
        }

        private void UpdateHealingOrbs()
        {
            if (playerController == null || playerCombatant == null)
                return;

            for (int i = healingOrbs.Count - 1; i >= 0; i--)
            {
                GameObject orb = healingOrbs[i];
                if (orb == null)
                {
                    healingOrbs.RemoveAt(i);
                    continue;
                }

                orb.transform.Rotate(0f, 90f * Time.deltaTime, 0f);
                if (Vector3.Distance(playerController.transform.position + Vector3.up * 0.8f, orb.transform.position) < 1.6f)
                {
                    ElJemAudioManager.Instance?.PlayPickup();
                    playerCombatant.Heal(35f);
                    score += 50;
                    hud.SetScore(score);
                    hud.SpawnWorldPopup("+35 HP", orb.transform.position + Vector3.up * 0.5f, new Color(0.42f, 0.96f, 0.56f, 1f));
                    Destroy(orb);
                    healingOrbs.RemoveAt(i);
                }
            }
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
            if (Physics.Raycast(pos + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 14f, 1, QueryTriggerInteraction.Ignore))
                return hit.point;
            return pos;
        }

        private int CountAliveEnemies()
        {
            int alive = 0;
            for (int i = activeEnemies.Count - 1; i >= 0; i--)
            {
                ElJemCombatant combatant = activeEnemies[i];
                if (combatant == null)
                {
                    activeEnemies.RemoveAt(i);
                    continue;
                }
                if (!combatant.IsDead)
                    alive++;
            }
            return alive;
        }

        private void ClearEnemies()
        {
            for (int i = 0; i < activeEnemies.Count; i++)
            {
                if (activeEnemies[i] != null)
                {
                    activeEnemies[i].OnDied -= HandleEnemyDied;
                    Destroy(activeEnemies[i].gameObject);
                }
            }
            activeEnemies.Clear();
        }

        private void ClearOrbs()
        {
            for (int i = 0; i < healingOrbs.Count; i++)
                if (healingOrbs[i] != null) Destroy(healingOrbs[i]);
            healingOrbs.Clear();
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
            EventSystem es = FindFirstObjectByType<EventSystem>();
            if (es != null)
                return;

            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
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

            RectTransform panel = CreateRect(canvasObject.transform, "MenuPanel", Vector2.zero, new Vector2(760f, 440f));
            menuPanel = panel.gameObject;
            Image panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = sprite;
            panelImage.color = new Color(0.10f, 0.08f, 0.06f, 0.88f);

            titleText = CreateText(panel, "Title", string.Empty, new Vector2(0f, 145f), 42, FontStyle.Bold, new Color(0.93f, 0.74f, 0.36f, 1f));
            subtitleText = CreateText(panel, "Subtitle", string.Empty, new Vector2(0f, 75f), 20, FontStyle.Normal, new Color(0.95f, 0.91f, 0.84f, 1f));
            subtitleText.rectTransform.sizeDelta = new Vector2(680f, 70f);
            subtitleText.horizontalOverflow = HorizontalWrapMode.Wrap;

            primaryButton = CreateButton(panel, "PrimaryButton", new Vector2(-220f, -35f), new Vector2(220f, 54f), "Start", new Color(0.62f, 0.28f, 0.14f, 0.98f));
            secondaryButton = CreateButton(panel, "SecondaryButton", new Vector2(0f, -35f), new Vector2(200f, 54f), "Explore", new Color(0.24f, 0.21f, 0.17f, 0.96f));
            tertiaryButton = CreateButton(panel, "TertiaryButton", new Vector2(220f, -35f), new Vector2(220f, 54f), "Era", new Color(0.24f, 0.21f, 0.17f, 0.96f));

            // Volume sliders row for Pause menu.
            settingsRow = new GameObject("SettingsRow");
            settingsRow.transform.SetParent(panel, false);
            var settingsRect = settingsRow.AddComponent<RectTransform>();
            settingsRect.anchoredPosition = new Vector2(0f, -120f);
            settingsRect.sizeDelta = new Vector2(640f, 70f);
            musicSlider = CreateLabeledSlider(settingsRect, "Music Vol", new Vector2(-160f, 0f), ElJemAudioManager.EnsureExists().MusicVolume, v => ElJemAudioManager.Instance?.SetMusicVolume(v));
            sfxSlider = CreateLabeledSlider(settingsRect, "SFX Vol", new Vector2(160f, 0f), ElJemAudioManager.EnsureExists().SfxVolume, v => ElJemAudioManager.Instance?.SetSfxVolume(v));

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
                    musicSlider.SetValueWithoutNotify(ElJemAudioManager.Instance.MusicVolume);
                    sfxSlider.SetValueWithoutNotify(ElJemAudioManager.Instance.SfxVolume);
                }
            }
        }

        private static void BindButton(Button btn, string label, UnityEngine.Events.UnityAction action)
        {
            btn.gameObject.SetActive(action != null);
            if (action == null)
                return;
            Text txt = btn.GetComponentInChildren<Text>();
            if (txt != null) txt.text = label;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(action);
        }

        private IEnumerator FadeCurtain(float from, float to, float duration)
        {
            if (fadeCurtain == null)
                yield break;
            yield return ElJemEase.Tween(duration, t =>
            {
                fadeCurtain.color = new Color(0.06f, 0.04f, 0.03f, Mathf.Lerp(from, to, t));
            }, ElJemEase.OutCubic, unscaled: true);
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

            Text text = CreateText(rect, name + "Text", label, Vector2.zero, 18, FontStyle.Bold, Color.white);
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
            if (playerCombatant != null)
            {
                playerCombatant.OnHealthChanged -= HandlePlayerHealthChanged;
                playerCombatant.OnDamaged -= HandlePlayerDamaged;
                playerCombatant.OnDied -= HandlePlayerDied;
            }
            if (playerCombat != null)
                playerCombat.OnHitLanded -= HandlePlayerHitLanded;
        }
    }
}
