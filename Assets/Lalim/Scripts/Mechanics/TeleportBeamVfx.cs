using UnityEngine;

namespace Lalim.Mechanics
{
    /// <summary>
    /// The teleport effect (after the user's teleport-vfx.blend): a disc of light on the floor, a thin
    /// beam shooting up out of it and widening, a glowing sleeve rising around it, then sparkles rising
    /// through the sleeve while the beam narrows away and the light fades, leaving only the sparkles.
    /// <see cref="Play"/> runs it once. The beam, sleeve and disc are built here (Lalim/Additive Beam);
    /// the sparkles are a particle system set up here too. Put it on an empty at the foot of the beam.
    /// </summary>
    public class TeleportBeamVfx : MonoBehaviour
    {
        [SerializeField] private Material _beamMaterial;
        [SerializeField] private Material _sleeveMaterial;
        [SerializeField] private Material _discMaterial;
        [SerializeField] private Material _sparkleMaterial;
        [Header("Size (metres)")]
        [SerializeField, Min(0.1f)] private float _height = 7f;
        [SerializeField, Min(0.01f)] private float _beamRadius = 0.22f;
        [SerializeField, Min(0.1f)] private float _sleeveRadius = 1.3f;
        [SerializeField, Min(0.1f)] private float _sleeveHeight = 5f;
        [SerializeField, Min(0.1f)] private float _discRadius = 1.6f;
        [Header("Light")]
        [SerializeField, Min(0f)] private float _beamIntensity = 3f;
        [SerializeField, Min(0f)] private float _sleeveIntensity = 1.2f;
        [SerializeField, Min(0f)] private float _discIntensity = 0.9f;
        [Header("Timing (seconds)")]
        [SerializeField, Min(0.1f)] private float _duration = 4.5f;
        [SerializeField] private bool _playOnEnable;

        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private Transform _beam, _sleeve, _disc;
        private Renderer _beamR, _sleeveR, _discR;
        private ParticleSystem _sparkles;
        private MaterialPropertyBlock _block;
        private float _t = -1f;
        private bool _sparkling;

        public float Duration => _duration;
        public bool IsPlaying => _t >= 0f && _t < _duration;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            Mesh tube = BuildTube(32);
            _beam = MakePart("Beam", tube, _beamMaterial, out _beamR);
            _sleeve = MakePart("Sleeve", tube, _sleeveMaterial, out _sleeveR);
            _disc = MakePart("Disc", BuildDisc(), _discMaterial, out _discR);
            _disc.localPosition = Vector3.up * 0.02f;
            _sparkles = BuildSparkles();
            Show(0f);
        }

        private void OnEnable()
        {
            if (_playOnEnable) Play();
        }

        /// <summary>Runs the effect once from the start.</summary>
        public void Play()
        {
            _t = 0f;
            _sparkling = false;
            if (_sparkles != null) _sparkles.Clear(true);
        }

        private void Update()
        {
            if (_t < 0f) return;
            _t += Time.deltaTime;
            Show(_t);
            if (!_sparkling && _t >= 1f && _t < 2.8f) { _sparkles.Play(true); _sparkling = true; }
            if (_sparkling && _t >= 2.8f) { _sparkles.Stop(true, ParticleSystemStopBehavior.StopEmitting); _sparkling = false; }
            if (_t >= _duration + 3f) _t = -1f;   // the last sparkles have risen away
        }

        private static float Ease(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));

        private void Show(float t)
        {
            float grow = Ease(t / 0.5f);              // the thin beam shoots up
            float widen = Ease((t - 0.5f) / 0.8f);    // ...and widens
            float narrow = Ease((t - 2.4f) / 0.9f);   // ...then narrows away
            float rise = Ease((t - 0.5f) / 0.9f);     // the sleeve rises
            float dim = Ease((t - 2.2f) / 1.1f);      // the light fades, the sparkles stay
            float beamR = Mathf.Lerp(0.025f, _beamRadius, widen) * (1f - narrow);

            Set(_beam, _beamR, new Vector3(beamR, _height * grow, beamR), _beamIntensity * (t > 0f ? 1f : 0f) * (1f - 0.5f * narrow));
            Set(_sleeve, _sleeveR, new Vector3(_sleeveRadius, _sleeveHeight * Mathf.Max(rise, 0.001f), _sleeveRadius), _sleeveIntensity * rise * (1f - dim));
            Set(_disc, _discR, Vector3.one * (_discRadius * 2f), _discIntensity * Ease(t / 0.3f) * (1f - Ease((t - 2.6f) / 0.9f)));
        }

        private void Set(Transform part, Renderer r, Vector3 scale, float intensity)
        {
            bool on = intensity > 0.001f && scale.x > 0.001f && scale.y > 0.001f;
            if (r.enabled != on) r.enabled = on;
            if (!on) return;
            part.localScale = scale;
            r.GetPropertyBlock(_block);
            _block.SetFloat(IntensityId, intensity);
            r.SetPropertyBlock(_block);
        }

        private Transform MakePart(string name, Mesh mesh, Material material, out Renderer renderer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            renderer = mr;
            return go.transform;
        }

        /// <summary>An open tube, radius 1 and height 1, its foot at the origin (uv.y 0 at the foot).</summary>
        private static Mesh BuildTube(int segments)
        {
            var v = new Vector3[(segments + 1) * 2];
            var n = new Vector3[v.Length];
            var uv = new Vector2[v.Length];
            var tri = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v[i * 2] = d; v[i * 2 + 1] = d + Vector3.up;
                n[i * 2] = n[i * 2 + 1] = d;
                uv[i * 2] = new Vector2((float)i / segments, 0f); uv[i * 2 + 1] = new Vector2((float)i / segments, 1f);
                if (i == segments) break;
                int k = i * 6, b = i * 2;
                tri[k] = b; tri[k + 1] = b + 1; tri[k + 2] = b + 2;
                tri[k + 3] = b + 2; tri[k + 4] = b + 1; tri[k + 5] = b + 3;
            }
            var m = new Mesh { name = "TeleportTube", vertices = v, normals = n, uv = uv, triangles = tri };
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A flat square, 1 m across, facing up (uv 0.5, 0.5 at the centre).</summary>
        private static Mesh BuildDisc()
        {
            var m = new Mesh
            {
                name = "TeleportDisc",
                vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) },
                normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
                uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            m.RecalculateBounds();
            return m;
        }

        private ParticleSystem BuildSparkles()
        {
            var go = new GameObject("Sparkles");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 1f), new Color(0.75f, 0.88f, 1f, 1f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            var emission = ps.emission;
            emission.rateOverTime = 110f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 0f;
            shape.radius = _sleeveRadius * 0.85f;
            shape.radiusThickness = 1f;
            shape.rotation = new Vector3(-90f, 0f, 0f);   // the cone points up

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            // Every axis in the same mode (two constants), or Unity complains.
            vel.x = vel.y = vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);

            var colour = ps.colorOverLifetime;
            colour.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            colour.color = g;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.6f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = _sparkleMaterial;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

#if UNITY_EDITOR
        public void EditorSetup(Material beam, Material sleeve, Material disc, Material sparkle)
        {
            _beamMaterial = beam; _sleeveMaterial = sleeve; _discMaterial = disc; _sparkleMaterial = sparkle;
        }
#endif
    }
}
