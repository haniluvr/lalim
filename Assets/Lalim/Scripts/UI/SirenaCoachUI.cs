using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Lalim.Core;

namespace Lalim.UI
{
    /// <summary>
    /// The small Sirena box, top left (PF_SirenaCoachBox): the tutorial's teaching lines while play
    /// goes on underneath. Not the long dialogue box: it never pauses the game, has no dialogue
    /// HUD, and only the box itself takes taps.
    ///
    /// Top left, the quest box's slot. Like the rest of the HUD (HudHandedness) it moves to the top
    /// right when Right Handed Mode is off — the pause button moves to the top left then.
    ///
    /// Lines type in at the dialogue speed; a tap while typing finishes the line. The ▼ shows when
    /// a line has finished and another follows, and a tap moves on to it. The last line of a
    /// <see cref="Say"/> is the instruction: no ▼, and it stays until the next Say or Hide.
    ///
    /// The line shows at most three lines of text at its authored size; a longer one scrolls
    /// vertically (drag or wheel) inside a masked viewport, following the typing, like the long
    /// dialogue box. A drag scrolls; a tap still moves on.
    ///
    /// Lives in PF_SirenaCoachBox — edit the prefab for art and layout.
    /// </summary>
    public class SirenaCoachUI : MonoBehaviour, IPointerClickHandler
    {
        public static SirenaCoachUI Instance { get; private set; }

        private const float CharsPerSecond = 45f;   // DialogueManager's typing speed at 1×
        private const float FadeSeconds = 0.25f;
        private const float SlideDistance = 60f;
        private const int VisibleLines = 3;

        // The ▼ is the long dialogue box's: same sprite, colour, fade and float (DialogueManager).
        private static readonly Color NextColor = new Color(0.16f, 0.32f, 0.5f, 0.9f);
        private const float NextFadeSeconds = 0.3f;
        private const float NextBob = 5f, NextBobSpeed = 4f;

        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _box;
        [SerializeField] private TMP_Text _line;
        [SerializeField] private Image _nextArrow;

        private string[] _lines = Array.Empty<string>();
        private int _index = -1;
        private float _typed;          // characters shown so far
        private bool _shown;
        private float _visible;        // 0 hidden … 1 shown
        private Vector2 _restPosition;
        private Vector2 _authoredAnchor, _authoredPivot, _authoredPosition;
        private bool _mirrored;
        private Vector2 _arrowRest;
        private float _arrowAlpha;
        private RectTransform _viewport;   // masks the line to three lines; the line scrolls inside it
        private ScrollRect _scroll;

        /// <summary>Raised when the player taps on to the next line (its index in the last Say).</summary>
        public event Action<int> LineAdvanced;

        /// <summary>True once the last line of the current Say is on screen (typing or not).</summary>
        public bool OnLastLine => _index >= 0 && _index == _lines.Length - 1;

        /// <summary>True once the last line of the current Say has finished typing.</summary>
        public bool AtLastLine => _index >= 0 && _index == _lines.Length - 1 && !IsTyping;

        public bool IsTyping => _index >= 0 && _line != null && _typed < _line.textInfo.characterCount;

        /// <summary>Shows these lines in order (tap to move on); the last one stays until the next Say or Hide.</summary>
        public static void Say(params string[] lines)
        {
            if (Instance == null || lines == null || lines.Length == 0) return;
            Instance.Begin(lines);
        }

        /// <summary>Fades the box out (the end of the tutorial).</summary>
        public static void Hide()
        {
            if (Instance == null) return;
            Instance._shown = false;
        }

