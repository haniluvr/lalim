using UnityEngine;

namespace Lalim.Mechanics.Mutya
{
    /// <summary>
    /// The <i>mutya</i> as it rests on an offering pedestal: the orb model (a glowing core inside a cracked
    /// sea-stone shell, four thin rings of light and a soft flame of light planes). <see cref="SetColour"/>
    /// tints every part with the mutya's colour; it floats above the bowl, turns slowly, and its rings
    /// circle it on different axes. The textures are grey so one set of materials serves every colour
    /// (tinted with a MaterialPropertyBlock). Put it on the orb's root.
    /// </summary>
    public class MutyaOrb : MonoBehaviour
    {
        [SerializeField] private Renderer _core;
        [SerializeField] private Renderer _shell;
        [SerializeField] private Renderer[] _rings = new Renderer[0];
        [SerializeField] private Renderer _flames;
        [SerializeField] private Light _light;
        [Header("Motion")]
        [SerializeField, Min(0f)] private float _floatHeight = 0.06f;
        [SerializeField, Min(0f)] private float _floatSpeed = 1.1f;
        [SerializeField] private float _spin = 30f;
        [SerializeField] private float _ringSpin = 90f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock _block;
        private Vector3 _home;
        private float _phase;
        private Vector3[] _ringAxes;

        private void Awake()
        {
            _home = transform.localPosition;
            _phase = Random.Range(0f, 10f);
            _ringAxes = new Vector3[_rings.Length];
            for (int i = 0; i < _rings.Length; i++)
                _ringAxes[i] = Quaternion.Euler(i * 47f, i * 73f, i * 29f) * Vector3.up;
        }

        /// <summary>Tints every part; <paramref name="glow"/> 1 is a kept promise, lower is a quiet mutya.</summary>
        public void SetColour(Color colour, float glow)
        {
            if (_block == null) _block = new MaterialPropertyBlock();
            Tint(_core, Color.Lerp(colour, Color.white, 0.25f), colour * (2.2f * glow));
            Tint(_shell, new Color(colour.r, colour.g, colour.b, 0.55f), colour * (0.35f * glow));
            Color additive = colour * (1.4f * glow);
            foreach (Renderer r in _rings) Tint(r, additive, Color.black);
            Tint(_flames, colour * (0.9f * glow), Color.black);
            if (_light != null) { _light.color = colour; _light.intensity = 1.2f * glow; }
        }

        private void Tint(Renderer r, Color baseColour, Color emission)
        {
            if (r == null) return;
            r.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, baseColour);
            _block.SetColor(EmissionId, emission);
            r.SetPropertyBlock(_block);
        }

        private void Update()
        {
            float t = Time.time + _phase;
            transform.localPosition = _home + Vector3.up * (Mathf.Sin(t * _floatSpeed) * _floatHeight);
            transform.Rotate(0f, _spin * Time.deltaTime, 0f, Space.Self);
            for (int i = 0; i < _rings.Length; i++)
                if (_rings[i] != null) _rings[i].transform.Rotate(_ringAxes[i], _ringSpin * (1f + 0.35f * i) * Time.deltaTime, Space.Self);
        }

#if UNITY_EDITOR
        public void EditorSetup(Renderer core, Renderer shell, Renderer[] rings, Renderer flames, Light light)
        {
            _core = core; _shell = shell; _rings = rings; _flames = flames; _light = light;
        }
#endif
    }
}
