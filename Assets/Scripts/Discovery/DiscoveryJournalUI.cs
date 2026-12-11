using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ElJem.Characters.Player;

namespace ElJem.Discovery
{
    /// <summary>
    /// Toggleable [Tab / N] Historical Field Journal UI with clean paginated entries
    /// covering all 8 El Jem storytelling locations, 3 artifacts, and historical accuracy notes.
    /// </summary>
    public sealed class DiscoveryJournalUI : MonoBehaviour
    {
        private ElJemDiscoveryManager manager;
        private Canvas canvas;
        private GameObject panel;
        private Text headerStatsText;
        private Text pageIndicatorText;
        private Text entriesBodyText;
        private Button prevButton;
        private Button nextButton;
        private bool isOpen;
        private int currentPage;
        private const int EntriesPerPage = 3;

        private ThirdPersonCharacterController playerController;
        private ThirdPersonCameraRig cameraRig;

        public bool IsOpen => isOpen;

        public void Initialize(ElJemDiscoveryManager discoveryManager)
        {
            manager = discoveryManager;
            playerController = FindAnyObjectByType<ThirdPersonCharacterController>();
            cameraRig = FindAnyObjectByType<ThirdPersonCameraRig>();
            BuildUI();
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.tabKey.wasPressedThisFrame || kb.nKey.wasPressedThisFrame)
                Toggle();
            else if (isOpen && kb.escapeKey.wasPressedThisFrame)
                SetOpen(false);
            else if (isOpen && kb.leftArrowKey.wasPressedThisFrame)
                ChangePage(-1);
            else if (isOpen && kb.rightArrowKey.wasPressedThisFrame)
                ChangePage(1);
        }

        public void Toggle() => SetOpen(!isOpen);

        public void SetOpen(bool open)
        {
            if (panel == null) return;
            isOpen = open;
            panel.SetActive(open);

            if (playerController == null) playerController = FindAnyObjectByType<ThirdPersonCharacterController>();
            if (cameraRig == null) cameraRig = FindAnyObjectByType<ThirdPersonCameraRig>();

            if (open)
            {
                RefreshContent();
                playerController?.SetMovementLocked(true);
                cameraRig?.SetInputLocked(true);
            }
            else
            {
                playerController?.SetMovementLocked(false);
                cameraRig?.SetInputLocked(false);
            }
        }

        public void RefreshIfOpen()
        {
            if (isOpen)
                RefreshContent();
        }

        private void ChangePage(int delta)
        {
            int totalPages = GetTotalPages();
            currentPage = Mathf.Clamp(currentPage + delta, 0, totalPages - 1);
            RefreshContent();
        }

        private int GetTotalPages()
        {
            int locCount = manager != null ? manager.Locations.Count : 8;
            int locPages = Mathf.CeilToInt(locCount / (float)EntriesPerPage);
            return locPages + 1; // +1 final page for Artifacts & Historical Notes
        }

        private void RefreshContent()
        {
            if (manager == null || entriesBodyText == null) return;

            ElJemStoryState story = ElJemStoryState.EnsureExists();
            int totalPages = GetTotalPages();
            currentPage = Mathf.Clamp(currentPage, 0, totalPages - 1);

            headerStatsText.text =
                $"DISCOVERED SITES: {manager.DiscoveredLocationCount} / {manager.TotalLocationCount}   ·   " +
                $"ARTIFACTS: {manager.DiscoveredArtifactCount} / {manager.TotalArtifactCount}   ·   " +
                $"Use [← / →] or buttons to flip pages";

            if (pageIndicatorText != null)
                pageIndicatorText.text = $"Page {currentPage + 1} / {totalPages}";

            if (prevButton != null) prevButton.interactable = currentPage > 0;
            if (nextButton != null) nextButton.interactable = currentPage < totalPages - 1;

            var sb = new StringBuilder();
            int locPages = Mathf.CeilToInt(manager.Locations.Count / (float)EntriesPerPage);

            if (currentPage < locPages)
            {
                int start = currentPage * EntriesPerPage;
                int end = Mathf.Min(manager.Locations.Count, start + EntriesPerPage);
                for (int i = start; i < end; i++)
                {
                    DiscoveryEntrySpec loc = manager.Locations[i];
                    bool found = story.DiscoveredLocations.Contains(loc.id);
                    if (found)
                    {
                        sb.AppendLine($"[✓] {loc.title.ToUpperInvariant()}  —  {loc.guideName} ({loc.guideRole})");
                        sb.AppendLine($"    {loc.journalText}");
                        sb.AppendLine($"    Historical Note: {loc.historicalAccuracyNote}");
                    }
                    else
                    {
                        sb.AppendLine($"[ ] {loc.title}  ({loc.subtitle})");
                        sb.AppendLine($"    Undiscovered — Locate and speak with {loc.guideName} to record this entry.");
                    }
                    sb.AppendLine();
                }
            }
            else
            {
                sb.AppendLine("── ARCHAEOLOGICAL ARTIFACTS ──");
                sb.AppendLine();
                AppendArtifactLine(sb, story, "ARTIFACT_CLAY_SEAL", "Clay Amphora Seal (c. 220–240 AD)",
                    "Olive-oil amphora seal near the western masonry piers. Olive exports funded the wealth of Thysdrus.");
                AppendArtifactLine(sb, story, "ARTIFACT_ROMAN_COIN", "Roman Sestertius of Gordian I (238 AD)",
                    "Found along the southern arcaded gallery. Commemorates the Gordian era in Roman Africa Proconsularis.");
                AppendArtifactLine(sb, story, "ARTIFACT_MOSAIC_FRAGMENT", "Beast Hunt Mosaic Fragment (c. 230 AD)",
                    "Found on the northeast arena perimeter, reflecting Thysdrus's celebrated mosaic tradition.");
                sb.AppendLine();
                sb.AppendLine("── HISTORICAL RESPONSIBILITY NOTE ──");
                sb.AppendLine("    This documentary distinguishes verified El Jem archaeology (the 3rd-century limestone amphitheatre,");
                sb.AppendLine("    64-bay three-tier facade, subterranean cross-shaped hypogeum, and UNESCO heritage status) from general");
                sb.AppendLine("    Roman amphitheatre reconstructions such as the representative gladiator-versus-lion venatio.");
            }

            entriesBodyText.text = sb.ToString();
        }

