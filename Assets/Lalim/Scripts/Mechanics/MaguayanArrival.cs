using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Lalim.Core;
using Lalim.Mechanics.Branch;
using Lalim.UI;

namespace Lalim.Mechanics
{
    /// <summary>
    /// The Maguayan scene's first visit, straight after the tutorial:
    ///  1. The Sirena waits in front of the diver at the edge of the Realm and tells her what this place is
    ///     (<see cref="Quest.SirenaDialogueScripts.Arrival"/>): the narration on a wide shot down the avenue to
    ///     the temple, the rest a two-shot. Each shot holds a few seconds at least (<see cref="LineDirector"/>).
    ///  2. She swims ahead down the avenue and into the temple along <see cref="_path"/>, keeping pace
    ///     with the diver: a little ahead while they follow, easing off as they drop back, and only
    ///     stopping to look back when they are far behind (stopped, or gone the other way).
    ///  3. When the diver reaches her inside, the temple talk plays: the temple, the pact and the quest
    ///     (<see cref="Quest.SirenaDialogueScripts.TempleTalk"/>), where she names the Heart of the Sea: Laot. It is
    ///     filmed: the narration's lines and her naming it on the Heart (<see cref="Mutya.TempleShots.Heart"/>), the rest as a medium two-shot of the two of them
    ///     side by side with the Heart behind them (the diver is set beside her while the camera is on the Heart).
    ///  4. She stays in the temple; the Talk button gives her idle line. The way on to the arches
    ///     (TeleportScene) is the vortex in the temple's central bowl (<see cref="MaguayanPortal"/>).
    ///
    /// After each island group she is back in the temple; while a <i>mutya</i> is waiting to be offered,
    /// Talk tells the player which bowl it belongs in (<see cref="Mutya.MutyaDialogueScripts.Waiting"/>).
    ///
    /// Later visits (<see cref="ArrivalFlag"/> in the save) start her in the temple. The scene also holds the
    /// branch scenes: when a branch is waiting, she stays out of the way.
    /// Put it on the Sirena root (the model's forward is +Z).
    /// </summary>
    public class MaguayanArrival : MonoBehaviour, IInteractable, IInteractionIcon
    {
        public const string ArrivalFlag = "maguayan_arrival";

        [SerializeField] private Animator _animator;
        [Header("Places")]
        [Tooltip("Where she waits, a little in front of where the diver arrives.")]
        [SerializeField] private Transform _greetSpot;
        [Tooltip("The way she swims to the temple, in order (down the avenue, through the door, round the column).")]
        [SerializeField] private Transform[] _path = new Transform[0];
        [Tooltip("Where she waits inside the temple, facing the door.")]
        [SerializeField] private Transform _templeSpot;

        [Header("Dialogue")]
        [SerializeField] private List<DialogueLine> _arrivalLines = new List<DialogueLine>();
        [SerializeField] private List<DialogueLine> _templeLines = new List<DialogueLine>();
        [SerializeField] private List<DialogueLine> _idleLines = new List<DialogueLine>();

        [Header("Motion")]
        [SerializeField, Min(0f)] private float _greetDelay = 1.5f;
        [SerializeField, Min(0.5f)] private float _swimSpeed = 5.5f;   // a little faster than the diver (5)
        [Tooltip("While leading the way she keeps full speed while the diver is this close.")]
        [SerializeField, Min(2f)] private float _leadGap = 8f;
        [Tooltip("...slows down as the diver drops further back, and stops to look back from this far.")]
        [SerializeField, Min(4f)] private float _stopGap = 24f;
        [Tooltip("How quickly she speeds up and slows down (m/s per second).")]
        [SerializeField, Min(0.5f)] private float _acceleration = 4f;
        [Tooltip("The temple talk starts when the diver is this close to her.")]
        [SerializeField, Min(1f)] private float _talkWithin = 4.5f;
        [SerializeField, Min(0f)] private float _bob = 0.08f;
        [SerializeField, Min(0.1f)] private float _turnSpeed = 3f;

