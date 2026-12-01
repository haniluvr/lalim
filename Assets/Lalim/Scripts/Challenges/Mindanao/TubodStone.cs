using System;
using UnityEngine;
using Lalim.Mechanics;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// One of the Tubod's six standing stones (Light the Tubod, Level 3 Zone 1), with its Baybayin glyph.
    /// Part 1: the diver brings it a tile (interact); the step says whether it is the right one.
    /// Part 2: with its tile set, it works as a mirror: each interact turns it one notch, and the light
    /// it catches leaves it along its aim. The step works out where the light goes; this holds the
    /// stone's aim, shows its glyph (faint, set, blazing) and draws its beam.
    /// </summary>
    public class TubodStone : MonoBehaviour, IInteractable, IInteractionAnchor
    {
        [SerializeField] private int _glyph;
        [Tooltip("Where its tile is set: at the stone's foot, on the spring side.")]
        [SerializeField] private Transform _socket;
        [Tooltip("Where the light leaves the stone (its glyph).")]
        [SerializeField] private Transform _beamOrigin;
        [SerializeField] private Renderer _glyphRenderer;
        [SerializeField] private Material _faint, _lit;
        [SerializeField] private LineRenderer _beam;
        [SerializeField] private Color _beamColour = new Color(1f, 0.92f, 0.65f, 0.85f);

        /// <summary>Set by the step: interact with a tile carried (true if the step took it).</summary>
        public Func<TubodStone, string> PromptFor;
        public Action<TubodStone> Interacted;

        public int Glyph => _glyph;
        public bool TileSet { get; private set; }
        public int Notch { get; private set; }
        public int Notches { get; private set; } = 8;
        public Transform Socket => _socket;
        public Vector3 BeamOrigin => _beamOrigin != null ? _beamOrigin.position : transform.position;
        /// <summary>The prompt sits on the stone's glyph.</summary>
        public Vector3 PromptAnchor => BeamOrigin;

        /// <summary>The way the glyph faces (out of the stone, flat).</summary>
        public Vector3 GlyphFacing
        {
            get
            {
                Vector3 f = _glyphRenderer != null ? -_glyphRenderer.transform.forward : BeamOrigin - transform.position;
                f.y = 0f;
                return f.sqrMagnitude > 1e-4f ? f.normalized : Vector3.forward;
            }
        }

        /// <summary>
        /// True when <paramref name="p"/> is in front of the glyph: within <paramref name="maxDistance"/> of it (flat)
        /// and within <paramref name="maxAngle"/> degrees of the way it faces. Behind or beside the stone: false.
        /// </summary>
        public bool InFrontOfGlyph(Vector3 p, float maxDistance, float maxAngle)
        {
            Vector3 glyph = _glyphRenderer != null ? _glyphRenderer.transform.position : BeamOrigin;
            Vector3 d = p - glyph; d.y = 0f;
            if (d.sqrMagnitude > maxDistance * maxDistance) return false;
            if (d.sqrMagnitude < 0.25f) return true;
            return Vector3.Angle(GlyphFacing, d) <= maxAngle;
        }

        private float _blaze;
        private TubodTile _mirror;          // its tile, set at its foot: it swings round to face the aim
        private float _turnFrom, _turnTo, _turnT = -1f;
        private float _aimYaw;     // world yaw of the aim, degrees
        private MaterialPropertyBlock _mpb;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (_beam != null) _beam.enabled = false;
        }

        public string GetInteractionPrompt() => PromptFor != null ? PromptFor(this) : null;
        public void Interact() => Interacted?.Invoke(this);

        public void SetNotches(int notches, int notch)
        {
            Notches = Mathf.Max(3, notches);
            Notch = ((notch % Notches) + Notches) % Notches;
            _aimYaw = Notch * 360f / Notches;
            _turnT = -1f;
        }

        /// <summary>Direction the light leaves along (flat, world).</summary>
        public Vector3 Aim => Quaternion.Euler(0f, _aimYaw, 0f) * Vector3.forward;
        public float AimYawTarget => Notch * 360f / Notches;

        /// <summary>Turn one notch (animated).</summary>
        public void Turn(int by = 1)
        {
            _turnFrom = _aimYaw;
            Notch = ((Notch + by) % Notches + Notches) % Notches;
            _turnTo = _turnFrom + Mathf.DeltaAngle(_turnFrom, Notch * 360f / Notches);
            _turnT = 0f;
        }

        public bool Turning => _turnT >= 0f;

        public void SetTile(bool set, TubodTile tile = null)
        {
            TileSet = set;
            _mirror = set ? tile : null;
            ShowGlyph();
        }

        /// <summary>0 none … 1 full: the light passing through it.</summary>
        public void Blaze(float amount) { _blaze = amount; ShowGlyph(); }

        private void ShowGlyph()
        {
            if (_glyphRenderer == null) return;
            _glyphRenderer.sharedMaterial = TileSet ? _lit : _faint;
            if (TileSet && _blaze > 0.01f)
            {
                Color c = new Color(0.55f, 0.95f, 1.15f, 1f) * (1f + _blaze * 1.5f);
                c.a = 1f;
                _mpb.SetColor(BaseColorId, c);
                _glyphRenderer.SetPropertyBlock(_mpb);
            }
            else _glyphRenderer.SetPropertyBlock(null);
        }

        /// <summary>Draw the light leaving this stone to <paramref name="to"/>, or hide it.</summary>
        public void DrawBeam(bool on, Vector3 to, float strength)
        {
            if (_beam == null) return;
            _beam.enabled = on;
            if (!on) return;
            _beam.positionCount = 2;
            _beam.SetPosition(0, BeamOrigin);
            _beam.SetPosition(1, to);
            Color c = _beamColour; c.a *= strength;
            Color e = c; e.a *= 0.35f;
            _beam.startColor = c; _beam.endColor = e;
        }

        private void Update()
        {
            // The set tile is the mirror: it leans at the stone's foot, facing the way the light will go.
            if (_mirror != null && TileSet && !_mirror.Flying && _socket != null)
                _mirror.transform.rotation = Quaternion.LookRotation(Aim) * Quaternion.Euler(-70f, 0f, 0f);
            if (_turnT < 0f) return;
            _turnT += Time.deltaTime / 0.35f;
            _aimYaw = Mathf.Lerp(_turnFrom, _turnTo, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_turnT)));
            if (_turnT >= 1f) { _turnT = -1f; _aimYaw = Notch * 360f / Notches; }
        }

#if UNITY_EDITOR
        public void EditorSetup(int glyph, Transform socket, Transform beamOrigin, Renderer glyphRenderer, Material faint, Material lit, LineRenderer beam)
        {
            _glyph = glyph; _socket = socket; _beamOrigin = beamOrigin; _glyphRenderer = glyphRenderer;
            _faint = faint; _lit = lit; _beam = beam;
        }
#endif
    }
}
