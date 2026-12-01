using UnityEngine;
using Lalim.Core;
using Lalim.Mechanics.Branch;

namespace Lalim.Mechanics
{
    /// <summary>
    /// The Waterline's way out (the user's portal, teleport_2.blend → Waterline_Portal.fbx, a baked 716-frame
    /// animation sampled here by hand on a legacy Animation):
    ///  - Dormant: its stones lie scattered on the sand (frame 1), and it can't be used.
    ///  - <see cref="Open"/> (called by BranchSceneDirector once the mutya is in her hands): the stones rise and
    ///    close into the ring, and the swirl opens (frames <see cref="_riseFrom"/> to <see cref="_formedAt"/>).
    ///  - Open: the ring holds still and the swirl turns, a seamless loop (the formed pose, with the swirl spun
    ///    in code at the clip's own speed), until she swims through the disc (the gate trigger).
    ///  - Then the director loads Maguayan (<see cref="BranchSceneDirector.Leave"/>).
    /// </summary>
    public class WaterlinePortal : MonoBehaviour
    {
        private enum State { Dormant, Rising, Open, Used }

        [SerializeField] private Animation _animation;
        [SerializeField] private string _clip;
        [Tooltip("Frames per second the animation was made at.")]
        [SerializeField] private float _fps = 30f;
        [Tooltip("The stones scattered on the sand.")]
        [SerializeField] private float _restFrame = 1f;
        [Tooltip("The first frame the stones move.")]
        [SerializeField] private float _riseFrom = 184f;
        [Tooltip("The first frame the ring holds still with the swirl fully open.")]
        [SerializeField] private float _formedAt = 500f;
        [Tooltip("How much faster than made the rise plays.")]
        [SerializeField, Min(0.1f)] private float _riseSpeed = 1.5f;

        [Header("Swirl")]
        [SerializeField] private Transform _swirl;
        [Tooltip("The disc's facing, in this object's space (what the swirl turns round).")]
        [SerializeField] private Vector3 _swirlAxis = Vector3.forward;
        [Tooltip("Degrees a second (the clip's own swirl turns about 206).")]
        [SerializeField] private float _spinSpeed = -206f;

        [Header("Way through")]
        [Tooltip("A trigger across the disc: swimming into it while open takes her to Maguayan.")]
        [SerializeField] private Collider _gate;
        [SerializeField] private BranchSceneDirector _director;

        private State _state = State.Dormant;
        private float _frame;
        private float _spin;
        private AnimationState _anim;
        private Renderer _swirlRenderer;

        public bool IsOpen => _state == State.Open;

        private void Awake()
        {
            if (_animation != null && !string.IsNullOrEmpty(_clip))
            {
                _anim = _animation[_clip];
                if (_anim != null) { _anim.enabled = true; _anim.weight = 1f; _anim.speed = 0f; }
                _animation.playAutomatically = false;
            }
            if (_director == null) _director = FindFirstObjectByType<BranchSceneDirector>();
            if (_swirl != null) _swirlRenderer = _swirl.GetComponent<Renderer>();
            if (_gate != null) { _gate.isTrigger = true; _gate.enabled = false; }
            _frame = _restFrame;
            Sample(_frame);
        }

        /// <summary>The stones rise into the ring and the swirl opens; then it waits for her.</summary>
        public void Open()
        {
            if (_state != State.Dormant) return;
            _state = State.Rising;
            _frame = _riseFrom;
            Sfx.PlayAt(SfxCue.Teleport, transform.position);
        }

        private void Update()
        {
            switch (_state)
            {
                case State.Rising:
                    _frame += Time.deltaTime * _fps * _riseSpeed;
                    if (_frame >= _formedAt)
                    {
                        _frame = _formedAt;
                        _state = State.Open;
                        if (_gate != null) _gate.enabled = true;
                    }
                    break;
                case State.Open:
                case State.Used:
                    _spin = Mathf.Repeat(_spin + _spinSpeed * Time.deltaTime, 360f);
                    break;
            }
            Sample(_frame);
        }

        private void LateUpdate()
        {
            // the formed pose holds; only the swirl turns, at the clip's own speed (no seam, however long she waits)
            if ((_state == State.Open || _state == State.Used) && _swirl != null)
            {
                Vector3 axis = transform.TransformDirection(_swirlAxis.normalized);
                Vector3 centre = _swirlRenderer != null ? _swirlRenderer.bounds.center : _swirl.position;
                _swirl.RotateAround(centre, axis, _spin);   // round the disc's own centre
            }
        }

        private void Sample(float frame)
        {
            if (_anim == null) return;
            _anim.time = (frame - 1f) / _fps;
            _animation.Sample();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_state != State.Open) return;
            if (!other.CompareTag(GameConstants.Tags.PLAYER) && other.GetComponentInParent<PlayerController>() == null) return;
            _state = State.Used;
            if (_gate != null) _gate.enabled = false;
            Sfx.PlayAt(SfxCue.Teleport, other.transform.position);
            if (_director != null) _director.Leave();
            else Debug.LogWarning("[WaterlinePortal] No BranchSceneDirector to leave through.");
        }

#if UNITY_EDITOR
        public void EditorSetup(Animation animation, string clip, Transform swirl, Vector3 swirlAxis, Collider gate, float riseFrom, float formedAt)
        {
            _animation = animation;
            _clip = clip;
            _swirl = swirl;
            _swirlAxis = swirlAxis;
            _gate = gate;
            _riseFrom = riseFrom;
            _formedAt = formedAt;
        }
#endif
    }
}
