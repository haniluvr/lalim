using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Lalim.Mechanics;
using InputSystemPointer = UnityEngine.InputSystem;

namespace Lalim.UI
{
    /// <summary>
    /// Bulalakaw's Pull (River Mouth Run, Level 3 Zone 1): a button like the interact prompt (the same hand
    /// icon, its verb underneath) pinned to Bulalakaw itself, the way the Talk prompt floats on a statue.
    /// It is an offer, not a standing button: the step offers it (when the diver has fallen behind) and it shows
    /// for <see cref="_cooldown"/> seconds, its ring draining counter-clockwise (no number: the ring is the timer).
    /// Tap it in time and Bulalakaw pulls her; miss it and it is gone, no pull, until the next offer. It sits on
    /// Bulalakaw's body while any of it is on screen within <see cref="_maxDistance"/>, a little smaller the
    /// farther away it is.
    /// (Drawn under the HUD, so a joystick or ability button in front of it wins.)
    ///
    /// Hidden while a conversation is open (the offer's time still runs).
    ///
    /// Taps are hit-tested by hand (as the world prompt does), so the HUD's full-screen look area cannot
    /// swallow them. Built at runtime; the step shows and hides it.
    /// </summary>
    public class GuidePullButton : MonoBehaviour
    {
        [SerializeField] private Sprite _icon;
        [SerializeField] private TMP_FontAsset _font;
        [SerializeField] private string _label = "Pull";
        [Tooltip("How long an offer lasts (seconds): the ring drains over this, then the button is gone.")]
        [SerializeField, Min(0.5f)] private float _cooldown = 3f;
        [SerializeField] private float _sizePixels = 140f;     // at the 1920×1080 reference
        [Tooltip("Metres above the guardian's pivot where the button sits (on its chest).")]
        [SerializeField] private float _aboveTarget = 2.5f;
        [Tooltip("Farther than this (metres), the button is not shown: Bulalakaw is too far ahead.")]
        [SerializeField, Min(5f)] private float _maxDistance = 55f;   // about where the fog swallows it (Level 3: exp² 0.018)
        [Tooltip("Its size at 10 m and at the far limit, as a share of _sizePixels.")]
        [SerializeField] private Vector2 _sizeNearFar = new Vector2(1f, 0.7f);

        public event Action Pressed;
        /// <summary>An offer is open (tapping now pulls).</summary>
        public bool Ready => Time.time < _offerUntil;
        public bool Offering => Ready;
        public bool Showing { get; private set; }

        private Transform _target;
        private float _offerUntil = -1f, _offerSeconds = 3f;
        private float _pulse;
        private RectTransform _root, _canvasRect;
        private CanvasGroup _group;
        private Image _iconImage, _ring, _ringBack;
        private TextMeshProUGUI _count;
        private float _alpha;
        private float _sizeScale = 1f;
        private bool _inView;

        private readonly Dictionary<int, Vector2> _presses = new Dictionary<int, Vector2>();
        private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

        public static GuidePullButton Create(Sprite icon, TMP_FontAsset font)
        {
            var go = new GameObject("[GuidePullButton]");
            var b = go.AddComponent<GuidePullButton>();
            b._icon = icon; b._font = font;
            b.Build();
            return b;
        }

        public void Show(Transform target) { _target = target; Showing = true; }

        /// <summary>On screen and near enough to use (what the player sees).</summary>
        public bool InView => _inView;
        public void Hide() { Showing = false; }

        /// <summary>Opens an offer: the button shows (if Bulalakaw is on screen) and its ring drains over <paramref name="seconds"/> (default <see cref="_cooldown"/>).</summary>
        public void Offer(float seconds = -1f)
        {
            _offerSeconds = seconds > 0f ? seconds : _cooldown;
            _offerUntil = Time.time + _offerSeconds;
            _pulse = 1f;   // it pops in
        }

        /// <summary>Closes the offer (taken, or the run is over).</summary>
        public void EndOffer() => _offerUntil = -1f;

        /// <summary>Old name: a pull was taken, so the offer closes.</summary>
        public void StartCooldown() => EndOffer();

        // ───────────────────────── Build ─────────────────────────

        private void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;
            _canvasRect = (RectTransform)transform;

