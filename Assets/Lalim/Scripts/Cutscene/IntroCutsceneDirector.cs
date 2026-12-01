using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;
using Lalim.Core;
using Lalim.UI;

namespace Lalim.Cutscene
{
    /// <summary>
    /// Runs the intro cutscene (01_Cutscene) on top of its Timeline. See INTRO_CUTSCENE_SHOT_LIST.md.
    ///
    /// The Timeline holds cameras (Cinemachine track), stand-in activation and animation at the
    /// shot-list timecodes. This component adds what the Timeline can't do by itself:
    ///  - Lines: every line (narration included) appears in the game's own dialogue box, with the
    ///    same HUD as in the levels: Story Review, Auto, Speed and Pause/Play. The whole cutscene is
    ///    one DialogueManager session, so the review keeps every line and Auto/Speed stay as set.
    ///    A <see cref="LineCue"/> appears at <c>start</c>; if it's still up when the Timeline reaches
    ///    <c>holdAt</c> (the end of its shot), the Timeline waits there until the player taps on
    ///    (or Auto moves on). Narration (Lola) uses the narration look and is tap-driven: the shot
    ///    holds until the tap, and a tap before the shot's end goes straight to the next shot.
    ///  - Holds: the Name modal at shot 4, and the captain's dialogue at shot 5. During that
    ///    dialogue the director is parked on a camera per speaker (<see cref="DialogueBeat.cameraTime"/>),
    ///    then jumps past the reserved block to the shot 5 outro.
    ///  - Title card and blackout (fades to / from black from <see cref="_blackoutCurve"/>).
    ///  - End: saves the name and the "intro seen" flag, then loads the Tutorial with the loading screen.
    ///  - Settings: the gear (top-right) opens the game's Settings modal; the cutscene waits while it's open.
    /// There is no Skip button (the dev P key still skips; see SceneSkipKey).
    /// </summary>
    public class IntroCutsceneDirector : MonoBehaviour
    {
        public const string SeenFlag = "intro_cutscene_seen";
        public const string Narrator = "Lola";

        [Serializable]
        public class CueLine
        {
            public string id;
            public string speaker;          // "{player}" for the player
            public bool isPlayer;
            [TextArea(2, 4)] public string text;

            public CueLine(string id, string speaker, bool isPlayer, string text)
            {
                this.id = id; this.speaker = speaker; this.isPlayer = isPlayer; this.text = text;
            }
        }

        [Serializable]
        public class LineCue
        {
            [Tooltip("Timeline time the line appears.")]
            public float start;
            [Tooltip("If the line is still up at this Timeline time (end of its shot), the Timeline waits here.")]
            public float holdAt;
            public List<CueLine> lines = new List<CueLine>();

            public LineCue(float start, float holdAt, params CueLine[] lines)
            {
                this.start = start; this.holdAt = holdAt; this.lines.AddRange(lines);
            }
        }

        [Serializable]
        public class TitleCard
        {
            public float start;
            public float duration;
            public string text;
        }

        [Serializable]
        public class DialogueBeat
        {
            public string id;
            public string speaker;          // "{player}" for the player
            public bool isPlayer;
            [TextArea(2, 4)] public string text;
            [Tooltip("Timeline time to park on while this line is up (picks the camera).")]
            public float cameraTime;

            public DialogueBeat(string id, string speaker, bool isPlayer, string text, float cameraTime)
            {
                this.id = id; this.speaker = speaker; this.isPlayer = isPlayer;
                this.text = text; this.cameraTime = cameraTime;
            }
        }

        private enum State { Playing, NameInput, Dialogue, Finished }

        [Header("References")]
        [SerializeField] private PlayableDirector _director;
        [SerializeField] private CutsceneCaptionUI _captions;     // title card only
        [SerializeField] private CutsceneNameModal _nameModal;
        [Tooltip("The title card's logo (the LALIM water-drop logo); when set it is shown instead of the title text.")]
        [SerializeField] private CanvasGroup _titleLogo;
        [Tooltip("The logo grows over its card: from this scale...")]
        [SerializeField] private float _titleScaleFrom = 0.95f;
        [Tooltip("...to this one (eased out: it swells in, then keeps growing slowly).")]
        [SerializeField] private float _titleScaleTo = 1.02f;
        [SerializeField] private CanvasGroup _blackout;
        [SerializeField] private Button _settingsButton;          // gear, top-right
        [SerializeField] private SettingsModalUI _settingsModal;