        private static void AppendArtifactLine(StringBuilder sb, ElJemStoryState story, string id, string label, string detail)
        {
            bool found = story.DiscoveredArtifacts.Contains(id);
            if (found)
            {
                sb.AppendLine($"[✓] {label}");
                sb.AppendLine($"    {detail}");
            }
            else
            {
                sb.AppendLine($"[ ] {label} — Examine its limestone pedestal with [E] to catalogue.");
            }
            sb.AppendLine();
        }

        private void BuildUI()
        {
            if (canvas != null) return;

            var canvasGo = new GameObject("DiscoveryJournalCanvas");
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 75;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            panel = new GameObject("JournalPanel");
            panel.transform.SetParent(canvasGo.transform, false);
            var rt = panel.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1260f, 760f);
            var bg = panel.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.07f, 0.05f, 0.94f);

            var title = CreateText(panel.transform, "Title", font, 28, FontStyle.Bold, new Color(0.95f, 0.78f, 0.42f),
                new Vector2(36f, -64f), new Vector2(-36f, -20f), new Vector2(0f, 1f), new Vector2(1f, 1f));
            title.text = "FIELD JOURNAL — EL JEM (ANCIENT THYSDRUS)";

            headerStatsText = CreateText(panel.transform, "Stats", font, 16, FontStyle.Bold, new Color(0.86f, 0.82f, 0.72f),
                new Vector2(36f, -96f), new Vector2(-36f, -64f), new Vector2(0f, 1f), new Vector2(1f, 1f));

            // Inner card (no Mask/RectMask2D so UI renders crisply on all drivers)
            var bodyBgGo = new GameObject("BodyFrame");
            bodyBgGo.transform.SetParent(panel.transform, false);
            var bodyBgRt = bodyBgGo.AddComponent<RectTransform>();
            bodyBgRt.anchorMin = Vector2.zero;
            bodyBgRt.anchorMax = Vector2.one;
            bodyBgRt.offsetMin = new Vector2(32f, 82f);
            bodyBgRt.offsetMax = new Vector2(-32f, -106f);
            bodyBgGo.AddComponent<Image>().color = new Color(0.12f, 0.10f, 0.08f, 0.92f);

            entriesBodyText = CreateText(bodyBgGo.transform, "EntriesBody", font, 18, FontStyle.Normal, new Color(0.95f, 0.92f, 0.86f),
                new Vector2(24f, 18f), new Vector2(-24f, -18f), Vector2.zero, Vector2.one);
            entriesBodyText.alignment = TextAnchor.UpperLeft;
            entriesBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            entriesBodyText.verticalOverflow = VerticalWrapMode.Overflow;
            entriesBodyText.lineSpacing = 1.18f;

            prevButton = CreateButton(panel.transform, "PrevBtn", "< Previous", font, new Vector2(0f, 0f), new Vector2(32f, 20f), new Vector2(160f, 44f),
                new Color(0.24f, 0.21f, 0.17f, 1f), () => ChangePage(-1));
            nextButton = CreateButton(panel.transform, "NextBtn", "Next >", font, new Vector2(0f, 0f), new Vector2(204f, 20f), new Vector2(160f, 44f),
                new Color(0.24f, 0.21f, 0.17f, 1f), () => ChangePage(1));

            pageIndicatorText = CreateText(panel.transform, "PageIndicator", font, 16, FontStyle.Bold, new Color(0.92f, 0.84f, 0.64f),
                new Vector2(380f, 20f), new Vector2(-260f, 64f), new Vector2(0f, 0f), new Vector2(1f, 0f));
            pageIndicatorText.alignment = TextAnchor.MiddleCenter;

            CreateButton(panel.transform, "CloseBtn", "Close [Tab / Esc]", font, new Vector2(1f, 0f), new Vector2(-32f, 20f), new Vector2(200f, 44f),
                new Color(0.56f, 0.25f, 0.13f, 1f), () => SetOpen(false));

            panel.SetActive(false);
        }

        private static Button CreateButton(Transform parent, string name, string label, Font font, Vector2 anchor,
            Vector2 pos, Vector2 size, Color bg, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.AddComponent<Image>().color = bg;
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            var txt = CreateText(go.transform, "Label", font, 16, FontStyle.Bold, Color.white, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.text = label;
            return btn;
        }

        private static Text CreateText(Transform parent, string name, Font font, int size, FontStyle style, Color color,
            Vector2 offsetMin, Vector2 offsetMax, Vector2 anchorMin, Vector2 anchorMax)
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
            txt.alignment = TextAnchor.MiddleLeft;
            return txt;
        }
    }
}
