using System.Collections;
using UnityEngine;
using Lalim.Mechanics;

namespace Lalim.Tutorial
{
    /// <summary>
    /// The Sirena in the tutorial: she swims to where the director sends her, then hovers there with
    /// a gentle bob, turned towards the player. Same model and animator as the teleport scene's
    /// Sirena (PF_Sirena, "Swimming" bool, model forward = +Z), without SirenaGuide's arch logic.
    ///
    /// Movement is eased so she never looks mechanical: she speeds up and slows down gradually,
    /// starts settling into her float pose a little before she stops (the animator crossfades
    /// Swim ⇄ Float over about a second), banks into turns and tilts with the way she swims, and
    /// while floating only turns to the player once they have moved well off to one side.
    /// </summary>
    public class TutorialSirena : MonoBehaviour
    {
        private static readonly int SwimmingHash = Animator.StringToHash("Swimming");

        [SerializeField] private Animator _animator;
        [SerializeField, Min(0.5f)] private float _swimSpeed = 5.5f;   // a little faster than the diver (5)
        [Tooltip("Seconds to reach full speed from a float.")]
        [SerializeField, Min(0.05f)] private float _accelerateSeconds = 0.8f;
        [Tooltip("She slows down over the last this-many metres.")]
        [SerializeField, Min(0.1f)] private float _slowDownDistance = 3.5f;
        [Tooltip("She starts blending into her float pose this far from where she stops.")]
        [SerializeField, Min(0f)] private float _settleDistance = 1.2f;
        [Tooltip("Seconds her heading takes to catch up while swimming / while floating.")]
        [SerializeField, Min(0.05f)] private float _swimTurnSeconds = 0.45f;
        [SerializeField, Min(0.05f)] private float _floatTurnSeconds = 0.9f;
        [Tooltip("Floating: she turns to the player only once they are more than this many degrees off her heading.")]
        [SerializeField, Range(0f, 90f)] private float _floatTurnThreshold = 25f;
        [Tooltip("Fastest she turns (degrees per second); a big turn becomes a curve, not a spin.")]
        [SerializeField, Min(10f)] private float _maxTurnRate = 100f;
        [Tooltip("Swimming: most she banks into a turn and tilts up or down (degrees).")]
        [SerializeField, Range(0f, 45f)] private float _maxBank = 18f;
        [SerializeField, Range(0f, 45f)] private float _maxTilt = 20f;
        [Tooltip("Seconds for bank and tilt to follow (and to ease back upright when she floats).")]
        [SerializeField, Min(0.05f)] private float _leanSeconds = 0.6f;
        [SerializeField, Min(0f)] private float _bob = 0.08f;
        [Tooltip("Where she stops when she comes to the player: metres in front, to the side, and up. Up is ignored: she always stops with her eyes level with the player's.")]
        [SerializeField] private Vector3 _besidePlayer = new Vector3(0.9f, 0.2f, 2.6f);
        [Tooltip("Her eyes above her pivot in her float pose (metres; measured on a two-shot: her head bone 1.70 up, her eyes 0.16 above it). " +
                 "Fixed, not measured live: right after she stops she's still blending out of her swim pose.")]
        [SerializeField] private float _eyeHeight = 1.86f;
        [Tooltip("While following: she catches up once the player is farther than this.")]
        [SerializeField, Min(2f)] private float _followDistance = 7f;

        private Vector3 _home;
        private Vector3 _target;
        private bool _swimming;
        private float _bobPhase;
        private float _speed, _speedVel;
        private float _yaw, _yawVel, _wantYaw;
        private bool _turningToPlayer;
        private bool _holdFacing;   // staged for a talk: keep the cheat toward the camera
        private float _bank, _bankVel, _tilt, _tiltVel;

        /// <summary>True once she has reached the last place she was sent.</summary>
        public bool Arrived => !_swimming;

        /// <summary>Between lessons she keeps near the player, catching up when they swim off.</summary>
        public bool Following { get; set; }