        [Header("Holds & jumps (seconds on the Timeline)")]
        [SerializeField] private float _nameHoldTime = 57.5f;      // shot 4: inside the shot 3 close-up
        [SerializeField] private float _dialogueHoldTime = 61f;    // shot 5: after the captain walks in
        [SerializeField] private float _dialogueResumeTime = 85f;  // shot 5 outro (1:25 – 1:28)
        [SerializeField] private float _endTime = 163f;            // end of shot 20 → load
        [SerializeField] private float _titleFade = 0.6f;
        [Tooltip("The title logo fades into view over this long (s), and out over _titleFade.")]
        [SerializeField] private float _titleFadeIn = 1.5f;

        [Header("Flow")]
        [SerializeField] private string _nextScene = GameConstants.Scenes.TUTORIAL;

        [Header("Blackout (time → alpha)")]
        [SerializeField] private AnimationCurve _blackoutCurve = DefaultBlackout();

        [Header("Cross-dissolves (0D → 1: myth → present; 5 → 6A: sunset → night)")]
        [Tooltip("Times (s) where the cut is a cross-dissolve: the myth giving way to the present (0D → 1), and the bow at dusk into the cabin at night (5 → 6A).")]
        [SerializeField] private float[] _dissolveTimes = { 36.45f, 88f };
        [SerializeField, Min(0.1f)] private float _dissolveSeconds = 1.6f;
        private RawImage _dissolve;
        private RenderTexture _dissolveFrame;
        private double _lastTime = -1;

        [Header("Lines (dialogue box)")]
        [SerializeField] private List<LineCue> _cues = DefaultCues();

        [Header("Title cards")]
        [SerializeField] private List<TitleCard> _titles = new List<TitleCard> { new TitleCard { start = 41f, duration = 5f, text = "LALIM" } };

        [Header("Shot 5 dialogue")]
        [SerializeField] private List<DialogueBeat> _dialogue = DefaultDialogue();

        private State _state = State.Playing;
        private bool _nameDone;
        private bool _dialogueDone;
        private string _playerName;

        private int _cueIndex;            // next cue to show
        private LineCue _openCue;         // cue whose line is up
        private bool _heldForLine;        // Timeline paused at the open cue's holdAt

        private void Start()
        {
            if (_director == null) _director = GetComponent<PlayableDirector>();
            if (_captions != null) _captions.Clear();
            _cues.Sort((a, b) => a.start.CompareTo(b.start));

            string saved = SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null
                ? SaveManager.Instance.CurrentSave.playerName : null;
            _playerName = string.IsNullOrEmpty(saved) ? SaveManager.DEFAULT_PLAYER_NAME : saved;

            if (_settingsButton != null) _settingsButton.onClick.AddListener(OpenSettings);

            DialogueManager.Instance?.BeginSession();
            if (_director != null && _director.state != PlayState.Playing) _director.Play();
        }