        [Header("Temple talk shots (lenses in mm, full frame)")]
        [Tooltip("Wider than outside: an arch stands close behind the camera.")]
        [SerializeField, Range(18f, 135f)] private float _talkLens = 35f;
        [Tooltip("Wide and close, so the camera stands between the Heart and the two talking in front of it.")]
        [SerializeField, Range(18f, 135f)] private float _heartLens = 28f;
        [Tooltip("A soft light from the camera on their faces (the Heart lights them from behind).")]
        [SerializeField, Min(0f)] private float _talkFill = 4f;
        [Tooltip("The wide shot of the city on the arrival talk's narration.")]
        [SerializeField, Range(14f, 135f)] private float _cityLens = 24f;
        [Tooltip("Seconds a shot holds at least before the next cut (the Heart stays a moment once she talks again).")]
        [SerializeField, Min(0.5f)] private float _shotHold = 4f;
        [Tooltip("Metres between the diver and the Sirena while they talk.")]
        [SerializeField, Min(0.5f)] private float _talkGap = 1.7f;
        [Tooltip("How much higher than the Sirena the diver floats (she is twice the diver's height).")]
        [SerializeField] private float _diverLift = 0.6f;
        [Tooltip("Metres of the pair the two-shot frames, from the top (a medium shot).")]
        [SerializeField, Min(0.5f)] private float _talkHeight = 1.8f;

        private static readonly int SwimmingHash = Animator.StringToHash("Swimming");

        private enum Phase { Greeting, Guiding, Waiting, Talking, Idle }
        private Phase _phase = Phase.Idle;
        private int _next;
        private Vector3 _home;
        private float _bobPhase;
        private float _speed;
        private CinemaShots _shots;
        private Bounds _sirenaBody, _diverBody;
        private bool _staged, _arrivalStaged;
        private int _heartShots;

        private static bool DialogueOpen => DialogueManager.Instance != null && DialogueManager.Instance.IsOpen;
        public InteractionIcon Icon => InteractionIcon.Chat;

        private void Awake()
        {
            if (_animator == null) _animator = GetComponentInChildren<Animator>();
            _home = transform.position;
        }

        private IEnumerator Start()
        {
            yield return null;   // the save is restored during the first frame
            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (BranchChoices.Requested.HasValue || BranchChoices.Pending(save).HasValue)
            {
                gameObject.SetActive(false);   // a branch scene is being held here
                yield break;
            }
            if (save != null && save.tutorialFlags.Contains(ArrivalFlag))
            {
                PlaceAt(_templeSpot);
                _phase = Phase.Idle;
                yield break;
            }

            PlaceAt(_greetSpot);
            _phase = Phase.Greeting;
            yield return new WaitForSeconds(_greetDelay);
            while (DialogueManager.Instance == null || DialogueOpen) yield return null;
            StartArrivalTalk();
        }

        private void PlaceAt(Transform spot)
        {
            if (spot == null) { _home = transform.position; return; }
            transform.SetPositionAndRotation(spot.position, Quaternion.Euler(0f, spot.eulerAngles.y, 0f));
            _home = spot.position;
        }

        // ─────────────────────────────────────────────
        // Motion
        // ─────────────────────────────────────────────

        private void Update()
        {
            Transform diver = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
            if (_phase == Phase.Guiding) { TickGuiding(diver); return; }

            SetSwimming(false);
            _bobPhase += Time.deltaTime;
            transform.position = _home + Vector3.up * (Mathf.Sin(_bobPhase * 1.3f) * _bob);
            if (diver != null) TurnTowards(diver.position - transform.position);

            if (_phase == Phase.Waiting && diver != null && !DialogueOpen &&
                (diver.position - transform.position).sqrMagnitude <= _talkWithin * _talkWithin)
            {
                StartTempleTalk();
            }
        }

        private Vector3 CurrentTarget()
        {
            if (_path != null && _next < _path.Length && _path[_next] != null) return _path[_next].position;
            return _templeSpot != null ? _templeSpot.position : transform.position;
        }

