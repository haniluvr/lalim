using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Lalim.UI;

namespace Lalim.Mechanics
{
    /// <summary>
    /// A deity statue (Amansinaya, Haik, Neguno). Shows the chat icon when the player can talk,
    /// plays the quest dialogue once the level flow arms it, and can play the closing dialogue,
    /// short barks and an idle line afterwards.
    ///
    /// Implements IInteractable so PlayerController's raycast + HUD action button just work.
    /// </summary>
    [DisallowMultipleComponent]
    public class StatueDialogueRouter : MonoBehaviour, IInteractable, IInteractionIcon
    {
        [Serializable]
        public class NamedLines
        {
            public string key;
            public List<DialogueLine> lines = new List<DialogueLine>();
        }

        [Header("Identity")]
        [SerializeField] private string _deityName = "Amansinaya";

        [Header("Quest dialogue (gives the zone's quest)")]
        [SerializeField] private List<DialogueLine> _questLines = new List<DialogueLine>();

        [Header("Closing dialogue (after the zone's last minigame)")]
        [SerializeField] private List<DialogueLine> _closingLines = new List<DialogueLine>();

        [Header("Idle line (re-talking after the quest)")]
        [SerializeField] private List<DialogueLine> _idleLines = new List<DialogueLine>();

        [Header("Mid-quest barks, played by quest steps by key")]
        [SerializeField] private List<NamedLines> _barks = new List<NamedLines>();

        [Header("Before the first talk (optional)")]
        [Tooltip("Something that implements ITalkPrelude (e.g. Bakunawa): it plays before the quest conversation opens, while it asks to.")]
        [SerializeField] private MonoBehaviour _talkPrelude;

        [Header("Conversation framing")]
        [Tooltip("Where the diver floats while talking, facing the statue's face (move it to adjust).")]
        [SerializeField] private Transform _talkPoint;
        [Tooltip("Where the dugong floats while talking, beside the diver (optional).")]
        [SerializeField] private Transform _dugongPoint;
        [Tooltip("The fixed camera shot while talking: a 3/4 view of the statue's face on the left, diver and dugong on the right.")]
        [SerializeField] private Transform _talkCamera;
        [Tooltip("Dialogues the statue starts on its own (closing, barks) are framed too when the diver is this close.")]
        [SerializeField, Min(0f)] private float _frameWithin = 30f;
        [Tooltip("The Talk prompt only shows with the diver this close to the spirit's body (metres from its outline; " +
                 "0 = no limit beyond the interact reach). Big spirits measure from their body, not their middle.")]
        [SerializeField, Min(0f)] private float _talkReach = 4f;
        [Tooltip("Fade to black (and back) while the diver, dugong and camera are put in place.")]
        [SerializeField, Min(0.05f)] private float _fadeSeconds = 0.35f;

        [Header("Conversation shots")]
        [Tooltip("Cut within a conversation: the fixed shot above as the base, a low close-up looking up at the speaker on its first and last lines, a shot of the diver on her lines, and the relic as it appears.")]
        [SerializeField] private bool _cutBetweenSpeakers = true;
        [Tooltip("Seconds a shot holds at least before the next cut.")]
        [SerializeField, Min(0.5f)] private float _shotHold = 3f;
        [SerializeField, Range(18f, 135f)] private float _diverLens = 45f;
        [SerializeField, Range(18f, 135f)] private float _relicLens = 50f;
        [Tooltip("Coverage, for a spirit that meets the diver anywhere (Bulalakaw): a side-on two-shot of the pair to open " +
                 "and on narration, then an over-the-shoulder single on whoever speaks. Every camera keeps to one side of the " +
                 "line between them (the diver stays on the left, the spirit on the right) and each is picked clear of rock " +
                 "and of the other's body, with room above the dialogue box. Off: the fixed talk camera as the base shot.")]
        [SerializeField] private bool _coverage;
        [SerializeField, Range(18f, 135f)] private float _twoShotLens = 30f;
        [Tooltip("A giant spirit (Tambanokano, 2026-11-28): the size in metres of what the shots hold round its face (its eyes, " +
                 "claws and the front of its shell). 0 = worked out from its body (a head and chest, at most 4 m). With a size set, " +
                 "the diver floats further off and lower than its eyes, so the shots look up at it.")]
        [SerializeField, Min(0f)] private float _giantFrame;

        private float _axisSide = 1f;          // the side of the line (diver → spirit) the cameras keep to
        private readonly List<Renderer> _nearMeshes = new List<Renderer>();

        private CinemaShots _cinema;
        private LineDirector _lines;
        private Transform _relic;

        private bool _fadingIn;
        private bool _restoreAfterTalk;
        private Coroutine _release;
        private bool _releaseFading;

        [Tooltip("Legacy hook: invoked after the quest dialogue ends.")]
        public UnityEvent onIntroComplete;

        private bool _questArmed;
        private bool _questDone;
        private bool _idleAllowed;
        private Action _onQuestComplete;
        private List<DialogueLine> _pendingTalk;
        private Action _onPendingTalkStarted;
        private Action _onPendingTalkDone;

        public string DeityName => _deityName;
        public bool HasPendingQuest => _questArmed && !_questDone;
        public bool QuestDone => _questDone;
        /// <summary>A one-off conversation (e.g. the relic gift) is waiting for the player.</summary>
        public bool HasPendingTalk => _pendingTalk != null;
        public InteractionIcon Icon => InteractionIcon.Chat;

        /// <summary>Called by the level flow when this statue's quest is the current step.</summary>
        public void ArmQuest(Action onQuestComplete)
        {
            _questArmed = true;
            _onQuestComplete = onQuestComplete;
        }

        /// <summary>Restoring a save: the quest was already given.</summary>
        public void MarkQuestDone(bool allowIdleTalk)
        {
            _questArmed = true;
            _questDone = true;
            _idleAllowed = allowIdleTalk;
            _onQuestComplete = null;
        }

        /// <summary>
        /// Waits for the player to swim over and talk, then plays <paramref name="lines"/>.
        /// <paramref name="onStarted"/> runs as the conversation opens, <paramref name="onDone"/> when it ends.
        /// </summary>
        public void ArmTalk(List<DialogueLine> lines, Action onStarted, Action onDone)
        {
            _pendingTalk = lines;
            _onPendingTalkStarted = onStarted;
            _onPendingTalkDone = onDone;
        }

        public void CancelTalk()
        {
            _pendingTalk = null;
            _onPendingTalkStarted = null;
            _onPendingTalkDone = null;
        }

        /// <summary>The lines stored under a bark key, or null.</summary>
        public List<DialogueLine> GetBark(string key)
        {
            foreach (NamedLines b in _barks) if (b.key == key) return b.lines;
            return null;
        }

