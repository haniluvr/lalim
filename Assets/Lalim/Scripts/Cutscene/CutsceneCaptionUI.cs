using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Lalim.Cutscene
{
    /// <summary>How a cutscene line is shown (see INTRO_CUTSCENE_SHOT_LIST.md ▸ Dialogue Script ▸ Text styles).</summary>
    public enum CaptionStyle
    {
        Narration,   // centered storybook text, no speaker label
        Dialogue,    // box with speaker name
        Shout,       // box with speaker name, bigger text, small shake
        Loudhailer,  // box with speaker name, radio tint
        Whisper,     // faint drifting text, no label
        Title        // big centered title card
    }

    /// <summary>
    /// On-screen text for the intro cutscene. The director calls <see cref="Set"/> every frame with
    /// the active line (or <see cref="Clear"/>); this only handles layout per style and the alpha.
    /// Blockout look: reuses the project's fonts; final styling comes in the art pass.
    /// </summary>
    public class CutsceneCaptionUI : MonoBehaviour
    {
        [Header("Narration / Whisper / Title (no box)")]
        [SerializeField] private CanvasGroup _freeGroup;
        [SerializeField] private TMP_Text _freeText;

        [Header("Dialogue / Shout / Loudhailer (box)")]
        [SerializeField] private CanvasGroup _boxGroup;
        [SerializeField] private Image _box;
        [SerializeField] private TMP_Text _speakerText;
        [SerializeField] private TMP_Text _boxText;

        [Header("Look")]
        [SerializeField] private float _narrationSize = 40f;
        [SerializeField] private float _whisperSize = 34f;
        [SerializeField] private float _titleSize = 150f;
        [SerializeField] private float _dialogueSize = 34f;
        [SerializeField] private float _shoutSize = 42f;
        [SerializeField] private Color _boxColor = new Color(0.01f, 0.08f, 0.13f, 0.82f);
        [SerializeField] private Color _loudhailerColor = new Color(0.16f, 0.12f, 0.05f, 0.85f);
        [SerializeField] private float _shakePixels = 4f;

        private RectTransform _boxRect;
        private Vector2 _boxHome;
        private RectTransform _freeRect;
        private Vector2 _freeHome;

        private void Awake()
        {
            if (_box != null) { _boxRect = _box.rectTransform; _boxHome = _boxRect.anchoredPosition; }
            if (_freeText != null) { _freeRect = _freeText.rectTransform; _freeHome = _freeRect.anchoredPosition; }
            Clear();
        }

        public void Clear()
        {
            if (_freeGroup != null) _freeGroup.alpha = 0f;
            if (_boxGroup != null) _boxGroup.alpha = 0f;
        }

        public void Set(CaptionStyle style, string speaker, string text, float alpha)
        {
            bool boxed = style == CaptionStyle.Dialogue || style == CaptionStyle.Shout || style == CaptionStyle.Loudhailer;
            if (boxed) SetBoxed(style, speaker, text, alpha);
            else SetFree(style, text, alpha);
        }

        private void SetFree(CaptionStyle style, string text, float alpha)
        {
            if (_boxGroup != null) _boxGroup.alpha = 0f;
            if (_freeGroup == null || _freeText == null) return;

            _freeText.text = text;
            Vector2 offset = Vector2.zero;
            switch (style)
            {
                case CaptionStyle.Title:
                    _freeText.fontSize = _titleSize;
                    _freeText.fontStyle = FontStyles.Bold;
                    _freeText.characterSpacing = 18f;
                    offset = new Vector2(0f, 330f);   // title sits at screen center (free text home is the lower third)
                    break;
                case CaptionStyle.Whisper:
                    _freeText.fontSize = _whisperSize;
                    _freeText.fontStyle = FontStyles.Italic;
                    _freeText.characterSpacing = 8f;
                    alpha *= 0.6f;
                    offset = new Vector2(Mathf.Sin(Time.time * 0.7f) * 14f, 200f + Mathf.Sin(Time.time * 0.45f) * 10f);
                    break;
                default: // Narration
                    _freeText.fontSize = _narrationSize;
                    _freeText.fontStyle = FontStyles.Italic;
                    _freeText.characterSpacing = 0f;
                    break;
            }
            if (_freeRect != null) _freeRect.anchoredPosition = _freeHome + offset;
            _freeGroup.alpha = alpha;
        }

        private void SetBoxed(CaptionStyle style, string speaker, string text, float alpha)
        {
            if (_freeGroup != null) _freeGroup.alpha = 0f;
            if (_boxGroup == null) return;

            if (_speakerText != null) _speakerText.text = speaker;
            if (_boxText != null)
            {
                _boxText.text = text;
                _boxText.fontSize = style == CaptionStyle.Shout ? _shoutSize : _dialogueSize;
                _boxText.fontStyle = style == CaptionStyle.Shout ? FontStyles.Bold : FontStyles.Normal;
            }
            if (_box != null) _box.color = style == CaptionStyle.Loudhailer ? _loudhailerColor : _boxColor;

            if (_boxRect != null)
            {
                Vector2 shake = style == CaptionStyle.Shout
                    ? new Vector2(Mathf.PerlinNoise(Time.time * 30f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 30f) - 0.5f) * (_shakePixels * 2f)
                    : Vector2.zero;
                _boxRect.anchoredPosition = _boxHome + shake;
            }
            _boxGroup.alpha = alpha;
        }

#if UNITY_EDITOR
        public void EditorSetup(CanvasGroup freeGroup, TMP_Text freeText, CanvasGroup boxGroup, Image box, TMP_Text speaker, TMP_Text boxText)
        {
            _freeGroup = freeGroup;
            _freeText = freeText;
            _boxGroup = boxGroup;
            _box = box;
            _speakerText = speaker;
            _boxText = boxText;
        }
#endif
    }
}
