using UnityEngine;
using Lalim.Mechanics;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// A drifting cloud of old river silt (Silt Wake, Level 3). It drifts slowly on its own and with
    /// any current it is in; a Surge dash through it shoves it a few metres, a Riptide wake much
    /// further. It hugs the cavern floor, slides off rock, and sinks away once pushed into a settling pit.
    /// </summary>
    public class SiltCloud : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] private float _radius = 3.5f;
        [SerializeField] private Material _material;
        [SerializeField] private Color _colour = new Color(0.52f, 0.46f, 0.36f, 0.55f);
        [Tooltip("Which way it drifts when left alone (flattened, normalised at runtime).")]
        [SerializeField] private Vector3 _drift = Vector3.forward;
        [SerializeField, Min(0.5f)] private float _hoverHeight = 2.6f;
        [Tooltip("Damping of a push: a push of v m/s travels about v / damping metres.")]
        [SerializeField, Min(0.1f)] private float _damping = 1.1f;
        [SerializeField, Min(5f)] private float _leash = 70f;

        private ParticleSystem _ps;
        private Vector3 _home;
        private Vector3 _push;
        private float _driftSpeed = 0.3f;
        private float _floorY;
        private float _floorCheck;
        private bool _sinking;
        private float _sink;
        private Vector3 _sinkFrom, _sinkTo;
        private Vector3 _guideTo;
        private bool _guided;

        public float Radius => _radius;
        public bool Settled { get; private set; }
        public bool Live => gameObject.activeSelf && !Settled && !_sinking;
        public Vector3 Home => _home;
        public Vector3 DriftDirection => _drift;
        public float DriftSpeed => _driftSpeed;
        public float PushSpeed => _push.magnitude;

        private void Awake()
        {
            _home = transform.position;
            _drift.y = 0f;
            _drift = _drift.sqrMagnitude > 1e-4f ? _drift.normalized : Vector3.forward;
            _floorY = transform.position.y - _hoverHeight;
            BuildSystem();
        }

        private void BuildSystem()
        {
            var go = new GameObject("Silt");
            go.transform.SetParent(transform, false);
            _ps = go.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = _ps.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 5.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(_radius * 0.7f, _radius * 1.25f);
            main.startColor = _colour;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 140;
            ParticleSystem.EmissionModule emission = _ps.emission;
            emission.rateOverTime = 26f;
            ParticleSystem.ShapeModule shape = _ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = _radius * 0.65f;
            ParticleSystem.ColorOverLifetimeModule col = _ps.colorOverLifetime;
            col.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;
            ParticleSystem.RotationOverLifetimeModule rot = _ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = _material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _ps.Play();
        }

        public void SetDriftSpeed(float metresPerSecond) => _driftSpeed = Mathf.Max(0f, metresPerSecond);

        /// <summary>Shove the cloud about <paramref name="metres"/> along <paramref name="direction"/> (flattened).</summary>
        public void Push(Vector3 direction, float metres)
        {
            if (!Live) return;
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-4f) return;
            _guided = false;
            _push = direction.normalized * metres * _damping;
        }

        /// <summary>The hint: glide on its own toward a point (a free pit).</summary>
        public void GuideTo(Vector3 point)
        {
            if (!Live) return;
            _guideTo = point;
            _guided = true;
        }

        /// <summary>Knocked back off a coral head it smothered.</summary>
        public void Bounce(Vector3 away, float metres) => Push(away, metres);

        public void SinkInto(Vector3 pitCentre)
        {
            if (!Live) return;
            _sinking = true;
            _sink = 0f;
            _sinkFrom = transform.position;
            _sinkTo = pitCentre + Vector3.down * 2.5f;
            _push = Vector3.zero;
            _guided = false;
        }

        /// <summary>Back where it started (a round restart).</summary>
        public void ResetHome()
        {
            if (Settled) return;
            _sinking = false;
            _guided = false;
            _push = Vector3.zero;
            transform.position = _home;
            _floorY = _home.y - _hoverHeight;
            if (_ps != null) { _ps.Clear(); _ps.Play(); }
        }

        /// <summary>Restoring a save: already in its pit.</summary>
        public void SetSettled()
        {
            Settled = true;
            _sinking = false;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || Settled) return;
            if (_sinking) { Sink(dt); return; }

            Vector3 v = _push;
            _push *= Mathf.Exp(-_damping * dt);
            if (_guided)
            {
                Vector3 to = _guideTo - transform.position; to.y = 0f;
                v += to.normalized * Mathf.Min(4f, to.magnitude);
            }
            else
            {
                v += _drift * _driftSpeed;
                Vector3 fromHome = transform.position - _home; fromHome.y = 0f;
                if (fromHome.magnitude > _leash) v -= fromHome.normalized * (fromHome.magnitude - _leash) * 0.3f;   // never wanders off for good
            }
            foreach (TideCurrent c in TideCurrent.All) if (c != null && c.isActiveAndEnabled) v += c.FlowAt(transform.position) * 0.85f;
            v.y = 0f;

            Vector3 step = v * dt;
            float dist = step.magnitude;
            if (dist > 1e-5f)
            {
                // Slide off the rock instead of passing into it.
                if (Physics.SphereCast(transform.position, _radius * 0.5f, step / dist, out RaycastHit hit, dist + 0.2f, ~0, QueryTriggerInteraction.Ignore)
                    && !IsPlayer(hit.collider))
                {
                    Vector3 n = hit.normal; n.y = 0f;
                    if (n.sqrMagnitude > 1e-4f)
                    {
                        n.Normalize();
                        step = Vector3.ProjectOnPlane(step, n);
                        _push = Vector3.ProjectOnPlane(_push, n) * 0.6f;
                    }
                    else step = Vector3.zero;
                }
                transform.position += step;
            }

            // Hover over the floor.
            _floorCheck -= dt;
            if (_floorCheck <= 0f)
            {
                _floorCheck = 0.25f;
                if (Physics.Raycast(transform.position + Vector3.up * 3f, Vector3.down, out RaycastHit floor, 30f, ~0, QueryTriggerInteraction.Ignore))
                    _floorY = floor.point.y;
            }
            Vector3 pos = transform.position;
            pos.y = Mathf.Lerp(pos.y, _floorY + _hoverHeight, dt * 1.5f);
            transform.position = pos;
        }

        private static bool IsPlayer(Collider c) => c.GetComponentInParent<PlayerController>() != null;

        private void Sink(float dt)
        {
            _sink += dt / 2.2f;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_sink));
            transform.position = Vector3.Lerp(_sinkFrom, _sinkTo, t);
            transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.35f, t);
            if (_sink < 1f) return;
            _sinking = false;
            if (_ps != null) _ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Settled = true;
            Invoke(nameof(Hide), 4f);
        }

        private void Hide() => gameObject.SetActive(false);

#if UNITY_EDITOR
        public void EditorSetup(float radius, Material material, Vector3 drift)
        {
            _radius = radius;
            _material = material;
            _drift = drift;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.6f, 0.5f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, _radius);
            Gizmos.DrawLine(transform.position, transform.position + _drift.normalized * 10f);
        }
#endif
    }
}
