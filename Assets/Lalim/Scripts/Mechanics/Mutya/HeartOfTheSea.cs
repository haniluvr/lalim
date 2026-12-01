using System.Collections.Generic;
using Lalim.Core;
using UnityEngine;

namespace Lalim.Mechanics.Mutya
{
    /// <summary>
    /// The Heart of the Sea, <i>Laot</i> (Tagalog: the deep open sea), floating above the bowl in the middle of Maguayan's
    /// temple. It glows brighter with every <i>mutya</i> laid in an offering bowl (a quiet one adds less),
    /// tinted by their colours, and beats slowly. Each new offering eases it up to its new brightness.
    /// It floats over its own pedestal behind the bowl, among large glowing crystals: rising and sinking
    /// slowly, drifting a little and rocking gently as it turns. Even before any offering it glows softly.
    /// Put it on the heart's root; the model and its glow light are found below it.
    /// </summary>
    public class HeartOfTheSea : MonoBehaviour
    {
        [SerializeField] private Renderer[] _renderers = new Renderer[0];
        [SerializeField] private Light _light;
        [Tooltip("A soft glow around it (a camera-facing quad, Lalim/Additive Beam in disc mode). Optional.")]
        [SerializeField] private Renderer _halo;
        [Header("Glow")]
        [Tooltip("Emission before any mutya is offered: a soft glow.")]
        [SerializeField, Min(0f)] private float _baseEmission = 0.9f;
        [Tooltip("Emission added per unit of offered mutya (3 kept mutya = 3 units).")]
        [SerializeField, Min(0f)] private float _emissionPerMutya = 0.9f;
        [SerializeField, Min(0f)] private float _baseLight = 1.6f;
        [SerializeField, Min(0f)] private float _lightPerMutya = 1.8f;
        [SerializeField, Min(0f)] private float _baseRange = 7f;
        [SerializeField, Min(0f)] private float _rangePerMutya = 3f;
        [SerializeField, Min(0f)] private float _haloBase = 0.85f;
        [SerializeField, Min(0f)] private float _haloPerMutya = 0.45f;
        [Header("Motion")]
        [SerializeField, Min(0.1f)] private float _beatsPerMinute = 36f;
        [SerializeField, Range(0f, 1f)] private float _beatDepth = 0.35f;
        [SerializeField, Min(0f)] private float _spinSpeed = 6f;
        [Tooltip("How far it rises and sinks as it floats (metres).")]
        [SerializeField, Min(0f)] private float _bob = 0.35f;
        [Tooltip("Seconds for one slow rise and fall.")]
        [SerializeField, Min(0.5f)] private float _bobSeconds = 7f;
        [Tooltip("How far it rocks to and fro as it floats (degrees).")]
        [SerializeField, Min(0f)] private float _rock = 5f;
        [Tooltip("How far it drifts sideways as it floats (metres).")]
        [SerializeField, Min(0f)] private float _drift = 0.15f;
        [SerializeField, Min(0.1f)] private float _riseSeconds = 4f;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly int HaloColorId = Shader.PropertyToID("_Color");
        private static readonly int HaloIntensityId = Shader.PropertyToID("_Intensity");
        private MaterialPropertyBlock _haloBlock;
        private readonly List<Material> _materials = new List<Material>();
        private float _level, _shownLevel;
        private Color _colour = new Color(0.55f, 0.85f, 1f), _shownColour;
        private Vector3 _home;
        private Quaternion _homeRotation;
        private float _yaw;

        public static HeartOfTheSea Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
            _home = transform.position;
            _homeRotation = transform.rotation;
            foreach (Renderer r in _renderers)
            {
                if (r == null) continue;
                foreach (Material m in r.materials) { m.EnableKeyword("_EMISSION"); _materials.Add(m); }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (Material m in _materials) if (m != null) Destroy(m);
        }

        private void Start()
        {
            Refresh(false);
        }

        /// <summary>Reads the offerings from the save; with <paramref name="ease"/> it rises to the new brightness slowly.</summary>
        public void Refresh(bool ease)
        {
            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            _level = MutyaOfferings.HeartLevel(save, out _colour);
            if (!ease) { _shownLevel = _level; _shownColour = _colour; }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _shownLevel = Mathf.MoveTowards(_shownLevel, _level, dt * 3f / _riseSeconds);
            _shownColour = Color.Lerp(_shownColour, _colour, dt * 2f / _riseSeconds);

            // Heartbeat: a quick double pulse, then rest.
            float t = Mathf.Repeat(Time.time * _beatsPerMinute / 60f, 1f);
            float beat = Mathf.Exp(-Mathf.Pow((t - 0.1f) * 18f, 2f)) + 0.6f * Mathf.Exp(-Mathf.Pow((t - 0.28f) * 18f, 2f));
            float pulse = 1f - _beatDepth + _beatDepth * beat * 1.6f;

            float emission = (_baseEmission + _emissionPerMutya * _shownLevel) * pulse;
            foreach (Material m in _materials) m.SetColor(EmissionId, _shownColour * emission);
            if (_light != null)
            {
                _light.color = _shownColour;
                _light.intensity = (_baseLight + _lightPerMutya * _shownLevel) * pulse;
                _light.range = _baseRange + _rangePerMutya * _shownLevel;
            }
            if (_halo != null)
            {
                if (_haloBlock == null) _haloBlock = new MaterialPropertyBlock();
                _halo.GetPropertyBlock(_haloBlock);
                _haloBlock.SetColor(HaloColorId, _shownColour);
                _haloBlock.SetFloat(HaloIntensityId, (_haloBase + _haloPerMutya * _shownLevel) * pulse);
                _halo.SetPropertyBlock(_haloBlock);
            }

            // Floating: a slow rise and fall, a little drift, and a gentle rocking, never quite in step.
            float now = Time.time, w = Mathf.PI * 2f / _bobSeconds;
            Vector3 drift = new Vector3(Mathf.Sin(now * w * 0.53f), 0f, Mathf.Sin(now * w * 0.41f + 1.3f)) * _drift;
            transform.position = _home + drift + Vector3.up * (Mathf.Sin(now * w) * _bob);
            _yaw += _spinSpeed * dt;
            Quaternion rock = Quaternion.Euler(Mathf.Sin(now * w * 0.77f + 0.4f) * _rock, 0f, Mathf.Sin(now * w * 0.61f + 2.1f) * _rock);
            transform.rotation = rock * Quaternion.Euler(0f, _yaw, 0f) * _homeRotation;
        }

#if UNITY_EDITOR
        public void EditorSetup(Renderer[] renderers, Light light, Renderer halo = null)
        {
            _renderers = renderers;
            _light = light;
            if (halo != null) _halo = halo;
        }
#endif
    }
}