        /// <summary>Lets the player re-talk for the idle line (after the zone's work is done).</summary>
        public void AllowIdleTalk(bool allowed) => _idleAllowed = allowed;

        public void Interact()
        {
            if (_fadingIn || DialogueManager.Instance == null || DialogueManager.Instance.IsOpen) return;

            if (HasPendingQuest)
            {
                if (_talkPrelude is ITalkPrelude prelude && prelude.PlayBeforeTalk)
                {
                    StartCoroutine(PreludeThenTalk(prelude));
                    return;
                }
                Open(_questLines, () =>
                {
                    _questDone = true;
                    Action callback = _onQuestComplete;
                    _onQuestComplete = null;
                    onIntroComplete?.Invoke();
                    callback?.Invoke();
                }, null, true);
            }
            else if (HasPendingTalk)
            {
                // Someone lying down (Bakunawa asleep in its lair) gets up to talk first.
                if (_talkPrelude is ITalkPrelude rise && rise.PlayBeforeTalk)
                {
                    StartCoroutine(PreludeThenTalk(rise));
                    return;
                }
                List<DialogueLine> lines = _pendingTalk;
                Action started = _onPendingTalkStarted;
                Action done = _onPendingTalkDone;
                CancelTalk();
                Open(lines, done, started, true);
            }
            else if (_questDone && _idleAllowed && _idleLines.Count > 0)
            {
                Open(_idleLines, null, null, true);
            }
        }

        // The prelude plays with the diver held still; then the usual fade into the conversation.
        private System.Collections.IEnumerator PreludeThenTalk(ITalkPrelude prelude)
        {
            _followSpot = null;   // talked to here: the trigger stops riding along
            _fadingIn = true;   // no second tap meanwhile
            PlayerController.Instance?.SetMovementEnabled(false);
            InputManager.Instance?.SetInputEnabled(false);
            yield return prelude.Prelude(_talkPoint);
            // A huge speaker floating above: the shot goes behind the diver's shoulder, looking up
            // past them into its face (put back after the talk).
            // A huge speaker that moves about: the talk happens wherever the diver is, and a wide
            // shot from behind and to the side holds the diver, the dugong and its face together.
            if (_talkPoint != null && prelude.TryGetTalkFocus(out Vector3 focus))
            {
                PlayerController pc = PlayerController.Instance;
                Vector3 diver = pc != null ? pc.transform.position : _talkPoint.position;
                Vector3 toward = focus - diver; toward.y = 0f;
                toward = toward.sqrMagnitude > 0.01f ? toward.normalized : _talkPoint.forward;
                Vector3 side = Vector3.Cross(Vector3.up, toward);
                float apart = Vector3.Distance(diver, focus);
                Vector3 cam = diver - toward * (6f + apart * 0.15f) + side * 5f + Vector3.up * 2.5f;
                Vector3 look = Vector3.Lerp(diver + Vector3.up * 0.5f, focus, 0.5f);
                FrameTalkAt(diver, Quaternion.LookRotation(toward), cam, Quaternion.LookRotation(look - cam),
                            diver + side * 2.4f - toward * 0.6f);
                _restoreAfterTalk = true;
            }
            _fadingIn = false;
            Interact();   // the prelude no longer asks to play: this opens the conversation
        }

        /// <summary>
        /// Moves the conversation's framing at runtime (a meeting away from the statue's usual spot):
        /// where the diver floats, the camera shot, and where the dugong waits.
        /// </summary>
        public void FrameTalkAt(Vector3 diver, Quaternion diverRotation, Vector3 camera, Quaternion cameraRotation, Vector3 dugong)
        {
            SaveFraming();
            if (_talkPoint != null) _talkPoint.SetPositionAndRotation(diver, diverRotation);
            if (_talkCamera != null) _talkCamera.SetPositionAndRotation(camera, cameraRotation);
            if (_dugongPoint != null) _dugongPoint.SetPositionAndRotation(dugong, diverRotation);
        }

        // Where the statue (its talk trigger) and its framing stood before a meeting moved them.
        private bool _framingSaved;
        private Vector3 _homePos, _talkPos, _dugongPos, _cameraPos;
        private Quaternion _talkRot, _dugongRot, _cameraRot;

        private void SaveFraming()
        {
            if (_framingSaved) return;
            _framingSaved = true;
            _homePos = transform.position;
            if (_talkPoint != null) { _talkPos = _talkPoint.position; _talkRot = _talkPoint.rotation; }
            if (_dugongPoint != null) { _dugongPos = _dugongPoint.position; _dugongRot = _dugongPoint.rotation; }
            if (_talkCamera != null) { _cameraPos = _talkCamera.position; _cameraRot = _talkCamera.rotation; }
        }

        /// <summary>
        /// The talk trigger and its framing go back to the statue's own place after a meeting
        /// elsewhere (so the next talk — e.g. the relic gift — is found where it should be).
        /// </summary>
        public void RestoreFraming()
        {
            if (!_framingSaved) return;
            _framingSaved = false;
            transform.position = _homePos;
            if (_talkPoint != null) _talkPoint.SetPositionAndRotation(_talkPos, _talkRot);
            if (_dugongPoint != null) _dugongPoint.SetPositionAndRotation(_dugongPos, _dugongRot);
            if (_talkCamera != null) _talkCamera.SetPositionAndRotation(_cameraPos, _cameraRot);
        }

        private Func<Vector3> _followSpot;

        /// <summary>
        /// The talk trigger rides along with something that moves (e.g. Bakunawa circling over its
        /// lair), so it can be talked to wherever it is. Stops when the talk starts; put back after.
        /// </summary>
        public void FollowSpot(Func<Vector3> spot)
        {
            SaveFraming();
            _followSpot = spot;
            if (spot != null) transform.position = spot();
        }

        private void LateUpdate()
        {
            if (_followSpot != null) transform.position = _followSpot();
        }

        /// <summary>Moves just the talk trigger (the framing moves with FrameTalkAt).</summary>
        public void MoveTriggerTo(Vector3 position)
        {
            SaveFraming();
            transform.position = position;
        }

        public string GetInteractionPrompt()
        {
            if (_fadingIn) return "";
            bool talk = HasPendingQuest || HasPendingTalk || (_questDone && _idleAllowed && _idleLines.Count > 0);
            if (!talk || !DiverClose()) return "";
            return "Talk";
        }

        private Bounds _reachBox;
        private float _reachBoxAt = -10f;

