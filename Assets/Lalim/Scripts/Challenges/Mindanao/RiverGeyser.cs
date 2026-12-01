using System;
using UnityEngine;
using Lalim.Mechanics;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// A geyser in Bulalakaw's riverbed (River Mouth Run, Level 3 Zone 1): gas from decades of rotting
    /// waste under the silt, bursting up once the Tubod wakes. It runs a cycle:
    ///
    ///   Rest   — a faint shimmer of tiny bubbles over the vent (a random length when set up with ConfigureRandom).
    ///   Warn   — (about 1.5 s) a ring of bubbles rises round the vent, faster and faster, and the vent
    ///            glows a sickly yellow-green, pulsing quicker as it builds.
    ///   Erupt  — (about 2 s) a column of murky gas shoots up the full height, with fat bubbles, a spray
    ///            at the top and dark sludge thrown up that then sinks. Anyone in the column is hit.
    ///   After  — (about 1.5 s) the column sags and fades; a haze drifts off and settles.
    ///
    /// All of it is made at runtime from a few particle systems and two meshes, bounded in count, and
    /// it only animates while the diver is within <see cref="_wakeRange"/> (mobile).
    /// The step drives it: <see cref="Run"/> starts the cycle, <see cref="Calm"/> skips one eruption
    /// (the hint bulb), <see cref="ForceErupt"/> fires now (the Tubod's wake), and <see cref="SenseTint"/>
    /// colours the vent green when it is safe and red when it is not (Spirit Sense).
    /// </summary>
    public class RiverGeyser : MonoBehaviour
    {
        public enum Phase { Rest, Warn, Erupt, After }

        [Header("Timing (s)")]
        [SerializeField, Min(0.2f)] private float _warn = 1.5f;
        [SerializeField, Min(0.2f)] private float _erupt = 2f;
        [SerializeField, Min(0.2f)] private float _after = 1.5f;
        [SerializeField, Min(0f)] private float _rest = 4f;
        [SerializeField] private float _phaseOffset;

        [Header("Size (m)")]
        [SerializeField, Min(0.5f)] private float _radius = 3f;
        [SerializeField, Min(2f)] private float _height = 16f;
        [SerializeField, Min(5f)] private float _wakeRange = 110f;

        [Header("Look")]
        [SerializeField] private Material _columnMaterial;   // Lalim/Additive Beam
        [SerializeField] private Material _ringMaterial;     // Lalim/Additive Beam, radial
        [SerializeField] private Material _bubbleMaterial;   // particles: a bubble sprite
        [SerializeField] private Material _hazeMaterial;     // particles: a soft puff
        [SerializeField] private Mesh _columnMesh;           // unit shaft, foot at y 0, top at y 1
        [SerializeField] private Color _gas = new Color(0.72f, 0.82f, 0.45f);
        [SerializeField] private Color _sludge = new Color(0.16f, 0.14f, 0.1f);
        [SerializeField] private AudioClip _rumble;
        [SerializeField] private AudioClip _burst;

        public event Action<RiverGeyser> WarnStarted;
        public event Action<RiverGeyser> Erupted;

        public Phase Current { get; private set; } = Phase.Rest;
        public bool Running { get; private set; }
        public float Radius => _radius;
        public float Height => _height;
        public float Period => _warn + _erupt + _after + _rest;
        /// <summary>Seconds until the next warning starts (0 while it is warning or erupting).</summary>
        public float SecondsToWarn => Current == Phase.Rest ? Mathf.Max(0f, _rest - _t) : (Current == Phase.After ? _after - _t + _rest : 0f);

        private float _t;                 // time in the current phase
        private bool _calmNext;
        private bool _built;
        private bool _awake;
        private Transform _column;
        private Renderer _columnRenderer;
        private Renderer _ringRenderer;
        private ParticleSystem _shimmer, _ring, _bubbles, _sludgePs, _spray, _haze;
        private AudioSource _audio;
        private MaterialPropertyBlock _mpb;
        private Color _senseColour;
        private float _senseUntil;
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        /// <summary>Base of the column (the vent mouth).</summary>
        public Vector3 Vent => transform.position;

        // ───────────────────────── Control ─────────────────────────

        public void Configure(float warn, float erupt, float after, float rest, float offset)
        {
            _warn = warn; _erupt = erupt; _after = after; _rest = rest; _phaseOffset = offset;
            _restMin = _restMax = rest;
        }

        /// <summary>Erupting at random: every rest lasts a fresh random time between the two.</summary>
        public void ConfigureRandom(float warn, float erupt, float after, float restMin, float restMax)
        {
            _warn = warn; _erupt = erupt; _after = after;
            _restMin = Mathf.Max(0.2f, restMin); _restMax = Mathf.Max(_restMin, restMax);
            _rest = UnityEngine.Random.Range(_restMin, _restMax);
            _phaseOffset = UnityEngine.Random.Range(0f, _rest);
        }

        private float _restMin = -1f, _restMax = -1f;

        /// <summary>Start (or stop) the cycle. Starting puts it part-way through its rest by its offset.</summary>
        public void Run(bool on)
        {
            Build();
            Running = on;
            Enter(Phase.Rest);
            _t = Mathf.Repeat(_phaseOffset, Mathf.Max(0.01f, _rest));
            if (!on) StopAll(true);
        }

        /// <summary>The hint bulb: the next eruption fizzles (warns faintly, no column).</summary>
        public void Calm() => _calmNext = true;

        /// <summary>Erupt right now (the Tubod waking), then carry on with its cycle if running.</summary>
        public void ForceErupt()
        {
            Build();
            Enter(Phase.Erupt);
        }

        public void SenseTint(Color colour, float seconds) { _senseColour = colour; _senseUntil = Time.time + seconds; }

        /// <summary>Is <paramref name="p"/> inside the erupting column?</summary>
        public bool Hits(Vector3 p)
        {
            if (Current != Phase.Erupt || _calmedThisCycle) return false;
            Vector3 d = p - Vent;
            if (d.y < -1f || d.y > _height) return false;
            d.y = 0f;
            return d.magnitude < _radius;
        }

        private bool _calmedThisCycle;

        // ───────────────────────── Cycle ─────────────────────────

        private void Update()
        {
            if (!_built) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();   // dropped by a script reload during play
            PlayerController pc = PlayerController.Instance;
            bool near = pc == null || (pc.transform.position - Vent).sqrMagnitude < _wakeRange * _wakeRange;
            if (near != _awake) { _awake = near; if (!near) StopAll(false); }
            if (!Running && Current == Phase.Rest) { if (_awake) Tint(); return; }

            _t += Time.deltaTime;
            switch (Current)
            {
                case Phase.Rest:
                    if (Running && _t >= _rest) Enter(Phase.Warn);
                    break;
                case Phase.Warn:
                    if (_t >= _warn) Enter(Phase.Erupt);
                    break;
                case Phase.Erupt:
                    if (_t >= _erupt) Enter(Phase.After);
                    break;
                case Phase.After:
                    if (_t >= _after) Enter(Phase.Rest);
                    break;
            }
            if (_awake) Animate();
        }

        private void Enter(Phase phase)
        {
            Current = phase;
            _t = 0f;
            switch (phase)
            {
                case Phase.Rest:
                    _calmedThisCycle = false;
                    if (_restMax > _restMin && _restMin > 0f) _rest = UnityEngine.Random.Range(_restMin, _restMax);
                    Emit(_ring, false); Emit(_bubbles, false); Emit(_sludgePs, false); Emit(_spray, false);
                    Emit(_shimmer, _awake);
                    break;
                case Phase.Warn:
                    _calmedThisCycle = _calmNext;
                    _calmNext = false;
                    if (_awake)
                    {
                        Emit(_ring, true);
                        if (_rumble != null && !_calmedThisCycle) _audio.PlayOneShot(_rumble, 0.8f);
                    }
                    WarnStarted?.Invoke(this);
                    break;
                case Phase.Erupt:
                    if (_awake && !_calmedThisCycle)
                    {
                        Emit(_ring, false);
                        Emit(_bubbles, true); Emit(_spray, true);
                        _sludgePs.Emit(28);
                        if (_burst != null) _audio.PlayOneShot(_burst, 1f);
                    }
                    if (!_calmedThisCycle) Erupted?.Invoke(this);
                    break;
                case Phase.After:
                    Emit(_bubbles, false); Emit(_spray, false);
                    if (_awake && !_calmedThisCycle) _haze.Emit(18);
                    break;
            }
        }

        private void Animate()
        {
            // The column: shoots up fast, wobbles at full height, then sags and fades.
            float rise = 0f, glow = 0f;
            switch (Current)
            {
                case Phase.Warn:
                    float w = _t / _warn;
                    glow = (0.25f + 0.75f * w) * (0.6f + 0.4f * Mathf.Sin(Time.time * Mathf.Lerp(6f, 22f, w)));
                    if (_calmedThisCycle) glow *= 0.3f;
                    var em = _ring.emission;
                    em.rateOverTime = _calmedThisCycle ? 6f : Mathf.Lerp(18f, 70f, w);
                    break;
                case Phase.Erupt:
                    if (!_calmedThisCycle)
                    {
                        rise = Mathf.Clamp01(_t / 0.22f);
                        glow = 1f;
                    }
                    break;
                case Phase.After:
                    if (!_calmedThisCycle)
                    {
                        float a = _t / _after;
                        rise = 1f - a * 0.6f;
                        glow = 1f - a;
                    }
                    break;
            }
            float fade = Current == Phase.After ? 1f - _t / _after : 1f;
            bool showColumn = rise > 0.01f;
            _column.gameObject.SetActive(showColumn);
            if (showColumn)
            {
                float wobble = 1f + Mathf.Sin(Time.time * 17f) * 0.06f;
                _column.localScale = new Vector3(_radius * wobble, Mathf.Max(0.1f, _height * rise), _radius * wobble);
                _mpb.SetColor(ColorId, _gas * 1.4f);
                _mpb.SetFloat(IntensityId, 1.6f * fade);
                _columnRenderer.SetPropertyBlock(_mpb);
            }
            SetRing(glow);
        }

        private void Tint() => SetRing(0f);

        private void SetRing(float glow)
        {
            // A script reload during play keeps "built" but drops the property block (not serialisable): every
            // geyser then threw every frame, 185k errors that ground the editor down (2026-11-26).
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            if (_ringRenderer == null) return;
            Color c = _gas * (0.25f + 1.6f * glow);
            if (Time.time < _senseUntil)
            {
                // Spirit Sense: red while warning or erupting, green when it is safe to pass.
                bool danger = Current == Phase.Warn || (Current == Phase.Erupt && !_calmedThisCycle);
                c = (danger ? new Color(1f, 0.25f, 0.2f) : _senseColour) * (0.8f + glow);
            }
            _mpb.SetColor(ColorId, c);
            _mpb.SetFloat(IntensityId, 1f);
            _ringRenderer.SetPropertyBlock(_mpb);
        }

        private void StopAll(bool clear)
        {
            if (!_built) return;
            foreach (ParticleSystem ps in new[] { _shimmer, _ring, _bubbles, _sludgePs, _spray, _haze })
                ps.Stop(true, clear ? ParticleSystemStopBehavior.StopEmittingAndClear : ParticleSystemStopBehavior.StopEmitting);
            _column.gameObject.SetActive(false);
        }

        private static void Emit(ParticleSystem ps, bool on)
        {
            if (ps == null) return;
            if (on) { if (!ps.isPlaying) ps.Play(true); }
            else if (ps.isEmitting) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        // ───────────────────────── Build ─────────────────────────

        private void Awake() => Build();

        private void Build()
        {
            if (_built) return;
            _built = true;
            _mpb = new MaterialPropertyBlock();
            _senseColour = new Color(0.35f, 1f, 0.5f);

            _audio = gameObject.AddComponent<AudioSource>();
            _audio.spatialBlend = 1f; _audio.minDistance = 6f; _audio.maxDistance = 70f; _audio.playOnAwake = false;

            // The vent glow: a flat disc of light on the riverbed.
            var ring = new GameObject("FX_Vent");
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = Vector3.up * 0.15f;
            ring.transform.localScale = new Vector3(_radius * 2.2f, 1f, _radius * 2.2f);
            ring.AddComponent<MeshFilter>().sharedMesh = Disc();
            _ringRenderer = ring.AddComponent<MeshRenderer>();
            _ringRenderer.sharedMaterial = _ringMaterial;
            _ringRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // The column of gas.
            var col = new GameObject("FX_Column");
            col.transform.SetParent(transform, false);
            col.AddComponent<MeshFilter>().sharedMesh = _columnMesh;
            _columnRenderer = col.AddComponent<MeshRenderer>();
            _columnRenderer.sharedMaterial = _columnMaterial;
            _columnRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _column = col.transform;
            col.SetActive(false);

            Color bubble = Color.Lerp(_gas, Color.white, 0.55f);
            _shimmer = Particles("FX_Shimmer", _bubbleMaterial, 24, 2f, new Vector2(1.5f, 2.5f), new Vector2(0.5f, 1.2f), new Vector2(0.05f, 0.12f), bubble, ParticleSystemShapeType.Cone, _radius * 0.5f, 3f);
            _ring = Particles("FX_RingBubbles", _bubbleMaterial, 90, 20f, new Vector2(1f, 1.6f), new Vector2(2f, 4f), new Vector2(0.08f, 0.22f), bubble, ParticleSystemShapeType.Cone, _radius * 0.9f, 0f);
            var shape = _ring.shape; shape.radiusThickness = 0.05f;     // only the edge: a ring
            _bubbles = Particles("FX_GasBubbles", _bubbleMaterial, 120, 55f, new Vector2(0.7f, 1.2f), new Vector2(_height * 0.7f, _height * 1.1f), new Vector2(0.25f, 0.9f), bubble, ParticleSystemShapeType.Cone, _radius * 0.6f, 0f);
            _spray = Particles("FX_Spray", _hazeMaterial, 40, 18f, new Vector2(1.2f, 2f), new Vector2(1f, 3f), new Vector2(1.5f, 3f), new Color(_gas.r, _gas.g, _gas.b, 0.35f), ParticleSystemShapeType.Sphere, _radius * 0.6f, 0f);
            _spray.transform.localPosition = Vector3.up * _height;
            _sludgePs = Particles("FX_Sludge", _hazeMaterial, 30, 0f, new Vector2(1.6f, 2.4f), new Vector2(_height * 0.45f, _height * 0.75f), new Vector2(0.18f, 0.45f), _sludge, ParticleSystemShapeType.Cone, _radius * 0.3f, 0f);
            var sm = _sludgePs.main; sm.gravityModifier = 1.1f;                 // thrown up, then it sinks
            var ss = _sludgePs.shape; ss.angle = 14f;
            _haze = Particles("FX_Haze", _hazeMaterial, 40, 0f, new Vector2(3f, 4.5f), new Vector2(0.3f, 1f), new Vector2(3f, 6f), new Color(_gas.r * 0.7f, _gas.g * 0.7f, _gas.b * 0.6f, 0.25f), ParticleSystemShapeType.Sphere, _radius * 1.2f, 0f);
            _haze.transform.localPosition = Vector3.up * (_height * 0.35f);
            var sol = _haze.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));
            var col2 = _haze.colorOverLifetime; col2.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col2.color = g;
            var noise = _bubbles.noise; noise.enabled = true; noise.strength = 1.2f; noise.frequency = 0.6f;
            StopAll(true);
            Emit(_shimmer, true);
        }

        private ParticleSystem Particles(string name, Material mat, int max, float rate, Vector2 life, Vector2 speed, Vector2 size,
                                         Color colour, ParticleSystemShapeType shapeType, float radius, float randomDir)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);     // emit upward
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = max;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = colour;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = shapeType; sh.radius = Mathf.Max(0.05f, radius);
            if (shapeType == ParticleSystemShapeType.Cone) { sh.angle = 4f; sh.radiusThickness = 1f; }   // a disc that emits straight up
            sh.randomDirectionAmount = randomDir > 0f ? 0.3f : 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        private static Mesh _disc;
        private static Mesh Disc()
        {
            if (_disc != null) return _disc;
            // A flat quad, uv 0..1 (the radial beam material fades from its centre).
            _disc = new Mesh { name = "GeyserDisc" };
            _disc.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f) };
            _disc.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            _disc.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            _disc.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            _disc.RecalculateBounds();
            return _disc;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.8f, 0.9f, 0.4f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, _radius);
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * _height);
        }

#if UNITY_EDITOR
        public void EditorSetup(float radius, float height, Material column, Material ring, Material bubble, Material haze, Mesh columnMesh, AudioClip rumble, AudioClip burst)
        {
            _radius = radius; _height = height; _columnMaterial = column; _ringMaterial = ring;
            _bubbleMaterial = bubble; _hazeMaterial = haze; _columnMesh = columnMesh; _rumble = rumble; _burst = burst;
        }
#endif
    }
}
