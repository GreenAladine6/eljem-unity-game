using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ElJem.Characters.Interaction;
using ElJem.Characters.NPC;
using ElJem.Characters.Player;
using ElJem.Characters.Timeline;

namespace ElJem.Characters.UI
{
    /// <summary>
    /// Prototype character-testing HUD. Self-bootstraps its own canvas.
    /// Controls:
    ///   C — Change Main Character Skin (Modern / Roman only)
    ///   T — Talk to Nearby NPC
    ///   O — Stop / Resume All NPC Movement (via NPCMovementManager)
    ///   Arrow keys / WASD — Move | R (hold) — Run | J — Jump | P — Pick Up
    /// </summary>
    public class PrototypeTestingUI : MonoBehaviour
    {
        [Header("References (auto-found if empty)")]
        [SerializeField] private PlayerAppearanceController appearanceController;
        [SerializeField] private ThirdPersonCharacterController playerController;
        [SerializeField] private PlayerInteractionController interactionController;

        private Text _charNameText;
        private Text _outfitText;
        private Text _npcMoveText;
        private Text _animStateText;
        private Text _speedText;
        private Button _outfitButton;
        private Text _outfitButtonLabel;

        private float _pollTimer;
        private const float PollInterval = 0.1f;

        private void Awake()
        {
            if (appearanceController == null)
                appearanceController = FindAnyObjectByType<PlayerAppearanceController>();
            if (playerController == null)
                playerController = FindAnyObjectByType<ThirdPersonCharacterController>();
            if (interactionController == null)
                interactionController = FindAnyObjectByType<PlayerInteractionController>();

            BuildUI();
            RefreshStateDisplay();
        }

        private void Update()
        {
            // C — Change Main Character Skin (never interferes with NPC dialogue)
            if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
            {
                if (interactionController == null || !interactionController.IsTalking)
                    OnOutfitButtonClicked();
            }

            _pollTimer += Time.deltaTime;
            if (_pollTimer < PollInterval) return;
            _pollTimer = 0f;
            RefreshStateDisplay();
        }

        private void BuildUI()
        {
            GameObject canvasGO = new GameObject("PrototypeUI_Canvas");
            canvasGO.transform.SetParent(transform, false);
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            canvasGO.AddComponent<CanvasScaler>();
            canvasGO.AddComponent<GraphicRaycaster>();

            CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Bottom-left info panel
            GameObject infoPanel = MakePanel(canvasGO.transform, "InfoPanel",
                new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(16f, 16f),
                new Vector2(380f, 168f));
            MakePanelBg(infoPanel);

            float lineH = 28f;
            _charNameText  = MakeLabel(infoPanel.transform, "CharName",  "Character: Main Player",  0, lineH, 20, FontStyle.Bold);
            _outfitText    = MakeLabel(infoPanel.transform, "Outfit",    "Active Skin: Modern",     1, lineH, 18, FontStyle.Normal);
            _npcMoveText   = MakeLabel(infoPanel.transform, "NpcMove",   "NPC MOVEMENT: ON",        2, lineH, 18, FontStyle.Bold);
            _animStateText = MakeLabel(infoPanel.transform, "AnimState", "Anim: —",                 3, lineH, 17, FontStyle.Normal);
            _speedText     = MakeLabel(infoPanel.transform, "Speed",     "Speed: 0.00 m/s",         4, lineH, 17, FontStyle.Normal);

            // Bottom-right controls panel
            GameObject ctrlPanel = MakePanel(canvasGO.transform, "ControlsPanel",
                new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-16f, 16f),
                new Vector2(360f, 250f));
            MakePanelBg(ctrlPanel);

            MakeLabel(ctrlPanel.transform, "CtrlTitle", "── CONTROLS ──",                       0, lineH, 18, FontStyle.Bold);
            MakeLabel(ctrlPanel.transform, "C1", "C      — Change Skin (Player Only)",          1, lineH, 16, FontStyle.Bold);
            MakeLabel(ctrlPanel.transform, "C2", "T      — Talk to Nearby NPC",                 2, lineH, 16, FontStyle.Bold);
            MakeLabel(ctrlPanel.transform, "C3", "O      — Stop / Resume All NPC Movement",     3, lineH, 16, FontStyle.Bold);
            MakeLabel(ctrlPanel.transform, "C4", "WASD   — Move",                               4, lineH, 16, FontStyle.Normal);
            MakeLabel(ctrlPanel.transform, "C5", "R hold — Run",                                5, lineH, 16, FontStyle.Normal);
            MakeLabel(ctrlPanel.transform, "C6", "J      — Jump",                               6, lineH, 16, FontStyle.Normal);
            MakeLabel(ctrlPanel.transform, "C7", "P      — Pick Up",                            7, lineH, 16, FontStyle.Normal);