        /// <summary>
        /// Is the diver really close to the spirit (within <see cref="_talkReach"/> of its body's box)? The interact
        /// ray reaches 10 m, and a big spirit's talk trigger is wider still, so without this the prompt showed from
        /// far away. The box is refreshed a few times a second (a spirit may be swimming its laps).
        /// </summary>
        private bool DiverClose()
        {
            if (_talkReach <= 0f || PlayerController.Instance == null) return true;
            if (Time.time - _reachBoxAt > 0.25f || Time.time < _reachBoxAt)
            {
                _reachBox = SpeakerBox();
                _reachBoxAt = Time.time;
            }
            Vector3 diver = PlayerController.Instance.transform.position + Vector3.up * 0.8f;
            return (_reachBox.ClosestPoint(diver) - diver).sqrMagnitude <= _talkReach * _talkReach;
        }

        /// <summary>The closing lines (the relic gift carries straight on into them).</summary>
        public List<DialogueLine> ClosingLines => _closingLines;

        /// <summary>The closing was already said as part of another conversation (the relic gift).</summary>
        public void MarkClosingSaid() => _closingSaid = true;

        private bool _closingSaid;

        /// <summary>Plays the closing dialogue (instantly calls back if there is none, or it was already said).</summary>
        public void PlayClosing(Action onDone)
        {
            if (_closingSaid) { _closingSaid = false; onDone?.Invoke(); return; }
            Play(_closingLines, onDone);
        }

        /// <summary>
        /// Plays a named bark (instantly calls back if the key is unknown). <paramref name="frame"/>
        /// false keeps the diver where they are (e.g. already placed at a minigame).
        /// </summary>
        public void PlayBark(string key, Action onDone, bool frame = true)
        {
            foreach (NamedLines b in _barks)
            {
                if (b.key == key) { Play(b.lines, onDone, frame); return; }
            }
            onDone?.Invoke();
        }

        /// <summary>
        /// Plays lines written at run time (The Eclipse's bridge, whose call-back depends on the save). <paramref name="frame"/>
        /// false keeps the camera on the game (he is climbing in the Oracle, far from his talk spot).
        /// </summary>
        public void PlayLines(List<DialogueLine> lines, Action onDone, bool frame = false) => Play(lines, onDone, frame);

        private void Play(List<DialogueLine> lines, Action onDone, bool frame = true)
        {
            if (lines == null || lines.Count == 0 || DialogueManager.Instance == null)
            {
                onDone?.Invoke();
                return;
            }
            PlayerController pc = PlayerController.Instance;
            // A spirit met anywhere (coverage: Bulalakaw on its lap) frames from farther: its talks open wherever
            // it happens to be, and the diver is brought close for them (the wake talk at 32 m went unframed).
            float within = _coverage ? Mathf.Max(_frameWithin, 70f) : _frameWithin;
            bool near = frame && pc != null && Vector3.Distance(pc.transform.position, transform.position) <= within;
            Open(lines, onDone, null, near);
        }

        // ─────────────────────────────────────────────
        // Conversation framing
        // ─────────────────────────────────────────────
        //
        // Opening: fade to black, put the diver (and dugong) at the talk spots and cut the camera to
        // the fixed shot, then fade back in as the dialogue opens. The camera stays put (it doesn't
        // follow the diver) until the conversation ends, then fades out and back behind the diver.

        private void OnEnable() => Lalim.Core.EventBus.Subscribe<Lalim.Core.DialogueEndedEvent>(OnDialogueEnded);

        private void OnDestroy()
        {
            _probe?.Dispose();
            _probe = null;
        }

        private void OnDisable()
        {
            Lalim.Core.EventBus.Unsubscribe<Lalim.Core.DialogueEndedEvent>(OnDialogueEnded);
            // Interrupted mid-fade (scene change): never leave the screen black or the diver frozen.
            if (_fadingIn || _releaseFading)
            {
                _fadingIn = false;
                _releaseFading = false;
                _release = null;
                if (DialogueManager.Instance == null || !DialogueManager.Instance.IsOpen)
                {
                    PlayerController.Instance?.SetMovementEnabled(true);
                    InputManager.Instance?.SetInputEnabled(true);
                }
                ScreenFader fader = ScreenFader.Instance;
                if (fader != null) fader.StartCoroutine(fader.FadeIn(0.2f));
            }
        }

        private bool CanFrame => _talkPoint != null && _talkCamera != null && PlayerController.Instance != null && CameraController.Instance != null;

        /// <summary>This statue's shot is already up (e.g. the relic gift flowing into the closing).</summary>
        private bool IsFramedHere => _talkCamera != null && CameraController.Instance != null &&
                                     (CameraController.Instance.Shot == _talkCamera || (_cinema != null && _cinema.Active && CameraController.Instance.Shot == _cinema.Rig));

        private static bool DialogueOpen => DialogueManager.Instance != null && DialogueManager.Instance.IsOpen;

        private void Open(List<DialogueLine> lines, Action onDone, Action started, bool frame)
        {
            if (frame && !_fadingIn && CanFrame && !IsFramedHere)
            {
                StartCoroutine(FadeIntoTalk(lines, onDone, started));
                return;
            }
            // A conversation that follows right on from the last one keeps the shot.
            if (_release != null && !_releaseFading) { StopCoroutine(_release); _release = null; }
            if (IsFramedHere) FilmLines(lines, false);
            DialogueManager.Instance.StartDialogue(lines, onDone);
            started?.Invoke();
        }

        private System.Collections.IEnumerator FadeIntoTalk(List<DialogueLine> lines, Action onDone, Action started)
        {
            _fadingIn = true;
            PlayerController.Instance.SetMovementEnabled(false);   // the dialogue re-enables both when it ends
            InputManager.Instance?.SetInputEnabled(false);

            ScreenFader fader = ScreenFader.Instance;
            yield return fader.FadeOut(_fadeSeconds);

            // A spirit that swims (Bulalakaw on its lap) stops dead and turns to her before the shots are picked:
            // it used to drift on and keep its heading, so the framing went stale (2026-11-26).
            if (_coverage && transform.parent != null)
            {
                var circling = transform.parent.GetComponentInChildren<GuardianCircling>();
                _staged = false;
                if (circling != null && circling.isActiveAndEnabled)
                {
                    // Always the same place and heading: its home pose (by the Tubod, or at the maze mouth), never where
                    // its lap happened to be when the talk began (user, 2026-11-26).
                    Vector3 diverNow = PlayerController.Instance.transform.position;
                    circling.HoldStill(diverNow);
                    circling.GoHomeForTalk();
                    _staged = StageFaceToFace(circling, diverNow, out _stagedSpot, keepHeading: true);
                }
            }
            PlaceForTalk();
            _cinema ??= new CinemaShots(null);
            _cinema.CutTo(_talkCamera);
            _fadingIn = false;
            if (DialogueManager.Instance != null)
            {
                FilmLines(lines, true);
                DialogueManager.Instance.StartDialogue(lines, onDone);
                started?.Invoke();
            }
            else onDone?.Invoke();

            // Coverage picks its first shot over a few frames (it looks through the best candidates one per frame):
            // stay black until it's up, so the old talk camera never shows for a moment.
            if (_coverage) for (int i = 0; i < 8; i++) yield return null;
            yield return fader.FadeIn(_fadeSeconds);
        }