            var root = new GameObject("Button", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            _root = (RectTransform)root.transform;
            _root.anchorMin = _root.anchorMax = new Vector2(0.5f, 0.5f);
            _root.sizeDelta = new Vector2(_sizePixels, _sizePixels);
            _group = root.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;   // hit-tested by hand

            Sprite ring = RingSprite();
            _ringBack = Img("RingBack", _root, ring, _sizePixels * 1.18f, new Color(0f, 0.06f, 0.1f, 0.55f));
            _ring = Img("Ring", _root, ring, _sizePixels * 1.18f, new Color(0.55f, 0.95f, 1f, 0.95f));
            _ring.type = Image.Type.Filled;
            _ring.fillMethod = Image.FillMethod.Radial360;
            _ring.fillOrigin = (int)Image.Origin360.Top;
            _ring.fillClockwise = true;    // filled clockwise, so as it empties its edge runs back counter-clockwise to the top
            _iconImage = Img("Icon", _root, _icon, _sizePixels, Color.white);

            _count = Text("Count", _root, Vector2.zero, new Vector2(_sizePixels, _sizePixels), _sizePixels * 0.42f);
            Text("Label", _root, new Vector2(0f, -_sizePixels * 0.74f), new Vector2(_sizePixels * 2f, _sizePixels * 0.4f), _sizePixels * 0.28f).text = _label;
        }

        private TextMeshProUGUI Text(string name, RectTransform parent, Vector2 at, Vector2 size, float fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchoredPosition = at;
            r.sizeDelta = size;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (_font != null) tmp.font = _font;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            tmp.fontMaterial = new Material(tmp.fontSharedMaterial);
            tmp.fontMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(0, 20, 40, 230);
            return tmp;
        }

