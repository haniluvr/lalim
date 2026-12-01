using UnityEngine;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// A pale sediment crust on the floor of Yúmud's pool (Quiet Dive). Swimming low over it stirs
    /// the silt beneath. Its rim glows a faint red (the Kataw sea-glass outline) so it can be read
    /// from a distance; it darkens for a moment when touched.
    /// </summary>
    public class FragileCrust : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] private float _radius = 4f;
        [Tooltip("Swimming lower than this above the crust counts as touching it.")]
        [SerializeField, Min(0.5f)] private float _touchHeight = 2.2f;
        [SerializeField] private Renderer _rim;

        private MaterialPropertyBlock _block;
        private float _crackedUntil;
        private Color _override;
        private bool _hasOverride;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color Outline = new Color(0.9f, 0.25f, 0.18f) * 0.6f;

        public float Radius => _radius;

        public bool Touching(Vector3 p)
        {
            Vector3 d = p - transform.position;
            float up = d.y;
            d.y = 0f;
            return d.magnitude <= _radius && up < _touchHeight;
        }

        public void Crack() => _crackedUntil = Time.time + 1.2f;

        public void Glow(Color c) { _override = c; _hasOverride = true; }
        public void ClearGlow() => _hasOverride = false;

        private void Update()
        {
            if (_rim == null) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            Color c = _hasOverride ? _override : Outline;
            if (Time.time < _crackedUntil) c = new Color(1f, 0.15f, 0.1f) * (1.5f + Mathf.Sin(Time.time * 20f));
            _rim.GetPropertyBlock(_block);
            _block.SetColor(EmissionId, c);
            _rim.SetPropertyBlock(_block);
        }

#if UNITY_EDITOR
        public void EditorSetup(float radius, Renderer rim)
        {
            _radius = radius;
            _rim = rim;
        }
#endif
    }
}
