using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// A dam of junk across Bulalakaw's river near its mouth (River Mouth Run, Level 3 Zone 1): a wall that
    /// fills the channel from floor to ceiling and wall to wall (a solid box blocks the way). It only gives to a
    /// Surge that hits it mid-dash; the step decides when that happens and calls <see cref="Break"/> with the
    /// point of contact. A hole bursts open there first, then the collapse spreads out across the wall from it;
    /// the pieces tumble downstream with the river and sink out of sight, and a puff of the old silt goes with
    /// them. Nothing alive is in it.
    ///
    /// While it stands it wears a red aura (a slightly larger glowing shell on every piece, breathing slowly) so
    /// it reads from far down the murky river as the thing to hit. The aura goes out when it breaks.
    /// </summary>
    public class JunkDam : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float _radius = 6f;
        [Tooltip("The wall's size (local x across the river, y up, z along it); its pivot is the wall's middle.")]
        [SerializeField] private Vector3 _wallSize = new Vector3(14f, 10f, 2.4f);
        [Tooltip("Pieces this close to the point of contact burst out at once: the hole.")]
        [SerializeField, Min(0.5f)] private float _holeRadius = 3.5f;
        [Tooltip("Seconds per metre the collapse takes to spread out from the hole.")]
        [SerializeField, Min(0f)] private float _collapseSpread = 0.05f;
        [SerializeField] private ParticleSystem _silt;
        [Tooltip("The aura's material (Lalim/Fill Glow, red); none: no aura.")]
        [SerializeField] private Material _auraMaterial;
        [SerializeField, Min(1f)] private float _auraScale = 1.12f;
        [SerializeField, Min(0.1f)] private float _auraBreath = 1.6f;   // seconds per breath
        [Tooltip("A red light on the dam so the glow spills onto the water and rock round it (0 = none).")]
        [SerializeField, Min(0f)] private float _auraLight = 4f;

        public event Action<JunkDam> BrokenNow;
        public bool Broken { get; private set; }
        public float Radius => _radius;

        private readonly List<Transform> _pieces = new List<Transform>();
        private readonly List<Vector3> _homePos = new List<Vector3>();
        private readonly List<Quaternion> _homeRot = new List<Quaternion>();
        private readonly List<Vector3> _homeScale = new List<Vector3>();
        private readonly List<Renderer> _aura = new List<Renderer>();
        private Material _auraInstance;
        private Light _glow;
        private Vector3[] _vel;
        private Vector3[] _spin;
        private float[] _delay;
        private float _brokeAt = -1f;
        private Collider _block;

        private void Awake()
        {
            _block = GetComponent<Collider>();
            foreach (Transform t in transform)
            {
                if (_silt != null && t == _silt.transform) continue;
                _pieces.Add(t); _homePos.Add(t.localPosition); _homeRot.Add(t.localRotation); _homeScale.Add(t.localScale);
            }
            BuildAura();
            _vel = new Vector3[_pieces.Count];
            _spin = new Vector3[_pieces.Count];
            _delay = new float[_pieces.Count];
        }

        /// <summary>The wall's size (across, up, along the river).</summary>
        public Vector3 WallSize => _wallSize;

        /// <summary>
        /// True when <paramref name="p"/> is right up against the wall's upstream face (within
        /// <paramref name="reach"/> of it) and inside its outline; <paramref name="contact"/> is that point on the face.
        /// </summary>
        public bool Touching(Vector3 p, float reach, out Vector3 contact)
        {
            Vector3 l = transform.InverseTransformPoint(p);
            Vector3 h = _wallSize * 0.5f;
            contact = transform.TransformPoint(new Vector3(Mathf.Clamp(l.x, -h.x, h.x), Mathf.Clamp(l.y, -h.y, h.y), -h.z));
            if (Broken) return false;
            return Mathf.Abs(l.x) <= h.x + 0.6f && Mathf.Abs(l.y) <= h.y + 0.6f && l.z >= -h.z - reach && l.z <= h.z;
        }

        /// <summary>Whole again (a restart).</summary>
        public void Restore()
        {
            Broken = false;
            _brokeAt = -1f;
            gameObject.SetActive(true);
            if (_block != null) _block.enabled = true;
            for (int i = 0; i < _pieces.Count; i++)
            {
                _pieces[i].gameObject.SetActive(true);
                _pieces[i].localPosition = _homePos[i];
                _pieces[i].localRotation = _homeRot[i];
                _pieces[i].localScale = _homeScale[i];
            }
            ShowAura(true);
        }

        /// <summary>Gone for good (loading a save where it was already broken).</summary>
        public void SetBroken()
        {
            Broken = true;
            if (_block != null) _block.enabled = false;
            foreach (Transform p in _pieces) p.gameObject.SetActive(false);
            ShowAura(false);
        }

        /// <summary>Burst it from its middle: the pieces go with the river (<paramref name="flow"/>, world m/s).</summary>
        public void Break(Vector3 flow) => Break(flow, transform.position);

        /// <summary>
        /// Burst it where the Surge struck (<paramref name="contact"/>): the pieces round that point blow out
        /// downstream at once (the hole), then the rest of the wall gives way, spreading out from the hole and
        /// sagging down as it goes; everything is carried off with the river (<paramref name="flow"/>, world m/s).
        /// </summary>
        public void Break(Vector3 flow, Vector3 contact)
        {
            if (Broken) return;
            Broken = true;
            _brokeAt = Time.time;
            if (_block != null) _block.enabled = false;
            var rng = new System.Random(name.GetHashCode());
            Vector3 downstream = flow.sqrMagnitude > 0.01f ? flow.normalized : transform.forward;
            for (int i = 0; i < _pieces.Count; i++)
            {
                Vector3 from = _pieces[i].position - contact;
                float d = from.magnitude;
                Vector3 jitter = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * 3f;
                if (d <= _holeRadius)
                {
                    // The hole: blown straight through, outward from the strike.
                    Vector3 outward = Vector3.ProjectOnPlane(from, downstream).normalized;
                    _vel[i] = downstream * (9f + (float)rng.NextDouble() * 5f) + outward * 4f + jitter;
                    _delay[i] = (float)rng.NextDouble() * 0.08f;
                }
                else
                {
                    // The rest: loosened as the collapse reaches it, then it slumps and goes with the river.
                    _vel[i] = flow * (0.4f + (float)rng.NextDouble() * 0.5f) + Vector3.down * (1.5f + (float)rng.NextDouble() * 2f) + jitter;
                    _delay[i] = (d - _holeRadius) * _collapseSpread + (float)rng.NextDouble() * 0.15f;
                }
                _spin[i] = new Vector3((float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble()) * 240f;
            }
            if (_silt != null) _silt.Emit(40);
            ShowAura(false);
            BrokenNow?.Invoke(this);
        }

        // ───────────────────────── Aura ─────────────────────────

        private void BuildAura()
        {
            if (_auraMaterial == null) return;
            _auraInstance = new Material(_auraMaterial) { name = _auraMaterial.name + " (" + name + ")" };
            foreach (Transform piece in _pieces)
            {
                var mf = piece.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var go = new GameObject("Aura");
                go.transform.SetParent(piece, false);
                go.transform.localScale = Vector3.one * _auraScale;
                go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = _auraInstance;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                _aura.Add(r);
            }
            if (_auraLight > 0f)
            {
                var lg = new GameObject("AuraLight");
                lg.transform.SetParent(transform, false);
                lg.transform.localPosition = new Vector3(0f, 0f, -_wallSize.z * 0.5f - 3f);   // just upstream of the wall, the side she comes from
                _glow = lg.AddComponent<Light>();
                _glow.type = LightType.Point;
                _glow.color = new Color(1f, 0.12f, 0.06f);
                _glow.range = Mathf.Max(_radius * 2.6f, Mathf.Max(_wallSize.x, _wallSize.y) * 1.1f);
                _glow.intensity = _auraLight;
                _glow.shadows = LightShadows.None;
            }
        }

        private void ShowAura(bool on)
        {
            foreach (Renderer r in _aura) if (r != null) r.enabled = on;
            if (_glow != null) _glow.enabled = on;
        }

        private void OnDestroy()
        {
            if (_auraInstance != null) Destroy(_auraInstance);
        }

        private void Update()
        {
            if (_auraInstance != null && !Broken)
            {
                float breath = 0.75f + 0.35f * Mathf.Sin(Time.time * Mathf.PI * 2f / _auraBreath);
                _auraInstance.SetFloat(PulseId, breath);
                if (_glow != null) _glow.intensity = _auraLight * breath;
            }
            if (_brokeAt < 0f) return;
            float since = Time.time - _brokeAt;
            float dt = Time.deltaTime;
            bool any = false;
            for (int i = 0; i < _pieces.Count; i++)
            {
                Transform p = _pieces[i];
                if (!p.gameObject.activeSelf) continue;
                any = true;
                float age = since - _delay[i];
                if (age < 0f) { p.localPosition = _homePos[i] + UnityEngine.Random.insideUnitSphere * 0.04f; continue; }   // a shudder before it goes
                _vel[i] = Vector3.MoveTowards(_vel[i], _vel[i].normalized * 2f + Vector3.down * 1.5f, dt * 2.5f);   // the river slows them; they sink
                p.position += _vel[i] * dt;
                p.Rotate(_spin[i] * dt, Space.Self);
                if (age > 3f) p.localScale = _homeScale[i] * Mathf.Clamp01(1f - (age - 3f) / 2f);
                if (age > 5f) p.gameObject.SetActive(false);
            }
            if (!any) _brokeAt = -1f;
        }

        private static readonly int PulseId = Shader.PropertyToID("_Pulse");

#if UNITY_EDITOR
        public void EditorSetup(float radius, ParticleSystem silt) { _radius = radius; _silt = silt; }
        public void EditorSetWall(Vector3 size) => _wallSize = size;
        public void EditorSetAura(Material aura) => _auraMaterial = aura;
#endif
    }
}
