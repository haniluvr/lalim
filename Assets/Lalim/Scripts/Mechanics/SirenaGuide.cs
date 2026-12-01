using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Lalim.Abilities;
using Lalim.Core;
using Lalim.UI;

namespace Lalim.Mechanics
{
    /// <summary>
    /// Sirena, keeper of the teleport arches (TeleportScene).
    ///
    ///  - First visit (only Luzon open): she has just brought the diver here from the tutorial reef,
    ///    so she starts in front of them and carries on talking (no greeting), then swims to her place
    ///    on the left of the arches (stopping to wait if the diver falls behind). When the diver
    ///    reaches her, the dugong they met in the tutorial comes back: it swims in from behind the
    ///    diver, circles them twice and settles at their side; when the talk ends it follows the diver
    ///    as their companion.
    ///  - Later visits: she floats on the left of the arches and the dugong follows the diver from
    ///    the start. When the diver swims over she talks about the region they just restored
    ///    (Luzon on the second visit, the Visayas on the third).
    ///
    /// While one of these talks is still waiting, the arches don't let the diver through.
    /// Progress is kept in the save's tutorialFlags ("sirena_intro", "sirena_cleared_{region}").
    /// Put it on the Sirena root (the model's forward is +Z).
    /// </summary>
    public class SirenaGuide : MonoBehaviour, IInteractable, IInteractionIcon
    {
        public const string IntroFlag = "sirena_intro";
        public static string ClearedFlag(Region region) => $"sirena_cleared_{region}";

        [Header("Model")]
        [SerializeField] private Animator _animator;

        [Header("Places")]
        [Tooltip("First visit: where she waits, a little in front of where the diver arrives.")]
        [SerializeField] private Transform _greetSpot;
        [Tooltip("Her place on the left of the arches.")]
        [SerializeField] private Transform _archSpot;
        [Tooltip("Where the dugong appears on the right of the arches when she introduces it.")]
        [SerializeField] private Transform _dugongIntroSpot;
        [Tooltip("Later visits: where the dugong waits beside the diver while she talks.")]
        [SerializeField] private Transform _dugongTalkSpot;
        [Tooltip("Later visits: where the dugong starts, beside the diver.")]
        [SerializeField] private Transform _dugongStartSpot;
        [Tooltip("Where the diver floats while talking at the arches, facing them.")]
        [SerializeField] private Transform _talkPoint;
        [Tooltip("The fixed camera shot of the first talk at the arches (later talks are a two-shot looking the same way).")]
        [SerializeField] private Transform _talkCamera;
        [Tooltip("Lens of the later talks' two-shot (mm, full frame).")]
        [SerializeField, Range(18f, 135f)] private float _talkLens = 50f;
        [Tooltip("Metres between the diver and her in the later talks' two-shot.")]
        [SerializeField, Min(0.5f)] private float _talkGap = 1.7f;
        [Tooltip("How much higher than her the diver floats then (she is twice the diver's height).")]
        [SerializeField] private float _diverLift = 0.6f;

        [Header("Dugong")]
        [Tooltip("The scene's dugong (PF_Dugong), left inactive in the scene until it joins the diver.")]
        [SerializeField] private DugongCompanion _dugong;

        [Header("Motion")]
        [SerializeField, Min(0f)] private float _greetDelay = 1.5f;
        [SerializeField, Min(0.5f)] private float _swimSpeed = 5.5f;   // a little faster than the diver (5)
        [Tooltip("While leading the way she stops and waits when the diver is further behind than this.")]
        [SerializeField, Min(2f)] private float _waitForDiverBeyond = 12f;
        [Tooltip("The talk at the arches starts when the diver is this close to her.")]
        [SerializeField, Min(1f)] private float _talkWithin = 4.5f;
        [SerializeField, Min(0f)] private float _bob = 0.08f;
        [SerializeField, Min(0.1f)] private float _turnSpeed = 3f;
        [SerializeField, Min(0.05f)] private float _fadeSeconds = 0.35f;

        [Header("Dialogue")]
        [SerializeField] private List<DialogueLine> _greetLines = new List<DialogueLine>();
        [SerializeField] private List<DialogueLine> _dugongIntroLines = new List<DialogueLine>();
        [Tooltip("Line of the dugong introduction (0-based) on which the dugong appears.")]
        [SerializeField, Min(0)] private int _dugongAppearsOnLine = 3;
        [Tooltip("Its entrance: how far behind the diver it starts, how many times it circles the diver, how wide and how fast.")]
        [SerializeField, Min(4f)] private float _dugongFromBehind = 14f;
        [SerializeField, Min(0)] private int _dugongLaps = 2;
        [SerializeField, Min(1f)] private float _dugongCircleRadius = 2.6f;
        [SerializeField, Min(1f)] private float _dugongSwimSpeed = 6f;
        [SerializeField] private List<DialogueLine> _luzonClearedLines = new List<DialogueLine>();
        [SerializeField] private List<DialogueLine> _visayasClearedLines = new List<DialogueLine>();
        [SerializeField] private List<DialogueLine> _idleLines = new List<DialogueLine>();

