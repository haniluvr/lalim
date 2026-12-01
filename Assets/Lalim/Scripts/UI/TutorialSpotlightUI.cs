using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Lalim.Core;

namespace Lalim.UI
{
    /// <summary>
    /// The tutorial's focus on one HUD element: the screen dims, the element stays bright and
    /// glowing above the dim, and a short label beside it says what to do ("Tap to use Surge").
    /// Only the lit element can be tapped while the dim is up.
    ///
    /// The element itself is never copied or moved: it is lifted above the dim by a temporary
    /// override canvas and stays the real, working button. The glow and label follow its live
    /// rect, so Right Handed Mode and the buttons' shake need nothing extra.
    /// Built at runtime, so it needs no art.
    /// </summary>
    public class TutorialSpotlightUI : MonoBehaviour
    {
        private static TutorialSpotlightUI _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _instance = null;

        // Sorting (TUTORIAL_IMPLEMENTATION_PLAN §3.1): above the HUD vitals and inventory (70),
        // below the Sirena box (77), the act toast (78), the zone banner (80) and pause (100).
        private const int DimSorting = 74;
        private const int LitSorting = 75;
        private const int LabelSorting = 76;

        private static readonly Color Dim = new Color(0.01f, 0.05f, 0.08f, 0.6f);   // InventoryModalUI's dim
        private const float GlowAlpha = 0.75f;        // a soft sprite: brightest under the element
        private const float DimFadeSeconds = 0.25f;
        private const float PulsePeriod = 1.2f;
        private const float PulseMin = 0.9f, PulseMax = 1.08f;
        private const float RoundGlowScale = 1.8f;    // the halo's reach around a round button
        private const float BarGlowPadding = 16f;     // and around a bar: tight, so it doesn't wash over the bar beside it
        private const float LabelGap = 24f;           // from the element's edge
        private const float LabelFontSize = 40f;

        private class Lit
        {
            public RectTransform Target;
            public Canvas AddedCanvas;
            public GraphicRaycaster AddedRaycaster;
            public RectTransform Glow;
            public bool Round;
        }

        private readonly List<Lit> _lit = new List<Lit>();
        private RectTransform _root;
        private CanvasGroup _dimGroup;
        private RectTransform _labelRect;
        private TextMeshProUGUI _label;
        private RectTransform _labelTarget;
        private float _dimTarget;

        /// <summary>True while a spotlight is up.</summary>
        public static bool IsShowing => _instance != null && _instance._lit.Count > 0;

        /// <summary>
        /// Dims the screen and lights <paramref name="target"/> (with <paramref name="label"/> beside
        /// it) and any <paramref name="alsoLight"/> parts (lit and glowing, no label). Each lit part
        /// is shown first if it was hidden. Replaces any spotlight already up.
        /// </summary>
        public static void Show(HudPart target, string label, params HudPart[] alsoLight)
        {
            HUDController hud = HUDController.Instance;
            if (hud == null) return;
            Ensure();
            _instance.Clear();

            _instance.Light(hud, target, true);
            if (alsoLight != null) foreach (HudPart p in alsoLight) if (p != target) _instance.Light(hud, p, true);
            // Pause stays usable above the dim (no glow) if it's on screen.
            if (target != HudPart.Pause && hud.IsPartVisible(HudPart.Pause)) _instance.Light(hud, HudPart.Pause, false);

            _instance._labelTarget = hud.GetPartRect(target);
            _instance._label.text = DialogueManager.ResolveTokens(label ?? "");
            _instance._labelRect.gameObject.SetActive(_instance._labelTarget != null && !string.IsNullOrEmpty(label));
            _instance._dimTarget = 1f;
            _instance.LateUpdate();   // placed before the first frame draws
        }

        /// <summary>
        /// The same glow and label without the dim, for while the player is busy playing (steering a
        /// Riptide, charging the swim bar): nothing else on screen is blocked.
        /// </summary>
        public static void ShowUndimmed(HudPart target, string label, params HudPart[] alsoLight)
        {
            Show(target, label, alsoLight);
            if (_instance == null) return;
            _instance._dimTarget = 0f;
            _instance._dimGroup.alpha = 0f;
            _instance._dimGroup.blocksRaycasts = false;
        }

        /// <summary>Takes the spotlight down; the lit elements go back to the HUD as they were.</summary>
        public static void Hide()
        {
            if (_instance == null) return;
            _instance.Clear();
            _instance._dimTarget = 0f;
        }

        private static void Ensure()
        {
            if (_instance != null) return;
            var go = new GameObject("[TutorialSpotlight]", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _instance = go.AddComponent<TutorialSpotlightUI>();
            _instance.Build(go);
        }

        private void Build(GameObject go)
        {
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = DimSorting;
            CopyScaler(go.GetComponent<CanvasScaler>());
            _root = (RectTransform)go.transform;

            // The dim takes every tap that doesn't land on a lit element.
            var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            dim.transform.SetParent(_root, false);
            Stretch((RectTransform)dim.transform);
            var dimImage = dim.GetComponent<Image>();
            dimImage.color = Dim;
            _dimGroup = dim.GetComponent<CanvasGroup>();
            _dimGroup.alpha = 0f;
            _dimGroup.blocksRaycasts = false;

            // The label gets its own canvas above the lit elements.
            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Canvas));
            labelGo.transform.SetParent(_root, false);
            var labelCanvas = labelGo.GetComponent<Canvas>();
            labelCanvas.overrideSorting = true;
            labelCanvas.sortingOrder = LabelSorting;
            _labelRect = (RectTransform)labelGo.transform;
            _labelRect.anchorMin = _labelRect.anchorMax = new Vector2(0.5f, 0.5f);
            _label = labelGo.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset body = HUDController.Instance != null ? HUDController.Instance.BodyFont : null;
            if (body != null) _label.font = body;
            _label.fontSize = LabelFontSize;
            _label.color = Color.white;
            _label.raycastTarget = false;
            _label.textWrappingMode = TextWrappingModes.NoWrap;
            labelGo.SetActive(false);
        }

