using UnityEngine;
using Lalim.Core;
using Lalim.Mechanics;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// The quake when the Tubod wakes too fast (Level 3 Zone 1), shaking on through River Mouth Run: the
    /// same language as Bakunawa's rising in Padre Burgos (Level 2). The camera trembles all the time, with
    /// a harder jolt every few seconds (and a crack of rock); silt boils up off the floor and grit rains
    /// down from the roof, in a box that follows the diver so it costs the same wherever she is.
    /// <see cref="Begin"/> starts it with a big first jolt, <see cref="SetLevel"/> eases it, <see cref="Stop"/>
    /// lets it settle; it also settles by itself once the diver is inside Maze A (<see cref="_endAt"/>).
    /// </summary>
    public class RiverQuake : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _shake = 0.35f;        // steady tremble at level 1
        [SerializeField, Min(0f)] private float _jolt = 0.9f;          // the hard jolts at level 1
        [SerializeField] private Vector2 _joltEvery = new Vector2(3.5f, 6f);
        [SerializeField] private Material _dustMaterial;
        [SerializeField] private AudioClip _crack;
        [Tooltip("It settles once the diver is this close to here (inside Maze A).")]
        [SerializeField] private Transform _endAt;
        [SerializeField, Min(1f)] private float _endRadius = 18f;

        public bool Running { get; private set; }
        public float Level { get; private set; }

        private ParticleSystem _silt, _grit;
        private float _nextJolt, _nextTremble;
        private bool _built;

        public void Begin(float level)
        {
            Build();
            Running = true;
            Level = level;
            Jolt(1.6f);
            SetEmission(true);
        }

        public void SetLevel(float level) { Level = Mathf.Max(0f, level); if (Running) SetEmission(true); }

        public void Stop()
        {
            if (!Running) return;
            Running = false;
            CameraController.Instance?.Shake(_shake * Level * 0.6f, 1.6f);   // settling
            SetEmission(false);
        }

        private void Jolt(float scale)
        {
            CameraController.Instance?.Shake(_jolt * Level * scale, 0.8f);
            if (_crack != null) GameAudio.PlayFlat(_crack, Mathf.Clamp01(0.35f + 0.3f * Level * scale));
            _nextJolt = Time.time + Random.Range(_joltEvery.x, _joltEvery.y);
        }

        private void Update()
        {
            if (!Running) return;
            PlayerController pc = PlayerController.Instance;
            if (pc != null && _endAt != null && (pc.transform.position - _endAt.position).sqrMagnitude < _endRadius * _endRadius) { Stop(); return; }
            if (pc != null)
            {
                Vector3 p = pc.transform.position;
                float floor = SwimBody.SeabedY(p, p.y + 2f);
                _silt.transform.position = new Vector3(p.x, floor + 0.5f, p.z);
                _grit.transform.position = p + Vector3.up * 14f;
            }
            if (Time.time >= _nextTremble)
            {
                CameraController.Instance?.Shake(_shake * Level, 0.5f);
                _nextTremble = Time.time + 0.2f;
            }
            if (Time.time >= _nextJolt) Jolt(1f);
        }

        private void SetEmission(bool on)
        {
            if (!_built) return;
            var a = _silt.emission; a.rateOverTime = on ? 22f * Level : 0f;
            var b = _grit.emission; b.rateOverTime = on ? 70f * Level : 0f;
            if (on) { if (!_silt.isPlaying) _silt.Play(); if (!_grit.isPlaying) _grit.Play(); }
        }

        private void Build()
        {
            if (_built) return;
            _built = true;
            _silt = Dust("Silt", new Vector3(34f, 1f, 34f), new Color(0.24f, 0.24f, 0.18f, 0.3f), new Vector2(2f, 4.5f), new Vector2(4f, 7f), Vector3.up * 0.6f, 0f);
            _grit = Dust("Grit", new Vector3(36f, 1f, 36f), new Color(0.55f, 0.55f, 0.5f, 0.8f), new Vector2(0.05f, 0.14f), new Vector2(3f, 5f), Vector3.down * 3.5f, 0.4f);
        }

        private ParticleSystem Dust(string name, Vector3 box, Color colour, Vector2 size, Vector2 life, Vector3 drift, float stretch)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.duration = 5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = colour;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            var em = ps.emission; em.rateOverTime = 0f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = box;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(drift.x - 0.3f, drift.x + 0.3f);
            vel.y = new ParticleSystem.MinMaxCurve(drift.y * 0.6f, drift.y * 1.2f);
            vel.z = new ParticleSystem.MinMaxCurve(drift.z - 0.3f, drift.z + 0.3f);
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (_dustMaterial != null) r.sharedMaterial = _dustMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (stretch > 0f) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = stretch; r.lengthScale = 1f; }
            return ps;
        }

#if UNITY_EDITOR
        public void EditorSetup(Material dust, AudioClip crack) { _dustMaterial = dust; _crack = crack; }
        public void EditorSetEnd(Transform endAt, float radius) { _endAt = endAt; _endRadius = radius; }
#endif
    }
}