        private void Awake()
        {
            Instance = this;
            if (_group == null) _group = GetComponentInChildren<CanvasGroup>(true);
            if (_box != null)
            {
                _authoredAnchor = _box.anchorMin;
                _authoredPivot = _box.pivot;
                _authoredPosition = _box.anchoredPosition;
                _restPosition = _authoredPosition;
            }
            SetupLineScroll();
            _visible = 0f;
            Apply();
            if (_nextArrow != null)
            {
                _nextArrow.sprite = DialogueManager.TriangleSprite();
                _nextArrow.raycastTarget = false;
                _arrowRest = _nextArrow.rectTransform.anchoredPosition;
                _nextArrow.gameObject.SetActive(false);
            }
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>
        /// Puts the line in a masked viewport three lines tall (from the top of its authored rect) at its
        /// authored font size, so a longer line scrolls instead of shrinking or cutting off.
        /// </summary>
        private void SetupLineScroll()
        {
            if (_line == null) return;
            RectTransform line = _line.rectTransform;
            var go = new GameObject("LineViewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image), typeof(ScrollRect));
            _viewport = (RectTransform)go.transform;
            _viewport.SetParent(line.parent, false);
            _viewport.SetSiblingIndex(line.GetSiblingIndex());
            _viewport.anchorMin = line.anchorMin;
            _viewport.anchorMax = line.anchorMax;
            _viewport.pivot = line.pivot;
            _viewport.offsetMin = line.offsetMin;
            _viewport.offsetMax = line.offsetMax;
            go.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);   // invisible: catches drags (taps bubble up to the box)

            // Long lines scroll instead of shrinking: a fixed size, the top of an auto-size range.
            if (_line.enableAutoSizing) _line.fontSize = _line.fontSizeMax;
            _line.enableAutoSizing = false;
            _line.overflowMode = TextOverflowModes.Overflow;
            _line.raycastTarget = false;

            // Exactly three lines tall, measured in the line's own font, size and spacing; top edge kept.
            string authored = _line.text;
            _line.text = "Ag\nAg\nAg";
            float threeLines = _line.GetPreferredValues(_line.text, Mathf.Max(1f, line.rect.width), 0f).y;
            _line.text = authored;
            Vector2 offsetMin = _viewport.offsetMin;
            float top = _viewport.offsetMax.y;
            if (Mathf.Approximately(_viewport.anchorMin.y, _viewport.anchorMax.y))
                _viewport.sizeDelta = new Vector2(_viewport.sizeDelta.x, threeLines);
            else
            {
                float parentHeight = ((RectTransform)_viewport.parent).rect.height;
                float spanTop = parentHeight * _viewport.anchorMax.y + top;   // the rect's top, from the parent's bottom
                offsetMin.y = spanTop - threeLines - parentHeight * _viewport.anchorMin.y;
                _viewport.offsetMin = offsetMin;
            }

            line.SetParent(_viewport, false);
            line.anchorMin = new Vector2(0f, 1f);
            line.anchorMax = new Vector2(1f, 1f);
            line.pivot = new Vector2(0.5f, 1f);
            line.offsetMin = line.offsetMax = Vector2.zero;
            line.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _scroll = go.GetComponent<ScrollRect>();
            _scroll.viewport = _viewport;
            _scroll.content = line;
            _scroll.horizontal = false;
            _scroll.vertical = true;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 30f;
        }

        /// <summary>While a long line types, scrolls so the line being typed stays in view.</summary>
        private void KeepTypingInView(int shown)
        {
            if (_scroll == null || shown <= 0) return;
            TMP_TextInfo info = _line.textInfo;
            if (info.characterCount == 0) return;
            TMP_CharacterInfo last = info.characterInfo[Mathf.Min(shown, info.characterCount) - 1];
            RectTransform content = _scroll.content;
            float contentHeight = content.rect.height, viewHeight = _viewport.rect.height;
            if (contentHeight <= viewHeight) return;
            float depth = content.rect.yMax - last.descender;   // the typed line's bottom, down from the text's top
            float needed = Mathf.Clamp(depth - viewHeight, 0f, contentHeight - viewHeight);
            if (needed > content.anchoredPosition.y)
                content.anchoredPosition = new Vector2(content.anchoredPosition.x, needed);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<SettingsChangedEvent>(OnSettingsChanged);
            SetMirrored(!SettingsManager.Active.rightHandedMode);
        }

        private void OnDisable() => EventBus.Unsubscribe<SettingsChangedEvent>(OnSettingsChanged);

        private void OnSettingsChanged(SettingsChangedEvent evt) => SetMirrored(!evt.Settings.rightHandedMode);

        /// <summary>Left-handed play: the box swaps to the top right, out of the pause button's way.</summary>
        private void SetMirrored(bool mirrored)
        {
            if (_box == null || mirrored == _mirrored) return;
            _mirrored = mirrored;
            _box.anchorMin = _box.anchorMax = mirrored ? new Vector2(1f - _authoredAnchor.x, _authoredAnchor.y) : _authoredAnchor;
            _box.pivot = mirrored ? new Vector2(1f - _authoredPivot.x, _authoredPivot.y) : _authoredPivot;
            _restPosition = mirrored ? new Vector2(-_authoredPosition.x, _authoredPosition.y) : _authoredPosition;
            Apply();
        }

        private void Begin(string[] lines)
        {
            _lines = new string[lines.Length];
            for (int i = 0; i < lines.Length; i++) _lines[i] = DialogueManager.ResolveTokens(lines[i] ?? "");
            _shown = true;
            ShowLine(0);
        }

        private void ShowLine(int index)
        {
            _index = index;
            _typed = 0f;
            _line.text = _lines[index];
            _line.maxVisibleCharacters = 0;
            _line.ForceMeshUpdate();
            if (_scroll != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(_scroll.content);
                _scroll.StopMovement();
                _scroll.verticalNormalizedPosition = 1f;   // each line starts at its top
            }
            SetArrow(false);
            if (!IsTyping) OnLineFinished();   // an empty line
        }

        private void Update()
        {
            // Steps aside while a full-screen window is up (the dialogue box, the inventory, the pause
            // menu), like the rest of the HUD. Real time: those windows pause the game clock.
            bool covered = Covered;
            float target = _shown && !covered ? 1f : 0f;
            if (!Mathf.Approximately(_visible, target))
            {
                _visible = Mathf.MoveTowards(_visible, target, Time.unscaledDeltaTime / FadeSeconds);
                Apply();
            }
            if (covered) return;   // nothing types or takes keys under the window

            UpdateArrow();
            if (_shown && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return))) Advance();
            if (_index < 0 || !IsTyping) return;
            _typed = Mathf.Min(_typed + CharsPerSecond * PauseClock.DeltaTime, _line.textInfo.characterCount);
            _line.maxVisibleCharacters = Mathf.FloorToInt(_typed);
            KeepTypingInView(_line.maxVisibleCharacters);
            if (!IsTyping) OnLineFinished();
        }

