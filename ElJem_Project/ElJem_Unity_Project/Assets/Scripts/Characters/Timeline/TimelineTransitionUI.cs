using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ElJem.Characters.Timeline
{
    /// <summary>
    /// Fullscreen cinematic fade + historical title card overlay used when
    /// transitioning between Modern El Jem (2026) and Roman Thysdrus (238 AD).
    /// </summary>
    public class TimelineTransitionUI : MonoBehaviour
    {
        private static TimelineTransitionUI _instance;

        private Canvas _canvas;
        private CanvasGroup _group;
        private Image _overlayImage;
        private Text _titleText;
        private Text _subtitleText;

        public static TimelineTransitionUI EnsureExists()
        {
            if (_instance != null)
                return _instance;

            _instance = FindFirstObjectByType<TimelineTransitionUI>();
            if (_instance != null)
                return _instance;

            var go = new GameObject("ElJem_TimelineTransitionUI");
            _instance = go.AddComponent<TimelineTransitionUI>();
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
            BuildOverlayIfNeeded();
        }

        public IEnumerator FadeOut(string title, string subtitle, float duration = 0.65f, Color? tint = null)
        {
            BuildOverlayIfNeeded();
            _overlayImage.color = tint ?? new Color(0.05f, 0.04f, 0.03f, 1f);
            _titleText.text = title ?? string.Empty;
            _subtitleText.text = subtitle ?? string.Empty;

            _group.blocksRaycasts = true;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                _group.alpha = Mathf.Clamp01(t / duration);
                yield return null;
            }
            _group.alpha = 1f;
        }

        public IEnumerator Hold(float seconds)
        {
            yield return new WaitForSeconds(seconds);
        }

        public IEnumerator FadeIn(float duration = 0.7f)
        {
            BuildOverlayIfNeeded();
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                _group.alpha = 1f - Mathf.Clamp01(t / duration);
                yield return null;
            }
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
        }

        private void BuildOverlayIfNeeded()
        {
            if (_canvas != null)
                return;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var canvasGo = new GameObject("TransitionCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var root = new GameObject("OverlayRoot");
            root.transform.SetParent(canvasGo.transform, false);
            var rt = root.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _overlayImage = root.AddComponent<Image>();
            _overlayImage.color = new Color(0.05f, 0.04f, 0.03f, 1f);

            _group = root.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;

            var titleGo = new GameObject("Title");
            titleGo.transform.SetParent(root.transform, false);
            var titleRt = titleGo.AddComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.1f, 0.5f);
            titleRt.anchorMax = new Vector2(0.9f, 0.65f);
            titleRt.offsetMin = Vector2.zero;
            titleRt.offsetMax = Vector2.zero;
            _titleText = titleGo.AddComponent<Text>();
            _titleText.font = font;
            _titleText.fontSize = 42;
            _titleText.fontStyle = FontStyle.Bold;
            _titleText.color = new Color(0.96f, 0.85f, 0.56f);
            _titleText.alignment = TextAnchor.MiddleCenter;

            var subGo = new GameObject("Subtitle");
            subGo.transform.SetParent(root.transform, false);
            var subRt = subGo.AddComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.15f, 0.36f);
            subRt.anchorMax = new Vector2(0.85f, 0.49f);
            subRt.offsetMin = Vector2.zero;
            subRt.offsetMax = Vector2.zero;
            _subtitleText = subGo.AddComponent<Text>();
            _subtitleText.font = font;
            _subtitleText.fontSize = 22;
            _subtitleText.fontStyle = FontStyle.Italic;
            _subtitleText.color = new Color(0.92f, 0.89f, 0.84f);
            _subtitleText.alignment = TextAnchor.MiddleCenter;
        }
    }
}
