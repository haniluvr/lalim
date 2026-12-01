using UnityEngine;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// A living coral head in the way of the silt (Silt Wake, Level 3). A cloud that drifts or is
    /// pushed onto it smothers it: it greys out and stays grey until the round restarts.
    /// </summary>
    public class SiltCoralHead : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] private float _radius = 3f;

        private Renderer[] _renderers;
        private MaterialPropertyBlock _block;

        public float Radius => _radius;
        public bool Smothered { get; private set; }

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _block = new MaterialPropertyBlock();
        }

        public void Smother()
        {
            Smothered = true;
            if (_renderers == null) Awake();
            foreach (Renderer r in _renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor("_BaseColor", new Color(0.42f, 0.4f, 0.37f));
                _block.SetColor("_Color", new Color(0.42f, 0.4f, 0.37f));
                r.SetPropertyBlock(_block);
            }
        }

        public void Restore()
        {
            Smothered = false;
            if (_renderers == null) Awake();
            foreach (Renderer r in _renderers) if (r != null) r.SetPropertyBlock(null);
        }

#if UNITY_EDITOR
        public void EditorSetup(float radius) => _radius = radius;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.35f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, _radius);
        }
#endif
    }
}
