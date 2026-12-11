using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using ElJem.Audio;
using ElJem.Characters.Data;
using ElJem.Characters.NPC;
using ElJem.Characters.Timeline;

namespace ElJem.Characters.Dialogue
{
    /// <summary>
    /// Self-bootstrapping documentary UI controller for interaction prompts,
    /// NPC dialogue playback, archaeological object inspection, and timeline HUD.
    /// Uses built-in uGUI so it works out of the box without TMP setup prompts.
    /// </summary>
    public class DialogueUIController : MonoBehaviour
    {
        private static DialogueUIController _instance;

        private Canvas _canvas;
        private GameObject _promptPanel;
        private Text _promptText;

        private GameObject _dialoguePanel;
        private Text _speakerText;
        private Text _roleText;
        private Text _bodyText;
        private Text _continueHintText;

        private GameObject _artifactPanel;
        private Text _artifactTitleText;
        private Text _artifactDateText;
        private Text _artifactDescText;
        private Button _enterFlashbackButton;
        private Button _closeArtifactButton;

        private Text _timelineBadgeText;
        private GameObject _timelineBadgePanel;
        private GameObject _returnHintPanel;
        private Text _returnHintText;

        public static event Action<DialogueData> OnDialogueConcludedFlashback;

        private CharacterIdentityData _activeIdentity;
        private DialogueData _activeDialogue;
        private NPCBehaviorController _activeNpc;
        private int _lineIndex;
        private Action _onDialogueClosed;
        private Action _onEnterFlashback;
        private Action _onCloseArtifact;
        private bool _dialogueOpen;
        private bool _artifactOpen;

        public static DialogueUIController EnsureExists()
        {
            if (_instance != null)
                return _instance;

            _instance = FindFirstObjectByType<DialogueUIController>();
            if (_instance != null)
                return _instance;

            var go = new GameObject("ElJem_DocumentaryUI");
            _instance = go.AddComponent<DialogueUIController>();
            DontDestroyOnLoad(go);
            return _instance;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            BuildUIIfNeeded();
        }

