using UnityEngine;
using UnityEngine.UI;

namespace ElJem
{
    public sealed class ElJemEnemyHealthBar : MonoBehaviour
    {
        [SerializeField] private Vector3 worldOffset = new Vector3(0f, 2.25f, 0f);

        private ElJemCombatant combatant;
        private Camera viewCamera;

        private Canvas canvas;
        private Image fillImage;
        private float targetFill = 1f;
        private static Sprite whiteSprite;

        public static Sprite GetWhiteSprite()
        {
            if (whiteSprite != null)
                return whiteSprite;
            var tex = Texture2D.whiteTexture;
            whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            return whiteSprite;
        }

        public void Initialize(ElJemCombatant target, Camera cameraRef, string title = "GLADIATOR")
        {
            combatant = target;
            viewCamera = cameraRef;

            BuildBar(title);

            combatant.OnHealthChanged += HandleHealthChanged;
            combatant.OnDied += HandleDied;
            HandleHealthChanged(combatant, combatant.Health, combatant.MaxHealth);
        }

        public void SetVisible(bool visible)
        {
            if (canvas != null)
                canvas.enabled = visible;
        }

        private void LateUpdate()
        {
            if (canvas == null)
                return;

            if (viewCamera == null)
                viewCamera = Camera.main;
            if (viewCamera == null)
                return;

            canvas.transform.position = transform.position + worldOffset;
            canvas.transform.rotation = viewCamera.transform.rotation;

            if (fillImage != null)
                fillImage.fillAmount = Mathf.MoveTowards(fillImage.fillAmount, targetFill, Time.deltaTime * 3.5f);
        }

        private void BuildBar(string title)
        {
            GameObject canvasObject = new GameObject("EnemyHealthCanvas");
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = viewCamera;
            canvas.sortingOrder = 25;

            RectTransform root = canvas.GetComponent<RectTransform>();
            root.sizeDelta = new Vector2(120f, 44f);
            root.localScale = Vector3.one * 0.01f;

            Sprite sprite = GetWhiteSprite();

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(root, false);
            var labelRect = labelGo.AddComponent<RectTransform>();
            labelRect.anchoredPosition = new Vector2(0f, 16f);
            labelRect.sizeDelta = new Vector2(180f, 22f);
            var labelText = labelGo.AddComponent<Text>();
            labelText.text = title;
            labelText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            labelText.fontSize = 15;
            labelText.fontStyle = FontStyle.Bold;
            labelText.color = new Color(0.98f, 0.90f, 0.72f, 1f);
            labelText.alignment = TextAnchor.MiddleCenter;

            RectTransform backRect = CreateRect(root, "Back", new Vector2(0f, -4f), new Vector2(110f, 14f));
            Image backImage = backRect.gameObject.AddComponent<Image>();
            backImage.sprite = sprite;
            backImage.color = new Color(0.11f, 0.08f, 0.06f, 0.90f);

            RectTransform fillRect = CreateRect(backRect, "Fill", Vector2.zero, Vector2.zero);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(2f, 2f);
            fillRect.offsetMax = new Vector2(-2f, -2f);
            fillImage = fillRect.gameObject.AddComponent<Image>();
            fillImage.sprite = sprite;
            fillImage.color = new Color(0.84f, 0.24f, 0.16f, 0.98f);
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.fillAmount = 1f;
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

        private void HandleHealthChanged(ElJemCombatant _, float value, float maxValue)
        {
            targetFill = maxValue <= 0f ? 0f : Mathf.Clamp01(value / maxValue);
        }

        private void HandleDied(ElJemCombatant _)
        {
            if (canvas != null)
                canvas.enabled = false;
        }

        private void OnDestroy()
        {
            if (combatant != null)
            {
                combatant.OnHealthChanged -= HandleHealthChanged;
                combatant.OnDied -= HandleDied;
            }
        }
    }
}