        private void Awake()
        {
            if (_animator == null) _animator = GetComponentInChildren<Animator>();
            _home = transform.position;
            _yaw = _wantYaw = transform.eulerAngles.y;
        }

        /// <summary>Starts swimming to <paramref name="point"/>; she hovers there once she arrives.</summary>
        public void SwimTo(Vector3 point)
        {
            _holdFacing = false;
            _target = point;
            _swimming = true;
            SetSwimming((point - transform.position).magnitude > _settleDistance);
        }

        /// <summary>Swims to <paramref name="point"/> and waits until she's there.</summary>
        public IEnumerator SwimToRoutine(Vector3 point)
        {
            SwimTo(point);
            while (_swimming) yield return null;
        }

        /// <summary>Comes to the player and stops a little in front of them, to one side.</summary>
        public IEnumerator Approach()
        {
            Transform player = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
            if (player == null) yield break;
            yield return SwimToRoutine(BesidePlayer(player));
        }

        /// <summary>Puts her at the player's side at once (resuming at a checkpoint), hovering and following.</summary>
        public void PlaceBesidePlayer()
        {
            Transform player = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
            if (player == null) return;
            transform.position = BesidePlayer(player);
            _home = transform.position;
            _swimming = false;
            _bobPhase = 0f;
            _speed = 0f;
            SetSwimming(false);
            Following = true;
        }

        private Vector3 BesidePlayer(Transform player)
        {
            Vector3 forward = Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 at = player.position + forward * _besidePlayer.z + right * _besidePlayer.x;
            at.y = EyeLevelY(player);
            return at;
        }

        /// <summary>
        /// For a talk (staged as Maguayan stages hers): puts her beside the player at once, a conversation's
        /// <paramref name="gap"/> off, her eyes level with the player's, the two facing each other and cheated toward a
        /// camera that looks past them at <paramref name="backdrop"/>. Done behind the first cut, so it isn't seen.
        /// She holds that facing (rather than turning square on) until she is sent somewhere again.
        /// </summary>
        public void StageBeside(Transform player, Vector3 backdrop, float gap)
        {
            float drop = EyeLevelY(player) - player.position.y;
            CinemaShots.Stage(player.position, backdrop, gap, drop, true, out Vector3 at, out Quaternion herFacing, out Quaternion playerFacing);
            transform.position = at;
            _home = at;
            _swimming = false;
            _speed = 0f;
            _bobPhase = 0f;
            SetSwimming(false);
            _yaw = _wantYaw = herFacing.eulerAngles.y;
            _turningToPlayer = false;
            _holdFacing = true;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            CinemaShots.TurnPlayer(playerFacing);
        }

        /// <summary>World height of the player's eyes (where a talk's camera stands to keep the two eye to eye on screen).</summary>
        public static float EyeY(Transform player) => PlayerEyeY(player);

        /// <summary>The height to put her pivot at so her eyes are level with the player's.</summary>
        private float EyeLevelY(Transform player) => PlayerEyeY(player) - _eyeHeight;

        /// <summary>
        /// World height of the player's eyes, upright: her average eye height over her float idle (her head bobs about
        /// ±0.1 m in it; measured on a two-shot 0.91 m over her pivot). Averaged, not sampled, so a talk staged at the top of a bob
        /// doesn't leave the two out of line.
        /// </summary>
        private static float PlayerEyeY(Transform player) => player.position.y + PlayerEyeHeight * Mathf.Max(0.5f, player.lossyScale.y);

        private const float PlayerEyeHeight = 0.91f;