        private void PlaceForTalk()
        {
            PlayerController pc = PlayerController.Instance;
            Transform t = pc.transform;
            var cc = t.GetComponent<CharacterController>();
            bool ccOn = cc != null && cc.enabled;
            if (ccOn) cc.enabled = false;
            Vector3 at = _talkPoint.position;
            if (_coverage) at = _staged ? _stagedSpot : CloseTalkSpot(at);
            t.SetPositionAndRotation(at, Quaternion.Euler(0f, _talkPoint.eulerAngles.y, 0f));
            if (ccOn) cc.enabled = true;
            pc.SyncFacingToTransform();
            if (_coverage)
            {
                // She turns to the spirit's face, so the singles see her looking at it.
                Bounds body = SpeakerBox();
                Vector3 toSpirit = FaceOf(body, t.position) - t.position; toSpirit.y = 0f;
                if (toSpirit.sqrMagnitude > 0.01f) { t.rotation = Quaternion.LookRotation(toSpirit.normalized); pc.SyncFacingToTransform(); }
                ChooseAxis();
                // The dugong waits just behind her, on the side away from the cameras (it never stands in a shot).
                if (_dugongPoint != null)
                {
                    Vector3 line = CinemaShots.Flat(body.center - at);
                    Vector3 spot = at - line * 1.8f - Vector3.Cross(Vector3.up, line) * _axisSide * 2f - Vector3.up * 0.3f;
                    // A giant's two-shot stands behind her: the dugong waits at her other side, a little ahead, instead.
                    if (_giantFrame > 0f) spot = at + line * 1.2f - Vector3.Cross(Vector3.up, line) * _axisSide * 3f - Vector3.up * 0.5f;
                    if (Physics.CheckSphere(spot, 1.1f, ~0, QueryTriggerInteraction.Ignore)) spot = at - line * 2.6f - Vector3.up * 0.3f;
                    _dugongPoint.SetPositionAndRotation(spot, t.rotation);
                }
            }

            if (_dugongPoint != null && Lalim.Abilities.DugongCompanion.Instance != null)
                Lalim.Abilities.DugongCompanion.Instance.HoldAt(_dugongPoint);
        }

        private void OnDialogueEnded(Lalim.Core.DialogueEndedEvent evt)
        {
            if (_lines != null) { _lines.End(false); _lines = null; }
            if (!IsFramedHere || _release != null) return;
            _release = StartCoroutine(ReleaseShot());
        }

        private System.Collections.IEnumerator ReleaseShot()
        {
            // The next step can open another conversation straight away (relic gift → closing).
            yield return new WaitForSecondsRealtime(0.1f);
            if (DialogueOpen) { _release = null; yield break; }

            _releaseFading = true;
            ScreenFader fader = ScreenFader.Instance;
            yield return fader.FadeOut(_fadeSeconds);
            if (!DialogueOpen)
            {
                if (_cinema != null && _cinema.Active) _cinema.End();
                else if (CameraController.Instance != null) CameraController.Instance.ClearShot(snap: true);
                _relic = null;
                if (Lalim.Abilities.DugongCompanion.Instance != null) Lalim.Abilities.DugongCompanion.Instance.ReleaseHold();
            }
            _releaseFading = false;
            _release = null;
            if (_restoreAfterTalk && !DialogueOpen) { _restoreAfterTalk = false; RestoreFraming(); }
            yield return fader.FadeIn(_fadeSeconds);
        }

        // ───────────────────────── Shots within a conversation ─────────────────────────

        /// <summary>
        /// Films a conversation line by line (<see cref="LineDirector"/>): the fixed shot as the base (and on
        /// narration), a close-up looking up at the speaker on its first and last lines, the diver on her lines.
        /// A continued conversation (the relic gift, then the closing) picks up from the current shot.
        /// </summary>
        private void FilmLines(List<DialogueLine> lines, bool fromBase)
        {
            if (_lines != null) { _lines.End(false); _lines = null; }
            if (!_cutBetweenSpeakers || _cinema == null || _talkCamera == null || _talkPoint == null) return;
            if (_coverage)
            {
                _lines = new LineDirector(this, _cinema, i => CoverageKind(lines, i), PlayShot) { MinHold = _shotHold };
                if (fromBase) _lines.Show("pair");
                _lines.Begin(DialogueManager.Instance);
                return;
            }
            int first = lines.FindIndex(IsSpeaker), last = lines.FindLastIndex(IsSpeaker);
            _lines = new LineDirector(this, _cinema, i =>
            {
                if (i < 0 || i >= lines.Count) return null;
                DialogueLine l = lines[i];
                if (l.isPlayer) return "diver";
                if (IsSpeaker(l) && (i == first || i == last) && first != last) return "speaker";
                return "base";
            }, PlayShot) { MinHold = _shotHold };
            if (fromBase) _lines.Show("base");
            _lines.Begin(DialogueManager.Instance);
        }

        private bool IsSpeaker(DialogueLine l) => !l.isPlayer && !l.isNarration && l.speakerName == _deityName;

        /// <summary>The relic has appeared (RelicRewardStep): the camera goes to it for a moment.</summary>
        public void ShowRelic(Transform relic)
        {
            _relic = relic;
            if (_lines != null && relic != null) _lines.Show("relic");
        }

