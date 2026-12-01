using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.Universal;

namespace Lalim.Mechanics
{
    /// <summary>
    /// Moving caustics on the seabed: the bright, wobbling lines that surface waves focus sunlight into.
    ///
    /// The Low Poly Ocean pack draws them in its own built-in-pipeline shaders, which URP can't use, so here
    /// they ride on the sun instead: every frame a small shader (Hidden/Lalim/Caustics Cookie) draws one tile
    /// of the pattern into a render texture, and the sun wears it as its light cookie, tiled every
    /// <see cref="_tileSize"/> metres. Everything the sun lights (sand, rocks, plants, the diver) gets the
    /// lines, and shadows stay dark, the way it looks underwater.
    ///
    /// Runtime only: in edit mode the sun stays plain, so the scene never saves a reference to the texture.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class SeabedCaustics : MonoBehaviour
    {
        [SerializeField] private Shader _shader;
        [SerializeField] private Texture2D _causticsTex;
        [SerializeField] private Texture2D _flowTex;

        [Tooltip("Metres of seabed one tile of the pattern covers (the pattern repeats this often).")]
        [SerializeField, Min(1f)] private float _tileSize = 20f;
        [Tooltip("Pixels per side of the pattern texture.")]
        [SerializeField] private int _resolution = 512;

        [Tooltip("Sunlight between the lines (1 = unchanged).")]
        [SerializeField, Range(0f, 1.5f)] private float _base = 0.65f;
        [Tooltip("How much brighter the lines are.")]
        [SerializeField, Range(0f, 4f)] private float _gain = 2.4f;
        [SerializeField, Min(0f)] private float _speed = 1f;
        [SerializeField, Range(0f, 1f)] private float _flowIntensity = 0.3f;

        [Tooltip("Optional: the caustics fade out while the camera is inside this renderer's bounds (a cave).")]
        [SerializeField] private Renderer _quietInside;
        [SerializeField, Min(0.01f)] private float _fadeSeconds = 1.5f;

        [Tooltip("Deeper water gets weaker caustics: full while the camera is above this height...")]
        [SerializeField] private float _fullAboveY;
        [Tooltip("...and none once it is below this one. Equal heights: no fading with depth.")]
        [SerializeField] private float _goneBelowY;

        private Light _light;
        private UniversalAdditionalLightData _lightData;
        private RenderTexture _cookie;
        private Material _material;
        private Texture _oldCookie;
        private Vector2 _oldSize;
        private float _strength = 1f;

        private static readonly int CausticsTexId = Shader.PropertyToID("_CausticsTex");
        private static readonly int FlowTexId = Shader.PropertyToID("_FlowTex");
        private static readonly int FlowIntensityId = Shader.PropertyToID("_FlowIntensity");
        private static readonly int BaseId = Shader.PropertyToID("_Base");
        private static readonly int GainId = Shader.PropertyToID("_Gain");
        private static readonly int TimeId = Shader.PropertyToID("_Time2");
        private static readonly int TileMetersId = Shader.PropertyToID("_TileMeters");

        public float TileSize => _tileSize;

        private void OnEnable()
        {
            if (_shader == null) _shader = Shader.Find("Hidden/Lalim/Caustics Cookie");
            if (_shader == null || !_shader.isSupported || _causticsTex == null) { enabled = false; return; }

            _light = GetComponent<Light>();
            _lightData = GetComponent<UniversalAdditionalLightData>();

            // Half float so the lines can be brighter than plain sunlight; plain 8-bit where that's missing.
            GraphicsFormat format = SystemInfo.IsFormatSupported(GraphicsFormat.R16_SFloat, GraphicsFormatUsage.Render)
                ? GraphicsFormat.R16_SFloat : GraphicsFormat.R8G8B8A8_UNorm;
            _cookie = new RenderTexture(_resolution, _resolution, GraphicsFormat.None, GraphicsFormat.None)
            {
                graphicsFormat = format,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                useMipMap = true,
                autoGenerateMips = true,
                name = "SeabedCaustics",
                hideFlags = HideFlags.HideAndDontSave,
            };
            _cookie.Create();

            _material = new Material(_shader) { hideFlags = HideFlags.HideAndDontSave };
            _material.SetTexture(CausticsTexId, _causticsTex);
            _material.SetTexture(FlowTexId, _flowTex != null ? _flowTex : Texture2D.grayTexture);

            _oldCookie = _light.cookie;
            if (_lightData != null) { _oldSize = _lightData.lightCookieSize; _lightData.lightCookieSize = new Vector2(_tileSize, _tileSize); }
            _strength = Target();
            Draw();
            _light.cookie = _cookie;
        }

        private void OnDisable()
        {
            if (_light != null && _light.cookie == _cookie) _light.cookie = _oldCookie;
            if (_lightData != null && _cookie != null) _lightData.lightCookieSize = _oldSize;
            if (_cookie != null) { _cookie.Release(); Destroy(_cookie); _cookie = null; }
            if (_material != null) { Destroy(_material); _material = null; }
        }

        private bool Quiet()
        {
            if (_quietInside == null || !_quietInside.gameObject.activeInHierarchy) return false;
            Camera cam = Camera.main;
            return cam != null && _quietInside.bounds.Contains(cam.transform.position);
        }

        /// <summary>1 in the shallows, 0 in the deep (see _fullAboveY / _goneBelowY), eased.</summary>
        private float DepthStrength()
        {
            Camera cam = Camera.main;
            if (cam == null || _fullAboveY <= _goneBelowY) return 1f;
            float t = Mathf.InverseLerp(_goneBelowY, _fullAboveY, cam.transform.position.y);
            return t * t * (3f - 2f * t);
        }

        private float Target() => Quiet() ? 0f : DepthStrength();

        private void Update()
        {
            _strength = Mathf.MoveTowards(_strength, Target(), Time.unscaledDeltaTime / _fadeSeconds);
            Draw();
        }

        private void Draw()
        {
            if (_cookie == null || _material == null) return;
            // Faded out, the cookie is plain white: base 1, no lines.
            _material.SetFloat(BaseId, Mathf.Lerp(1f, _base, _strength));
            _material.SetFloat(GainId, _gain * _strength);
            _material.SetFloat(FlowIntensityId, _flowIntensity);
            _material.SetFloat(TileMetersId, _tileSize);
            _material.SetFloat(TimeId, Lalim.Core.PauseClock.Time * _speed);
            Graphics.Blit(null, _cookie, _material);
        }

#if UNITY_EDITOR
        public void EditorSetup(Shader shader, Texture2D caustics, Texture2D flow, Renderer quietInside,
                                float fullAboveY = 0f, float goneBelowY = 0f)
        {
            _fullAboveY = fullAboveY;
            _goneBelowY = goneBelowY;
            _shader = shader;
            _causticsTex = caustics;
            _flowTex = flow;
            _quietInside = quietInside;
        }
#endif
    }
}
