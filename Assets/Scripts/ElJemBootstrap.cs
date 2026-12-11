using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using ElJem.Characters.Dialogue;
using ElJem.Characters.Interaction;
using ElJem.Characters.Player;
using ElJem.Characters.Timeline;

namespace ElJem
{
    // The three serialized scenes use this common loader and two state prefabs.
    public sealed class ElJemBootstrap : MonoBehaviour
    {
        // 0 Roman only, 1 present day, 2 both eras (opening in present day).
        public int mode = 2;
        public bool useCharacterPrototype = true;
        public bool spawnNpcCrowds = true;

        private void Awake()
        {
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.76f, 0.82f, 0.88f);
            RenderSettings.fogStartDistance = 145f;
            RenderSettings.fogEndDistance = 360f;

            // Keep PresentDay_ElJem and Roman_ElJem strictly separate; only mode 2 loads both for comparison.
            ElJemStoryState story = ElJemStoryState.EnsureExists();
            story.SyncDirectSceneLaunch(SceneManager.GetActiveScene().name, mode);

            ElJemSite roman = mode != 1 ? LoadState("Roman_ElJem") : null;
            ElJemSite present = mode != 0 ? LoadState("PresentDay_ElJem") : null;

            if (useCharacterPrototype && TrySpawnThirdPersonGameplay(roman, present))
                return;

            SpawnFirstPersonExplorer(roman, present);
        }

