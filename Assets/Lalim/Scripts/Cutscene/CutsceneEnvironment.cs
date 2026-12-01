using System;
using UnityEngine;
using UnityEngine.Playables;

namespace Lalim.Cutscene
{
    /// <summary>
    /// The intro's sky, water fog and sun over the Timeline (see INTRO_CUTSCENE_SHOT_LIST.md):
    ///  - Skybox: a runtime copy of the panoramic sky (so the asset is never changed), with exposure
    ///    and tint keyed over time: clear day, night in the cabin, grey storm.
    ///  - Decay (shot 0C-1): over <see cref="_decayStart"/>–<see cref="_decayEnd"/> days and nights rush
    ///    past (the sky and sun pulse bright/dark) while the sky dims and browns and the water turns
    ///    murky. It stays dirty until <see cref="_decayHoldUntil"/> (end of 0D), then the present-day
    ///    sky comes back for shot 1.
    ///  - Underwater fog whenever the camera is below the waterline (so the 0D → 1 rise clears the fog the
    ///    moment the camera breaks the surface), within the ranges below.
    ///  - <see cref="Flash"/>: lightning brightens the sky for an instant (CutsceneLightning sets it).
    /// Everything is restored when the cutscene ends.
    /// </summary>
    public class CutsceneEnvironment : MonoBehaviour
    {
        [Serializable]
        public struct SkyKey
        {
            public float time;
            public float exposure;
            public Color tint;
            public SkyKey(float time, float exposure, Color tint) { this.time = time; this.exposure = exposure; this.tint = tint; }
        }

        [SerializeField] private PlayableDirector _director;
        [SerializeField] private Light _sun;
        [SerializeField] private Material _skybox;

        [Header("Sky over time (exposure, tint)")]
        [SerializeField] private SkyKey[] _skyKeys =
        {
            new SkyKey(0f, 1.0f, Color.white),
            new SkyKey(87.5f, 1.0f, Color.white),
            new SkyKey(88.5f, 0.12f, new Color(0.45f, 0.55f, 0.85f)),   // night (cabin)
            new SkyKey(104.5f, 0.12f, new Color(0.45f, 0.55f, 0.85f)),
            new SkyKey(105.5f, 0.32f, new Color(0.55f, 0.6f, 0.68f)),   // storm
            new SkyKey(163f, 0.32f, new Color(0.55f, 0.6f, 0.68f)),
        };

        [Header("Decay (0C-1) and the dirty sea after it")]
        [SerializeField] private float _decayStart = 17f;
        [SerializeField] private float _decayEnd = 29f;   // the water dirties steadily over all of 0C, brown by 0D
        [SerializeField] private float _decayHoldUntil = 36.45f;   // the camera breaks the surface: present day
        [SerializeField] private int _dayNightCycles = 3;
        [SerializeField] private float _decayedExposure = 0.3f;
        [SerializeField] private Color _decayedTint = new Color(0.62f, 0.55f, 0.45f);

        [Header("Underwater fog")]
        [SerializeField] private Vector2[] _fogRanges = { new Vector2(0f, 40f), new Vector2(141f, 163f) };   // the whole prologue is underwater (the Realm of Maguayan)
        [SerializeField] private Color _fogClean = new Color(0.052f, 0.704f, 1f);   // exactly Maguayan's own fog: the prologue starts as the hub looks in the game
        [SerializeField] private Color _fogMurky = new Color(0.3f, 0.27f, 0.17f);   // brown silt, lit from above: murky, not black
        [SerializeField] private Color _fogDirty = new Color(0.12f, 0.26f, 0.22f);  // halfway: a dull green, the clean blue going bad
        [SerializeField] private float _fogDensityClean = 0.015f;   // the hub's own is 0.02; a little thinner so the wide reaches the temple
        [SerializeField] private float _fogDensityMurky = 0.04f;
        [Tooltip("0D (over the reef, close up): murky but thinner, so the silted reef still reads before the light goes.")]
        [SerializeField] private Vector2 _closeReefRange = new Vector2(29f, 36.45f);
        [SerializeField] private float _fogDensityCloseReef = 0.032f;   // 0D: still murky, the city just readable below
        [Tooltip("The sea's surface height: below it the camera is underwater.")]
        [SerializeField] private float _waterLevel = 0f;
        [Tooltip("The light from above (the prologue's underwater key), dimmed as the water dirties.")]
        [SerializeField] private Light _decayLight;
        [SerializeField] private float _decayLightMin = 0.35f;
        private float _decayLightBase = -1f;
        [Tooltip("The hub's ambient light (flat, almost black: its sun and fog carry the look), used while the prologue plays.")]
        [SerializeField] private Color _prologueAmbient = new Color(0.0043f, 0.008f, 0.011f);
        private bool _ambientOverridden;
        private UnityEngine.Rendering.AmbientMode _ambientWasMode;
        private Color _ambientWasLight;

        /// <summary>Extra sky exposure this frame (a lightning flash), added on top of the keyed sky.</summary>
        public static float Flash;

        private Material _skyInstance;
        private Material _skyWas;
        private float _sunBase = 1f;
        private bool _saved, _fogWasOn;
        private Color _fogWasColor;
        private float _fogWasDensity;
        private FogMode _fogWasMode;

        private static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        private static readonly int TintId = Shader.PropertyToID("_Tint");