        private static readonly int SwimmingHash = Animator.StringToHash("Swimming");
        private CinemaShots _cinema;

        private enum Phase { Greeting, Guiding, Waiting, Talking, Idle }
        private Phase _phase = Phase.Idle;
        private bool _introPending;
        private Region? _clearedPending;
        private Vector3 _home;
        private float _bobPhase;
        private bool _subscribedToLines;

        private static bool DialogueOpen => DialogueManager.Instance != null && DialogueManager.Instance.IsOpen;
        private bool HasPendingTalk => _introPending || _clearedPending.HasValue;

        public InteractionIcon Icon => InteractionIcon.Chat;

        private void Awake()
        {
            if (_animator == null) _animator = GetComponentInChildren<Animator>();
        }

        private void OnDestroy()
        {
            TeleportArchGate.EntryHeld = false;
            UnsubscribeLines();
        }

        private IEnumerator Start()
        {
            // The save's region progress is restored during the first frame; read it after that.
            TeleportArchGate.EntryHeld = true;
            yield return null;

            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            _introPending = save == null || !save.tutorialFlags.Contains(IntroFlag);
            _clearedPending = PendingClearedRegion(save);
            TeleportArchGate.EntryHeld = HasPendingTalk;

            if (!_introPending)
            {
                PlaceAt(_archSpot);
                ActivateDugong(_dugongStartSpot);
                _phase = HasPendingTalk ? Phase.Waiting : Phase.Idle;
                yield break;
            }

            // First visit: no dugong yet; she waits in front of the diver.
            PlaceAt(_greetSpot);
            _phase = Phase.Greeting;
            yield return new WaitForSeconds(_greetDelay);
            while (DialogueManager.Instance == null || DialogueOpen) yield return null;
            DialogueManager.Instance.StartDialogue(_greetLines, () => _phase = Phase.Guiding);
        }