        private static bool Covered =>
            (DialogueManager.Instance != null && DialogueManager.Instance.IsOpen) ||
            (InventoryModalUI.Instance != null && InventoryModalUI.Instance.IsOpen) ||
            (PauseModalUI.Instance != null && PauseModalUI.Instance.IsOpen);

        private void FinishTyping()
        {
            if (_index < 0 || _line == null) return;
            _typed = _line.textInfo.characterCount;
            OnLineFinished();
        }

        private void OnLineFinished()
        {
            _line.maxVisibleCharacters = int.MaxValue;
            SetArrow(_index < _lines.Length - 1);
        }

        private void SetArrow(bool show)
        {
            if (_nextArrow == null) return;
            if (!show) _arrowAlpha = 0f;
            _nextArrow.gameObject.SetActive(show);
            UpdateArrow();
        }

        /// <summary>Fades in once the line has finished, then floats gently.</summary>
        private void UpdateArrow()
        {
            if (_nextArrow == null || !_nextArrow.gameObject.activeSelf) return;
            _arrowAlpha = Mathf.MoveTowards(_arrowAlpha, 1f, PauseClock.DeltaTime / NextFadeSeconds);
            Color c = NextColor;
            c.a *= _arrowAlpha;
            _nextArrow.color = c;
            _nextArrow.rectTransform.anchoredPosition = _arrowRest + Vector2.up * Mathf.Sin(PauseClock.Time * NextBobSpeed) * NextBob;
        }

        public void OnPointerClick(PointerEventData eventData) => Advance();

        /// <summary>A tap on the box, or E / Enter (not Space: that swims up, and play goes on under the box).</summary>
        private void Advance()
        {
            if (_index < 0 || !_shown) return;
            if (IsTyping)
            {
                FinishTyping();
                return;
            }
            if (_index >= _lines.Length - 1) return;   // the instruction waits for the action, not a tap
            ShowLine(_index + 1);
            LineAdvanced?.Invoke(_index);
        }

        /// <summary>Slides in from the left while fading in, and back out.</summary>
        private void Apply()
        {
            float eased = Mathf.SmoothStep(0f, 1f, _visible);
            if (_group != null)
            {
                _group.alpha = eased;
                bool live = _shown && !Covered;
                _group.blocksRaycasts = live;
                _group.interactable = live;
            }
            // Slides in from the screen edge it sits against.
            Vector2 from = _mirrored ? Vector2.right : Vector2.left;
            if (_box != null) _box.anchoredPosition = _restPosition + from * SlideDistance * (1f - eased);
        }
    }
}
