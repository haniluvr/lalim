using UnityEngine;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// The night of The Eclipse (Level 3, Zone 2, game 2, 2026-11-28): the full Moon in the skylight over the Oracle, its
    /// light falling straight down the ring, and the cave darkened round it. <see cref="Night"/> fades it in and out;
    /// <see cref="Eclipse"/> darkens the Moon (Tambanokano has reached it). Also carries his eye lightning and the
    /// red water that warns of a claw sweep. Plays nicely with the other fog writers: whatever someone else set since
    /// its last write becomes the new daytime value (as CaveDarkness does).
    /// </summary>
    public class EclipseSky : MonoBehaviour
    {
        [SerializeField] private Renderer _moon;
        [SerializeField] private Light _moonLight;
        [SerializeField] private Light _eyeLight;
        [SerializeField] private MeshFilter _clawZone;
        [SerializeField, Range(0f, 1f)] private float _nightFog = 0.8f;
        [SerializeField, Range(0f, 1f)] private float _nightAmbient = 0.6f;
        [SerializeField] private Color _nightFogColour = new Color(0.02f, 0.035f, 0.08f);
        [SerializeField] private Color _moonColour = new Color(1.6f, 1.7f, 1.85f);
        [SerializeField] private Color _eclipsedColour = new Color(0.12f, 0.03f, 0.02f);
        [Tooltip("The water a claw will sweep glows red (2026-11-28: a dark tint didn't show at night).")]
        [SerializeField] private Color _clawColour = new Color(0.95f, 0.16f, 0.08f, 0.22f);

        private float _night, _nightTarget, _dark, _darkTarget, _moonLightBase = 6f;
        private bool _applied;
        private Color _baseFog, _lastFog;
        private UnityEngine.Rendering.SphericalHarmonicsL2 _baseProbe, _lastProbe;
        private Light _sun;
        private float _baseSun, _lastSun;
        private MaterialPropertyBlock _mpb;
        private Renderer _clawRenderer;
        private float _clawAlpha, _clawTarget;
        private float _flicker;

        public bool IsNight => _night > 0.5f;

        private void Awake()
        {
            if (_moonLight != null) { _moonLightBase = _moonLight.intensity; _moonLight.enabled = false; }
            if (_moon != null) _moon.enabled = false;
            if (_eyeLight != null) _eyeLight.enabled = false;
            if (_clawZone != null)
            {
                _clawRenderer = _clawZone.GetComponent<Renderer>();
                if (_clawRenderer != null) _clawRenderer.enabled = false;
            }
        }

        /// <summary>Night falls (true) or the day comes back (false), over a few seconds; instant for a restore.</summary>
        public void Night(bool on, bool instant = false)
        {
            _nightTarget = on ? 1f : 0f;
            if (!on) _darkTarget = 0f;
            if (instant) { _night = _nightTarget; _dark = _darkTarget; }
        }

        /// <summary>The Moon goes dark (true): he has reached it. False: it shines again.</summary>
        public void Eclipse(bool on) => _darkTarget = on ? 1f : 0f;

        /// <summary>His eye lightning: flickering for as long as it is on (the claw warning).</summary>
        public void EyeLightning(bool on) => _flicker = on ? 1f : 0f;

        /// <summary>The water a claw will sweep (it glows red): 0 hidden, 0.5 warning, 1 striking.</summary>
        public void ClawZone(float level) => _clawTarget = Mathf.Clamp01(level);

        /// <summary>
        /// The claw zone's shape: a wedge in front of him, <paramref name="inner"/> to <paramref name="outer"/> metres out
        /// from <paramref name="centre"/>, ±<paramref name="halfAngle"/> degrees from <paramref name="facing"/>, and
        /// <paramref name="halfHeight"/> metres above and below.
        /// </summary>
        public void PlaceClawZone(Vector3 centre, Vector3 facing, float inner, float outer, float halfAngle, float halfHeight)
        {
            if (_clawZone == null) return;
            if (_clawZone.sharedMesh == null) _clawZone.sharedMesh = Wedge(inner, outer, halfAngle, halfHeight);
            facing.y = 0f;
            if (facing.sqrMagnitude < 0.0001f) facing = Vector3.forward;
            _clawZone.transform.SetPositionAndRotation(centre, Quaternion.LookRotation(facing.normalized, Vector3.up));
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _night = Mathf.MoveTowards(_night, _nightTarget, dt / 3f);
            _dark = Mathf.MoveTowards(_dark, _darkTarget, dt / 1.2f);
            float k = Mathf.SmoothStep(0f, 1f, _night);
            if (k > 0.001f || _applied) ApplyNight(k, _dark * k);
            if (k <= 0.001f && _applied) Restore();

            bool showMoon = k > 0.01f;
            if (_moon != null)
            {
                if (_moon.enabled != showMoon) _moon.enabled = showMoon;
                if (showMoon)
                {
                    if (_mpb == null) _mpb = new MaterialPropertyBlock();
                    _moon.GetPropertyBlock(_mpb);
                    Color c = Color.Lerp(_moonColour, _eclipsedColour, _dark) * k;
                    _mpb.SetColor("_BaseColor", c);
                    _mpb.SetColor("_Color", c);
                    _moon.SetPropertyBlock(_mpb);
                }
            }
            if (_moonLight != null)
            {
                _moonLight.enabled = showMoon;
                _moonLight.intensity = _moonLightBase * k * (1f - _dark * 0.92f);
            }

            if (_eyeLight != null)
            {
                bool flick = _flicker > 0f;
                _eyeLight.enabled = flick;
                if (flick) _eyeLight.intensity = Random.value < 0.35f ? Random.Range(6f, 14f) : Random.Range(0f, 1.5f);
            }

            _clawAlpha = Mathf.MoveTowards(_clawAlpha, _clawTarget, dt * 4f);
            if (_clawRenderer != null)
            {
                bool show = _clawAlpha > 0.01f;
                if (_clawRenderer.enabled != show) _clawRenderer.enabled = show;
                if (show)
                {
                    if (_mpb == null) _mpb = new MaterialPropertyBlock();
                    _clawRenderer.GetPropertyBlock(_mpb);
                    float pulse = _clawTarget < 0.99f ? 0.75f + 0.25f * Mathf.Sin(Time.time * 14f) : 1.4f;
                    Color c = _clawColour;
                    c.a = Mathf.Clamp01(_clawColour.a * _clawAlpha * pulse);
                    _mpb.SetColor("_BaseColor", c);
                    _clawRenderer.SetPropertyBlock(_mpb);
                }
            }
        }

        private void ApplyNight(float k, float eclipsed)
        {
            if (_sun == null) _sun = RenderSettings.sun;
            if (!_applied || RenderSettings.fogColor != _lastFog) _baseFog = RenderSettings.fogColor;
            if (!_applied || RenderSettings.ambientProbe != _lastProbe) _baseProbe = RenderSettings.ambientProbe;
            if (_sun != null && (!_applied || !Mathf.Approximately(_sun.intensity, _lastSun))) _baseSun = _sun.intensity;

            float fogK = Mathf.Clamp01(k * _nightFog + eclipsed * 0.15f);
            _lastFog = Color.Lerp(_baseFog, _nightFogColour * (1f - eclipsed * 0.6f), fogK);
            _lastProbe = _baseProbe * (1f - Mathf.Clamp01(k * _nightAmbient + eclipsed * 0.25f));
            RenderSettings.fogColor = _lastFog;
            RenderSettings.ambientProbe = _lastProbe;
            if (_sun != null)
            {
                _lastSun = _baseSun * (1f - Mathf.Clamp01(k * 0.7f + eclipsed * 0.25f));
                _sun.intensity = _lastSun;
            }
            _applied = true;
        }

        private void Restore()
        {
            if (RenderSettings.fogColor == _lastFog) RenderSettings.fogColor = _baseFog;
            if (RenderSettings.ambientProbe == _lastProbe) RenderSettings.ambientProbe = _baseProbe;
            if (_sun != null && Mathf.Approximately(_sun.intensity, _lastSun)) _sun.intensity = _baseSun;
            _applied = false;
        }

        private void OnDisable()
        {
            if (_applied) Restore();
        }

        /// <summary>A closed wedge (top, bottom, outer and inner arcs, two sides), seen from inside and out.</summary>
        private static Mesh Wedge(float inner, float outer, float halfAngle, float halfHeight)
        {
            const int seg = 14;
            var v = new System.Collections.Generic.List<Vector3>();
            var t = new System.Collections.Generic.List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(-halfAngle, halfAngle, i / (float)seg) * Mathf.Deg2Rad;
                Vector3 d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                v.Add(d * inner + Vector3.down * halfHeight);  // 0
                v.Add(d * outer + Vector3.down * halfHeight);  // 1
                v.Add(d * inner + Vector3.up * halfHeight);    // 2
                v.Add(d * outer + Vector3.up * halfHeight);    // 3
            }
            for (int i = 0; i < seg; i++)
            {
                int a = i * 4, b = (i + 1) * 4;
                Quad(t, a + 0, b + 0, b + 1, a + 1);   // bottom
                Quad(t, a + 2, a + 3, b + 3, b + 2);   // top
                Quad(t, a + 1, b + 1, b + 3, a + 3);   // outer arc
                Quad(t, a + 0, a + 2, b + 2, b + 0);   // inner arc
            }
            int e = seg * 4;
            Quad(t, 0, 1, 3, 2);           // one side
            Quad(t, e + 0, e + 2, e + 3, e + 1);   // the other
            var m = new Mesh { name = "ClawZone" };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static void Quad(System.Collections.Generic.List<int> t, int a, int b, int c, int d)
        {
            t.Add(a); t.Add(b); t.Add(c);
            t.Add(a); t.Add(c); t.Add(d);
        }

#if UNITY_EDITOR
        public void EditorSetup(Renderer moon, Light moonLight, Light eyeLight, MeshFilter clawZone)
        {
            _moon = moon; _moonLight = moonLight; _eyeLight = eyeLight; _clawZone = clawZone;
        }
#endif
    }
}
