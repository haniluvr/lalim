using UnityEngine;

namespace Lalim.Mechanics
{
    /// <summary>
    /// A resident of the Realm of Maguayan going about their day along a fixed route (a closed loop of
    /// points, baked in the editor so it keeps clear of the bridges, houses and rocks): up and down one
    /// bridge, out to a house and in through its door, to the temple and back. At a <see cref="Stop.Pause"/>
    /// point they slow down and tread water for a while; at a <see cref="Stop.Enter"/> point (a house
    /// door) they go inside, out of sight, and come out again later; at an <see cref="Stop.Observe"/> point
    /// (inside the temple) they float for a while watching the Heart of the Sea, then go back.
    ///
    /// Companions swim with them in formation (a pair side by side, a small group in a loose cluster),
    /// each easing after their own place with their own bob, so they read as people swimming together.
    /// Put it on the leader's root (a resident prefab whose child is the model facing +Z); companions are
    /// other resident roots. Any <see cref="WanderingMarineAnimal"/> on them is switched off.
    /// </summary>
    public class ResidentSwimmer : MonoBehaviour
    {
        public enum Stop { Pass = 0, Pause = 1, Enter = 2, Observe = 3 }

        [SerializeField] private Vector3[] _points = new Vector3[0];
        [SerializeField] private Stop[] _stops = new Stop[0];
        [SerializeField, Min(0.2f)] private float _speed = 1.8f;
        [SerializeField] private Vector2 _pauseSeconds = new Vector2(3f, 8f);
        [SerializeField] private Vector2 _insideSeconds = new Vector2(12f, 25f);
        [Tooltip("How long they float and watch at an Observe point (inside the temple).")]
        [SerializeField] private Vector2 _observeSeconds = new Vector2(8f, 15f);
        [Tooltip("What they watch at an Observe point (the Heart of the Sea).")]
        [SerializeField] private Vector3 _lookAt;
        [Tooltip("Narrow places (the temple doorway): companions fall in behind the leader in single file.")]
        [SerializeField] private Bounds[] _singleFile = new Bounds[0];
        [Tooltip("Companions swimming with this resident, and their places beside them (x right, z ahead).")]
        [SerializeField] private Transform[] _companions = new Transform[0];
        [SerializeField] private Vector3[] _offsets = new Vector3[0];
        [SerializeField, Min(0f)] private float _bob = 0.12f;
        [SerializeField, Min(0f)] private float _wiggle = 4f;

        private class Body
        {
            public Transform Root, Model;
            public Vector3 ModelHome, Velocity;
            public Animator Animator;
            public Renderer[] Renderers;
            public float Phase;
        }

        private Body _self;
        private Body[] _others;
        private int _next;
        private float _wait;
        private bool _inside, _observing;
        private float _file;   // 0 side by side, 1 single file
        private Vector3 _velocity;

        private void Awake()
        {
            _self = MakeBody(transform);
            _others = new Body[_companions.Length];
            for (int i = 0; i < _companions.Length; i++) if (_companions[i] != null) _others[i] = MakeBody(_companions[i]);
        }

        private static Body MakeBody(Transform root)
        {
            foreach (WanderingMarineAnimal w in root.GetComponents<WanderingMarineAnimal>()) w.enabled = false;
            Transform model = root.childCount > 0 ? root.GetChild(0) : null;
            return new Body
            {
                Root = root,
                Model = model,
                ModelHome = model != null ? model.localPosition : Vector3.zero,
                Animator = root.GetComponentInChildren<Animator>(),
                Renderers = root.GetComponentsInChildren<Renderer>(true),
                Phase = Random.Range(0f, 10f),
            };
        }

