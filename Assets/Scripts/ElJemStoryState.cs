using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ElJem.Audio;

namespace ElJem
{
    public enum ElJemStoryPhase
    {
        PresentDay_Explore = 0,
        Roman_Flashback_Cinematic = 1,
        PresentDay_WalkToArena = 2,
        Roman_Gladiator_Mission = 3,
        Mission_Complete = 4
    }

    public enum RomanSceneMode
    {
        Flashback = 0,
        Combat = 1,
        AncientExploration = 2
    }

    /// <summary>
    /// Persistent cross-scene coordinator that keeps PresentDay_ElJem.unity and Roman_ElJem.unity
    /// strictly separate while preserving player Cavea coordinates, artifact discoveries, and story progression.
    /// </summary>
    public sealed class ElJemStoryState : MonoBehaviour
    {
        public static ElJemStoryState Instance { get; private set; }

        public const string PresentDaySceneName = "PresentDay_ElJem";
        public const string RomanSceneName = "Roman_ElJem";

        public ElJemStoryPhase Phase { get; private set; } = ElJemStoryPhase.PresentDay_Explore;
        public RomanSceneMode RomanMode { get; private set; } = RomanSceneMode.Combat;
        public bool PendingPostVictoryEraChoice { get; set; }
        public bool HasSavedCaveaTransform { get; private set; }
        public Vector3 SavedCaveaPosition { get; private set; }
        public Quaternion SavedCaveaRotation { get; private set; }
        public bool HasSavedArenaReturnTransform { get; private set; }
        public Vector3 SavedArenaReturnPosition { get; private set; }
        public Quaternion SavedArenaReturnRotation { get; private set; }
        public bool HasWatchedSpectacleFlashback { get; private set; }
        public bool HasSpokenToEntranceGuide { get; private set; }
        public bool HasCompletedGladiatorMission { get; private set; }
        public bool IsTransitioning { get; private set; }

        public readonly HashSet<string> DiscoveredArtifacts = new HashSet<string>(StringComparer.Ordinal);
        public readonly HashSet<string> DiscoveredLocations = new HashSet<string>(StringComparer.Ordinal);
        public readonly HashSet<string> DiscoveredAncientObjectives = new HashSet<string>(StringComparer.Ordinal);

        public static event Action OnDiscoveryProgressChanged;
        public static event Action OnAncientObjectivesChanged;

        private Canvas fadeCanvas;
        private Image fadeCurtain;
        private Text transitionTitle;
        private Text transitionSubtitle;

        public static ElJemStoryState EnsureExists()
        {
            if (Instance != null)
                return Instance;

            Instance = FindAnyObjectByType<ElJemStoryState>();
            if (Instance != null)
                return Instance;

            var go = new GameObject("ElJem Story Coordinator");
            Instance = go.AddComponent<ElJemStoryState>();
            DontDestroyOnLoad(go);
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildFadeOverlay();
        }

        public void RecordArtifactDiscovered(string artifactId)
        {
            if (!string.IsNullOrEmpty(artifactId) && DiscoveredArtifacts.Add(artifactId))
                OnDiscoveryProgressChanged?.Invoke();
        }

        public bool RecordLocationDiscovered(string locationId)
        {
            if (string.IsNullOrEmpty(locationId))
                return false;
            bool added = DiscoveredLocations.Add(locationId);
            if (locationId == "LOC_ENTRANCE")
                HasSpokenToEntranceGuide = true;
            if (added)
                OnDiscoveryProgressChanged?.Invoke();
            return added;
        }

        public bool RecordAncientObjective(string objectiveId)
        {
            if (string.IsNullOrEmpty(objectiveId))
                return false;
            bool added = DiscoveredAncientObjectives.Add(objectiveId);
            if (added)
                OnAncientObjectivesChanged?.Invoke();
            return added;
        }

        public void ClearSavedArenaReturnTransform()
        {
            HasSavedArenaReturnTransform = false;
        }

        public void MarkGladiatorMissionCompleted()
        {
            HasCompletedGladiatorMission = true;
            Phase = ElJemStoryPhase.Mission_Complete;
        }

