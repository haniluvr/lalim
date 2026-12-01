using UnityEngine;
using UnityEngine.Rendering;

namespace Lalim.Mechanics
{
    /// <summary>
    /// Cave levels: while there is rock between the diver and the water surface (a ray straight up
    /// hits a collider), the sun dims, the ambient light drops and the water colour darkens.
    /// Under an opening (a skylight shaft, the blue hole, the cave mouth) the ray reaches the
    /// surface and the light comes back. The shafts' own lights are left alone.
    ///
    /// Same rules as <see cref="ShaftDarkness"/>: runs in LateUpdate on top of whatever else sets
    /// fog and lights this frame, and puts everything back once the diver is out.
    /// </summary>
    public class CaveDarkness : MonoBehaviour
    {
        [Tooltip("World height of the water surface the ray checks up to.")]
        [SerializeField] private float _surfaceY;
        [Tooltip("How dark it gets under rock (0 = no change, 1 = sun and ambient fully out).")]
        [SerializeField, Range(0f, 1f)] private float _darkness = 0.85f;
        [Tooltip("How far the water colour goes toward black under rock (scaled by Darkness).")]
        [SerializeField, Range(0f, 1f)] private float _fogDarkening = 0.8f;
        [SerializeField, Min(0.1f)] private float _blendPerSecond = 0.8f;
        [Tooltip("Thickness of the overhead check, so a hairline gap between rocks doesn't count as open.")]
        [SerializeField, Min(0f)] private float _probeRadius = 0.5f;
        [SerializeField] private LayerMask _rockLayers = Physics.DefaultRaycastLayers;
        [Tooltip("The sun. Empty = RenderSettings.sun, else the first directional light.")]
        [SerializeField] private Light _sun;

        private float _k;
        private bool _applied;

        private Color _baseFog, _lastFog;
        private SphericalHarmonicsL2 _baseProbe, _lastProbe;
        private float _baseSun, _lastSun;

        /// <summary>0 = open water, 1 = as dark as this cave gets.</summary>
        public float Darkness => _k;

        private void Start()
        {
            if (_sun == null) _sun = RenderSettings.sun;
            if (_sun == null)
                foreach (Light l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                    if (l.type == LightType.Directional) { _sun = l; break; }
        }

        private void LateUpdate()
        {
            _k = Mathf.MoveTowards(_k, TargetDarkness(), Time.deltaTime * _blendPerSecond);
            if (_k <= 0f)
            {
                if (_applied) Restore();
                return;
            }
            Apply(_k);
        }

        private float TargetDarkness()
        {
            Transform who = PlayerController.Instance != null ? PlayerController.Instance.transform : (Camera.main != null ? Camera.main.transform : null);
            if (who == null) return 0f;
            Vector3 p = who.position + Vector3.up * 1f;
            float up = _surfaceY - p.y;
            if (up <= 0f) return 0f;
            bool underRock = _probeRadius > 0f
                ? Physics.SphereCast(p, _probeRadius, Vector3.up, out _, up, _rockLayers, QueryTriggerInteraction.Ignore)
                : Physics.Raycast(p, Vector3.up, up, _rockLayers, QueryTriggerInteraction.Ignore);
            return underRock ? _darkness : 0f;
        }

        private void Apply(float k)
        {
            // Anything changed by someone else since our last write becomes the new "lit" value.
            if (!_applied || RenderSettings.fogColor != _lastFog) _baseFog = RenderSettings.fogColor;
            if (!_applied || RenderSettings.ambientProbe != _lastProbe) _baseProbe = RenderSettings.ambientProbe;
            if (_sun != null && (!_applied || !Mathf.Approximately(_sun.intensity, _lastSun))) _baseSun = _sun.intensity;

            _lastFog = Color.Lerp(_baseFog, Color.black, k * _fogDarkening);
            _lastProbe = _baseProbe * (1f - k);
            RenderSettings.fogColor = _lastFog;
            RenderSettings.ambientProbe = _lastProbe;
            if (_sun != null)
            {
                _lastSun = _baseSun * (1f - k);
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
            _k = 0f;
        }
    }
}