        private void Start()
        {
            if (_points.Length < 2) { enabled = false; return; }
            // Start at the route point nearest to where the resident was placed.
            int best = 0;
            for (int i = 1; i < _points.Length; i++)
                if ((_points[i] - transform.position).sqrMagnitude < (_points[best] - transform.position).sqrMagnitude) best = i;
            transform.position = _points[best];
            _next = (best + 1) % _points.Length;
            Vector3 ahead = _points[_next] - transform.position; ahead.y = 0f;
            if (ahead.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(ahead);
            for (int i = 0; i < _others.Length; i++)
                if (_others[i] != null) _others[i].Root.SetPositionAndRotation(PlaceOf(i), transform.rotation);
        }

        private Stop StopAt(int i) => i < _stops.Length ? _stops[i] : Stop.Pass;

        private Vector3 PlaceOf(int i)
        {
            Vector3 side = i < _offsets.Length ? _offsets[i] : Vector3.right * (1.2f * (i + 1));
            Vector3 behind = new Vector3(0f, side.y, -1.8f * (i + 1));   // single file, through narrow places
            return transform.position + transform.rotation * Vector3.Lerp(side, behind, Mathf.SmoothStep(0f, 1f, _file));
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_wait > 0f)
            {
                _wait -= dt;
                _velocity = Vector3.MoveTowards(_velocity, Vector3.zero, _speed * 1.5f * dt);
                transform.position += _velocity * dt;
                if (_wait <= 0f && _inside) SetInside(false);
                if (_wait <= 0f) _observing = false;
            }
            else
            {
                Vector3 target = _points[_next];
                Vector3 to = target - transform.position;
                float dist = to.magnitude;
                Stop stop = StopAt(_next);
                bool arrives = stop != Stop.Pass;
                // Pass points are rounded off (the next one is taken a little early); stops are arrived at.
                if (dist < (arrives ? 0.25f : 1.6f))
                {
                    if (stop == Stop.Pause) _wait = Random.Range(_pauseSeconds.x, _pauseSeconds.y);
                    else if (stop == Stop.Enter) { _wait = Random.Range(_insideSeconds.x, _insideSeconds.y); SetInside(true); }
                    else if (stop == Stop.Observe) { _wait = Random.Range(_observeSeconds.x, _observeSeconds.y); _observing = true; }
                    _next = (_next + 1) % _points.Length;
                }
                else
                {
                    float speed = _speed * (arrives ? Mathf.Clamp(dist / 2.5f, 0.25f, 1f) : 1f);
                    _velocity = Vector3.Lerp(_velocity, to / dist * speed, 1f - Mathf.Exp(-2.2f * dt));
                    transform.position += _velocity * dt;
                }
            }

            // Watching: turn to what they came to see (the heart), level, instead of the way they swam.
            Vector3 heading = _observing ? (_lookAt - transform.position) * 0.05f : _velocity;
            Face(transform, heading, dt);
            Animate(_self, _velocity.magnitude, dt);

            bool narrow = false;
            foreach (Bounds b in _singleFile) if (b.Contains(transform.position)) { narrow = true; break; }
            _file = Mathf.MoveTowards(_file, narrow ? 1f : 0f, dt * 0.8f);

            for (int i = 0; i < _others.Length; i++)
            {
                Body b = _others[i];
                if (b == null) continue;
                Vector3 want = PlaceOf(i);
                Vector3 before = b.Root.position;
                b.Root.position = Vector3.Lerp(before, want, 1f - Mathf.Exp(-2.5f * dt));
                b.Velocity = (b.Root.position - before) / dt;
                Vector3 look = _observing ? (_lookAt - b.Root.position) * 0.05f : b.Velocity.sqrMagnitude > 0.04f ? b.Velocity : transform.forward * 0.3f;
                Face(b.Root, look, dt);
                Animate(b, b.Velocity.magnitude, dt);
            }
        }

        private void Face(Transform t, Vector3 velocity, float dt)
        {
            velocity.y *= 0.3f;
            if (velocity.sqrMagnitude < 0.01f) return;
            Quaternion want = Quaternion.LookRotation(velocity.normalized);
            t.rotation = Quaternion.Slerp(t.rotation, want, 1f - Mathf.Exp(-2.5f * dt));
        }

        private void Animate(Body b, float speed, float dt)
        {
            float now = Time.time + b.Phase;
            if (b.Model != null)
            {
                b.Model.localPosition = b.ModelHome + Vector3.up * (Mathf.Sin(now * 1.1f) * _bob);
                b.Model.localRotation = Quaternion.Euler(0f, Mathf.Sin(now * 1.7f) * _wiggle, 0f);
            }
            if (b.Animator != null) b.Animator.speed = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(speed / Mathf.Max(0.1f, _speed)));
        }

        private void SetInside(bool inside)
        {
            _inside = inside;
            Show(_self, !inside);
            foreach (Body b in _others) if (b != null) Show(b, !inside);
        }

        private static void Show(Body b, bool on)
        {
            foreach (Renderer r in b.Renderers) if (r != null) r.enabled = on;
        }

#if UNITY_EDITOR
        public Vector3[] Points => _points;
        public Stop[] Stops => _stops;

        public void EditorSetup(Vector3[] points, Stop[] stops, float speed, Transform[] companions, Vector3[] offsets,
                                Vector3 lookAt, Bounds[] singleFile)
        {
            _lookAt = lookAt;
            _singleFile = singleFile;
            _points = points;
            _stops = stops;
            _speed = speed;
            _companions = companions;
            _offsets = offsets;
        }

        private void OnDrawGizmosSelected()
        {
            if (_points == null) return;
            for (int i = 0; i < _points.Length; i++)
            {
                Gizmos.color = StopAt(i) == Stop.Enter ? Color.red : StopAt(i) == Stop.Pause ? Color.yellow : StopAt(i) == Stop.Observe ? Color.magenta : Color.cyan;
                Gizmos.DrawSphere(_points[i], 0.3f);
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(_points[i], _points[(i + 1) % _points.Length]);
            }
        }
#endif
    }
}