        private System.Collections.IEnumerator PlayShot(string kind)
        {
            if (_coverage && (kind == "pair" || kind == "speaker" || kind == "diver"))
            {
                yield return Coverage(kind);
                yield break;
            }
            Transform diver = PlayerController.Instance != null ? PlayerController.Instance.transform : _talkPoint;
            Bounds speaker = SpeakerBox();
            Vector3 diverHead = diver.position + Vector3.up * 0.9f;
            // the speaker's face: high on its body, on the side facing the diver
            Vector3 toDiver = CinemaShots.Flat(diver.position - speaker.center);
            float halfDepth = Mathf.Abs(toDiver.x) * speaker.extents.x + Mathf.Abs(toDiver.z) * speaker.extents.z;
            Vector3 face = new Vector3(speaker.center.x, speaker.min.y + speaker.size.y * (speaker.size.y > 4f ? 0.83f : 0.88f), speaker.center.z) + toDiver * halfDepth * 0.5f;
            Vector3 side = Vector3.Cross(Vector3.up, toDiver);
            if (Vector3.Dot(side, _talkCamera.position - diver.position) < 0f) side = -side;   // the base shot's side

            switch (kind)
            {
                case "speaker":
                {
                    // low and off to the side of her, looking up at the face (she stays at the frame's edge, below it);
                    // the lens frames the upper part of the speaker
                    Vector3 pos = diverHead + toDiver * 1.2f + side * 1.6f - Vector3.up * 1.3f;
                    pos = CinemaShots.Clear(diverHead, pos);
                    float dist = Vector3.Distance(pos, face);
                    float height = Mathf.Clamp(speaker.size.y * 0.45f, 1.1f, 14f);
                    float mm = Mathf.Clamp(CinemaShots.SensorHeight * dist / height, 18f, 85f);
                    yield return _cinema.Move(pos, pos - toDiver * 0.3f, face, face, mm, 6f);
                    yield break;
                }
                case "diver":
                {
                    // from the speaker's side (turned 30° toward the base shot's side), a medium shot of her as she speaks
                    Bounds box = CinemaShots.Body(diver);
                    box.Encapsulate(diver.position + Vector3.up * 1.15f);   // her whole height, whatever the box lags
                    Vector3 dir = Vector3.Slerp(toDiver, -side, 0.33f);   // looking at her from in front (the camera on the base shot's side)
                    CinemaShots.Frame(box, dir, _diverLens, 2.2f, 0.1f, 0.6f, out Vector3 pos, out Vector3 target);
                    _cinema.Cut(CinemaShots.Clear(box.center, pos), target, _diverLens);
                    yield break;
                }
                case "relic":
                    if (_relic != null)
                    {
                        // the relic glowing in front of the speaker, from beside and a little above her, pushing in
                        Vector3 r = _relic.position;
                        Vector3 pos = r + CinemaShots.Flat(diver.position - r) * 2.6f + side * 1.4f + Vector3.up * 0.7f;
                        pos = CinemaShots.Clear(r, pos);
                        yield return _cinema.Move(pos, Vector3.Lerp(pos, r, 0.2f), r, r, _relicLens, 5f);
                        yield break;
                    }
                    goto default;
                default:
                    _cinema.CutTo(_talkCamera);
                    yield break;
            }
        }

        // ───────────────────────── Coverage (shot / reverse shot) ─────────────────────────

        /// <summary>
        /// Coverage: the diver floats close in front of the spirit's face, a little below it (a huge spirit is met
        /// at a talking distance, not from where it stopped), on her side of it. Spots in rock are skipped; with
        /// none free she stays at <paramref name="fallback"/>.
        /// </summary>
        private Vector3 CloseTalkSpot(Vector3 fallback)
        {
            Bounds body = SpeakerBox();
            Vector3 face = FaceOf(body, fallback);
            Vector3 away = CinemaShots.Flat(fallback - face);
            float upper = Upper(body);
            float gap = _giantFrame > 0f ? upper * 1.25f : Mathf.Clamp(upper * 2.2f, 3f, 7f);
            // Her pivot under the face: her head a little lower than its face (a giant's well below, so she looks up at it).
            float below = _giantFrame > 0f ? upper * 0.35f : 0.9f + upper * 0.25f;
            Transform spirit = transform.parent != null ? transform.parent : transform;
            foreach (float turn in new[] { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 125f, -125f })
                foreach (float k in new[] { 1f, 1.35f, 0.8f, 1.7f })
                {
                    Vector3 spot = face + Quaternion.Euler(0f, turn, 0f) * away * (gap * k) - Vector3.up * below;
                    bool blocked = false;
                    foreach (Collider c in Physics.OverlapSphere(spot, 0.9f, ~0, QueryTriggerInteraction.Ignore))
                        if (!IsIgnored(c.transform, new[] { spirit })) { blocked = true; break; }
                    if (blocked) continue;
                    if (Physics.Linecast(spot + Vector3.up * 0.9f, face, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
                        && !IsIgnored(hit.collider.transform, new[] { spirit })) continue;   // rock between them
                    return spot;
                }
            return fallback;
        }

        private bool _staged;
        private Vector3 _stagedSpot;

        /// <summary>
        /// Face to face, for a spirit that swims (Bulalakaw): under the fade it is turned (and if rock is in the way,
        /// lifted into open water) so that a clear spot lies straight in front of its face, and the diver goes
        /// there, her eyes level with its eyes, a talking distance away. Then every shot is built on that one
        /// line between their faces (2026-11-26: wherever it happened to stop, the camera ended up on its legs and
        /// tail with her far off). The spot also needs room for a side camera on one side. False: nowhere clear
        /// (the usual close spot is used).
        /// </summary>
        private bool StageFaceToFace(GuardianCircling circling, Vector3 diverNow, out Vector3 spot, bool keepHeading = false)
        {
            spot = default;
            Transform s = circling.transform;
            Bounds body = SpeakerBox();
            Vector3 head = FaceOf(body, diverNow);
            Vector3 offset = head - s.position;
            Vector3 faceFwd = CinemaShots.Flat(offset);
            if (faceFwd.sqrMagnitude < 0.04f) faceFwd = CinemaShots.Flat(s.forward);
            faceFwd.Normalize();
            float upper = Mathf.Clamp(body.size.y * 0.3f, 1.2f, 4f);
            float gap = Mathf.Clamp(upper * 2.2f, 3.5f, 6f);
            const float below = 1.25f;   // her pivot under its face: her eyes about level with its eyes
            Vector3 toDiver = CinemaShots.Flat(diverNow - s.position);
            if (toDiver.sqrMagnitude < 0.01f) toDiver = faceFwd;
            float baseTurn = keepHeading ? 0f : Vector3.SignedAngle(faceFwd, toDiver, Vector3.up);
            Transform[] ignore = { transform.parent != null ? transform.parent : transform, PlayerController.Instance.transform };
            Vector3 bodyOff = body.center - s.position;
            foreach (float lift in new[] { 0f, 3f, 6f, -3f, 9f })
                foreach (float turn in new[] { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 135f, -135f, 180f })
                {
                    Quaternion rot = Quaternion.Euler(0f, baseTurn + turn, 0f);
                    Vector3 pivot = s.position + Vector3.up * lift;
                    Vector3 h = pivot + rot * offset;
                    Vector3 f = rot * faceFwd;
                    Vector3 at = h + f * gap - Vector3.up * below;
                    if (Blocked(at, 1.0f, ignore)) continue;
                    if (lift != 0f && Blocked(pivot + rot * bodyOff, Mathf.Clamp(body.extents.y * 0.6f, 1f, 3f), ignore)) continue;   // lifted into rock
                    if (Physics.Linecast(at + Vector3.up * 0.9f, h, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) && !IsIgnored(hit.collider.transform, ignore)) continue;
                    Vector3 mid = Vector3.Lerp(at + Vector3.up * 0.9f, h, 0.5f);
                    Vector3 perp = Vector3.Cross(Vector3.up, f);
                    if (Blocked(mid + perp * 7f, 0.8f, ignore) && Blocked(mid - perp * 7f, 0.8f, ignore)) continue;   // no room for the two-shot
                    circling.PlaceAt(pivot, rot * s.rotation);
                    spot = at;
                    return true;
                }
            return false;
        }

        /// <summary>The size of what the shots hold round the spirit's face (see <see cref="_giantFrame"/>).</summary>
        private float Upper(Bounds body) => _giantFrame > 0f ? _giantFrame : Mathf.Clamp(body.size.y * 0.3f, 1.2f, 4f);

        private static bool Blocked(Vector3 p, float r, Transform[] ignore)
        {
            foreach (Collider c in Physics.OverlapSphere(p, r, ~0, QueryTriggerInteraction.Ignore))
                if (!IsIgnored(c.transform, ignore)) return true;
            return false;
        }

        /// <summary>Narration and other voices: the pair. Her lines: her single. The spirit's: its single, back to the pair every third line of a long run.</summary>
        private string CoverageKind(List<DialogueLine> lines, int i)
        {
            if (i < 0 || i >= lines.Count) return null;
            DialogueLine l = lines[i];
            if (l.isNarration) return "pair";
            if (l.isPlayer) return "diver";
            if (!IsSpeaker(l)) return "pair";
            int run = 0;
            for (int k = i - 1; k >= 0 && IsSpeaker(lines[k]); k--) run++;
            return run % 3 == 2 ? "pair" : "speaker";
        }

        /// <summary>At the start of a conversation: the side the talk camera is on, and the meshes round the pair.</summary>
        private void ChooseAxis()
        {
            Transform diver = PlayerController.Instance != null ? PlayerController.Instance.transform : _talkPoint;
            Vector3 line = CinemaShots.Flat(SpeakerBox().center - diver.position);
            _axisSide = Vector3.Dot(Vector3.Cross(Vector3.up, line), _talkCamera.position - diver.position) >= 0f ? 1f : -1f;

            // Meshes without colliders (statues, coral) that could stand in a shot: the ones near the pair.
            _nearMeshes.Clear();
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                Bounds b = r.bounds;
                float big = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (big < 0.4f || big > 8f || (b.center - diver.position).sqrMagnitude > 45f * 45f) continue;
                _nearMeshes.Add(r);
            }
        }

