using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ElJem
{
    public sealed class ElJemGameplayHud : MonoBehaviour
    {
        private const float MaxHealth = 100f;

        private Transform player;
        private ElJemSite site;
        private ElJemPlayerCombat playerCombat;

        private float targetHealth = MaxHealth;
        private float displayedHealth = MaxHealth;
        private int score;
        private int waveNumber;
        private int totalWaves = 3;

        private Canvas canvas;
        private Text healthText;
        private Image healthFill;
        private Image dodgeFill;
        private Text waveText;
        private Text scoreText;
        private Text objectiveText;
        private Text interactionPromptText;
        private Text hintText;
        private RectTransform minimapPanelRect;
        private RectTransform vitalityPanelRect;
        private Transform dodgeControlsRoot;
        private Text minimapLabelText;
        private RawImage minimapImage;
        private RectTransform minimapImageRect;
        private Image objectiveMarker;
        private Image playerMarker;
        private Image damageOverlay;
        private Image flashOverlay;
        private Text milestoneBannerText;
        private float damageOverlayAlpha;

        private Camera minimapCamera;
        private RenderTexture minimapTexture;
        private Transform trackedTarget;

        private readonly List<FloatingPopup> popups = new List<FloatingPopup>();

        private sealed class FloatingPopup
        {
            public RectTransform rect;
            public Text text;
            public Vector3 worldPos;
            public float elapsed;
            public float duration;
            public Color baseColor;
        }

        public float CurrentHealth => targetHealth;
        public float MaxHealthValue => MaxHealth;

        public void Initialize(Transform playerTransform, ElJemSite activeSite, ElJemPlayerCombat combat)
        {
            player = playerTransform;
            site = activeSite;
            playerCombat = combat;
            BuildHud();
            SetHealth(MaxHealth);
            SetScore(0);
            SetWave(0, totalWaves);
            SetObjectiveText("Explore El Jem or enter the Arena");
        }

        public void SetSite(ElJemSite activeSite)
        {
            site = activeSite;
        }

        public void SetTrackedTarget(Transform target)
        {
            trackedTarget = target;
        }

        private void Update()
        {
            if (player == null)
                return;

            if (healthFill != null)
            {
                displayedHealth = Mathf.MoveTowards(displayedHealth, targetHealth, Time.deltaTime * 65f);
                healthFill.fillAmount = Mathf.Clamp01(displayedHealth / MaxHealth);
            }

            if (dodgeFill != null && playerCombat != null)
                dodgeFill.fillAmount = playerCombat.DodgeCooldownProgress;

            UpdateMinimapCamera();
            UpdateMinimapMarkers();
            UpdateDamageOverlay();
            UpdatePopups();
        }

        private void BuildHud()
        {
            if (canvas != null)
                return;

            var canvasObject = new GameObject("HUD Canvas");
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObject.AddComponent<GraphicRaycaster>();

            BuildHealthPanel(canvasObject.transform);
            BuildObjectivePanel(canvasObject.transform);
            BuildMinimapPanel(canvasObject.transform);
            BuildHintsAndOverlays(canvasObject.transform);
        }

        private void BuildHealthPanel(Transform parent)
        {
            Sprite sprite = ElJemEnemyHealthBar.GetWhiteSprite();
            RectTransform panel = CreatePanel(parent, "HealthPanel", new Vector2(22f, -22f), new Vector2(360f, 122f), TextAnchor.UpperLeft);
            vitalityPanelRect = panel;

            CreateText(panel, "HealthLabel", "VITALITY", new Vector2(16f, -10f), 16, FontStyle.Bold, TextAnchor.UpperLeft, new Color(0.91f, 0.72f, 0.36f, 1f));
            healthText = CreateText(panel, "HealthValue", "100 / 100", new Vector2(16f, -34f), 16, FontStyle.Bold, TextAnchor.UpperLeft, new Color(0.98f, 0.94f, 0.86f, 1f));

            RectTransform barBack = CreateRect(panel, "HealthBarBack", new Vector2(16f, -60f), new Vector2(328f, 18f), TextAnchor.UpperLeft);
            Image backImage = barBack.gameObject.AddComponent<Image>();
            backImage.sprite = sprite;
            backImage.color = new Color(0.18f, 0.11f, 0.08f, 0.96f);

            RectTransform barFill = CreateRect(barBack, "HealthBarFill", Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft);
            barFill.anchorMin = Vector2.zero;
            barFill.anchorMax = Vector2.one;
            barFill.offsetMin = new Vector2(2f, 2f);
            barFill.offsetMax = new Vector2(-2f, -2f);
            healthFill = barFill.gameObject.AddComponent<Image>();
            healthFill.sprite = sprite;
            healthFill.color = new Color(0.84f, 0.24f, 0.17f, 0.98f);
            healthFill.type = Image.Type.Filled;
            healthFill.fillMethod = Image.FillMethod.Horizontal;
            healthFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            healthFill.fillAmount = 1f;

            var dodgeBarRoot = new GameObject("DodgeBarControls", typeof(RectTransform));
            dodgeBarRoot.transform.SetParent(panel, false);
            dodgeControlsRoot = dodgeBarRoot.transform;
            CreateText(dodgeBarRoot.transform, "DodgeLabel", "DODGE READY", new Vector2(16f, -85f), 12, FontStyle.Bold, TextAnchor.UpperLeft, new Color(0.82f, 0.78f, 0.70f, 1f));
            RectTransform dodgeBack = CreateRect(dodgeBarRoot.transform, "DodgeBarBack", new Vector2(130f, -88f), new Vector2(214f, 10f), TextAnchor.UpperLeft);
            Image dodgeBackImg = dodgeBack.gameObject.AddComponent<Image>();
            dodgeBackImg.sprite = sprite;
            dodgeBackImg.color = new Color(0.16f, 0.13f, 0.10f, 0.92f);

            RectTransform dodgeFillRect = CreateRect(dodgeBack, "DodgeBarFill", Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft);
            dodgeFillRect.anchorMin = Vector2.zero;
            dodgeFillRect.anchorMax = Vector2.one;
            dodgeFillRect.offsetMin = new Vector2(1f, 1f);
            dodgeFillRect.offsetMax = new Vector2(-1f, -1f);
            dodgeFill = dodgeFillRect.gameObject.AddComponent<Image>();
            dodgeFill.sprite = sprite;
            dodgeFill.color = new Color(0.88f, 0.68f, 0.26f, 0.96f);
            dodgeFill.type = Image.Type.Filled;
            dodgeFill.fillMethod = Image.FillMethod.Horizontal;
            dodgeFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            dodgeFill.fillAmount = 1f;
        }

        private void BuildObjectivePanel(Transform parent)
        {
            RectTransform panel = CreatePanel(parent, "ObjectivePanel", new Vector2(0f, -22f), new Vector2(680f, 108f), TextAnchor.UpperCenter);
            waveText = CreateText(panel, "WaveHeader", "ARENA OF THYSDRUS", new Vector2(-120f, -12f), 18, FontStyle.Bold, TextAnchor.UpperCenter, new Color(0.91f, 0.72f, 0.36f, 1f));
            scoreText = CreateText(panel, "ScoreHeader", "SCORE: 0", new Vector2(190f, -12f), 18, FontStyle.Bold, TextAnchor.UpperCenter, new Color(0.98f, 0.92f, 0.78f, 1f));
            objectiveText = CreateText(panel, "ObjectiveValue", string.Empty, new Vector2(0f, -52f), 19, FontStyle.Normal, TextAnchor.UpperCenter, new Color(0.98f, 0.95f, 0.89f, 1f));
            interactionPromptText = CreateText(panel, "InteractionPrompt", string.Empty, new Vector2(0f, -82f), 15, FontStyle.Bold, TextAnchor.UpperCenter, new Color(0.98f, 0.82f, 0.43f, 1f));
        }

        private void BuildMinimapPanel(Transform parent)
        {
            Sprite sprite = ElJemEnemyHealthBar.GetWhiteSprite();
            RectTransform panel = CreatePanel(parent, "MinimapPanel", new Vector2(-22f, -22f), new Vector2(230f, 260f), TextAnchor.UpperRight);
            minimapPanelRect = panel;
            minimapLabelText = CreateText(panel, "MinimapLabel", "ARENA RADAR", new Vector2(-16f, -10f), 15, FontStyle.Bold, TextAnchor.UpperRight, new Color(0.91f, 0.72f, 0.36f, 1f));

            RectTransform mapFrame = CreateRect(panel, "MapFrame", new Vector2(-16f, -36f), new Vector2(198f, 198f), TextAnchor.UpperRight);
            Image frameImage = mapFrame.gameObject.AddComponent<Image>();
            frameImage.sprite = sprite;
            frameImage.color = new Color(0.18f, 0.14f, 0.10f, 0.96f);

            minimapImageRect = CreateRect(mapFrame, "MapImage", new Vector2(6f, -6f), new Vector2(186f, 186f), TextAnchor.UpperLeft);
            minimapImage = minimapImageRect.gameObject.AddComponent<RawImage>();

            minimapTexture = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32);
            minimapTexture.name = "ElJem_Minimap_RT";
            minimapTexture.Create();
            minimapImage.texture = minimapTexture;

            GameObject cameraObject = new GameObject("Minimap Camera");
            cameraObject.transform.SetParent(transform, false);
            cameraObject.layer = 5; // Keep the overlay-only map camera out of the world camera.
            minimapCamera = cameraObject.AddComponent<Camera>();
            minimapCamera.orthographic = true;
            minimapCamera.orthographicSize = 36f;
            minimapCamera.nearClipPlane = 0.3f;
            minimapCamera.farClipPlane = 350f;
            minimapCamera.clearFlags = CameraClearFlags.SolidColor;
            minimapCamera.backgroundColor = new Color(0.27f, 0.23f, 0.19f, 1f);
            int crowdLayer = LayerMask.NameToLayer("Crowd");
            int mask = ~(1 << 5);
            if (crowdLayer >= 0) mask &= ~(1 << crowdLayer);
            minimapCamera.cullingMask = mask;
            minimapCamera.targetTexture = minimapTexture;
            minimapCamera.depth = -5f;

            var urpMini = cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            urpMini.renderShadows = false;
            urpMini.renderPostProcessing = false;

            playerMarker = CreateMarker(minimapImageRect, "PlayerMarker", new Color(0.28f, 0.92f, 0.52f, 0.96f), 12f);
            objectiveMarker = CreateMarker(minimapImageRect, "ObjectiveMarker", new Color(0.98f, 0.42f, 0.20f, 0.98f), 11f);
        }

        private void BuildHintsAndOverlays(Transform parent)
        {
            Sprite sprite = ElJemEnemyHealthBar.GetWhiteSprite();
            RectTransform panel = CreatePanel(parent, "HintsPanel", new Vector2(22f, 22f), new Vector2(1060f, 48f), TextAnchor.LowerLeft);
            hintText = CreateText(panel, "HintText", string.Empty, new Vector2(16f, 0f), 14, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.95f, 0.91f, 0.82f, 1f));
            hintText.rectTransform.sizeDelta = new Vector2(1028f, 40f);
            hintText.horizontalOverflow = HorizontalWrapMode.Wrap;

            RectTransform overlayRect = CreateRect(parent, "DamageOverlay", Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            damageOverlay = overlayRect.gameObject.AddComponent<Image>();
            damageOverlay.sprite = sprite;
            damageOverlay.color = new Color(0.78f, 0.10f, 0.06f, 0f);
            damageOverlay.raycastTarget = false;

            RectTransform flashRect = CreateRect(parent, "FlashOverlay", Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);
            flashRect.anchorMin = Vector2.zero;
            flashRect.anchorMax = Vector2.one;
            flashRect.offsetMin = Vector2.zero;
            flashRect.offsetMax = Vector2.zero;
            flashOverlay = flashRect.gameObject.AddComponent<Image>();
            flashOverlay.sprite = sprite;
            flashOverlay.color = new Color(0.94f, 0.72f, 0.28f, 0f);
            flashOverlay.raycastTarget = false;

            RectTransform bannerRect = CreateRect(parent, "MilestoneBanner", new Vector2(0f, 180f), new Vector2(1280f, 110f), TextAnchor.MiddleCenter);
            milestoneBannerText = bannerRect.gameObject.AddComponent<Text>();
            milestoneBannerText.text = string.Empty;
            milestoneBannerText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            milestoneBannerText.fontSize = 36;
            milestoneBannerText.fontStyle = FontStyle.Bold;
            milestoneBannerText.alignment = TextAnchor.MiddleCenter;
            milestoneBannerText.horizontalOverflow = HorizontalWrapMode.Wrap;
            milestoneBannerText.color = new Color(0.98f, 0.84f, 0.44f, 1f);
            milestoneBannerText.raycastTarget = false;
            var shadow = bannerRect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.08f, 0.05f, 0.03f, 0.9f);
            shadow.effectDistance = new Vector2(2f, -2f);
            bannerRect.localScale = Vector3.zero;
        }

        public void SetHealth(float value)
        {
            targetHealth = Mathf.Clamp(value, 0f, MaxHealth);
            if (healthText != null)
                healthText.text = Mathf.CeilToInt(targetHealth) + " / " + Mathf.RoundToInt(MaxHealth);
        }

        public void ApplyDamageFlash()
        {
            damageOverlayAlpha = Mathf.Clamp01(damageOverlayAlpha + 0.32f);
        }

        public void SetScore(int newScore)
        {
            score = newScore;
            if (scoreText != null)
                scoreText.text = "SCORE: " + score;
        }

        public void SetWave(int wave, int maxWaves)
        {
            waveNumber = wave;
            totalWaves = maxWaves;
            if (waveText != null)
                waveText.text = wave > 0 ? $"WAVE {wave} / {maxWaves}" : "THYSDRUS ARENA";
        }

        public void SetObjectiveText(string text)
        {
            if (objectiveText != null)
                objectiveText.text = string.IsNullOrEmpty(text) ? "Explore El Jem" : text;
        }

        public void SetInteractionPrompt(string text)
        {
            if (interactionPromptText == null)
                return;

            interactionPromptText.text = text ?? string.Empty;
            interactionPromptText.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        public void SetControlHints(bool arenaCombat)
        {
            if (hintText != null)
                hintText.text = arenaCombat
                    ? "WASD Move  |  Shift Sprint  |  Mouse Look  |  J Jump  |  LMB/F Strike  |  RMB/Q Block  |  Space Dodge  |  Esc Pause"
                    : "WASD Move  |  Shift Sprint  |  Mouse Look  |  J Jump  |  C Crouch  |  E Interact  |  Tab Journal  |  Esc Pause";

            if (waveText != null)
            {
                waveText.text = arenaCombat ? "ARENA OF THYSDRUS" : "EL JEM HISTORICAL EXPLORATION";
                waveText.rectTransform.anchoredPosition = arenaCombat ? new Vector2(-120f, -12f) : new Vector2(0f, -12f);
            }

            if (scoreText != null)
                scoreText.gameObject.SetActive(arenaCombat);

            if (dodgeFill != null)
            {
                if (vitalityPanelRect != null)
                    vitalityPanelRect.gameObject.SetActive(true);
                if (dodgeControlsRoot != null) dodgeControlsRoot.gameObject.SetActive(arenaCombat);
            }

            if (minimapCamera != null)
                minimapCamera.enabled = arenaCombat;
            if (minimapPanelRect != null)
                minimapPanelRect.gameObject.SetActive(arenaCombat);
        }

        public void SetRadarVisible(bool visible, string label = null)
        {
            if (minimapCamera != null)
                minimapCamera.enabled = visible;
            if (minimapPanelRect != null)
                minimapPanelRect.gameObject.SetActive(visible);
            if (minimapLabelText != null && !string.IsNullOrEmpty(label))
                minimapLabelText.text = label;
        }

        public void SetVisible(bool visible)
        {
            if (canvas != null)
                canvas.enabled = visible;
        }

        public void ShowMilestoneBanner(string title)
        {
            if (milestoneBannerText == null)
                return;
            StopCoroutine(nameof(MilestoneRoutine));
            StartCoroutine(MilestoneRoutine(title));
        }

        public void SpawnWorldPopup(string content, Vector3 worldPos, Color color)
        {
            if (canvas == null)
                return;
            var go = new GameObject("FloatingPopup");
            go.transform.SetParent(canvas.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(220f, 40f);

            var txt = go.AddComponent<Text>();
            txt.text = content;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 24;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.raycastTarget = false;
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);

            popups.Add(new FloatingPopup
            {
                rect = rect,
                text = txt,
                worldPos = worldPos,
                elapsed = 0f,
                duration = 0.65f,
                baseColor = color
            });
        }

        private IEnumerator MilestoneRoutine(string title)
        {
            ElJemAudioManager.Instance?.PlayMilestone();
            milestoneBannerText.text = title;

            if (flashOverlay != null)
            {
                StartCoroutine(ElJemEase.Tween(0.14f, t =>
                {
                    flashOverlay.color = new Color(0.94f, 0.72f, 0.28f, Mathf.Lerp(0.45f, 0f, t));
                }, ElJemEase.OutCubic, unscaled: true));
            }

            RectTransform bannerRect = milestoneBannerText.rectTransform;
            yield return ElJemEase.Tween(0.32f, t =>
            {
                bannerRect.localScale = Vector3.one * t;
            }, ElJemEase.OutBack, unscaled: true);

            yield return new WaitForSecondsRealtime(1.1f);

            yield return ElJemEase.Tween(0.22f, t =>
            {
                bannerRect.localScale = Vector3.one * (1f - t);
            }, ElJemEase.OutCubic, unscaled: true);

            bannerRect.localScale = Vector3.zero;
        }

        private void UpdatePopups()
        {
            Camera cam = Camera.main;
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                FloatingPopup p = popups[i];
                p.elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(p.elapsed / p.duration);
                if (t >= 1f || p.rect == null)
                {
                    if (p.rect != null) Destroy(p.rect.gameObject);
                    popups.RemoveAt(i);
                    continue;
                }

                Vector3 world = p.worldPos + Vector3.up * (0.9f * t);
                if (cam != null)
                {
                    Vector3 screen = cam.WorldToScreenPoint(world);
                    p.rect.gameObject.SetActive(screen.z > 0f);
                    p.rect.position = screen;
                }
                Color c = p.baseColor;
                c.a = 1f - t;
                p.text.color = c;
            }
        }

        private void UpdateMinimapCamera()
        {
            if (minimapCamera == null || player == null)
                return;

            Vector3 position = player.position;
            position.y += 70f;
            minimapCamera.transform.position = position;
            minimapCamera.transform.rotation = Quaternion.Euler(90f, player.eulerAngles.y, 0f);
        }

        private void UpdateMinimapMarkers()
        {
            if (minimapImageRect == null || player == null || minimapCamera == null)
                return;

            if (playerMarker != null)
                playerMarker.rectTransform.anchoredPosition = Vector2.zero;

            if (objectiveMarker == null)
                return;

            Vector3? targetWorld = null;
            if (trackedTarget != null)
                targetWorld = trackedTarget.position;
            else if (site != null && site.destinations != null && site.destinations.Length > 0)
                targetWorld = site.transform.TransformPoint(site.destinations[0].floor);

            if (!targetWorld.HasValue)
            {
                objectiveMarker.enabled = false;
                return;
            }

            objectiveMarker.enabled = true;
            Vector3 delta = targetWorld.Value - player.position;
            delta.y = 0f;

            Vector3 local = Quaternion.Inverse(Quaternion.Euler(0f, player.eulerAngles.y, 0f)) * delta;
            float range = Mathf.Max(1f, minimapCamera.orthographicSize);
            float halfWidth = minimapImageRect.rect.width * 0.5f;
            float halfHeight = minimapImageRect.rect.height * 0.5f;

            float nx = Mathf.Clamp(local.x / range, -1f, 1f);
            float ny = Mathf.Clamp(local.z / range, -1f, 1f);
            objectiveMarker.rectTransform.anchoredPosition = new Vector2(nx * halfWidth, ny * halfHeight);
        }

        private void UpdateDamageOverlay()
        {
            if (damageOverlay == null)
                return;

            damageOverlayAlpha = Mathf.MoveTowards(damageOverlayAlpha, 0f, Time.deltaTime * 0.95f);
            Color color = damageOverlay.color;
            color.a = damageOverlayAlpha;
            damageOverlay.color = color;
        }

        private static Image CreateMarker(Transform parent, string name, Color color, float size)
        {
            RectTransform rect = CreateRect(parent, name, Vector2.zero, new Vector2(size, size), TextAnchor.MiddleCenter);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = ElJemEnemyHealthBar.GetWhiteSprite();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform CreatePanel(Transform parent, string name, Vector2 anchoredPos, Vector2 size, TextAnchor anchor)
        {
            RectTransform rect = CreateRect(parent, name, anchoredPos, size, anchor);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = ElJemEnemyHealthBar.GetWhiteSprite();
            image.color = new Color(0.11f, 0.08f, 0.06f, 0.84f);
            return rect;
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 anchoredPos, Vector2 size, TextAnchor anchor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rect = go.AddComponent<RectTransform>();

            switch (anchor)
            {
                case TextAnchor.UpperLeft:
                    rect.anchorMin = new Vector2(0f, 1f);
                    rect.anchorMax = new Vector2(0f, 1f);
                    rect.pivot = new Vector2(0f, 1f);
                    break;
                case TextAnchor.UpperCenter:
                    rect.anchorMin = new Vector2(0.5f, 1f);
                    rect.anchorMax = new Vector2(0.5f, 1f);
                    rect.pivot = new Vector2(0.5f, 1f);
                    break;
                case TextAnchor.UpperRight:
                    rect.anchorMin = new Vector2(1f, 1f);
                    rect.anchorMax = new Vector2(1f, 1f);
                    rect.pivot = new Vector2(1f, 1f);
                    break;
                case TextAnchor.LowerLeft:
                    rect.anchorMin = new Vector2(0f, 0f);
                    rect.anchorMax = new Vector2(0f, 0f);
                    rect.pivot = new Vector2(0f, 0f);
                    break;
                default:
                    rect.anchorMin = new Vector2(0.5f, 0.5f);
                    rect.anchorMax = new Vector2(0.5f, 0.5f);
                    rect.pivot = new Vector2(0.5f, 0.5f);
                    break;
            }

            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
            return rect;
        }

        private static Text CreateText(Transform parent, string name, string content, Vector2 anchoredPos, int fontSize, FontStyle style, TextAnchor alignment, Color color)
        {
            RectTransform rect = CreateRect(parent, name, anchoredPos, Vector2.zero, alignment);
            Text text = rect.gameObject.AddComponent<Text>();
            text.text = content;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = color;
            return text;
        }

        private void OnDestroy()
        {
            if (minimapTexture != null)
            {
                minimapTexture.Release();
                Destroy(minimapTexture);
            }
        }
    }
}