        /// <summary>
        /// A real cross-dissolve: the camera's picture just before the cut (the world only, no UI) is rendered into a
        /// texture and laid over the screen (under the dialogue box and HUD), then it fades out over the new shot.
        /// </summary>
        private IEnumerator Dissolve()
        {
            Camera cam = Camera.main;
            if (cam == null) yield break;
            if (_dissolveFrame != null) _dissolveFrame.Release();
            else
            {
                // a format with no alpha, so the picture is fully opaque on the RawImage (the camera leaves alpha at 0)
                RenderTextureFormat fmt = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float) ? RenderTextureFormat.RGB111110Float : RenderTextureFormat.RGB565;
                _dissolveFrame = new RenderTexture(Mathf.Max(64, Screen.width), Mathf.Max(64, Screen.height), 24, fmt) { name = "Dissolve frame" };
            }
            RenderTexture was = cam.targetTexture;
            cam.targetTexture = _dissolveFrame;
            cam.Render();
            cam.targetTexture = was;
            if (_dissolve == null && _blackout != null)
            {
                var go = new GameObject("Dissolve (runtime)", typeof(RectTransform), typeof(RawImage));
                go.transform.SetParent(_blackout.transform.parent, false);
                go.transform.SetSiblingIndex(_blackout.transform.GetSiblingIndex());   // just under the blackout
                var rt = (RectTransform)go.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                _dissolve = go.GetComponent<RawImage>();
                _dissolve.raycastTarget = false;
            }
            if (_dissolve == null) yield break;
            _dissolve.texture = _dissolveFrame;
            _dissolve.enabled = true;
            for (float a = 0f; a < _dissolveSeconds; a += Time.deltaTime)
            {
                _dissolve.color = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, a / _dissolveSeconds));
                yield return null;
            }
            _dissolve.enabled = false;
            _dissolveFrame.Release();
            Destroy(_dissolveFrame);
            _dissolveFrame = null;
        }

        private void OnDestroy()
        {
            if (_dissolveFrame != null) Destroy(_dissolveFrame);
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.LineStarted -= OnLineStarted;
                DialogueManager.Instance.SetBlocked(false);
                DialogueManager.Instance.EndSession();
            }
        }

        private void Update()
        {
            if (_director == null || _state == State.Finished) return;
            double t = _director.time;

            if (_state == State.Playing)
            {
                if (_openCue != null && !_heldForLine && t >= _openCue.holdAt - 0.05f) HoldForLine();
                else if (_openCue == null && _cueIndex < _cues.Count && t >= _cues[_cueIndex].start) ShowCue(_cues[_cueIndex++]);
                else if (!_nameDone && t >= _nameHoldTime) BeginNameInput();
                else if (_nameDone && !_dialogueDone && t >= _dialogueHoldTime) BeginDialogue();
                else if (_openCue == null && t >= _endTime - 0.02f) Finish();
            }

            // just before the dissolve's cut, keep this frame to fade it out over the next shot
            if (_dissolveTimes != null)
                foreach (float at in _dissolveTimes)
                    if (_lastTime < at - 0.04f && t >= at - 0.04f && t < at + 0.5f) StartCoroutine(Dissolve());
            _lastTime = t;

            UpdateBlackout((float)t);
            UpdateTitle((float)t);
            if (_settingsButton != null)
                _settingsButton.gameObject.SetActive(_state != State.Finished && (_settingsModal == null || !_settingsModal.IsOpen));
        }

        // ───────────────────────── Settings (gear) ─────────────────────────

        private float _timeScaleBeforeSettings = 1f;

        /// <summary>Opens the game's Settings modal; the cutscene (Timeline, typing, auto, taps) waits while it's open.</summary>
        private void OpenSettings()
        {
            if (_settingsModal == null || _settingsModal.IsOpen || _state == State.Finished) return;
            DialogueManager dm = DialogueManager.Instance;
            if (dm != null) dm.SetBlocked(true);
            else { _timeScaleBeforeSettings = Time.timeScale > 0f ? Time.timeScale : 1f; Time.timeScale = 0f; }
            _settingsModal.Open(SettingsContext.InGame, OnSettingsClosed);
        }

        private void OnSettingsClosed()
        {
            DialogueManager dm = DialogueManager.Instance;
            if (dm != null) dm.SetBlocked(false);
            else Time.timeScale = _timeScaleBeforeSettings;
        }

        // ───────────────────────── Lines ─────────────────────────

        private void ShowCue(LineCue cue)
        {
            DialogueManager dm = DialogueManager.Instance;
            if (dm == null || cue.lines.Count == 0) return;

            var lines = new List<DialogueLine>(cue.lines.Count);
            foreach (CueLine l in cue.lines)
                lines.Add(new DialogueLine { speakerName = Resolve(l.speaker), text = Resolve(l.text), isPlayer = l.isPlayer, isNarration = IsNarration(cue) });

            _openCue = cue;
            _heldForLine = false;
            dm.StartDialogue(lines, OnCueFinished);
        }

        private void HoldForLine()
        {
            _heldForLine = true;
            // Wait a hair before holdAt: holdAt is the shot's end, where the next shot's camera takes over.
            Park(Mathf.Max(_openCue.start, _openCue.holdAt - 0.05f));
        }

        private void OnCueFinished()
        {
            LineCue cue = _openCue;
            _openCue = null;
            if (_heldForLine)
            {
                _heldForLine = false;
                if (_state == State.Playing) _director.Play();
            }
            else if (cue != null && IsNarration(cue) && _state == State.Playing && _director.time < cue.holdAt)
            {
                // Narration is tap-driven: the next line and its shot come on the tap, not on a clock.
                _director.time = cue.holdAt;
                _director.Evaluate();
            }
        }

        /// <summary>Lola's lines: narration look, and tap-driven (the shot holds until the tap, then the next shot starts).</summary>
        private static bool IsNarration(LineCue cue) => cue.lines.Count > 0 && cue.lines[0].speaker == Narrator;

        // ───────────────────────── Holds ─────────────────────────

        private void BeginNameInput()
        {
            _state = State.NameInput;
            Park(_nameHoldTime);
            if (_nameModal == null)
            {
                Debug.LogWarning("[IntroCutscene] No name modal; keeping the current name.");
                OnNameConfirmed(_playerName);
                return;
            }
            _nameModal.Open(OnNameConfirmed);
        }

        private void OnNameConfirmed(string name)
        {
            _playerName = name;
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.playerName = name;
                SaveManager.Instance.AutoSave();
            }
            Debug.Log($"[IntroCutscene] Player name set: {name}");
            _nameDone = true;
            _state = State.Playing;
            _director.Play();
        }

        private void BeginDialogue()
        {
            _state = State.Dialogue;
            Park(_dialogueHoldTime);

            DialogueManager dm = DialogueManager.Instance;
            if (dm == null || _dialogue.Count == 0)
            {
                Debug.LogWarning("[IntroCutscene] No DialogueManager in the scene; skipping the shot 5 dialogue.");
                OnDialogueFinished();
                return;
            }

            var lines = new List<DialogueLine>(_dialogue.Count);
            foreach (DialogueBeat beat in _dialogue)
                lines.Add(new DialogueLine { speakerName = Resolve(beat.speaker), text = Resolve(beat.text), isPlayer = beat.isPlayer,
                                            isNarration = beat.speaker == Narrator });   // what people do is told, not acted out in brackets

            dm.LineStarted += OnLineStarted;
            dm.StartDialogue(lines, OnDialogueFinished);
        }

        private void OnLineStarted(int index)
        {
            if (index >= 0 && index < _dialogue.Count) Park(_dialogue[index].cameraTime);
        }

        private void OnDialogueFinished()
        {
            if (DialogueManager.Instance != null) DialogueManager.Instance.LineStarted -= OnLineStarted;
            _dialogueDone = true;
            _state = State.Playing;
            _director.time = _dialogueResumeTime;
            _director.Play();
        }

        /// <summary>Pause the Timeline on a given time and show that frame.</summary>
        private void Park(float time)
        {
            _director.Pause();
            _director.time = time;
            _director.Evaluate();
        }

        private void Finish()
        {
            _state = State.Finished;
            if (_captions != null) _captions.Clear();
            if (_blackout != null) _blackout.alpha = 1f;
            GetComponent<CutsceneEnvironment>()?.Restore();
            if (_settingsModal != null) _settingsModal.ForceClose();
            DialogueManager.Instance?.SetBlocked(false);
            DialogueManager.Instance?.EndSession();

            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                List<string> flags = SaveManager.Instance.CurrentSave.tutorialFlags;
                if (flags != null && !flags.Contains(SeenFlag)) flags.Add(SeenFlag);
                // The intro leads into the tutorial from its opening (she wakes on the seabed, the Sirena swims to her):
                // drop any tutorial checkpoint left in this slot, or the tutorial would resume from it (e.g. at Surge)
                SaveManager.Instance.CurrentSave.lastSceneName = _nextScene;
                SaveManager.Instance.CurrentSave.lastCheckpointId = null;
                SaveManager.Instance.AutoSave();
            }

            Debug.Log($"[IntroCutscene] Finished; loading {_nextScene}.");
            SceneLoader.Ensure().LoadScene(_nextScene, true);
        }

        // ───────────────────────── Per-frame visuals ─────────────────────────

        private void UpdateBlackout(float t)
        {
            if (_blackout == null) return;
            _blackout.alpha = Mathf.Clamp01(_blackoutCurve.Evaluate(t));
            _blackout.blocksRaycasts = false;
        }

        private void UpdateTitle(float t)
        {
            if (_captions == null) return;
            if (_state == State.NameInput || _state == State.Dialogue) { _captions.Clear(); if (_titleLogo != null) _titleLogo.alpha = 0f; return; }
            foreach (TitleCard card in _titles)
            {
                float end = card.start + card.duration;
                if (t < card.start || t > end) continue;
                float a = _titleFade > 0f ? Mathf.Min(Mathf.Clamp01((t - card.start) / _titleFade), Mathf.Clamp01((end - t) / _titleFade)) : 1f;
                if (_titleLogo != null)
                {
                    // a slow, eased fade into view (the splash bursts as it comes up), a quicker fade out
                    float fadeIn = Mathf.Clamp01((t - card.start) / Mathf.Max(0.01f, _titleFadeIn));
                    _titleLogo.alpha = Mathf.Min(fadeIn * fadeIn * (3f - 2f * fadeIn), Mathf.Clamp01((end - t) / Mathf.Max(0.01f, _titleFade)));
                    float u = Mathf.Clamp01((t - card.start) / Mathf.Max(0.01f, card.duration));
                    float grow = 1f - Mathf.Pow(1f - u, 3f);   // ease out: swells in, then keeps growing slowly
                    _titleLogo.transform.localScale = Vector3.one * Mathf.Lerp(_titleScaleFrom, _titleScaleTo, grow);
                    _captions.Clear();
                }
                else _captions.Set(CaptionStyle.Title, "", card.text, a);
                return;
            }
            if (_titleLogo != null) _titleLogo.alpha = 0f;
            _captions.Clear();
        }

        private string Resolve(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return s.Replace("{player}", _playerName ?? SaveManager.DEFAULT_PLAYER_NAME);
        }

        // ───────────────────────── Defaults (from the shot list) ─────────────────────────

        private static AnimationCurve DefaultBlackout()
        {
            var c = new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(2f, 0f),                              // 0A: fade in from black
                new Keyframe(100f, 0f), new Keyframe(103f, 1f), new Keyframe(105f, 1f),  // 7: fade to black + hold
                new Keyframe(105.01f, 0f),                                               // 8: hard cut back in
                new Keyframe(159f, 0f), new Keyframe(161f, 1f), new Keyframe(163f, 1f)); // 20: fade to black + hold
            for (int i = 0; i < c.length; i++) LinearTangents(c, i);
            return c;
        }

        private static void LinearTangents(AnimationCurve c, int i)
        {
            Keyframe k = c[i];
            float inT = 0f, outT = 0f;
            if (i > 0) inT = (k.value - c[i - 1].value) / Mathf.Max(0.0001f, k.time - c[i - 1].time);
            if (i < c.length - 1) outT = (c[i + 1].value - k.value) / Mathf.Max(0.0001f, c[i + 1].time - k.time);
            k.inTangent = inT;
            k.outTangent = outT;
            c.MoveKey(i, k);
        }

        private static CueLine L(string id, string speaker, string text, bool isPlayer = false) => new CueLine(id, speaker, isPlayer, text);

        private static List<LineCue> DefaultCues() => new List<LineCue>
        {
            // Prologue (Lola narrates)
            new LineCue(1.5f, 8f, L("INTRO_00_01", Narrator, "Long before cartographers drew borders across the archipelago, the ocean breathed as a single living entity.")),
            new LineCue(8.5f, 12.5f, L("INTRO_00_02A", Narrator, "Amansinaya's exhalations shaped the tides,")),
            new LineCue(12.8f, 17f, L("INTRO_00_02B", Narrator, "while Bathala's gaze stitched the sky to the waterline.")),
            new LineCue(17.2f, 21f, L("INTRO_00_03", Narrator, "But as centuries turned, the ancient pacts of gratitude frayed.")),
            new LineCue(21.2f, 24.5f, L("INTRO_00_04", Narrator, "Fishermen forgot to whisper thanks to the waves,")),
            new LineCue(24.7f, 29f, L("INTRO_00_05", Narrator, "nets dragged across ancestral beds without blessing,")),
            new LineCue(29.5f, 36f, L("INTRO_00_06", Narrator, "and the sea's memory grew clouded with silt and silence.")),
            new LineCue(37f, 41f, L("INTRO_01_01", Narrator, "That year, a young woman sailed home across these waters. She did not know the sea had already begun to call her name.")),
            // Act 3
            new LineCue(109f, 112f, L("INTRO_09_01", "{player}", "What's happening?!", true)),
            new LineCue(113f, 118f, L("INTRO_10_01", "Kapitan Ariston", "{player}! Everyone out on deck — now!")),
            new LineCue(124.5f, 129f, L("INTRO_12_01", "Kian", "Hey! What are you doing out here?!"), L("INTRO_12_02", "Kian", "We're taking on water — get in the dinghy, now!")),
            new LineCue(135.8f, 138.6f, L("INTRO_14_01", "Jazon", "Hold on!")),
            new LineCue(155f, 159f, L("INTRO_19_01", "Unknown", "…{player}…")),
        };

        // cameraTime: 65 = over the player onto the captain, 73 = over the captain onto the player,
        // 81 = wide toward the island (Timeline block 1:01 – 1:25 is reserved for these).
        private static List<DialogueBeat> DefaultDialogue() => new List<DialogueBeat>
        {
            new DialogueBeat("INTRO_05_01", "Kapitan Ariston", false, "There you are. {player}, isn't it? We don't get many passengers on this old boat.", 65f),
            new DialogueBeat("INTRO_05_02", "{player}", true, "Thank you for taking me, <i>Kapitan</i>. It's been years since I've been home.", 73f),
            new DialogueBeat("INTRO_05_03", "Kapitan Ariston", false, "I can tell. You've been staring at that island since we left port.", 65f),
            new DialogueBeat("INTRO_05_04", "{player}", true, "It looks smaller than I remember.", 73f),
            new DialogueBeat("INTRO_05_05", "Kapitan Ariston", false, "Islands don't shrink, <i>anak</i>. We just grow up.", 65f),
            new DialogueBeat("INTRO_05_05A", "Kapitan Ariston", false, "So what brings you back? Visiting family?", 65f),
            new DialogueBeat("INTRO_05_05B", "{player}", true, "Fieldwork. I'm studying marine biology. My thesis is on the reefs I grew up swimming over.", 73f),
            new DialogueBeat("INTRO_05_05C", "Kapitan Ariston", false, "A scientist, eh? Then you'll see it for yourself.", 65f),
            new DialogueBeat("INTRO_05_06", "Kapitan Ariston", false, "The sea's the one that changed. Thinner catch every year. The reefs have gone quiet.", 81f),
            new DialogueBeat("INTRO_05_07", "Kapitan Ariston", false, "My <i>lolo</i> used to whisper thanks to the waves before every voyage. Nobody does that anymore.", 65f),
            new DialogueBeat("INTRO_05_08", "{player}", true, "Maybe somebody should.", 73f),
            new DialogueBeat("INTRO_05_09A", Narrator, false, "Kapitan Ariston taps the rail twice and murmurs to the sea.", 81f),
            new DialogueBeat("INTRO_05_09", "Kapitan Ariston", false, "<i>Salamat po</i>.", 81f),
            new DialogueBeat("INTRO_05_10", "Kapitan Ariston", false, "Go get some rest. We make landfall by morning — if the weather holds.", 65f),
        };

#if UNITY_EDITOR
        public void EditorSetupTitleLogo(CanvasGroup logo) => _titleLogo = logo;

        public void EditorSetup(PlayableDirector director, CutsceneCaptionUI captions, CutsceneNameModal nameModal, CanvasGroup blackout,
                                Button settingsButton, SettingsModalUI settingsModal)
        {
            _settingsButton = settingsButton;
            _settingsModal = settingsModal;
            _director = director;
            _captions = captions;
            _nameModal = nameModal;
            _blackout = blackout;
        }
#endif
    }
}