        private void Start()
        {
            _saved = true;
            _skyWas = RenderSettings.skybox;
            _fogWasOn = RenderSettings.fog; _fogWasColor = RenderSettings.fogColor;
            _fogWasDensity = RenderSettings.fogDensity; _fogWasMode = RenderSettings.fogMode;
            if (_sun != null) _sunBase = _sun.intensity;
            if (_decayLight != null) _decayLightBase = _decayLight.intensity;
            Material source = _skybox != null ? _skybox : RenderSettings.skybox;
            if (source != null)
            {
                _skyInstance = new Material(source) { name = source.name + " (cutscene)" };
                RenderSettings.skybox = _skyInstance;
            }
        }

        private void OnDestroy() => Restore();

        public void Restore()
        {
            if (!_saved) return;
            _saved = false;
            RenderSettings.skybox = _skyWas;
            Flash = 0f;
            RenderSettings.fog = _fogWasOn; RenderSettings.fogColor = _fogWasColor;
            RenderSettings.fogDensity = _fogWasDensity; RenderSettings.fogMode = _fogWasMode;
            if (_decayLight != null && _decayLightBase >= 0f) _decayLight.intensity = _decayLightBase;
            RestoreAmbient();
            if (_sun != null) _sun.intensity = _sunBase;
            if (_skyInstance != null) Destroy(_skyInstance);
        }

        private void Update()
        {
            if (_director == null || !_saved) return;
            float t = (float)_director.time;

            // Base sky for this moment.
            SampleSky(t, out float exposure, out Color tint);

            // Decay: 0 before, ramps to 1 over 0C-1, holds through 0D.
            // eased, so the water clouds over slowly from the first line of 0C rather than all at once (the user
            // didn't want it to turn "bad" suddenly; the old day/night flicker is gone for the same reason)
            float decay = t < _decayStart || t >= _decayHoldUntil ? 0f : Mathf.Clamp01((t - _decayStart) / Mathf.Max(0.01f, _decayEnd - _decayStart));
            decay = decay * decay * (3f - 2f * decay);
            const float pulse = 1f;
            exposure = Mathf.Lerp(exposure, _decayedExposure, decay) * pulse + Flash;
            tint = Color.Lerp(tint, _decayedTint, decay);
            if (_skyInstance != null)
            {
                if (_skyInstance.HasProperty(ExposureId)) _skyInstance.SetFloat(ExposureId, exposure);
                if (_skyInstance.HasProperty(TintId)) _skyInstance.SetColor(TintId, tint);
            }
            if (_sun != null) _sun.intensity = _sunBase * Mathf.Lerp(1f, 0.45f, decay) * pulse;

            // the Realm's ambient while the prologue plays (until the camera breaks the surface), the scene's own after
            bool prologue = t < _decayHoldUntil;
            if (prologue && !_ambientOverridden)
            {
                _ambientWasMode = RenderSettings.ambientMode; _ambientWasLight = RenderSettings.ambientLight;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = _prologueAmbient;
                _ambientOverridden = true;
            }
            else if (!prologue && _ambientOverridden) RestoreAmbient();

            bool under = false;
            foreach (Vector2 r in _fogRanges) if (t >= r.x && t < r.y) { under = true; break; }
            Camera cam = Camera.main;
            if (under && cam != null) under = cam.transform.position.y < _waterLevel;   // fog only while the camera is under the surface
            RenderSettings.fog = under || _fogWasOn;
            RenderSettings.fogMode = under ? FogMode.ExponentialSquared : _fogWasMode;
            Color dirty = decay < 0.5f ? Color.Lerp(_fogClean, _fogDirty, decay * 2f) : Color.Lerp(_fogDirty, _fogMurky, decay * 2f - 1f);
            RenderSettings.fogColor = under ? dirty : _fogWasColor;
            if (_decayLight != null && _decayLightBase >= 0f) _decayLight.intensity = _decayLightBase * Mathf.Lerp(1f, _decayLightMin, decay);
            float murky = t >= _closeReefRange.x && t < _closeReefRange.y ? _fogDensityCloseReef : _fogDensityMurky;
            RenderSettings.fogDensity = under ? Mathf.Lerp(_fogDensityClean, murky, decay) : _fogWasDensity;
        }

        private void RestoreAmbient()
        {
            if (!_ambientOverridden) return;
            RenderSettings.ambientMode = _ambientWasMode; RenderSettings.ambientLight = _ambientWasLight;
            _ambientOverridden = false;
        }

        private void SampleSky(float t, out float exposure, out Color tint)
        {
            exposure = 1f; tint = Color.white;
            if (_skyKeys == null || _skyKeys.Length == 0) return;
            if (t <= _skyKeys[0].time) { exposure = _skyKeys[0].exposure; tint = _skyKeys[0].tint; return; }
            for (int i = 0; i < _skyKeys.Length - 1; i++)
            {
                SkyKey a = _skyKeys[i], b = _skyKeys[i + 1];
                if (t >= a.time && t <= b.time)
                {
                    float u = b.time > a.time ? (t - a.time) / (b.time - a.time) : 0f;
                    exposure = Mathf.Lerp(a.exposure, b.exposure, u);
                    tint = Color.Lerp(a.tint, b.tint, u);
                    return;
                }
            }
            SkyKey last = _skyKeys[_skyKeys.Length - 1];
            exposure = last.exposure; tint = last.tint;
        }

#if UNITY_EDITOR
        public void EditorSetup(PlayableDirector director, Light sun, Material skybox)
        {
            _director = director;
            _sun = sun;
            _skybox = skybox;
        }

        public void EditorSetupDecayLight(Light light) => _decayLight = light;
#endif
    }
}