        /// <summary>The region whose "restored" talk hasn't been heard yet (the latest one only).</summary>
        private static Region? PendingClearedRegion(SaveData save)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || save == null) return null;
            if (gm.IsRegionAccessible(Region.Mindanao) && !save.tutorialFlags.Contains(ClearedFlag(Region.Visayas))) return Region.Visayas;
            if (gm.IsRegionAccessible(Region.Visayas) && !save.tutorialFlags.Contains(ClearedFlag(Region.Luzon))) return Region.Luzon;
            return null;
        }

        private void PlaceAt(Transform spot)
        {
            if (spot == null) { _home = transform.position; return; }
            transform.SetPositionAndRotation(spot.position, Quaternion.Euler(0f, spot.eulerAngles.y, 0f));
            _home = spot.position;
        }

        private void ActivateDugong(Transform spot)
        {
            if (_dugong == null) return;
            if (spot != null) _dugong.transform.SetPositionAndRotation(spot.position, Quaternion.Euler(0f, spot.eulerAngles.y, 0f));
            _dugong.gameObject.SetActive(true);
        }

        // ─────────────────────────────────────────────
        // Motion
        // ─────────────────────────────────────────────

        private void Update()
        {
            Transform diver = PlayerController.Instance != null ? PlayerController.Instance.transform : null;

            if (_phase == Phase.Guiding)
            {
                TickGuiding(diver);
                return;
            }

            SetSwimming(false);
            _bobPhase += Time.deltaTime;
            transform.position = _home + Vector3.up * (Mathf.Sin(_bobPhase * 1.3f) * _bob);
            if (diver != null) TurnTowards(diver.position - transform.position);

            if (_phase == Phase.Waiting && diver != null && !DialogueOpen &&
                (diver.position - transform.position).sqrMagnitude <= _talkWithin * _talkWithin)
            {
                StartCoroutine(TalkAtArches());
            }
        }

        private void TickGuiding(Transform diver)
        {
            Vector3 target = _archSpot != null ? _archSpot.position : transform.position;
            Vector3 toTarget = target - transform.position;

            // Leading the way: if the diver has fallen behind, stop and look back for them.
            bool diverBehind = diver != null && (diver.position - transform.position).sqrMagnitude > _waitForDiverBeyond * _waitForDiverBeyond;
            if (diverBehind && toTarget.magnitude > 1f)
            {
                SetSwimming(false);
                TurnTowards(diver.position - transform.position);
                return;
            }

            if (toTarget.magnitude <= 0.05f)
            {
                _home = target;
                _bobPhase = 0f;
                _phase = Phase.Waiting;
                return;
            }

            SetSwimming(true);
            float slow = Mathf.Clamp01(toTarget.magnitude / 1.5f);   // eases into her place
            transform.position = Vector3.MoveTowards(transform.position, target, _swimSpeed * Mathf.Max(0.25f, slow) * Time.deltaTime);
            TurnTowards(toTarget);
        }

        private void TurnTowards(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            Quaternion want = Quaternion.LookRotation(direction.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-_turnSpeed * Time.deltaTime));
        }

        private void SetSwimming(bool swimming)
        {
            if (_animator != null && _animator.runtimeAnimatorController != null) _animator.SetBool(SwimmingHash, swimming);
        }

        // ─────────────────────────────────────────────
        // Talks at the arches
        // ─────────────────────────────────────────────

        private IEnumerator TalkAtArches()
        {
            _phase = Phase.Talking;
            PlayerController pc = PlayerController.Instance;
            bool frame = pc != null && _talkPoint != null && _talkCamera != null && CameraController.Instance != null;
            if (frame)
            {
                pc.SetMovementEnabled(false);   // the dialogue re-enables both when it ends
                InputManager.Instance?.SetInputEnabled(false);
                // their body boxes, measured before anyone is moved (a box lags a frame behind a move)
                Bounds diverBody = CinemaShots.Relative(pc.transform), sirenaBody = CinemaShots.Relative(transform);
                yield return ScreenFader.Instance.FadeOut(_fadeSeconds);

                Transform t = pc.transform;
                var cc = t.GetComponent<CharacterController>();
                bool ccOn = cc != null && cc.enabled;
                if (ccOn) cc.enabled = false;
                t.SetPositionAndRotation(_talkPoint.position, Quaternion.Euler(0f, _talkPoint.eulerAngles.y, 0f));
                if (ccOn) cc.enabled = true;
                pc.SyncFacingToTransform();

                transform.position = _home;
                transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(_talkPoint.position - _home, Vector3.up));
                if (!_introPending && _dugong != null && _dugong.isActiveAndEnabled) _dugong.HoldAt(_dugongTalkSpot);
                if (_introPending) CameraController.Instance.SetShot(_talkCamera, snap: true);   // the dugong's entrance is staged for this shot
                else
                {
                    // later visits: a medium two-shot, the diver set beside her, the two facing each other, with the
                    // camera on the fixed shot's side (placed by hand where nothing stands in the way)
                    Vector3 arches = _home + CinemaShots.Flat(_home - _talkCamera.position) * 20f;
                    CinemaShots.Stage(_home, arches, _talkGap, _diverLift, true, out Vector3 at, out Quaternion diverFacing, out Quaternion sirenaFacing);
                    if (ccOn) cc.enabled = false;
                    t.position = at;
                    if (ccOn) cc.enabled = true;
                    CinemaShots.TurnPlayer(diverFacing);
                    transform.rotation = sirenaFacing;
                    _cinema ??= new CinemaShots(null);
                    _cinema.ClearTwoShot(CinemaShots.At(t, diverBody), CinemaShots.At(transform, sirenaBody), arches, _talkLens, 1.8f, 2f, t, transform);
                }
            }

            StartNextTalk();
            if (frame) yield return ScreenFader.Instance.FadeIn(_fadeSeconds);
        }

        /// <summary>Plays the next waiting talk (the introduction first), or lets the shot go.</summary>
        private void StartNextTalk()
        {
            if (_introPending)
            {
                SubscribeLines();
                DialogueManager.Instance.StartDialogue(_dugongIntroLines, () =>
                {
                    UnsubscribeLines();
                    ShowDugong();   // in case the line was skipped past
                    _introPending = false;
                    AddFlag(IntroFlag);
                    StartNextTalk();
                });
                return;
            }
            if (_clearedPending.HasValue)
            {
                Region region = _clearedPending.Value;
                List<DialogueLine> lines = region == Region.Visayas ? _visayasClearedLines : _luzonClearedLines;
                DialogueManager.Instance.StartDialogue(lines, () =>
                {
                    _clearedPending = null;
                    AddFlag(ClearedFlag(region));
                    if (region == Region.Visayas) AddFlag(ClearedFlag(Region.Luzon));   // an older save skipped it
                    StartNextTalk();
                });
                return;
            }

            SaveManager.Instance?.AutoSave();
            StartCoroutine(ReleaseShot());
        }

        private IEnumerator ReleaseShot()
        {
            bool fixedShot = CameraController.Instance != null && _talkCamera != null && CameraController.Instance.Shot == _talkCamera;
            bool framed = fixedShot || (_cinema != null && _cinema.Active);
            if (framed) yield return ScreenFader.Instance.FadeOut(_fadeSeconds);
            if (fixedShot) CameraController.Instance.ClearShot(snap: true);
            else if (framed) _cinema.End();
            if (_dugong != null && _dugong.isActiveAndEnabled) _dugong.ReleaseHold();   // from here it follows the diver
            TeleportArchGate.EntryHeld = false;
            _phase = Phase.Idle;
            if (framed) yield return ScreenFader.Instance.FadeIn(_fadeSeconds);
        }

        private void SubscribeLines()
        {
            if (_subscribedToLines || DialogueManager.Instance == null) return;
            DialogueManager.Instance.LineStarted += OnLineStarted;
            _subscribedToLines = true;
        }

        private void UnsubscribeLines()
        {
            if (!_subscribedToLines) return;
            if (DialogueManager.Instance != null) DialogueManager.Instance.LineStarted -= OnLineStarted;
            _subscribedToLines = false;
        }

        private void OnLineStarted(int index)
        {
            if (index == _dugongAppearsOnLine) ShowDugong();
        }

        /// <summary>
        /// The dugong answers her call: it swims in from behind the diver (out of the shot, behind the
        /// camera), spirals in and circles the diver twice, then settles into its place at the diver's side
        /// (<see cref="_dugongTalkSpot"/>), where it stays for the rest of the talk.
        /// </summary>
        private void ShowDugong()
        {
            if (_dugong == null || _dugong.isActiveAndEnabled) return;
            Transform settle = _dugongTalkSpot != null ? _dugongTalkSpot : _dugongIntroSpot;
            Transform diver = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
            if (diver == null || settle == null)
            {
                ActivateDugong(_dugongIntroSpot);
                _dugong.HoldAt(_dugongIntroSpot);
                return;
            }
            Vector3 back = -Vector3.ProjectOnPlane(diver.forward, Vector3.up).normalized;
            // Circle a point nudged away from Sirena, so it passes round her without brushing her.
            Vector3 away = Vector3.ProjectOnPlane(diver.position - transform.position, Vector3.up).normalized;
            Vector3 centre = diver.position + away * 0.6f + Vector3.up * (settle.position.y - diver.position.y);
            // From behind, a little to the side it turns towards, so its spiral swings away from the camera.
            Vector3 from = diver.position + Quaternion.Euler(0f, -25f, 0f) * back * _dugongFromBehind + Vector3.up * 1.5f;
            ActivateDugong(null);
            _dugong.transform.SetPositionAndRotation(from, Quaternion.LookRotation(Vector3.ProjectOnPlane(centre - from, Vector3.up)));
            _dugong.SwimInAround(from, centre, settle, _dugongLaps, _dugongCircleRadius, _dugongSwimSpeed);
        }

        private static void AddFlag(string flag)
        {
            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null && !save.tutorialFlags.Contains(flag)) save.tutorialFlags.Add(flag);
        }

        // ─────────────────────────────────────────────
        // Talking to her (Talk button)
        // ─────────────────────────────────────────────

        public void Interact()
        {
            if (DialogueOpen) return;
            if (_phase == Phase.Waiting) StartCoroutine(TalkAtArches());
            else if (_phase == Phase.Idle && _idleLines.Count > 0) DialogueManager.Instance?.StartDialogue(_idleLines);
        }

        public string GetInteractionPrompt()
        {
            if (DialogueOpen) return "";
            if (_phase == Phase.Waiting) return "Talk";
            if (_phase == Phase.Idle && _idleLines.Count > 0) return "Talk";
            return "";
        }

