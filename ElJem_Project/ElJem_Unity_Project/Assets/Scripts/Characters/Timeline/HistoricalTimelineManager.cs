using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using ElJem.Characters.Data;
using ElJem.Characters.Dialogue;
using ElJem.Characters.Player;

namespace ElJem.Characters.Timeline
{
    /// <summary>
    /// Coordinates transitions between Modern El Jem (2026) and Roman Thysdrus (238 AD) flashbacks.
    /// Switches the player's appearance seamlessly, toggles TimelineObjectToggle groups/NPCs,
    /// and optionally loads/unloads additive flashback scenes.
    /// </summary>
    public class HistoricalTimelineManager : MonoBehaviour
    {
        public static HistoricalTimelineManager Instance { get; private set; }

        [Header("Initial State")]
        [SerializeField] private HistoricalPeriod initialPeriod = HistoricalPeriod.Modern2026;
        [SerializeField] private bool enableKeyboardDemoShortcuts = true;

        [Header("Player References")]
        [SerializeField] private PlayerAppearanceController playerAppearance;
        [SerializeField] private ThirdPersonCharacterController playerController;

        [Header("Transition Timing")]
        [SerializeField] private float fadeOutSeconds = 0.65f;
        [SerializeField] private float titleHoldSeconds = 1.05f;
        [SerializeField] private float fadeInSeconds = 0.7f;

        private HistoricalPeriod _currentPeriod;
        private bool _isTransitioning;
        private bool _isFlashbackActive;
        private HistoricalObjectData _activeArtifact;
        private string _loadedAdditiveScene;
        private Vector3 _savedModernPosition;
        private Quaternion _savedModernRotation;
        private bool _hasSavedModernTransform;

        public HistoricalPeriod CurrentPeriod => _currentPeriod;
        public bool IsTransitioning => _isTransitioning;
        public bool IsFlashbackActive => _isFlashbackActive;
        public HistoricalObjectData ActiveArtifact => _activeArtifact;

        public event Action<HistoricalPeriod> OnPeriodChanged;
        public event Action<HistoricalObjectData> OnFlashbackStarted;
        public event Action OnFlashbackEnded;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (playerAppearance == null)
                playerAppearance = FindFirstObjectByType<PlayerAppearanceController>();
            if (playerController == null)
                playerController = FindFirstObjectByType<ThirdPersonCharacterController>();

            ApplyPeriodImmediate(initialPeriod);
        }

        private void Update()
        {
            if (!enableKeyboardDemoShortcuts || _isTransitioning || Keyboard.current == null)
                return;

            // [R] returns to Modern El Jem when inside a flashback
            if (_isFlashbackActive && Keyboard.current.rKey.wasPressedThisFrame)
            {
                EndFlashback();
                return;
            }

            // [F9] lets developers test Modern <-> Roman timeline & appearance switching (T is reserved for NPC Talk)
            if (Keyboard.current.f9Key.wasPressedThisFrame && (playerController == null || !playerController.IsMovementLocked))
            {
                TogglePeriodCinematic();
            }
        }

        public void StartFlashback(HistoricalObjectData artifact)
        {
            if (_isTransitioning || artifact == null || !artifact.triggersFlashback)
                return;

            StartCoroutine(EnterFlashbackRoutine(artifact));
        }

        public void EndFlashback()
        {
            if (_isTransitioning || !_isFlashbackActive)
                return;

            StartCoroutine(ExitFlashbackRoutine());
        }

        public void TogglePeriodCinematic()
        {
            if (_isTransitioning)
                return;

            HistoricalPeriod target = _currentPeriod == HistoricalPeriod.Modern2026
                ? HistoricalPeriod.Roman238AD
                : HistoricalPeriod.Modern2026;

            StartCoroutine(SwitchPeriodRoutine(target,
                target == HistoricalPeriod.Roman238AD ? "THYSDRUS â€” 238 AD" : "EL JEM â€” 2026",
                target == HistoricalPeriod.Roman238AD ? "Roman Africa Proconsularis" : "Modern Archaeological Site"));
        }

        public void ApplyPeriodImmediate(HistoricalPeriod period)
        {
            _currentPeriod = period;

            if (playerAppearance != null)
                playerAppearance.ApplyPeriodImmediate(period);

            var toggles = FindObjectsByType<TimelineObjectToggle>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var toggle in toggles)
                toggle.SetPeriodState(period);