        private bool OnLastLeg => _path == null || _next >= _path.Length;

        private void TickGuiding(Transform diver)
        {
            Vector3 target = CurrentTarget();
            Vector3 toTarget = target - transform.position;

            // Leading the way: full speed while the diver follows close, easing off as they drop back,
            // so while both swim she settles a little ahead instead of stopping and starting. She only
            // stops (and looks back) when the diver is far behind.
            float gap = diver != null ? Vector3.Distance(diver.position, transform.position) : 0f;
            float pace = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_leadGap, _stopGap, gap));
            _speed = Mathf.MoveTowards(_speed, _swimSpeed * pace, _acceleration * Time.deltaTime);
            if (_speed < 0.05f && pace <= 0.001f)
            {
                SetSwimming(false);
                TurnTowards(diver.position - transform.position);
                return;
            }

            if (toTarget.magnitude <= (OnLastLeg ? 0.05f : 0.6f))
            {
                if (!OnLastLeg) { _next++; return; }
                _home = target;
                _bobPhase = 0f;
                _phase = Phase.Waiting;
                return;
            }

            SetSwimming(true);
            float slow = OnLastLeg ? Mathf.Clamp01(toTarget.magnitude / 1.5f) : 1f;   // eases into her place
            transform.position = Vector3.MoveTowards(transform.position, target, Mathf.Max(_speed, 0.3f) * Mathf.Max(0.25f, slow) * Time.deltaTime);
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
        // The temple talk
        // ─────────────────────────────────────────────

        private void StartTempleTalk()
        {
            _phase = Phase.Talking;
            DialogueManager dm = DialogueManager.Instance;
            _shots ??= new CinemaShots(null);
            _staged = false;
            _sirenaBody = CinemaShots.Relative(transform);
            if (PlayerController.Instance != null) _diverBody = CinemaShots.Relative(PlayerController.Instance.transform);
            var lines = new LineDirector(this, _shots, TempleShotFor, PlayTempleShot) { MinHold = _shotHold };
            lines.Begin(dm);
            dm.StartDialogue(_templeLines, () =>
            {
                lines.End();
                SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
                if (save != null && !save.tutorialFlags.Contains(ArrivalFlag)) save.tutorialFlags.Add(ArrivalFlag);
                SaveManager.Instance?.AutoSave();
                _phase = Phase.Idle;
            });
        }

        /// <summary>The narration's lines, and the Sirena naming it, are on the Heart (Laot); the talk itself is a two-shot.</summary>
        private string TempleShotFor(int index)
        {
            if (index < 0 || index >= _templeLines.Count) return null;
            DialogueLine line = _templeLines[index];
            bool onHeart = line.isNarration || (line.text ?? "").StartsWith("Laot");
            return onHeart && Mutya.TempleShots.Backdrop.HasValue ? "heart" : "pair";
        }

        private IEnumerator PlayTempleShot(string kind)
        {
            Vector3 heart = Mutya.TempleShots.Backdrop ?? transform.position - transform.forward * 10f;
            // the diver is set beside her for the two-shot (behind the first cut, so it isn't seen)
            if (!_staged) { _staged = true; StageDiver(heart); }
            if (kind == "heart")
            {
                yield return Mutya.TempleShots.Heart(_shots, _heartLens, _heartShots++ % 2 == 0 ? 0f : 18f, 7f);
                yield break;
            }
            PlayerController player = PlayerController.Instance;
            if (player == null) yield break;
            _shots.TwoShot(CinemaShots.At(player.transform, _diverBody), CinemaShots.At(transform, _sirenaBody),
                           heart, _talkLens, _talkHeight, _talkFill);
        }

        // ─────────────────────────────────────────────
        // The arrival talk, at the edge of the Realm
        // ─────────────────────────────────────────────

