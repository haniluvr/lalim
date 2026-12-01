using UnityEngine;

namespace Lalim.Mechanics
{
    /// <summary>
    /// Motes hanging in the water at fixed places (the Waterline reef's own particles, from the blend), each
    /// drifting slowly round its place. In the editor the blend's still motes show (<see cref="_stillMesh"/>);
    /// when playing they are hidden and this particle system floats one particle at each place instead.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class FloatingMotes : MonoBehaviour
    {
        [SerializeField] private Vector3[] _points = new Vector3[0];
        [SerializeField] private float[] _sizes = new float[0];
        [Tooltip("The still motes shown in the editor: hidden while playing.")]
        [SerializeField] private Renderer _stillMesh;
        [Tooltip("How far (metres) a mote wanders from its place.")]
        [SerializeField, Min(0f)] private float _drift = 0.4f;
        [SerializeField, Min(0f)] private float _speed = 0.3f;
        [SerializeField] private Color _colour = new Color(0.92f, 0.98f, 1f, 0.85f);

        private ParticleSystem _ps;
        private ParticleSystem.Particle[] _particles;
        private Vector3[] _phase;

        private void Start()
        {
            if (_stillMesh != null) _stillMesh.enabled = false;
            _ps = GetComponent<ParticleSystem>();
            int n = _points.Length;
            var main = _ps.main;
            main.maxParticles = Mathf.Max(main.maxParticles, n);
            _particles = new ParticleSystem.Particle[n];
            _phase = new Vector3[n];
            var rng = new System.Random(11);
            for (int i = 0; i < n; i++)
            {
                _phase[i] = new Vector3((float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble()) * 6.283f;
                _particles[i].position = _points[i];
                _particles[i].startSize = i < _sizes.Length ? _sizes[i] : 0.15f;
                _particles[i].startColor = _colour;
                _particles[i].startLifetime = _particles[i].remainingLifetime = 1e6f;
            }
            _ps.Play();
            _ps.SetParticles(_particles, n);
        }

        private void LateUpdate()
        {
            if (_particles == null) return;
            float t = Time.time * _speed;
            for (int i = 0; i < _particles.Length; i++)
            {
                Vector3 ph = _phase[i];
                _particles[i].position = _points[i] + new Vector3(Mathf.Sin(t * 1.3f + ph.x), 0.6f * Mathf.Sin(t + ph.y), Mathf.Cos(t * 1.1f + ph.z)) * _drift;
                _particles[i].remainingLifetime = 1e6f;
            }
            _ps.SetParticles(_particles, _particles.Length);
        }

#if UNITY_EDITOR
        public void EditorSetup(Vector3[] points, float[] sizes, Renderer stillMesh)
        {
            _points = points;
            _sizes = sizes;
            _stillMesh = stillMesh;
        }
#endif
    }
}