        public void SyncDirectSceneLaunch(string sceneName, int bootstrapMode)
        {
            if (IsTransitioning)
                return;

            // If the user hits Play directly in Roman_ElJem.unity without arriving via PresentDay,
            // launch the playable Gladiator vs Lion mission by default unless AncientExploration is active.
            if (sceneName == RomanSceneName)
            {
                if (Phase == ElJemStoryPhase.Roman_Flashback_Cinematic)
                    RomanMode = RomanSceneMode.Flashback;
                else if (RomanMode != RomanSceneMode.AncientExploration)
                {
                    RomanMode = RomanSceneMode.Combat;
                    Phase = ElJemStoryPhase.Roman_Gladiator_Mission;
                }
            }
            else if (sceneName == PresentDaySceneName &&
                     Phase != ElJemStoryPhase.PresentDay_Explore &&
                     Phase != ElJemStoryPhase.PresentDay_WalkToArena &&
                     Phase != ElJemStoryPhase.Mission_Complete)
            {
                Phase = HasCompletedGladiatorMission
                    ? ElJemStoryPhase.Mission_Complete
                    : (HasWatchedSpectacleFlashback
                        ? ElJemStoryPhase.PresentDay_WalkToArena
                        : ElJemStoryPhase.PresentDay_Explore);
            }
        }

        public void BeginRomanFlashbackFromCavea(Vector3 caveaPosition, Quaternion caveaRotation)
        {
            if (IsTransitioning)
                return;

            SavedCaveaPosition = caveaPosition;
            SavedCaveaRotation = caveaRotation;
            HasSavedCaveaTransform = true;
            HasSavedArenaReturnTransform = false;
            RomanMode = RomanSceneMode.Flashback;
            Phase = ElJemStoryPhase.Roman_Flashback_Cinematic;

            StartCoroutine(LoadSceneWithFade(
                RomanSceneName,
                "THYSDRUS — 238 AD",
                "Echoes of the amphitheatre spectacles...",
                0.75f,
                0.8f));
        }

        public void ReturnToCaveaAfterFlashback()
        {
            if (IsTransitioning)
                return;

            HasWatchedSpectacleFlashback = true;
            Phase = ElJemStoryPhase.PresentDay_WalkToArena;

            StartCoroutine(LoadSceneWithFade(
                PresentDaySceneName,
                "EL JEM — PRESENT DAY",
                "Walk down from the cavea to the arena floor",
                0.75f,
                0.7f));
        }

        public void BeginGladiatorLionMission()
        {
            if (IsTransitioning)
                return;

            RomanMode = RomanSceneMode.Combat;
            Phase = ElJemStoryPhase.Roman_Gladiator_Mission;

            StartCoroutine(LoadSceneWithFade(
                RomanSceneName,
                "ENTER THE ARENA — 238 AD",
                "Face the Numidian Lion as a Roman Gladiator",
                0.75f,
                0.85f));
        }

        public void ReturnToPresentAfterVictory()
        {
            if (IsTransitioning)
                return;

            HasCompletedGladiatorMission = true;
            HasSavedCaveaTransform = false;
            HasSavedArenaReturnTransform = true;
            SavedArenaReturnPosition = new Vector3(-6.8f, 0.08f, -3.2f);
            SavedArenaReturnRotation = Quaternion.LookRotation(new Vector3(0.75f, 0f, 0.55f).normalized);
            PendingPostVictoryEraChoice = true;
            Phase = ElJemStoryPhase.Mission_Complete;

            StartCoroutine(LoadSceneWithFade(
                PresentDaySceneName,
                "EL JEM — PRESENT DAY",
                "Returning to the modern monument",
                0.75f,
                0.6f));
        }

        public void BeginAncientExploration()
        {
            if (IsTransitioning)
                return;

            HasCompletedGladiatorMission = true;
            HasSavedCaveaTransform = false;
            HasSavedArenaReturnTransform = false;
            PendingPostVictoryEraChoice = false;
            RomanMode = RomanSceneMode.AncientExploration;
            Phase = ElJemStoryPhase.Mission_Complete;

            StartCoroutine(LoadSceneWithFade(
                RomanSceneName,
                "ANCIENT THYSDRUS — 238 AD",
                "Explore the reconstructed Roman amphitheatre",
                0.75f,
                0.75f));
        }

