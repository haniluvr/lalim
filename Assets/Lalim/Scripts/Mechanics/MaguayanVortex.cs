using UnityEngine;

namespace Lalim.Mechanics
{
    /// <summary>
    /// The swirl of the Maguayan portal (the funnel in the temple's central bowl, Lalim/Vortex Swirl).
    /// Turns the two copies of the galaxy texture at their own speeds. The angles only ever grow, so the
    /// spin loops seamlessly; <see cref="Boost"/> speeds it up while the portal pulls the player in.
    /// Put it on the funnel's renderer.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class MaguayanVortex : MonoBehaviour
    {
        [Tooltip("Degrees per second for each texture layer (negative turns clockwise seen from above).")]
        [SerializeField] private float _spinA = -35f;
        [SerializeField] private float _spinB = -17f;
        [SerializeField, Min(0.01f)] private float _openSeconds = 1.5f;

        private static readonly int AngleAId = Shader.PropertyToID("_AngleA");
        private static readonly int AngleBId = Shader.PropertyToID("_AngleB");
        private static readonly int OpenId = Shader.PropertyToID("_Open");
        private Renderer _renderer;
        private MaterialPropertyBlock _block;
        private float _a, _b, _open;

        /// <summary>Spin multiplier (1 = idle).</summary>
        public float Boost { get; set; } = 1f;

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
            _b = 1.7f;   // the two layers start apart so they don't line up
        }

        private void OnEnable() => _open = 0f;

        private void Update()
        {
            float dt = Time.deltaTime;
            _a = Mathf.Repeat(_a + _spinA * Boost * Mathf.Deg2Rad * dt, Mathf.PI * 2f);
            _b = Mathf.Repeat(_b + _spinB * Boost * Mathf.Deg2Rad * dt, Mathf.PI * 2f);
            _open = Mathf.MoveTowards(_open, 1f, dt / _openSeconds);
            _renderer.GetPropertyBlock(_block);
            _block.SetFloat(AngleAId, _a);
            _block.SetFloat(AngleBId, _b);
            _block.SetFloat(OpenId, Mathf.SmoothStep(0f, 1f, _open));
            _renderer.SetPropertyBlock(_block);
        }
    }
}
