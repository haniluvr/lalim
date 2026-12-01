using System;
using Lalim.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Lalim.Cutscene
{
    /// <summary>
    /// The end credits text, timed to the camera's glide (<see cref="CreditsCameraPath"/>), as in ABZÛ:
    ///  0. the scene fades in from black;
    ///  1. cards that fade in and out one at a time in the middle of the screen (the title, the studio, where it
    ///     was made, "Powered by" Unity, the producer, the director, then the single-title roles);
    ///  2. the roll: every other credit rising slowly from the bottom of the screen to the top, timed so it is
    ///     done just before the glide ends;
    ///  3. the closing card (the studio's logo), which stays until the glide ends, then fades and reports
    ///     <see cref="Finished"/>.
    /// The cards and the roll are built in the scene by the credits builder (from CREDITS.md); this only
    /// moves and fades them. Holding the screen plays everything (and the glide) faster; a tap shows the
    /// Skip button for a few seconds. The credits music plays through the game's MusicDirector (on the
    /// Music volume). When the credits end, or Skip is pressed, the main menu loads.
    /// </summary>
    public class CreditsRoll : MonoBehaviour
    {
        [Serializable]
        public class Card
        {
            public CanvasGroup group;
            [Tooltip("Seconds fully shown.")]
            public float hold = 4f;
        }

        [SerializeField] private CreditsCameraPath _path;
        [Tooltip("Full-screen black that fades out as the credits begin.")]
        [SerializeField] private Image _black;
        [SerializeField] private float _blackFade = 2.5f;
        [Tooltip("Seconds before the first card starts fading in (lets the scene come up from black first).")]
        [SerializeField] private float _firstCardDelay = 2f;
        [SerializeField] private Card[] _cards = new Card[0];
        [Tooltip("The roll's content: its top edge starts at the bottom of the screen.")]
        [SerializeField] private RectTransform _roll;
        [SerializeField] private RectTransform _viewport;
        [SerializeField] private Card _endCard;
        [SerializeField] private float _fade = 1.2f;
        [SerializeField] private float _gap = 0.6f;
        [Tooltip("Seconds between the last card and the roll's first line coming in.")]
        [SerializeField] private float _rollLead = 1f;
        [Tooltip("Seconds before the glide ends that the roll is gone and the closing card starts.")]
        [SerializeField] private float _endCardLead = 10f;
        [Tooltip("How much faster everything plays while the screen is held.")]
        [SerializeField] private float _holdSpeed = 4f;

        [Header("Music and leaving")]
        [Tooltip("The credits music (a placeholder until the chosen track is cleared for use).")]
        [SerializeField] private AudioClip _music;
        [SerializeField] private float _musicLevel = 1f;
        [Tooltip("Shown for a few seconds after the screen is tapped.")]
        [SerializeField] private Button _skipButton;
        [SerializeField] private CanvasGroup _skipGroup;
        [SerializeField] private float _skipShowSeconds = 3f;
        [SerializeField] private string _returnScene = GameConstants.Scenes.MAIN_MENU;

        private float _skipUntil = -1f;
        private bool _leaving;

        /// <summary>Raised once the closing card has faded out.</summary>
        public event Action Finished;

        private float _rollStart, _rollEnd, _endStart;
        private float _extra;       // seconds after the glide has ended (the closing card's fade-out)
        private bool _done;

        private void Start()
        {
            float t = _firstCardDelay;
            foreach (var card in _cards) t += _fade * 2f + card.hold + _gap;
            _rollStart = t + _rollLead;
            float total = _path != null ? _path.duration : t + 120f;
            _endStart = Mathf.Max(_rollStart + 30f, total - _endCardLead);
            _rollEnd = _endStart - 1f;
            foreach (var card in _cards) if (card.group != null) card.group.alpha = 0f;
            if (_endCard?.group != null) _endCard.group.alpha = 0f;
            if (_black != null) { _black.gameObject.SetActive(true); _black.color = Color.black; }
            Place(0f);

            if (_music != null)
            {
                if (MusicDirector.Instance != null) MusicDirector.Instance.Play(_music, _musicLevel);
                else { var src = gameObject.AddComponent<AudioSource>(); src.clip = _music; src.loop = true; src.volume = _musicLevel; src.Play(); }
            }
            if (_skipGroup != null) { _skipGroup.alpha = 0f; _skipGroup.interactable = false; _skipGroup.blocksRaycasts = false; }
            if (_skipButton != null) _skipButton.onClick.AddListener(Leave);
            Finished += Leave;
        }

        private void Update()
        {
            UpdateSkip();
            if (_done) return;
            bool held = Pointer.current != null && Pointer.current.press.isPressed;
            if (_path != null) _path.speed = held ? _holdSpeed : 1f;
            float time = _path != null ? _path.Elapsed : Time.time;
            if (_path != null && _path.Finished) { _extra += Time.deltaTime * (held ? _holdSpeed : 1f); time += _extra; }

            if (_black != null)
            {
                float a = 1f - Smooth(Mathf.Clamp01(time / Mathf.Max(_blackFade, 0.01f)));
                _black.color = new Color(0f, 0f, 0f, a);
                bool show = a > 0f;   // off once clear (nothing to draw), back on if time goes back
                if (_black.gameObject.activeSelf != show) _black.gameObject.SetActive(show);
            }

            // The cards, one after another.
            float t = _firstCardDelay;
            foreach (var card in _cards)
            {
                float length = _fade * 2f + card.hold;
                if (card.group != null) card.group.alpha = Envelope(time - t, card.hold);
                t += length + _gap;
            }

            Place(Mathf.InverseLerp(_rollStart, _rollEnd, time));

            if (_endCard?.group != null)
            {
                float hold = (_path != null ? _path.duration : _endStart + _endCard.hold) - _endStart - _fade + 1.5f;
                _endCard.group.alpha = Envelope(time - _endStart, Mathf.Max(hold, _endCard.hold));
                if (time - _endStart > _fade * 2f + Mathf.Max(hold, _endCard.hold)) Finish();
            }
            else if (_path != null && _path.Finished) Finish();
        }

        private void Finish()
        {
            if (_done) return;
            _done = true;
            if (_path != null) _path.speed = 1f;
            Finished?.Invoke();
        }

        /// <summary>A tap shows Skip for a few seconds; it fades away again after.</summary>
        private void UpdateSkip()
        {
            if (_skipGroup == null) return;
            if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame) _skipUntil = Time.unscaledTime + _skipShowSeconds;
            bool show = !_leaving && Time.unscaledTime < _skipUntil;
            _skipGroup.alpha = Mathf.MoveTowards(_skipGroup.alpha, show ? 1f : 0f, Time.unscaledDeltaTime / 0.3f);
            _skipGroup.interactable = _skipGroup.blocksRaycasts = _skipGroup.alpha > 0.5f;
        }

        /// <summary>Back to the main menu (the menu's own music takes over there).</summary>
        private void Leave()
        {
            if (_leaving) return;
            _leaving = true;
            if (_path != null) _path.speed = 1f;
            if (_music != null && MusicDirector.Instance != null && MusicDirector.Instance.CurrentClip == _music)
                MusicDirector.Instance.Stop();   // the main menu doesn't stop a carried track itself
            SceneLoader.Ensure().LoadScene(_returnScene);
        }

        /// <summary>Fade in, hold, fade out, from local time 0.</summary>
        private float Envelope(float local, float hold)
        {
            if (local <= 0f) return 0f;
            if (local < _fade) return Smooth(local / _fade);
            local -= _fade;
            if (local < hold) return 1f;
            local -= hold;
            return local < _fade ? 1f - Smooth(local / _fade) : 0f;
        }

        private static float Smooth(float x) => x * x * (3f - 2f * x);

        /// <summary>The roll from its top edge at the bottom of the screen (0) to its bottom edge at the top (1).</summary>
        private void Place(float progress)
        {
            if (_roll == null || _viewport == null) return;
            float travel = _roll.rect.height + _viewport.rect.height;
            _roll.anchoredPosition = new Vector2(_roll.anchoredPosition.x, Mathf.Clamp01(progress) * travel);
        }
    }
}
