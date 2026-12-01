using UnityEngine;
using UnityEngine.UI;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// The Eclipse's climb meter (Level 3, Zone 2, 2026-11-28): how high Tambanokano has climbed toward the Moon. A bar
    /// across the top of the screen filling toward a moon at its right end; it warms to red as he nears the top, and the
    /// moon darkens when he reaches it. No words. Built in code on its own overlay canvas (16:9 phones).
    /// </summary>
    public class ClimbMeter : MonoBehaviour
    {
        private Image _fill, _moon, _back;
        private RectTransform _fillRect;
        private CanvasGroup _group;
        private float _shown, _showTarget, _value, _target;
        private bool _eclipsed;

        private static readonly Color Calm = new Color(0.78f, 0.86f, 1f, 0.95f);
        private static readonly Color Near = new Color(1f, 0.36f, 0.25f, 0.95f);
        private static readonly Color MoonLit = new Color(0.96f, 0.97f, 1f, 1f);
        private static readonly Color MoonDark = new Color(0.25f, 0.08f, 0.06f, 1f);

        public static ClimbMeter Create()
        {
            var go = new GameObject("[ClimbMeter]");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            var meter = go.AddComponent<ClimbMeter>();
            meter.Build();
            return meter;
        }

        private void Build()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;

            Sprite round = Round();
            var bar = new GameObject("Bar", typeof(RectTransform)).GetComponent<RectTransform>();
            bar.SetParent(transform, false);
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = new Vector2(0f, -52f);
            bar.sizeDelta = new Vector2(620f, 22f);

            _back = Img("Back", bar, round, new Color(0.02f, 0.05f, 0.1f, 0.7f));
            Stretch(_back.rectTransform, 0f);
            _back.type = Image.Type.Sliced;
            _back.pixelsPerUnitMultiplier = 3f;

            _fill = Img("Fill", bar, round, Calm);
            _fill.type = Image.Type.Sliced;
            _fill.pixelsPerUnitMultiplier = 3f;
            _fillRect = _fill.rectTransform;
            _fillRect.anchorMin = new Vector2(0f, 0f);
            _fillRect.anchorMax = new Vector2(0f, 1f);
            _fillRect.pivot = new Vector2(0f, 0.5f);
            _fillRect.offsetMin = new Vector2(3f, 3f);
            _fillRect.offsetMax = new Vector2(3f, -3f);

            _moon = Img("Moon", bar, round, MoonLit);
            RectTransform m = _moon.rectTransform;
            m.anchorMin = m.anchorMax = new Vector2(1f, 0.5f);
            m.pivot = new Vector2(0.5f, 0.5f);
            m.anchoredPosition = new Vector2(30f, 0f);
            m.sizeDelta = new Vector2(52f, 52f);
        }

        /// <summary>Shows or hides the meter (it fades).</summary>
        public void Show(bool on) => _showTarget = on ? 1f : 0f;

        /// <summary>How high he is, 0 (in his hole) … 1 (at the Moon).</summary>
        public void Set(float climb) => _target = Mathf.Clamp01(climb);

        public void SetEclipsed(bool on) => _eclipsed = on;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _shown = Mathf.MoveTowards(_shown, _showTarget, dt * 2.5f);
            if (_group != null) _group.alpha = _shown;
            _value = Mathf.Lerp(_value, _target, 1f - Mathf.Exp(-dt * 8f));
            if (_fillRect != null)
            {
                float w = ((RectTransform)_fillRect.parent).rect.width - 6f;
                _fillRect.sizeDelta = new Vector2(Mathf.Max(0f, w * _value), _fillRect.sizeDelta.y);
            }
            if (_fill != null)
            {
                Color c = Color.Lerp(Calm, Near, Mathf.InverseLerp(0.6f, 0.95f, _value));
                if (_value > 0.8f) c.a *= 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 10f);
                _fill.color = c;
            }
            if (_moon != null) _moon.color = Color.Lerp(_moon.color, _eclipsed ? MoonDark : MoonLit, 1f - Mathf.Exp(-dt * 4f));
        }

        private static Image Img(string name, Transform parent, Sprite sprite, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = colour;
            img.raycastTarget = false;
            return img;
        }

        private static void Stretch(RectTransform r, float pad)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(pad, pad); r.offsetMax = new Vector2(-pad, -pad);
        }

        private static Sprite _round;

        /// <summary>A soft white disc, sliced at its middle so it also makes a rounded bar.</summary>
        private static Sprite Round()
        {
            if (_round != null) return _round;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            float r = n * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    byte a = (byte)(Mathf.Clamp01(r - d) * 255f);
                    px[y * n + x] = new Color32(255, 255, 255, a);
                }
            tex.SetPixels32(px);
            tex.Apply();
            _round = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(31, 31, 31, 31));
            return _round;
        }
    }
}