        public void ReturnToPresentDayEntrance(bool showEraChoice = false)
        {
            if (IsTransitioning)
                return;

            HasSavedCaveaTransform = false;
            PendingPostVictoryEraChoice = showEraChoice;
            if (showEraChoice)
            {
                HasSavedArenaReturnTransform = true;
                SavedArenaReturnPosition = new Vector3(-6.8f, 0.08f, -3.2f);
                SavedArenaReturnRotation = Quaternion.LookRotation(new Vector3(0.75f, 0f, 0.55f).normalized);
            }
            else
            {
                HasSavedArenaReturnTransform = false;
            }

            Phase = HasCompletedGladiatorMission
                ? ElJemStoryPhase.Mission_Complete
                : ElJemStoryPhase.PresentDay_Explore;

            StartCoroutine(LoadSceneWithFade(
                PresentDaySceneName,
                "EL JEM — PRESENT DAY",
                HasCompletedGladiatorMission
                    ? "Return to the sunlit monument of El Jem"
                    : "Return to the modern amphitheatre",
                0.65f,
                0.5f));
        }

        public void SetPhase(ElJemStoryPhase nextPhase)
        {
            Phase = nextPhase;
        }

        private IEnumerator LoadSceneWithFade(string sceneName, string title, string subtitle, float fadeTime, float holdTime)
        {
            IsTransitioning = true;
            NarratorAudioController.Instance?.StopNarratorLine();
            ElJemAudioManager.Instance?.PlayEraTransition();
            CrowdAudioController.Instance?.SetCrowdState(ArenaCrowdState.Silent);
            BuildFadeOverlay();
            fadeCanvas.enabled = true;
            transitionTitle.text = title ?? string.Empty;
            transitionSubtitle.text = subtitle ?? string.Empty;

            yield return TweenFade(0f, 1f, fadeTime);
            yield return new WaitForSecondsRealtime(holdTime);

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (op != null)
            {
                while (!op.isDone)
                    yield return null;
            }

            yield return null;
            yield return TweenFade(1f, 0f, fadeTime);

            fadeCanvas.enabled = false;
            IsTransitioning = false;
        }

        private IEnumerator TweenFade(float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
                float alpha = Mathf.Lerp(from, to, t);
                SetOverlayAlpha(alpha);
                yield return null;
            }
            SetOverlayAlpha(to);
        }

        private void SetOverlayAlpha(float alpha)
        {
            if (fadeCurtain != null)
                fadeCurtain.color = new Color(0.05f, 0.04f, 0.03f, alpha);
            if (transitionTitle != null)
            {
                Color c = transitionTitle.color;
                c.a = alpha;
                transitionTitle.color = c;
            }
            if (transitionSubtitle != null)
            {
                Color c = transitionSubtitle.color;
                c.a = alpha;
                transitionSubtitle.color = c;
            }
        }

        private void BuildFadeOverlay()
        {
            if (fadeCanvas != null)
                return;

            var canvasGo = new GameObject("StoryFadeCanvas");
            canvasGo.transform.SetParent(transform, false);
            fadeCanvas = canvasGo.AddComponent<Canvas>();
            fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            fadeCanvas.sortingOrder = 500;
            fadeCanvas.enabled = false;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var curtainGo = new GameObject("Curtain");
            curtainGo.transform.SetParent(canvasGo.transform, false);
            var rect = curtainGo.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            fadeCurtain = curtainGo.AddComponent<Image>();
            fadeCurtain.sprite = ElJemEnemyHealthBar.GetWhiteSprite();
            fadeCurtain.color = new Color(0.05f, 0.04f, 0.03f, 0f);
            fadeCurtain.raycastTarget = true;

            transitionTitle = CreateText(curtainGo.transform, "Title", 48, FontStyle.Bold, new Vector2(0f, 36f), new Color(0.95f, 0.78f, 0.38f, 0f));
            transitionSubtitle = CreateText(curtainGo.transform, "Subtitle", 22, FontStyle.Normal, new Vector2(0f, -24f), new Color(0.94f, 0.90f, 0.82f, 0f));
        }

        private static Text CreateText(Transform parent, string name, int size, FontStyle style, Vector2 pos, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(1100f, 80f);
            rect.anchoredPosition = pos;

            var txt = go.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }
    }
}
