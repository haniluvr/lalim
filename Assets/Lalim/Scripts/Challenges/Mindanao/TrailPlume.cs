using System.Collections.Generic;
using UnityEngine;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// A drifting trail of murk along a path (Outfall Tracker, Level 3): faint where it starts and
    /// thicker toward its source, or, for a decoy branch of harmless runoff, thinning out to nothing.
    /// The motes drift slowly back down the path, the way the water flows away from an outfall.
    /// Spirit Sense tints it (toxic red, clean green) for a while; a planted filter bed fades it out.
    /// Particles are emitted by hand along the path, so one system covers the whole trail.
    /// </summary>
    public class TrailPlume : MonoBehaviour
    {
        [Tooltip("World points from the faint end to the source end.")]
        [SerializeField] private List<Vector3> _points = new List<Vector3>();
        [SerializeField] private Material _material;
        [SerializeField] private Color _colour = new Color(0.46f, 0.42f, 0.2f, 0.5f);
        [Tooltip("Off for a decoy: thick where it leaves the fork, thinning out toward its end.")]
        [SerializeField] private bool _thickensToEnd = true;
        [SerializeField, Min(0.1f)] private float _startWidth = 1.2f;
        [SerializeField, Min(0.1f)] private float _endWidth = 3.4f;
        [Tooltip("Motes per metre of trail per second.")]
        [SerializeField, Min(0f)] private float _perMetre = 0.45f;
        [SerializeField, Min(0f)] private float _flowSpeed = 0.5f;

        private ParticleSystem _ps;
        private readonly List<float> _distance = new List<float>();
        private float _length;
        private float _visibility;
        private float _targetVisibility;
        private float _fadeRate = 1f;
        private Color _tint;
        private float _tintUntil;
        private float _emitDebt;

        public IReadOnlyList<Vector3> Points => _points;
        public float Length => _length;
        public Vector3 Start => _points.Count > 0 ? _points[0] : transform.position;
        public Vector3 End => _points.Count > 0 ? _points[_points.Count - 1] : transform.position;
        public bool Visible => _targetVisibility > 0f;

        private void Awake()
        {
            Measure();
            BuildSystem();
        }

        private void Measure()
        {
            _distance.Clear();
            _length = 0f;
            for (int i = 0; i < _points.Count; i++)
            {
                if (i > 0) _length += Vector3.Distance(_points[i - 1], _points[i]);
                _distance.Add(_length);
            }
        }

        private void BuildSystem()
        {
            var go = new GameObject("Motes");
            go.transform.SetParent(transform, false);
            _ps = go.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = _ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6.5f);
            main.startSpeed = 0f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 1200;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            ParticleSystem.EmissionModule emission = _ps.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = _ps.shape;
            shape.enabled = false;
            ParticleSystem.ColorOverLifetimeModule col = _ps.colorOverLifetime;
            col.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;
            ParticleSystem.SizeOverLifetimeModule size = _ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.3f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = _material;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingFudge = 10f;
            _ps.Play();
        }

        /// <summary>Show or hide the trail (fades over <paramref name="seconds"/>).</summary>
        public void Show(bool on, float seconds = 1.2f)
        {
            _targetVisibility = on ? 1f : 0f;
            _fadeRate = 1f / Mathf.Max(0.05f, seconds);
        }

        /// <summary>Instantly visible or gone (save restore, round restart).</summary>
        public void Snap(bool on)
        {
            _targetVisibility = _visibility = on ? 1f : 0f;
            if (!on && _ps != null) _ps.Clear();
        }

        /// <summary>Spirit Sense: paint the trail one colour for a while.</summary>
        public void Tint(Color colour, float seconds)
        {
            _tint = colour;
            _tintUntil = Time.time + seconds;
        }

        /// <summary>How far along the trail (0 start … 1 source end) the nearest point to <paramref name="p"/> is, and how far off.</summary>
        public float Progress(Vector3 p, out float off)
        {
            off = float.MaxValue;
            float along = 0f;
            for (int i = 0; i < _points.Count - 1; i++)
            {
                Vector3 a = _points[i], ab = _points[i + 1] - a;
                float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                float d = (p - (a + ab * t)).magnitude;
                if (d < off) { off = d; along = _distance[i] + ab.magnitude * t; }
            }
            return _length > 0f ? along / _length : 0f;
        }

        /// <summary>The point <paramref name="along"/> metres from the trail's start (clamped).</summary>
        public Vector3 Sample(float along) => _points.Count < 2 ? Start : PointAt(Mathf.Clamp(along, 0f, _length), out _);

        private Vector3 PointAt(float along, out Vector3 tangent)
        {
            int i = 0;
            while (i < _distance.Count - 2 && _distance[i + 1] < along) i++;
            Vector3 a = _points[i], b = _points[i + 1];
            tangent = (b - a).normalized;
            float seg = Mathf.Max(1e-5f, _distance[i + 1] - _distance[i]);
            return Vector3.Lerp(a, b, Mathf.Clamp01((along - _distance[i]) / seg));
        }

        private void Update()
        {
            if (_ps == null || _points.Count < 2) return;
            _visibility = Mathf.MoveTowards(_visibility, _targetVisibility, Time.deltaTime * _fadeRate);
            if (_visibility <= 0f) return;

            _emitDebt += _length * _perMetre * _visibility * Time.deltaTime;
            int n = Mathf.Min(40, (int)_emitDebt);
            _emitDebt -= n;
            bool tinted = Time.time < _tintUntil;
            var emit = new ParticleSystem.EmitParams();
            for (int k = 0; k < n; k++)
            {
                // More motes toward the thick end: a trail that "grows thicker the closer you get".
                float u = Random.value;
                float thick = _thickensToEnd ? u : 1f - u;
                float along = u * _length;
                if (Random.value > Mathf.Lerp(0.25f, 1f, thick)) continue;
                Vector3 p = PointAt(along, out Vector3 tangent);
                float width = Mathf.Lerp(_startWidth, _endWidth, along / _length);
                if (!_thickensToEnd) width = Mathf.Lerp(_endWidth, _startWidth, along / _length);
                emit.position = p + Random.insideUnitSphere * width;
                emit.velocity = -tangent * _flowSpeed + Random.insideUnitSphere * 0.15f;
                emit.startSize = width * Random.Range(0.9f, 1.6f);
                Color c = tinted ? _tint : _colour;
                c.a *= Mathf.Lerp(0.6f, 1f, thick) * _visibility;   // still clear at the thin end, where the diver picks it up
                emit.startColor = c;
                _ps.Emit(emit, 1);
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(List<Vector3> points, Material material, Color colour, bool thickensToEnd, float startWidth, float endWidth)
        {
            _points = points;
            _material = material;
            _colour = colour;
            _thickensToEnd = thickensToEnd;
            _startWidth = startWidth;
            _endWidth = endWidth;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = _thickensToEnd ? new Color(1f, 0.55f, 0.2f) : new Color(0.7f, 0.7f, 0.6f);
            for (int i = 0; i < _points.Count - 1; i++) Gizmos.DrawLine(_points[i], _points[i + 1]);
        }
#endif
    }
}