        private void Update()
        {
            if (_dialogueOpen)
            {
                if (WasAdvancePressed())
                    AdvanceDialogue();
                else if (WasCancelPressed())
                    CloseDialogue();
            }
            else if (_artifactOpen)
            {
                if (Keyboard.current != null && (Keyboard.current.fKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                    TriggerFlashbackFromCard();
                else if (WasCancelPressed())
                    CloseArtifactCard();
            }
        }

        public void SetPrompt(string text)
        {
            BuildUIIfNeeded();
            if (_promptPanel == null) return;

            bool show = !string.IsNullOrEmpty(text) && !_dialogueOpen && !_artifactOpen;
            _promptPanel.SetActive(show);
            if (show)
                _promptText.text = text;
        }

        public void UpdateTimelineHUD(HistoricalPeriod period, bool isFlashbackActive, string flashbackTitle = null)
        {
            BuildUIIfNeeded();
            if (_timelineBadgeText != null)
            {
                if (period == HistoricalPeriod.Modern2026)
                    _timelineBadgeText.text = "EL JEM, TUNISIA — 2026 (MODERN)   |   [WASD] Move  [Shift] Run  [E] Interact  [T] Switch Era";
                else
                    _timelineBadgeText.text = string.IsNullOrEmpty(flashbackTitle)
                        ? "THYSDRUS — 238 AD (ROMAN FLASHBACK)   |   [R] Return to 2026  [T] Switch Era"
                        : $"{flashbackTitle.ToUpperInvariant()}   |   [R] Return to 2026";
            }

            if (_returnHintPanel != null)
                _returnHintPanel.SetActive(isFlashbackActive && period == HistoricalPeriod.Roman238AD);
        }

        public void SetTimelineBadgeVisible(bool visible)
        {
            BuildUIIfNeeded();
            if (_timelineBadgePanel != null)
                _timelineBadgePanel.SetActive(visible);
        }

        public void StartDialogue(CharacterIdentityData identity, DialogueData dialogue, NPCBehaviorController npc, Action onClosed)
        {
            BuildUIIfNeeded();
            _activeIdentity = identity;
            _activeDialogue = dialogue;
            _activeNpc = npc;
            _onDialogueClosed = onClosed;
            _lineIndex = 0;
            _dialogueOpen = true;
            _artifactOpen = false;

            _promptPanel.SetActive(false);
            _artifactPanel.SetActive(false);
            _dialoguePanel.SetActive(true);

            DisplayCurrentLine();
        }

        public void ShowArtifactInspection(HistoricalObjectData data, Action onEnterFlashback, Action onCloseOnly)
        {
            BuildUIIfNeeded();
            _onEnterFlashback = onEnterFlashback;
            _onCloseArtifact = onCloseOnly;
            _artifactOpen = true;
            _dialogueOpen = false;

            _promptPanel.SetActive(false);
            _dialoguePanel.SetActive(false);
            _artifactPanel.SetActive(true);

            if (data != null)
            {
                _artifactTitleText.text = data.objectTitle;
                _artifactDateText.text = $"{data.dateEstimate}  —  Flashback: {data.flashbackTitle}";
                _artifactDescText.text = data.archaeologicalDescription;
            }
        }

        private void DisplayCurrentLine()
        {
            if (_activeDialogue == null || _activeDialogue.lines == null || _lineIndex >= _activeDialogue.lines.Count)
            {
                CloseDialogue();
                return;
            }

            DialogueLine line = _activeDialogue.lines[_lineIndex];
            DialogueSpeakerType speakerType = line.speakerType;
            bool isPlayer = speakerType == DialogueSpeakerType.MainPlayer;

            string speaker = !string.IsNullOrEmpty(line.speakerNameOverride)
                ? line.speakerNameOverride
                : (isPlayer ? "Explorer (You)" : (_activeIdentity != null ? _activeIdentity.displayName : "Speaker"));

            string periodLabel = _activeIdentity != null && _activeIdentity.historicalPeriod == HistoricalPeriod.Roman238AD
                ? "Thysdrus (238 AD)"
                : "El Jem (2026)";
            string role = isPlayer
                ? $"Explorer · {periodLabel}"
                : (_activeIdentity != null ? $"{_activeIdentity.roleTitle}  •  {periodLabel}" : periodLabel);

            _speakerText.text = speaker;
            _roleText.text = role;
            _bodyText.text = line.text;

            bool isLast = _lineIndex >= _activeDialogue.lines.Count - 1;
            _continueHintText.text = isLast ? "[Space / Click] Finish   •   [Esc] Close" : "[Space / Click] Skip / Next   •   [Esc] Close";

            if (_activeNpc != null && !isPlayer)
            {
                string trigger = !string.IsNullOrEmpty(line.npcAnimationTrigger)
                    ? line.npcAnimationTrigger
                    : (_activeIdentity != null ? _activeIdentity.talkingTrigger : "Talk");
                _activeNpc.PlayAnimationTrigger(trigger);
            }

            string voiceKey = !string.IsNullOrEmpty(line.voiceClipKey)
                ? line.voiceClipKey
                : (_activeDialogue != null && !string.IsNullOrEmpty(_activeDialogue.dialogueId)
                    ? $"{_activeDialogue.dialogueId}_{_lineIndex + 1:00}"
                    : null);

            int displayedIndex = _lineIndex;
            DialogueData expectedDialogue = _activeDialogue;
            NarratorAudioController.EnsureExists().PlayDialogueVoice(
                voiceKey,
                speakerType,
                line.text,
                !isPlayer && _activeNpc != null ? _activeNpc.transform : null,
                () =>
                {
                    if (_dialogueOpen && _activeDialogue == expectedDialogue && _lineIndex == displayedIndex)
                        AdvanceDialogue();
                });
        }

        public void AdvanceDialogue()
        {
            if (!_dialogueOpen || _activeDialogue == null)
                return;

            bool currentConcludes = _lineIndex < _activeDialogue.lines.Count && _activeDialogue.lines[_lineIndex].concludesFlashback;
            _lineIndex++;

            if (_lineIndex >= _activeDialogue.lines.Count)
            {
                DialogueData finishedDialogue = _activeDialogue;
                CloseDialogue();
                if (currentConcludes)
                {
                    if (HistoricalTimelineManager.Instance != null && HistoricalTimelineManager.Instance.IsFlashbackActive)
                        HistoricalTimelineManager.Instance.EndFlashback();
                    else
                        OnDialogueConcludedFlashback?.Invoke(finishedDialogue);
                }
                return;
            }

            DisplayCurrentLine();
        }

        public void CloseDialogue()
        {
            if (!_dialogueOpen)
                return;

            _dialogueOpen = false;
            _dialoguePanel.SetActive(false);
            NarratorAudioController.Instance?.StopDialogueVoice(fadeOut: true);

            var cb = _onDialogueClosed;
            _onDialogueClosed = null;
            _activeNpc = null;
            cb?.Invoke();
        }

        // ── Prototype Talk Dialogue (T key) ──────────────────────────────────
        private bool _prototypeTalkOpen;

        /// <summary>Shows a simple two-line exchange panel for the T-key prototype talk.</summary>
        public void ShowPrototypeTalkDialogue(string[] playerLines, string[] npcLines, string npcName, string hint)
        {
            BuildUIIfNeeded();
            if (_dialoguePanel == null) return;
            if (_dialogueOpen) return;   // don't clobber a real dialogue

            string playerSays = (playerLines != null && playerLines.Length > 0) ? playerLines[0] : "Hello!";
            string npcSays    = (npcLines    != null && npcLines.Length    > 0) ? npcLines[0]    : "Hello!";

            if (_speakerText      != null) _speakerText.text      = string.IsNullOrEmpty(npcName) ? "NPC" : npcName;
            if (_roleText         != null) _roleText.text         = "You: \"" + playerSays + "\"";
            if (_bodyText         != null) _bodyText.text         = "\"" + npcSays + "\"";
            if (_continueHintText != null) _continueHintText.text = hint ?? "[T] End conversation";

            _prototypeTalkOpen = true;
            _dialoguePanel.SetActive(true);

            NarratorAudioController.EnsureExists().PlayDialogueVoice(
                "MP_PROTO_01",
                DialogueSpeakerType.MainPlayer,
                playerSays,
                null,
                () =>
                {
                    if (_prototypeTalkOpen)
                    {
                        NarratorAudioController.EnsureExists().PlayDialogueVoice(
                            "NPC_PROTO_01",
                            DialogueSpeakerType.Npc,
                            npcSays,
                            null);
                    }
                });
        }

        /// <summary>Hides the prototype talk panel.</summary>
        public void HidePrototypeTalkDialogue()
        {
            if (_prototypeTalkOpen && _dialoguePanel != null)
                _dialoguePanel.SetActive(false);
            _prototypeTalkOpen = false;
            NarratorAudioController.Instance?.StopDialogueVoice(fadeOut: true);
        }

        private void TriggerFlashbackFromCard()
        {
            if (!_artifactOpen)
                return;

            _artifactOpen = false;
            _artifactPanel.SetActive(false);

            var cb = _onEnterFlashback;
            _onEnterFlashback = null;
            _onCloseArtifact = null;
            cb?.Invoke();
        }

        private void CloseArtifactCard()
        {
            if (!_artifactOpen)
                return;

            _artifactOpen = false;
            _artifactPanel.SetActive(false);

            var cb = _onCloseArtifact;
            _onEnterFlashback = null;
            _onCloseArtifact = null;
            cb?.Invoke();
        }

        private static bool WasAdvancePressed()
        {
            if (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                return true;
            return false;
        }

        private static bool WasCancelPressed()
        {
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        }

        private void BuildUIIfNeeded()
        {
            if (_canvas != null)
                return;

            EnsureEventSystem();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var canvasGo = new GameObject("DocumentaryCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Timeline Badge (Top-Left)
            var badge = CreatePanel(canvasGo.transform, "TimelineBadge", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(820f, 44f), new Color(0.08f, 0.07f, 0.06f, 0.78f));
            _timelineBadgePanel = badge;
            _timelineBadgeText = CreateText(badge.transform, "BadgeText", font, 16, FontStyle.Bold, new Color(0.95f, 0.89f, 0.74f), TextAnchor.MiddleLeft, new Vector2(16f, 0f), new Vector2(-16f, 0f));

            // Return-to-Present Button (Top-Right during flashback)
            _returnHintPanel = CreatePanel(canvasGo.transform, "ReturnFlashbackPanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(290f, 44f), new Color(0.55f, 0.24f, 0.14f, 0.9f));
            var retBtn = _returnHintPanel.AddComponent<Button>();
            retBtn.onClick.AddListener(() => HistoricalTimelineManager.Instance?.EndFlashback());
            _returnHintText = CreateText(_returnHintPanel.transform, "ReturnText", font, 16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero);
            _returnHintText.text = "[R] Return to Modern El Jem";
            _returnHintPanel.SetActive(false);

            // Interaction Prompt (Center-Bottom)
            _promptPanel = CreatePanel(canvasGo.transform, "PromptPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(440f, 46f), new Color(0.07f, 0.07f, 0.08f, 0.84f));
            _promptText = CreateText(_promptPanel.transform, "PromptText", font, 19, FontStyle.Bold, new Color(0.98f, 0.92f, 0.78f), TextAnchor.MiddleCenter, new Vector2(12f, 0f), new Vector2(-12f, 0f));
            _promptPanel.SetActive(false);

            // Dialogue Panel (Bottom)
            _dialoguePanel = CreatePanel(canvasGo.transform, "DialoguePanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(960f, 210f), new Color(0.07f, 0.06f, 0.05f, 0.90f));
            var dlgBtn = _dialoguePanel.AddComponent<Button>();
            dlgBtn.transition = Selectable.Transition.None;
            dlgBtn.onClick.AddListener(AdvanceDialogue);

            _speakerText = CreateAnchoredText(_dialoguePanel.transform, "Speaker", font, 24, FontStyle.Bold, new Color(0.95f, 0.80f, 0.48f), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -18f), new Vector2(-28f, -50f));
            _roleText = CreateAnchoredText(_dialoguePanel.transform, "Role", font, 15, FontStyle.Italic, new Color(0.75f, 0.72f, 0.67f), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -48f), new Vector2(-28f, -72f));
            _bodyText = CreateAnchoredText(_dialoguePanel.transform, "Body", font, 20, FontStyle.Normal, Color.white, TextAnchor.UpperLeft, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(28f, 44f), new Vector2(-28f, -78f));
            _continueHintText = CreateAnchoredText(_dialoguePanel.transform, "Hint", font, 14, FontStyle.Normal, new Color(0.78f, 0.75f, 0.68f), TextAnchor.LowerRight, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(28f, 14f), new Vector2(-28f, 38f));
            _dialoguePanel.SetActive(false);

            // Artifact Inspection Panel (Center)
            _artifactPanel = CreatePanel(canvasGo.transform, "ArtifactPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 340f), new Color(0.08f, 0.07f, 0.06f, 0.94f));
            _artifactTitleText = CreateAnchoredText(_artifactPanel.transform, "Title", font, 26, FontStyle.Bold, new Color(0.96f, 0.82f, 0.50f), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -22f), new Vector2(-28f, -58f));
            _artifactDateText = CreateAnchoredText(_artifactPanel.transform, "Date", font, 16, FontStyle.Italic, new Color(0.82f, 0.76f, 0.66f), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(28f, -60f), new Vector2(-28f, -86f));
            _artifactDescText = CreateAnchoredText(_artifactPanel.transform, "Desc", font, 18, FontStyle.Normal, Color.white, TextAnchor.UpperLeft, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(28f, 84f), new Vector2(-28f, -94f));

            _enterFlashbackButton = CreateButton(_artifactPanel.transform, "EnterFlashbackBtn", "[F] Enter Flashback (238 AD)", font, new Vector2(0f, 0f), new Vector2(28f, 22f), new Vector2(310f, 44f), new Color(0.62f, 0.30f, 0.14f, 1f));
            _enterFlashbackButton.onClick.AddListener(TriggerFlashbackFromCard);

            _closeArtifactButton = CreateButton(_artifactPanel.transform, "CloseArtifactBtn", "[Esc] Close", font, new Vector2(1f, 0f), new Vector2(-28f, 22f), new Vector2(160f, 44f), new Color(0.24f, 0.24f, 0.26f, 1f));
            _closeArtifactButton.onClick.AddListener(CloseArtifactCard);

            _artifactPanel.SetActive(false);

            UpdateTimelineHUD(HistoricalPeriod.Modern2026, false);
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null)
                return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color bgColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin;
            if (anchorMin == new Vector2(0.5f, 0.5f)) rt.pivot = new Vector2(0.5f, 0.5f);
            if (anchorMin == new Vector2(0.5f, 0f)) rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            return go;
        }

        private static Text CreateText(Transform parent, string name, Font font, int size, FontStyle style, Color color, TextAnchor align, Vector2 offsetMin, Vector2 offsetMax)
        {
            return CreateAnchoredText(parent, name, font, size, style, color, align, Vector2.zero, Vector2.one, offsetMin, offsetMax);
        }

        private static Text CreateAnchoredText(Transform parent, string name, Font font, int size, FontStyle style, Color color, TextAnchor align, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, string label, Font font, Vector2 anchor, Vector2 pos, Vector2 size, Color bg)
        {
            var go = CreatePanel(parent, name, anchor, anchor, pos, size, bg);
            var rt = go.GetComponent<RectTransform>();
            rt.pivot = anchor;
            var btn = go.AddComponent<Button>();
            var txt = CreateText(go.transform, "Label", font, 16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero);
            txt.text = label;
            return btn;
        }
    }
}