            DialogueUIController.EnsureExists().UpdateTimelineHUD(period, _isFlashbackActive, _activeArtifact != null ? _activeArtifact.flashbackTitle : null);
            OnPeriodChanged?.Invoke(period);
        }

        private IEnumerator EnterFlashbackRoutine(HistoricalObjectData artifact)
        {
            _isTransitioning = true;
            _activeArtifact = artifact;
            _isFlashbackActive = true;

            if (playerController != null)
            {
                playerController.SetMovementLocked(true);
                _savedModernPosition = playerController.transform.position;
                _savedModernRotation = playerController.transform.rotation;
                _hasSavedModernTransform = true;
            }

            var transitionUI = TimelineTransitionUI.EnsureExists();
            yield return transitionUI.FadeOut(artifact.flashbackTitle, artifact.flashbackSubtitle, fadeOutSeconds, new Color(0.09f, 0.06f, 0.03f, 1f));

            if (!string.IsNullOrEmpty(artifact.additiveFlashbackSceneName) && Application.CanStreamedLevelBeLoaded(artifact.additiveFlashbackSceneName))
            {
                AsyncOperation loadOp = SceneManager.LoadSceneAsync(artifact.additiveFlashbackSceneName, LoadSceneMode.Additive);
                if (loadOp != null)
                {
                    while (!loadOp.isDone) yield return null;
                    _loadedAdditiveScene = artifact.additiveFlashbackSceneName;
                }
            }

            ApplyPeriodImmediate(HistoricalPeriod.Roman238AD);

            if (!string.IsNullOrEmpty(artifact.flashbackSpawnPointName) && playerController != null)
            {
                GameObject spawn = GameObject.Find(artifact.flashbackSpawnPointName);
                if (spawn != null)
                    playerController.TeleportTo(spawn.transform.position, spawn.transform.rotation);
            }

            OnFlashbackStarted?.Invoke(artifact);

            yield return transitionUI.Hold(titleHoldSeconds);
            yield return transitionUI.FadeIn(fadeInSeconds);

            if (playerController != null)
                playerController.SetMovementLocked(false);

            _isTransitioning = false;

            if (artifact.suggestedSceneDuration > 0f)
                StartCoroutine(AutoConcludeAfterDelay(artifact.suggestedSceneDuration));
        }

        private IEnumerator ExitFlashbackRoutine()
        {
            _isTransitioning = true;

            if (playerController != null)
                playerController.SetMovementLocked(true);

            var transitionUI = TimelineTransitionUI.EnsureExists();
            yield return transitionUI.FadeOut("EL JEM â€” 2026", "Returning to the modern excavation site", fadeOutSeconds, new Color(0.04f, 0.04f, 0.05f, 1f));

            if (!string.IsNullOrEmpty(_loadedAdditiveScene))
            {
                Scene loaded = SceneManager.GetSceneByName(_loadedAdditiveScene);
                if (loaded.IsValid() && loaded.isLoaded)
                {
                    AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(loaded);
                    if (unloadOp != null)
                        while (!unloadOp.isDone) yield return null;
                }
                _loadedAdditiveScene = null;
            }

            _isFlashbackActive = false;
            _activeArtifact = null;

            ApplyPeriodImmediate(HistoricalPeriod.Modern2026);

            if (_hasSavedModernTransform && playerController != null)
                playerController.TeleportTo(_savedModernPosition, _savedModernRotation);

            OnFlashbackEnded?.Invoke();

            yield return transitionUI.Hold(titleHoldSeconds * 0.7f);
            yield return transitionUI.FadeIn(fadeInSeconds);

            if (playerController != null)
                playerController.SetMovementLocked(false);

            _isTransitioning = false;
        }

        private IEnumerator SwitchPeriodRoutine(HistoricalPeriod target, string title, string subtitle)
        {
            _isTransitioning = true;
            if (playerController != null)
                playerController.SetMovementLocked(true);

            var transitionUI = TimelineTransitionUI.EnsureExists();
            yield return transitionUI.FadeOut(title, subtitle, fadeOutSeconds * 0.8f);

            _isFlashbackActive = target == HistoricalPeriod.Roman238AD;
            ApplyPeriodImmediate(target);

            yield return transitionUI.Hold(titleHoldSeconds * 0.55f);
            yield return transitionUI.FadeIn(fadeInSeconds * 0.85f);

            if (playerController != null)
                playerController.SetMovementLocked(false);

            _isTransitioning = false;
        }

        private IEnumerator AutoConcludeAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (_isFlashbackActive && !_isTransitioning)
                EndFlashback();
        }
    }
}