        /// <summary>
        /// The arrival talk: the narration on a wide shot of the city (from behind and above the diver, down the
        /// avenue to the temple's dome, its windows mostly dark), the rest a two-shot of the two of them side by side with
    /// the avenue behind them (she is set beside the Sirena behind the first cut).
        /// </summary>
        private void StartArrivalTalk()
        {
            DialogueManager dm = DialogueManager.Instance;
            _shots ??= new CinemaShots(null);
            var lines = new LineDirector(this, _shots, i => i >= 0 && i < _arrivalLines.Count && _arrivalLines[i].isNarration ? "city" : "pair", PlayArrivalShot) { MinHold = _shotHold };
            lines.Begin(dm);
            dm.StartDialogue(_arrivalLines, () => { lines.End(); _next = 0; _phase = Phase.Guiding; });
        }

        private IEnumerator PlayArrivalShot(string kind)
        {
            PlayerController player = PlayerController.Instance;
            if (player == null) yield break;
            Vector3 temple = _templeSpot != null ? _templeSpot.position : transform.position + transform.forward * 60f;
            // she is set beside the Sirena behind the first cut: side by side, the avenue and the dome behind them
            if (!_arrivalStaged) { _arrivalStaged = true; _diverBody = CinemaShots.Relative(player.transform); _sirenaBody = CinemaShots.Relative(transform); StageDiver(temple); }   // measured before the move (a body's box lags a frame behind)
            if (kind == "pair")
            {
                _shots.TwoShot(CinemaShots.At(player.transform, _diverBody), CinemaShots.At(transform, _sirenaBody), temple, _talkLens, _talkHeight);
                yield break;
            }
            // behind and above her, looking down the avenue to the dome, drifting forward
            Vector3 diver = player.transform.position;
            Vector3 ahead = CinemaShots.Flat(temple - diver);
            Vector3 from = CinemaShots.Clear(diver, diver - ahead * 4.5f + Vector3.up * 3f);
            Vector3 look = diver + ahead * 40f + Vector3.up * 6f;
            yield return _shots.Move(from, from + ahead * 1.5f, look, look, _cityLens, 9f);
        }

        /// <summary>The diver beside her (side-on to the camera, the Heart behind them), the two facing each other.</summary>
        private void StageDiver(Vector3 heart)
        {
            PlayerController player = PlayerController.Instance;
            if (player == null) return;
            CinemaShots.Stage(_home, heart, _talkGap, _diverLift, true, out Vector3 at, out Quaternion diverFacing, out Quaternion sirenaFacing);
            player.SetPosition(at);
            CinemaShots.TurnPlayer(diverFacing);
            transform.rotation = sirenaFacing;
        }

        public void Interact()
        {
            if (DialogueOpen) return;
            if (_phase == Phase.Waiting) { StartTempleTalk(); return; }
            if (_phase != Phase.Idle || DialogueManager.Instance == null) return;
            Branch.BranchId? waiting = Mutya.MutyaOfferings.Waiting(SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null);
            if (waiting.HasValue) DialogueManager.Instance.StartDialogue(Mutya.MutyaDialogueScripts.Waiting(waiting.Value));
            else if (_idleLines.Count > 0) DialogueManager.Instance.StartDialogue(_idleLines);
        }

        public string GetInteractionPrompt()
        {
            if (DialogueOpen) return "";
            if (_phase == Phase.Waiting || _phase == Phase.Idle) return "Talk";
            return "";
        }

#if UNITY_EDITOR
        /// <summary>The temple talk's lines (Tools/editor: refreshed from the script after it changes).</summary>
        public void EditorSetTempleLines(List<DialogueLine> lines) => _templeLines = lines;

        /// <summary>Editor setup: the places and the three scripts.</summary>
        public void EditorSetup(Animator animator, Transform greetSpot, Transform[] path, Transform templeSpot,
                                List<DialogueLine> arrival, List<DialogueLine> temple, List<DialogueLine> idle)
        {
            _animator = animator;
            _greetSpot = greetSpot;
            _path = path;
            _templeSpot = templeSpot;
            _arrivalLines = arrival;
            _templeLines = temple;
            _idleLines = idle;
        }
#endif
    }
}