#if UNITY_EDITOR
        public void EditorSetup(Animator animator, Transform greetSpot, Transform archSpot, Transform dugongIntroSpot,
                                Transform dugongTalkSpot, Transform dugongStartSpot, Transform talkPoint,
                                Transform talkCamera, DugongCompanion dugong)
        {
            _animator = animator;
            _greetSpot = greetSpot;
            _archSpot = archSpot;
            _dugongIntroSpot = dugongIntroSpot;
            _dugongTalkSpot = dugongTalkSpot;
            _dugongStartSpot = dugongStartSpot;
            _talkPoint = talkPoint;
            _talkCamera = talkCamera;
            _dugong = dugong;
        }

        /// <summary>Editor builder: fills the scripts (only when empty, so hand edits are kept).</summary>
        public void EditorFillIfEmpty(List<DialogueLine> greet, List<DialogueLine> dugongIntro, int dugongAppearsOnLine,
                                      List<DialogueLine> luzonCleared, List<DialogueLine> visayasCleared, List<DialogueLine> idle)
        {
            if (_greetLines.Count == 0) _greetLines = greet;
            if (_dugongIntroLines.Count == 0) { _dugongIntroLines = dugongIntro; _dugongAppearsOnLine = dugongAppearsOnLine; }
            if (_luzonClearedLines.Count == 0) _luzonClearedLines = luzonCleared;
            if (_visayasClearedLines.Count == 0) _visayasClearedLines = visayasCleared;
            if (_idleLines.Count == 0) _idleLines = idle;
        }
#endif
    }
}