            // Top-right CHANGE SKIN button
            GameObject btnGO = new GameObject("OutfitButton");
            btnGO.transform.SetParent(canvasGO.transform, false);
            RectTransform btnRT = btnGO.AddComponent<RectTransform>();
            btnRT.anchorMin = new Vector2(1f, 1f);
            btnRT.anchorMax = new Vector2(1f, 1f);
            btnRT.pivot = new Vector2(1f, 1f);
            btnRT.sizeDelta = new Vector2(250f, 56f);
            btnRT.anchoredPosition = new Vector2(-16f, -16f);

            Image btnImg = btnGO.AddComponent<Image>();
            btnImg.color = new Color(0.55f, 0.28f, 0.16f, 0.94f);

            _outfitButton = btnGO.AddComponent<Button>();
            ColorBlock cb = _outfitButton.colors;
            cb.highlightedColor = new Color(0.68f, 0.36f, 0.22f, 1f);
            cb.pressedColor = new Color(0.42f, 0.20f, 0.11f, 1f);
            _outfitButton.colors = cb;
            _outfitButton.onClick.AddListener(OnOutfitButtonClicked);

            GameObject labelGO = new GameObject("Label");
            labelGO.transform.SetParent(btnGO.transform, false);
            RectTransform labelRT = labelGO.AddComponent<RectTransform>();
            labelRT.anchorMin = Vector2.zero;
            labelRT.anchorMax = Vector2.one;
            labelRT.sizeDelta = Vector2.zero;
            labelRT.anchoredPosition = Vector2.zero;

            _outfitButtonLabel = labelGO.AddComponent<Text>();
            _outfitButtonLabel.text = "[C] CHANGE SKIN";
            _outfitButtonLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _outfitButtonLabel.fontSize = 17;
            _outfitButtonLabel.fontStyle = FontStyle.Bold;
            _outfitButtonLabel.color = Color.white;
            _outfitButtonLabel.alignment = TextAnchor.MiddleCenter;
        }

        private void RefreshStateDisplay()
        {
            if (_npcMoveText != null)
            {
                bool npcMoveOn = NPCMovementManager.Instance == null || NPCMovementManager.Instance.IsMovementEnabled;
                _npcMoveText.text = npcMoveOn ? "NPC MOVEMENT: ON" : "NPC MOVEMENT: PAUSED";
                _npcMoveText.color = npcMoveOn ? new Color(0.55f, 0.95f, 0.60f) : new Color(1f, 0.65f, 0.35f);
            }

            if (appearanceController == null) return;

            bool isModern = appearanceController.ActivePeriod == HistoricalPeriod.Modern2026;

            if (_charNameText != null)
                _charNameText.text = "Character: Main Player";

            if (_outfitText != null)
                _outfitText.text = isModern ? "Active Skin: Modern (2026)" : "Active Skin: Roman (238 CE)";

            if (_animStateText != null)
            {
                Animator anim = appearanceController.ActiveAnimator;
                if (anim != null && anim.runtimeAnimatorController != null)
                {
                    AnimatorClipInfo[] clips = anim.GetCurrentAnimatorClipInfo(0);
                    string clipName = clips.Length > 0 && clips[0].clip != null
                        ? clips[0].clip.name
                        : anim.GetCurrentAnimatorStateInfo(0).ToString();
                    int at = clipName.IndexOf('@');
                    if (at > 0) clipName = clipName.Substring(0, at);
                    _animStateText.text = $"Anim: {clipName}";
                }
                else
                {
                    _animStateText.text = "Anim: —";
                }
            }

            if (_speedText != null && playerController != null)
                _speedText.text = $"Speed: {playerController.CurrentSpeed:F2} m/s";

            if (_outfitButtonLabel != null)
            {
                string next = isModern ? "→ ROMAN (238 CE)" : "→ MODERN (2026)";
                _outfitButtonLabel.text = $"[C] CHANGE SKIN\n{next}";
            }
        }

        private void OnOutfitButtonClicked()
        {
            if (appearanceController != null)
                appearanceController.ToggleAppearance();

            RefreshStateDisplay();
        }

        private static GameObject MakePanel(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.sizeDelta = sizeDelta;
            rt.anchoredPosition = anchoredPos;
            return go;
        }

        private static void MakePanelBg(GameObject panel)
        {
            var img = panel.AddComponent<Image>();
            img.color = new Color(0.06f, 0.05f, 0.04f, 0.78f);
        }

        private static Text MakeLabel(Transform parent, string name, string defaultText,
            int row, float rowHeight, int fontSize, FontStyle style)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(-20f, rowHeight);
            rt.anchoredPosition = new Vector2(12f, -(10f + row * rowHeight));

            var txt = go.AddComponent<Text>();
            txt.text = defaultText;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleLeft;
            return txt;
        }
    }
}