        private static Image Img(string name, RectTransform parent, Sprite sprite, float size, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.sizeDelta = new Vector2(size, size);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = colour;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static Sprite _ringSprite;

        private static Sprite RingSprite()
        {
            if (_ringSprite != null) return _ringSprite;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    float a = Mathf.Clamp01((1f - d) * 40f) * Mathf.Clamp01((d - 0.82f) * 40f);   // a ring
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            _ringSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return _ringSprite;
        }

        // ───────────────────────── Per frame ─────────────────────────

        private void LateUpdate()
        {
            bool talk = DialogueManager.Instance != null && DialogueManager.Instance.IsOpen;
            Camera cam = Camera.main;
            if (_target != null && cam != null) Place(cam);
            else _inView = false;
            bool on = Showing && Offering && !talk && _inView;
            _alpha = Mathf.MoveTowards(_alpha, on ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            _group.alpha = _alpha;
            if (_target == null || cam == null) return;
            DrawCountdown();
            if (on && _alpha > 0.5f) HandleTaps();
            else _presses.Clear();
        }

        private Renderer[] _bodyRenderers;
        private Transform _bodyOf;

        /// <summary>The guardian's body box (its renderers), or a small box round its chest point.</summary>
        private Bounds Body()
        {
            if (_bodyOf != _target)
            {
                _bodyOf = _target;
                var list = new List<Renderer>();
                foreach (Renderer r in _target.GetComponentsInChildren<Renderer>())
                    if (!(r is ParticleSystemRenderer) && !(r is TrailRenderer) && !(r is LineRenderer)) list.Add(r);
                _bodyRenderers = list.ToArray();
            }
            bool any = false;
            var b = new Bounds(_target.position + Vector3.up * _aboveTarget, Vector3.one);
            foreach (Renderer r in _bodyRenderers)
            {
                if (r == null || !r.enabled) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        /// <summary>
        /// On the guardian on screen. It used to sit on one point above the guardian's pivot, which went off the
        /// top of the screen when the diver was close (right after a pull), so the button vanished just when she
        /// was near it (2026-11-26). Now it sits on the guardian's body: on its middle when that's on screen,
        /// otherwise on the nearest bit of the body that is. Out of view only when none of the body is on screen
        /// (it's behind the camera or off to the side) or it's too far.
        /// </summary>
        private void Place(Camera cam)
        {
            Bounds body = Body();
            float dist = Vector3.Distance(cam.transform.position, body.ClosestPoint(cam.transform.position));
            float margin = Screen.height * 0.08f;
            var safe = Rect.MinMaxRect(margin, margin, Screen.width - margin, Screen.height - margin);

            // The body's rectangle on screen (corners behind the camera are left out).
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            int inFront = 0;
            Vector3 c = body.center, e = body.extents;
            for (int i = 0; i < 9; i++)
            {
                Vector3 w = i == 8 ? c : c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                Vector3 sp = cam.WorldToScreenPoint(w);
                if (sp.z <= 0.3f) continue;
                inFront++;
                min = Vector2.Min(min, sp); max = Vector2.Max(max, sp);
            }
            Vector3 centre = cam.WorldToScreenPoint(c + Vector3.up * e.y * 0.3f);   // a little above its middle (its chest)
            bool overlaps = inFront > 0 && max.x > safe.xMin && min.x < safe.xMax && max.y > safe.yMin && min.y < safe.yMax;
            _inView = overlaps && dist <= _maxDistance;
            if (!_inView) return;   // it keeps its last spot while it fades out

            Vector2 at = centre.z > 0.3f ? (Vector2)centre : (min + max) * 0.5f;
            at.x = Mathf.Clamp(at.x, Mathf.Max(safe.xMin, min.x), Mathf.Min(safe.xMax, max.x));
            at.y = Mathf.Clamp(at.y, Mathf.Max(safe.yMin, min.y), Mathf.Min(safe.yMax, max.y));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, at, null, out Vector2 local);
            _root.anchoredPosition = local;
            _sizeScale = Mathf.Lerp(_sizeNearFar.x, _sizeNearFar.y, Mathf.InverseLerp(10f, _maxDistance, dist));
        }

        /// <summary>The offer's time left: the ring drains counter-clockwise, cyan turning gold as it runs out.</summary>
        private void DrawCountdown()
        {
            float left = Mathf.Max(0f, _offerUntil - Time.time);
            float share = _offerSeconds > 0f ? Mathf.Clamp01(left / _offerSeconds) : 0f;
            _ring.fillAmount = share;
            _ring.color = Color.Lerp(new Color(1f, 0.75f, 0.35f, 0.95f), new Color(0.55f, 0.95f, 1f, 0.95f), share);
            _iconImage.color = Color.white;
            _count.text = "";   // no number: the ring running back counter-clockwise is the timer (user, 2026-11-26)
            _pulse = Mathf.MoveTowards(_pulse, 0f, Time.unscaledDeltaTime * 2.5f);
            _root.localScale = Vector3.one * (_sizeScale * (1f + 0.18f * Mathf.Sin(_pulse * Mathf.PI)));
        }

        // ───────────────────────── Taps ─────────────────────────

        private void HandleTaps()
        {
            var touchscreen = InputSystemPointer.Touchscreen.current;
            if (touchscreen != null)
                foreach (var touch in touchscreen.touches)
                {
                    int id = touch.touchId.ReadValue();
                    Vector2 p = touch.position.ReadValue();
                    if (touch.press.wasPressedThisFrame) OnPress(id, p);
                    else if (touch.press.wasReleasedThisFrame) OnRelease(id, p);
                }
            var mouse = InputSystemPointer.Mouse.current;
            if (mouse != null)
            {
                Vector2 p = mouse.position.ReadValue();
                if (mouse.leftButton.wasPressedThisFrame) OnPress(-1, p);
                else if (mouse.leftButton.wasReleasedThisFrame) OnRelease(-1, p);
            }
        }

        private void OnPress(int id, Vector2 screen)
        {
            if (Hits(screen) && !OverHudControl(screen)) _presses[id] = screen;
        }

        private void OnRelease(int id, Vector2 screen)
        {
            if (!_presses.TryGetValue(id, out Vector2 at)) return;
            _presses.Remove(id);
            float slop = Screen.dpi > 0f ? Screen.dpi * 0.2f : 40f;
            if ((screen - at).sqrMagnitude > slop * slop || !Hits(screen)) return;
            if (Ready) Pressed?.Invoke();
        }

        /// <summary>A circle round the button (with its ring), padded for fingers. Overlay corners are screen pixels.</summary>
        public bool Hits(Vector2 screen)
        {
            var corners = new Vector3[4];
            _root.GetWorldCorners(corners);
            Vector2 c = (corners[0] + corners[2]) * 0.5f;
            float radius = Mathf.Abs(corners[2].x - corners[0].x) * 0.62f + (Screen.dpi > 0f ? Screen.dpi * 0.06f : 10f);
            return (screen - c).sqrMagnitude <= radius * radius;
        }

        // A HUD control (joystick, ability button) under the finger wins over the button.
        private bool OverHudControl(Vector2 screen)
        {
            if (EventSystem.current == null) return false;
            _uiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screen }, _uiHits);
            foreach (RaycastResult hit in _uiHits)
            {
                GameObject go = hit.gameObject;
                if (go.GetComponentInParent<Selectable>() != null || go.GetComponentInParent<VirtualJoystick>() != null) return true;
            }
            return false;
        }

#if UNITY_EDITOR
        /// <summary>Tests: the button's screen position (pixels) and whether it is pinned to the edge.</summary>
        public Vector2 EditorScreenPoint()
        {
            var corners = new Vector3[4];
            _root.GetWorldCorners(corners);
            return (corners[0] + corners[2]) * 0.5f;
        }
        public void EditorTap(Vector2 screen) { OnPress(-7, screen); OnRelease(-7, screen); }
#endif
    }
}