        private struct ShotOption
        {
            public Vector3 Pos, Target;
            public float Mm, Score, Side;
        }

        private ShotProbe _probe;
        private readonly List<Renderer> _hideDiver = new List<Renderer>(), _hideSpirit = new List<Renderer>(), _hideBoth = new List<Renderer>();

        private System.Collections.IEnumerator Coverage(string kind)
        {
            Transform diver = PlayerController.Instance != null ? PlayerController.Instance.transform : _talkPoint;
            Transform spirit = transform.parent != null ? transform.parent : transform;
            Transform dugong = Lalim.Abilities.DugongCompanion.Instance != null ? Lalim.Abilities.DugongCompanion.Instance.transform : null;
            Bounds body = SpeakerBox();
            Bounds her = CinemaShots.Body(diver);
            her.Encapsulate(diver.position + Vector3.up * 1.15f);   // her whole height, whatever the box lags
            Vector3 head = new Vector3(diver.position.x, her.max.y - 0.18f, diver.position.z);
            Vector3 face = FaceOf(body, diver.position);
            Vector3 line = CinemaShots.Flat(face - head);   // diver → spirit, on the floor plane
            Vector3 across = Vector3.Cross(Vector3.up, line);
            float aspect = Camera.main != null ? Camera.main.aspect : 16f / 9f;
            // What of the spirit the shots hold: its head and chest round the face (its arms, fins and tail spread
            // far wider than that; Bulalakaw's whole box is 16 m across).
            float upper = Upper(body);
            Bounds top = new Bounds(face - Vector3.up * upper * 0.3f, new Vector3(upper, upper * 1.4f, upper));

            var options = new List<ShotOption>();
            switch (kind)
            {
                case "pair":
                {
                    // Side-on to the line: her whole body and the spirit's head, chest and shoulders (more of a tall
                    // spirit than its singles hold, so it reads as a figure, not a head cut off at the frame's edge).
                    if (_giantFrame > 0f)
                    {
                        // A giant (2026-11-28): framing both from the side put the camera ~40 m off, the diver a speck and the
                        // spirit lost in the murk. Instead the camera stays near her, low, behind and to one side, on a wide
                        // lens: her large in the near frame, the spirit looming up over her toward its eyes.
                        foreach (float s in new[] { _axisSide, -_axisSide })
                            foreach (float ang in new[] { 40f, 55f, 70f })
                                foreach (float back in new[] { 5.5f, 7.5f })
                                {
                                    Vector3 dir = Quaternion.AngleAxis(ang * s, Vector3.up) * -line;
                                    Vector3 pos = CinemaShots.Clear(head, head + dir * back - Vector3.up * 1.4f);
                                    Vector3 target = Vector3.Lerp(head, face - Vector3.up * upper * 0.2f, 0.6f);
                                    const float mm = 20f;
                                    float score = Obstruction(pos, target, mm, aspect, diver, spirit)   // the dugong counts as in the way here
                                                  + (s != _axisSide ? 0.8f : 0f) + Mathf.Abs(ang - 55f) / 60f + Mathf.Abs(back - 5.5f) * 0.1f
                                                  + (Vector3.Distance(pos, head) < 2.5f ? 4f : 0f);   // pulled right in by rock
                                    options.Add(new ShotOption { Pos = pos, Target = target, Mm = mm, Score = score, Side = s });
                                }
                        break;
                    }
                    Bounds pair = her;
                    pair.Encapsulate(new Bounds(face - Vector3.up * upper * 0.5f, new Vector3(upper * 1.4f, upper * 2.2f, upper * 1.4f)));
                    foreach (float s in new[] { _axisSide, -_axisSide })
                        foreach (float turn in new[] { 0f, 25f, -25f, 50f, -50f })
                        {
                            Vector3 look = Quaternion.Euler(0f, turn, 0f) * (-across * s);   // the camera stands on side s, looking across
                            // Little lift and the camera level with the pair's middle: a bigger lift put the spirit's face
                            // and the diver right at the top edge, the bottom half all floor (2026-11-26).
                            CinemaShots.Frame(pair, look, _twoShotLens, 1.3f, 0.18f, 0f, out Vector3 pos, out Vector3 target);
                            pos = CinemaShots.Clear(pair.center, pos);
                            float score = Obstruction(pos, target, _twoShotLens, aspect, diver, spirit, dugong)
                                          + Mathf.Abs(turn) / 50f * 0.8f + (s != _axisSide ? 0.8f : 0f)
                                          + (Vector3.Distance(pos, target) < 3f ? 4f : 0f);   // pulled right in by rock
                            options.Add(new ShotOption { Pos = pos, Target = target, Mm = _twoShotLens, Score = score, Side = s });
                        }
                    break;
                }
                case "speaker":
                {
                    // Over her shoulder (her head in the near bottom corner), at the spirit's head and chest, on the far third.
                    foreach (float s in new[] { _axisSide, -_axisSide })
                        foreach (float back in new[] { 1.4f, 2.1f, 1.0f })
                        {
                            Vector3 side = across * s;
                            Vector3 pos = CinemaShots.Clear(head, head - line * back + side * 0.6f + Vector3.up * 0.15f, 0.25f);
                            float dist = Vector3.Distance(pos, face);
                            float mm = Mathf.Clamp(CinemaShots.SensorHeight * dist / (upper * 1.8f), 24f, 100f);
                            float h = CinemaShots.SensorHeight * dist / mm;   // frame height at the face
                            Vector3 target = face - Vector3.up * (h / 6f) - side * (h * aspect * 0.15f);
                            float score = Obstruction(pos, target, mm, aspect, diver, spirit) + (s != _axisSide ? 1f : 0f) + Mathf.Abs(back - 1.4f) * 0.2f;
                            options.Add(new ShotOption { Pos = pos, Target = target, Mm = mm, Score = score, Side = s });
                        }
                    break;
                }
                default:   // "diver"
                {
                    // The reverse: from the spirit's side of her (same side of the line), a medium shot, her on the near
                    // third looking across the frame at it. The spirit's own body must not stand in the way.
                    foreach (float s in new[] { _axisSide, -_axisSide })
                        foreach (float off in new[] { 1.2f, 1.9f, 2.6f })
                        {
                            Vector3 side = across * s;
                            Vector3 pos = CinemaShots.Clear(head, head + line * 2.8f + side * off + Vector3.up * 0.1f, 0.25f);
                            float dist = Vector3.Distance(pos, head);
                            float mm = Mathf.Clamp(CinemaShots.SensorHeight * dist / 1.7f, 24f, 75f);   // head to knees, room for the box
                            float h = CinemaShots.SensorHeight * dist / mm;
                            Vector3 target = head - Vector3.up * (h / 6f) - side * (h * aspect * 0.15f);
                            float score = Obstruction(pos, target, mm, aspect, diver) + (s != _axisSide ? 1f : 0f) + off * 0.1f
                                          + (dist < 1.4f ? 4f : 0f) + (body.Contains(pos) ? 6f : 0f);   // not inside the spirit
                            options.Add(new ShotOption { Pos = pos, Target = target, Mm = mm, Score = score, Side = s });
                        }
                    break;
                }
            }
            options.Sort((x, y) => x.Score.CompareTo(y.Score));

            // The best few by the rays, then really looked through: how much of each subject shows.
            HideLists(diver, spirit);
            _probe ??= new ShotProbe();
            int tries = Mathf.Min(4, options.Count);
            for (int i = 0; i < tries; i++)
            {
                ShotOption o = options[i];
                float fov = CinemaShots.Fov(o.Mm);
                float hidden;
                if (kind == "pair")
                {
                    float[] v = _probe.Visible(o.Pos, o.Target, fov, _hideBoth, her, top);
                    hidden = Hidden(v[0]) + Hidden(v[1]);
                }
                else if (kind == "speaker") hidden = Hidden(_probe.Visible(o.Pos, o.Target, fov, _hideSpirit, top)[0]) * 1.5f;
                else hidden = Hidden(_probe.Visible(o.Pos, o.Target, fov, _hideDiver, her)[0]) * 1.5f;
                o.Score += hidden * 6f;
                options[i] = o;
                if (i < tries - 1) yield return null;   // one look per frame
            }
            ShotOption best = options[0];
            for (int i = 1; i < tries; i++) if (options[i].Score < best.Score) best = options[i];

            Vector3 drift;
            if (kind == "pair") { _axisSide = best.Side; drift = (best.Target - best.Pos).normalized * 0.4f; }   // a slow push in
            else if (kind == "speaker") drift = line * 0.3f;
            else drift = (head - best.Pos).normalized * 0.2f;
            yield return _cinema.Move(best.Pos, best.Pos + drift, best.Target, best.Target, best.Mm, 8f);
        }