        private void Update()
        {
            Transform player = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
            float dt = Time.deltaTime;

            if (_swimming)
            {
                Vector3 toTarget = _target - transform.position;
                float distance = toTarget.magnitude;
                if (distance <= 0.05f)
                {
                    _home = _target;
                    _bobPhase = 0f;
                    _swimming = false;
                    _speed = 0f;
                    SetSwimming(false);
                }
                else
                {
                    // Speeds up gradually, slows over the last few metres, and starts blending into
                    // her float pose just before she stops.
                    float wanted = _swimSpeed * Mathf.Clamp(distance / _slowDownDistance, 0.15f, 1f);
                    // Still turning to face the way? Swim slowly until she does, so she curves round.
                    Vector3 heading = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
                    Vector3 way = Vector3.ProjectOnPlane(toTarget, Vector3.up);
                    if (way.sqrMagnitude > 0.01f) wanted *= Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(Vector3.Dot(heading, way.normalized)));
                    _speed = Mathf.SmoothDamp(_speed, wanted, ref _speedVel, _accelerateSeconds * 0.5f);
                    transform.position = Vector3.MoveTowards(transform.position, _target, Mathf.Max(_speed, 0.2f) * dt);
                    if (distance <= _settleDistance) SetSwimming(false);

                    Vector3 flat = Vector3.ProjectOnPlane(toTarget, Vector3.up);
                    if (flat.sqrMagnitude > 0.01f) _wantYaw = Quaternion.LookRotation(flat).eulerAngles.y;
                    float climb = Mathf.Atan2(toTarget.y, Mathf.Max(0.01f, flat.magnitude)) * Mathf.Rad2Deg;
                    // Leaning only while really swimming; it eases out as she settles.
                    float lean = Mathf.Clamp01(_speed / _swimSpeed) * (distance > _settleDistance ? 1f : distance / _settleDistance);
                    Rotate(_swimTurnSeconds, -climb * lean, lean, dt);
                    return;
                }
            }

            if (Following && player != null && (player.position - _home).sqrMagnitude > _followDistance * _followDistance)
            {
                SwimTo(BesidePlayer(player));
                return;
            }

            _bobPhase += dt;
            transform.position = _home + Vector3.up * (Mathf.Sin(_bobPhase * 1.3f) * _bob);

            // Floating: turn to the player only once they're well off to one side, then all the way round.
            if (player != null && !_holdFacing)
            {
                Vector3 flat = Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up);
                if (flat.sqrMagnitude > 0.01f)
                {
                    float toPlayer = Quaternion.LookRotation(flat).eulerAngles.y;
                    float off = Mathf.Abs(Mathf.DeltaAngle(_yaw, toPlayer));
                    if (off > _floatTurnThreshold) _turningToPlayer = true;
                    if (_turningToPlayer) _wantYaw = toPlayer;
                    if (_turningToPlayer && off < 3f) _turningToPlayer = false;
                }
            }
            Rotate(_floatTurnSeconds, 0f, 0f, dt);
        }

        /// <summary>Eases heading towards <see cref="_wantYaw"/>, banking into the turn and tilting by <paramref name="pitch"/> (scaled by <paramref name="lean"/>).</summary>
        private void Rotate(float turnSeconds, float pitch, float lean, float dt)
        {
            if (dt <= 0f) return;
            float before = _yaw;
            _yaw = Mathf.SmoothDampAngle(_yaw, _wantYaw, ref _yawVel, turnSeconds, _maxTurnRate);
            float turnRate = Mathf.DeltaAngle(before, _yaw) / dt;   // degrees per second
            float wantBank = Mathf.Clamp(-turnRate * 0.25f, -_maxBank, _maxBank) * lean;
            float wantTilt = Mathf.Clamp(pitch, -_maxTilt, _maxTilt);
            _bank = Mathf.SmoothDamp(_bank, wantBank, ref _bankVel, _leanSeconds);
            _tilt = Mathf.SmoothDamp(_tilt, wantTilt, ref _tiltVel, _leanSeconds);
            transform.rotation = Quaternion.Euler(_tilt, _yaw, _bank);
        }

        private void SetSwimming(bool swimming)
        {
            if (_animator != null && _animator.runtimeAnimatorController != null) _animator.SetBool(SwimmingHash, swimming);
        }

#if UNITY_EDITOR
        public void EditorSetup(Animator animator) => _animator = animator;
#endif
    }
}