        private void CopyScaler(CanvasScaler scaler)
        {
            CanvasScaler hud = HUDController.Instance != null ? HUDController.Instance.GetComponent<CanvasScaler>() : null;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = hud != null ? hud.referenceResolution : new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = hud != null ? hud.matchWidthOrHeight : 0.5f;
        }

        private void Light(HUDController hud, HudPart part, bool glow)
        {
            RectTransform target = hud.GetPartRect(part);
            if (target == null) return;
            hud.SetPartVisible(part, true);

            var lit = new Lit { Target = target, Round = part != HudPart.Health && part != HudPart.SwimBar && part != HudPart.Shells };

            // Lift the real element above the dim.
            Canvas canvas = target.GetComponent<Canvas>();
            if (canvas == null) { canvas = target.gameObject.AddComponent<Canvas>(); lit.AddedCanvas = canvas; }
            canvas.overrideSorting = true;
            canvas.sortingOrder = LitSorting;
            if (target.GetComponent<GraphicRaycaster>() == null) lit.AddedRaycaster = target.gameObject.AddComponent<GraphicRaycaster>();

            if (!glow) { _lit.Add(lit); return; }

            // The glow sits on the dim's canvas, so it draws over the dim and under the element.
            var glowGo = new GameObject("Glow", typeof(RectTransform), typeof(Image));
            glowGo.transform.SetParent(_root, false);
            glowGo.transform.SetSiblingIndex(1);   // just above the dim, below the label
            var image = glowGo.GetComponent<Image>();
            image.sprite = lit.Round ? GlassSprites.Glow : GlassSprites.GlowRounded;
            image.type = lit.Round ? Image.Type.Simple : Image.Type.Sliced;
            Color c = HudPalette.ShellReady;
            c.a = GlowAlpha;
            image.color = c;
            image.raycastTarget = false;
            lit.Glow = (RectTransform)glowGo.transform;
            lit.Glow.anchorMin = lit.Glow.anchorMax = new Vector2(0.5f, 0.5f);

            _lit.Add(lit);
        }

        private void Clear()
        {
            foreach (Lit lit in _lit)
            {
                // Immediately, not at the end of the frame: a Show right after this would otherwise
                // find the old canvas, keep it, and lose it when the delayed Destroy lands.
                if (lit.AddedRaycaster != null) DestroyImmediate(lit.AddedRaycaster);   // it needs the canvas: goes first
                if (lit.AddedCanvas != null) DestroyImmediate(lit.AddedCanvas);
                else if (lit.Target != null)
                {
                    Canvas own = lit.Target.GetComponent<Canvas>();
                    if (own != null) own.overrideSorting = false;
                }
                if (lit.Glow != null) Destroy(lit.Glow.gameObject);
            }
            _lit.Clear();
            _labelTarget = null;
            if (_labelRect != null) _labelRect.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (_dimGroup == null) return;
            if (!Mathf.Approximately(_dimGroup.alpha, _dimTarget))
                _dimGroup.alpha = Mathf.MoveTowards(_dimGroup.alpha, _dimTarget, Time.unscaledDeltaTime / DimFadeSeconds);
            _dimGroup.blocksRaycasts = _dimTarget > 0f;

            float pulse = Mathf.Lerp(PulseMin, PulseMax, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / PulsePeriod));
            foreach (Lit lit in _lit)
            {
                if (lit.Target == null || lit.Glow == null) continue;
                Rect r = ScreenRect(lit.Target);
                lit.Glow.anchoredPosition = r.center;
                lit.Glow.sizeDelta = lit.Round
                    ? Vector2.one * Mathf.Max(r.width, r.height) * RoundGlowScale
                    : r.size + Vector2.one * BarGlowPadding * 2f;
                lit.Glow.localScale = Vector3.one * pulse;
            }

            if (_labelTarget != null && _labelRect.gameObject.activeSelf) PlaceLabel(ScreenRect(_labelTarget));
        }

        /// <summary>
        /// Beside the element on the side facing the screen centre; above it for an element in the
        /// middle of the screen (the HP bar, swim bar and shells).
        /// </summary>
        private void PlaceLabel(Rect target)
        {
            float halfWidth = _root.rect.width * 0.5f;
            _label.ForceMeshUpdate();
            Vector2 size = _label.GetPreferredValues();
            _labelRect.sizeDelta = size;

            if (Mathf.Abs(target.center.x) < halfWidth * 0.15f)
            {
                _label.alignment = TextAlignmentOptions.Center;
                _labelRect.anchoredPosition = new Vector2(target.center.x, target.yMax + LabelGap + size.y * 0.5f);
            }
            else if (target.center.x > 0f)
            {
                _label.alignment = TextAlignmentOptions.Right;
                _labelRect.anchoredPosition = new Vector2(target.xMin - LabelGap - size.x * 0.5f, target.center.y);
            }
            else
            {
                _label.alignment = TextAlignmentOptions.Left;
                _labelRect.anchoredPosition = new Vector2(target.xMax + LabelGap + size.x * 0.5f, target.center.y);
            }
        }

        /// <summary>The element's rect in this canvas's units, centred on the screen's middle.</summary>
        private Rect ScreenRect(RectTransform target)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            foreach (Vector3 corner in corners)
            {
                // Overlay canvases: world space is screen space.
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, corner, null, out Vector2 local);
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private void OnDestroy()
        {
            Clear();
            if (_instance == this) _instance = null;
        }
    }
}