        private static void SpawnFirstPersonExplorer(ElJemSite roman, ElJemSite present)
        {
            var explorer = new GameObject("First-person explorer");
            explorer.layer = 2;
            var controller = explorer.AddComponent<CharacterController>();
            controller.height = 1.78f;
            controller.radius = .29f;
            controller.center = new Vector3(0, controller.height * .5f, 0);
            controller.slopeLimit = 48;
            controller.stepOffset = .285f;
            controller.skinWidth = .035f;
            controller.minMoveDistance = 0;
            var rig = explorer.AddComponent<ElJemExplorer>();
            rig.roman = roman;
            rig.present = present;

            var cameraObject = new GameObject("Walk camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(explorer.transform, false);
            cameraObject.transform.localPosition = new Vector3(0, 1.59f, 0);
            rig.eye = cameraObject.AddComponent<Camera>();
            rig.eye.nearClipPlane = .04f;
            rig.eye.farClipPlane = 265;
            rig.eye.fieldOfView = 69;
            rig.eye.clearFlags = CameraClearFlags.SolidColor;
            rig.eye.backgroundColor = RenderSettings.fogColor;
        }

        private bool TrySpawnThirdPersonGameplay(ElJemSite roman, ElJemSite present)
        {
            ElJemSite activeSite = mode == 0 ? roman : present;
            if (activeSite == null)
                activeSite = present != null ? present : roman;
            if (activeSite == null)
                return false;

            if (roman != null)
                roman.gameObject.SetActive(activeSite == roman);
            if (present != null)
                present.gameObject.SetActive(activeSite == present);

            activeSite.Prepare();
            if (activeSite.destinations == null || activeSite.destinations.Length == 0)
                return false;

            ElJemCharacterCatalog catalog = Resources.Load<ElJemCharacterCatalog>("ElJemCharacterCatalog");
            GameObject playerTemplate = catalog != null && catalog.playerPrefab != null
                ? catalog.playerPrefab
                : Resources.Load<GameObject>("ElJemCharacters/Player_ElJem");
            if (playerTemplate == null)
                return false;

            WalkDestination start = activeSite.destinations[0];
            Vector3 spawn;
            Quaternion rotation;
            ElJemStoryState story = ElJemStoryState.EnsureExists();

            if (activeSite.presentDay)
            {
                if (story.HasSavedArenaReturnTransform)
                {
                    Vector3 arenaReturn = story.SavedArenaReturnPosition;
                    if (Physics.Raycast(arenaReturn + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 10f, 1, QueryTriggerInteraction.Ignore))
                        arenaReturn = hit.point + Vector3.up * 0.08f;
                    spawn = arenaReturn;
                    rotation = story.SavedArenaReturnRotation;
                    story.ClearSavedArenaReturnTransform();
                }
                else if (story.Phase == ElJemStoryPhase.PresentDay_WalkToArena && story.HasSavedCaveaTransform)
                {
                    spawn = story.SavedCaveaPosition;
                    rotation = story.SavedCaveaRotation;
                }
                else
                {
                    // Spawn at the present-day monument west entrance facing the amphitheatre.
                    Vector3 entrancePos = new Vector3(-52f, 0.08f, -4f);
                    if (Physics.Raycast(entrancePos + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 10f, 1, QueryTriggerInteraction.Ignore))
                        entrancePos = hit.point + Vector3.up * 0.08f;
                    spawn = entrancePos;
                    rotation = Quaternion.LookRotation(Vector3.right);
                }
            }
            else
            {
                Vector3 arenaStart = story.RomanMode == RomanSceneMode.AncientExploration
                    ? new Vector3(-10.5f, 0.08f, -3.5f)
                    : new Vector3(-8f, 0.08f, 0f);
                if (Physics.Raycast(arenaStart + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 10f, 1, QueryTriggerInteraction.Ignore))
                    arenaStart = hit.point + Vector3.up * 0.08f;
                spawn = arenaStart;
                rotation = story.RomanMode == RomanSceneMode.AncientExploration
                    ? Quaternion.LookRotation(new Vector3(0.95f, 0f, 0.25f).normalized)
                    : Quaternion.LookRotation(Vector3.right);
            }

            foreach (var strayListener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                Destroy(strayListener);

            GameObject player = Instantiate(playerTemplate, spawn, rotation);
            player.name = "Player_ElJem";
            player.layer = 2; // Ignore Raycast for architectural probing while staying grounded.

            ThirdPersonCharacterController playerController = player.GetComponent<ThirdPersonCharacterController>();

            var cameraObject = new GameObject("Third-person camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            camera.fieldOfView = 64f;
            camera.nearClipPlane = .04f;
            camera.farClipPlane = 420f;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = RenderSettings.fogColor;

            var urpCam = cameraObject.GetComponent<UniversalAdditionalCameraData>()
                      ?? cameraObject.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;

            ThirdPersonCameraRig rig = cameraObject.AddComponent<ThirdPersonCameraRig>();
            rig.SetTarget(player.transform);

            if (playerController != null)
                playerController.ConfigureCameraRig(rig, cameraRelative: true);

            var interaction = player.GetComponent<PlayerInteractionController>()
                           ?? player.AddComponent<PlayerInteractionController>();
            interaction.ConfigureReferences(playerController, rig);

            var appearance = player.GetComponent<PlayerAppearanceController>();
            if (appearance != null)
            {
                var period = activeSite.presentDay ? HistoricalPeriod.Modern2026 : HistoricalPeriod.Roman238AD;
                appearance.ApplyPeriodImmediate(period);
            }

            var visuals = new GameObject("Visual Enhancer").AddComponent<ElJemVisualEnhancer>();
            visuals.Initialize(activeSite.presentDay, activeSite.transform, activeSite.destinations);

            var hud = new GameObject("Gameplay HUD").AddComponent<ElJemGameplayHud>();
            var flow = new GameObject("Game Flow").AddComponent<ElJemGameFlow>();
            var playerCombat = player.GetComponent<ElJemPlayerCombat>() ?? player.AddComponent<ElJemPlayerCombat>();

            DialogueUIController.EnsureExists().SetTimelineBadgeVisible(false);
            interaction.ConfigureReferences(playerController, rig, hud);
            hud.Initialize(player.transform, activeSite, playerCombat);
            flow.Initialize(playerController, rig, roman, present, activeSite, hud, visuals, catalog);

            return true;
        }

        private static ElJemSite LoadState(string name)
        {
            var template = Resources.Load<GameObject>("ElJemPrefabs/" + name);
            if (template == null)
                throw new InvalidOperationException("Missing state prefab " + name);
            GameObject instance = Instantiate(template);
            instance.name = name;
            return instance.GetComponent<ElJemSite>();
        }
    }
}