        /// <summary>0 when a subject shows fully, up to 1 when hidden (a silhouette fills about a third of its box).</summary>
        private static float Hidden(float share) => 1f - Mathf.Clamp01(share / 0.3f);

        private void HideLists(Transform diver, Transform spirit)
        {
            _hideDiver.Clear(); _hideSpirit.Clear(); _hideBoth.Clear();
            foreach (Renderer r in diver.GetComponentsInChildren<Renderer>()) if (!(r is ParticleSystemRenderer)) _hideDiver.Add(r);
            foreach (Renderer r in spirit.GetComponentsInChildren<Renderer>()) if (!(r is ParticleSystemRenderer)) _hideSpirit.Add(r);
            _hideBoth.AddRange(_hideDiver);
            _hideBoth.AddRange(_hideSpirit);
        }

        /// <summary>
        /// How much stands between a camera and what it films: rays spread over the frame (5 × 3), stopping short of
        /// the subject, against colliders and the nearby meshes without them. The middle counts most. Also a big
        /// penalty for a camera inside rock. <paramref name="ignore"/>: the people meant to be in the shot.
        /// </summary>
        private float Obstruction(Vector3 cam, Vector3 target, float mm, float aspect, params Transform[] ignore)
        {
            Vector3 d = target - cam;
            float len = d.magnitude;
            if (len < 0.3f) return 99f;
            float score = Physics.CheckSphere(cam, 0.3f, ~0, QueryTriggerInteraction.Ignore) && !Ignored(Physics.OverlapSphere(cam, 0.3f, ~0, QueryTriggerInteraction.Ignore), ignore) ? 8f : 0f;
            Quaternion rot = Quaternion.LookRotation(d / len, Vector3.up);
            float tanV = Mathf.Tan(CinemaShots.Fov(mm) * 0.5f * Mathf.Deg2Rad), tanH = tanV * aspect;
            for (int u = -2; u <= 2; u++)
                for (int v = -1; v <= 1; v++)
                {
                    Vector3 dir = rot * new Vector3(tanH * 0.85f * u * 0.5f, tanV * 0.75f * v, 1f).normalized;
                    float reach = len * 0.9f / Mathf.Max(0.2f, Vector3.Dot(dir, d / len));
                    float weight = u == 0 && v == 0 ? 3f : Mathf.Abs(u) <= 1 ? 1.5f : 1f;
                    bool blocked = false;
                    foreach (RaycastHit hit in Physics.RaycastAll(cam, dir, reach, ~0, QueryTriggerInteraction.Ignore))
                        if (!IsIgnored(hit.collider.transform, ignore)) { blocked = true; break; }
                    if (!blocked)
                    {
                        var ray = new Ray(cam, dir);
                        foreach (Renderer r in _nearMeshes)
                        {
                            if (r == null || !r.enabled) continue;
                            Bounds b = r.bounds;
                            if (b.Contains(cam) || !b.IntersectRay(ray, out float at) || at > reach) continue;
                            if (IsIgnored(r.transform, ignore)) continue;
                            blocked = true;
                            break;
                        }
                    }
                    if (blocked) score += weight;
                }
            return score;
        }

