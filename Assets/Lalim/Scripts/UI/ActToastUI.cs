using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Lalim.UI
{
    /// <summary>What a toast is for; when several are waiting they play in this order.</summary>
    public enum ToastKind { Act = 0, QuestComplete = 1, Reward = 2, Achievement = 3 }

    /// <summary>
    /// The achievement-title toast (achievement-title-toast.png). Used ONLY for: the act title when
    /// a level is first entered ("ACT I"), "Quest Complete" with the zone's rewards, a tool received
    /// mid-quest, and achievements.
    ///
    /// Toasts never overlap: they wait while a dialogue is open and play one at a time, in
    /// ToastKind order (act, quest complete, reward, achievement). ZoneBannerUI waits for them.
    /// </summary>
    [DisallowMultipleComponent]
    public class ActToastUI : MonoBehaviour
    {
        public static ActToastUI Instance { get; private set; }

        private struct PendingToast { public string Title; public string Body; public ToastKind Kind; public float? Hold; public bool BodyOnly; }
        private readonly List<PendingToast> _queue = new List<PendingToast>();
        private bool _playing;
        private bool _dismissed;   // ends a toast shown until dismissed (Hold < 0)

        /// <summary>A toast is showing or waiting to (banners hold back until it's done).</summary>
        public static bool IsBusy => Instance != null && (Instance._playing || Instance._queue.Count > 0);

        [SerializeField] private CanvasGroup _panelGroup;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _bodyText;

        [SerializeField, Min(0f)] private float _panelFadeIn = 0.6f;
        [SerializeField, Min(0f)] private float _textFadeIn = 1.0f;
        [SerializeField, Min(0f)] private float _hold = 3f;
        [SerializeField, Min(0f)] private float _fadeOut = 1.2f;
        [SerializeField] private bool _playOnStart = true;

        [Header("Body only (a question card with no title)")]
        [Tooltip("The body's height when it takes the title's place too.")]
        [SerializeField, Min(10f)] private float _bodyOnlyHeight = 160f;
        [Tooltip("Where the body's centre sits then (up from the panel's middle: between the screen's top and the ornament).")]
        [SerializeField] private float _bodyOnlyCentre = 0f;
        [Tooltip("How much wider the body is then.")]
        [SerializeField] private float _bodyOnlyWiden = 70f;
        private Vector2 _bodyPos, _bodySize;
        private bool _bodyLayoutSaved;

        private void Awake()
        {
            Instance = this;
            if (_panelGroup == null) _panelGroup = GetComponentInChildren<CanvasGroup>(true);
            SetHidden();
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Start()
        {
            if (_playOnStart && ShouldShowAct()) Show();
        }

        /// <summary>
        /// The act title plays once per save, on the first fresh entry into the level: not when
        /// resuming a saved game, and not on later visits.
        /// </summary>
        private bool ShouldShowAct()
        {
            Lalim.Core.SaveManager sm = Lalim.Core.SaveManager.Instance;
            if (sm == null) return true;
            if (sm.Origin == Lalim.Core.SaveManager.SessionOrigin.LoadedGame) return false;
            Lalim.Core.SaveData save = sm.CurrentSave;
            if (save == null) return true;
            string flag = "seen_act_" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (save.tutorialFlags.Contains(flag)) return false;
            save.tutorialFlags.Add(flag);
            return true;
        }

        /// <summary>Plays the toast with the texts currently in the scene (the level's act title).</summary>
        public void Show()
        {
            if (_panelGroup == null || _titleText == null) return;
            Add(new PendingToast { Title = null, Body = null, Kind = ToastKind.Act });
        }

        /// <summary>
        /// Queue a toast with new title/body text. An empty title ("") shows the body alone; null
        /// keeps the scene's title. <paramref name="hold"/> overrides the seconds it stays up (the
        /// tutorial's skill toasts are shorter).
        /// </summary>
        public void Enqueue(string title, string body, ToastKind kind = ToastKind.Reward, float? hold = null)
        {
            if (_panelGroup == null || _titleText == null) return;
            Add(new PendingToast { Title = title, Body = body, Kind = kind, Hold = hold });
        }

        private void Add(PendingToast toast)
        {
            _queue.Add(toast);
            if (!_playing) StartCoroutine(RunQueue());
        }

        /// <summary>
        /// A toast that stays up until <see cref="Dismiss"/> (the branch scenes' question, up until she chooses).
        /// It still waits for any open dialogue before it shows.
        /// </summary>
        public static void ShowUntilDismissed(string title, string body, ToastKind kind = ToastKind.Act)
        {
            if (Instance == null) { Debug.Log($"[Toast] {title} — {body}"); return; }
            if (Instance._panelGroup == null || Instance._titleText == null) return;
            Instance._dismissed = false;
            // with no title, the body takes the title's room too (a few lines and a question)
            Instance.Add(new PendingToast { Title = title ?? "", Body = body, Kind = kind, Hold = -1f, BodyOnly = string.IsNullOrEmpty(title) });
        }

        /// <summary>Ends a toast shown with <see cref="ShowUntilDismissed"/> (or drops it if it hasn't shown yet).</summary>
        public static void Dismiss()
        {
            if (Instance == null) return;
            Instance._dismissed = true;
            Instance._queue.RemoveAll(t => t.Hold.HasValue && t.Hold.Value < 0f);
        }

        /// <summary>Static convenience that tolerates a missing toast in the scene.</summary>
        public static void Post(string title, string body, ToastKind kind = ToastKind.Reward, float? hold = null)
        {
            if (Instance != null) Instance.Enqueue(title, body, kind, hold);
            else Debug.Log($"[Toast] {title} — {body}");
        }

        private IEnumerator RunQueue()
        {
            _playing = true;
            while (_queue.Count > 0)
            {
                // Never cover a dialogue; then give anything posted in the same moment a frame to
                // arrive, so the order below holds (e.g. Quest Complete before its achievement).
                while (DialogueManager.Instance != null && DialogueManager.Instance.IsOpen) yield return null;
                yield return null;
                if (DialogueManager.Instance != null && DialogueManager.Instance.IsOpen) continue;

                int pick = 0;
                for (int i = 1; i < _queue.Count; i++) if (_queue[i].Kind < _queue[pick].Kind) pick = i;
                PendingToast next = _queue[pick];
                _queue.RemoveAt(pick);
                if (next.Title != null) _titleText.text = next.Title;
                if (_bodyText != null && next.Body != null) _bodyText.text = next.Body;
                Layout(next.BodyOnly);
                // A tool handed over mid-quest has no handover to watch, so its toast carries the
                // reward sound. A relic's sound plays as it appears (RelicRewardStep), not here.
                if (next.Kind == ToastKind.Reward) Lalim.Core.Sfx.Play(Lalim.Core.SfxCue.Reward);
                else if (next.Kind == ToastKind.Act) Lalim.Core.Sfx.Play(Lalim.Core.SfxCue.ActTitle);
                yield return Sequence(next.Hold ?? _hold);
            }
            _playing = false;
        }

        private IEnumerator Sequence(float hold)
        {
            _panelGroup.alpha = 0f;
            _titleText.alpha = 0f;
            if (_bodyText != null) _bodyText.alpha = 0f;

            yield return Fade(0f, 1f, _panelFadeIn, a => _panelGroup.alpha = a);
            yield return Fade(0f, 1f, _textFadeIn, a => {
                _titleText.alpha = a;
                if (_bodyText != null) _bodyText.alpha = a;
            });
            if (hold < 0f) { while (!_dismissed) yield return null; }   // shown until dismissed
            else if (hold > 0f) yield return Lalim.Core.PauseClock.Wait(hold);
            yield return Fade(1f, 0f, _fadeOut, a => { 
                _panelGroup.alpha = a; 
                _titleText.alpha = a; 
                if (_bodyText != null) _bodyText.alpha = a;
            });

            SetHidden();
        }

        private static IEnumerator Fade(float from, float to, float duration, System.Action<float> apply)
        {
            if (duration <= 0f) { apply(to); yield break; }
            float t = 0f;
            while (t < duration)
            {
                t += Lalim.Core.PauseClock.DeltaTime;
                apply(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / duration)));
                yield return null;
            }
            apply(to);
        }

        /// <summary>The body in its own place, or (a titleless question card) over the title's place as well.</summary>
        private void Layout(bool bodyOnly)
        {
            if (_bodyText == null) return;
            RectTransform rt = _bodyText.rectTransform;
            if (!_bodyLayoutSaved) { _bodyPos = rt.anchoredPosition; _bodySize = rt.sizeDelta; _bodyLayoutSaved = true; }
            rt.anchoredPosition = bodyOnly ? new Vector2(_bodyPos.x, _bodyOnlyCentre) : _bodyPos;
            rt.sizeDelta = bodyOnly ? new Vector2(_bodySize.x + _bodyOnlyWiden, _bodyOnlyHeight) : _bodySize;
        }

        private void SetHidden()
        {
            if (_panelGroup != null) { _panelGroup.alpha = 0f; _panelGroup.blocksRaycasts = false; _panelGroup.interactable = false; }
            if (_titleText != null) _titleText.alpha = 0f;
        }
    }
}