        private static bool IsIgnored(Transform t, Transform[] ignore)
        {
            if (t.GetComponentInParent<PlayerController>() != null) return true;
            foreach (Transform i in ignore) if (i != null && t.IsChildOf(i)) return true;
            return false;
        }

        private static bool Ignored(Collider[] hits, Transform[] ignore)
        {
            foreach (Collider c in hits) if (!IsIgnored(c.transform, ignore)) return false;
            return true;
        }

        private Transform _headBone;
        private bool _headSearched;

        /// <summary>The speaker's face: its head bone when the model has one (a serpent's head is nowhere near the top of its box), else an estimate.</summary>
        private Vector3 FaceOf(Bounds body, Vector3 diver)
        {
            if (!_headSearched)
            {
                _headSearched = true;
                Transform root = transform.parent != null ? transform.parent : transform;
                // A marker placed at the face wins (a crab's eyes are on stalks at the front of its shell, no head bone).
                foreach (Transform t in root.GetComponentsInChildren<Transform>())
                    if (t.name == "FaceAnchor") { _headBone = t; break; }
                foreach (Animator an in root.GetComponentsInChildren<Animator>())
                    if (an.isHuman && an.avatar != null) { _headBone = an.GetBoneTransform(HumanBodyBones.Head); if (_headBone != null) break; }
                if (_headBone == null)
                    foreach (Transform t in root.GetComponentsInChildren<Transform>())
                    {
                        string n = t.name.ToLowerInvariant();
                        if (!n.EndsWith("head") || n.Contains("top") || n.Contains("end") || n.Contains("nub")) continue;
                        _headBone = t;
                        break;
                    }
            }
            if (_headBone != null && (_headBone.name == "FaceAnchor" || body.Contains(_headBone.position))) return _headBone.position;
            return SpeakerFace(body, diver);
        }

        /// <summary>The speaker's face estimated from its box: high on its body, on the side facing the diver.</summary>
        private static Vector3 SpeakerFace(Bounds speaker, Vector3 diver)
        {
            Vector3 toDiver = CinemaShots.Flat(diver - speaker.center);
            float halfDepth = Mathf.Abs(toDiver.x) * speaker.extents.x + Mathf.Abs(toDiver.z) * speaker.extents.z;
            return new Vector3(speaker.center.x, speaker.min.y + speaker.size.y * (speaker.size.y > 4f ? 0.83f : 0.88f), speaker.center.z) + toDiver * halfDepth * 0.5f;
        }

        /// <summary>The speaker's body: a "Body" child (a teacher's Talk child's parent), or the router's own model.</summary>
        private Bounds SpeakerBox()
        {
            Transform named = transform.Find("Body");
            if (named == null && transform.parent != null) named = transform.parent.Find("Body");
            Bounds b = CinemaShots.Body(named != null ? named : transform);
            if (b.size.y < 0.3f && transform.parent != null) b = CinemaShots.Body(transform.parent);
            return b;
        }

#if UNITY_EDITOR
        public bool EditorTryGetFraming(out Transform talkPoint, out Transform dugongPoint, out Transform talkCamera)
        {
            talkPoint = _talkPoint;
            dugongPoint = _dugongPoint;
            talkCamera = _talkCamera;
            return _talkPoint != null && _talkCamera != null;
        }

        public void EditorSetTalkPrelude(MonoBehaviour prelude) => _talkPrelude = prelude;
        public void EditorSetCoverage(bool on) => _coverage = on;
        public void EditorSetGiantFrame(float metres) => _giantFrame = metres;

        public void EditorSetTalkFraming(Transform talkPoint, Transform dugongPoint, Transform talkCamera)
        {
            _talkPoint = talkPoint;
            _dugongPoint = dugongPoint;
            _talkCamera = talkCamera;
        }
#endif

#if UNITY_EDITOR
        /// <summary>Editor builder: fills the scripts (only when empty, so hand edits are kept).</summary>
        public void EditorFillIfEmpty(string deityName, List<DialogueLine> quest, List<DialogueLine> closing,
                                      List<DialogueLine> idle, List<NamedLines> barks)
        {
            if (string.IsNullOrEmpty(_deityName) || _deityName == "Amansinaya") _deityName = deityName;
            if (_questLines.Count == 0) _questLines = quest;
            if (_closingLines.Count == 0) _closingLines = closing;
            if (_idleLines.Count == 0) _idleLines = idle;
            if (_barks.Count == 0) _barks = barks;
        }

        /// <summary>Editor builder: adds or replaces one named bark.</summary>
        public void EditorSetBark(string key, List<DialogueLine> lines)
        {
            _barks.RemoveAll(b => b.key == key);
            _barks.Add(new NamedLines { key = key, lines = lines });
        }

        /// <summary>Editor builder: replaces the scripts (used when migrating the old placeholder lines).</summary>
        public void EditorReplaceScripts(string deityName, List<DialogueLine> quest, List<DialogueLine> closing,
                                         List<DialogueLine> idle, List<NamedLines> barks)
        {
            _deityName = deityName;
            _questLines = quest;
            _closingLines = closing;
            _idleLines = idle;
            _barks = barks;
        }
#endif
    }
}
