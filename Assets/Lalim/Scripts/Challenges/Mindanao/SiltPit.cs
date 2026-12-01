using UnityEngine;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// A settling pit for Silt Wake (Level 3): a dark hollow ringed with stones. One silt cloud
    /// pushed inside its ring sinks into it and stays. DDA sets the ring's size.
    /// </summary>
    public class SiltPit : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float _radius = 4.5f;
        [Tooltip("Scaled with the radius (the hollow and its ring of stones), authored for 4.5 m.")]
        [SerializeField] private Transform _visual;
        [SerializeField] private Renderer _hollow;

        private const float AuthoredRadius = 4.5f;

        public float Radius => _radius;
        public bool Filled { get; private set; }

        public void SetRadius(float metres)
        {
            _radius = Mathf.Max(1f, metres);
            if (_visual != null) { float s = _radius / AuthoredRadius; _visual.localScale = new Vector3(s, 1f, s); }
        }

        public bool Contains(Vector3 p)
        {
            Vector3 d = p - transform.position; d.y = 0f;
            return d.magnitude <= _radius;
        }

        public void Fill(bool filled)
        {
            Filled = filled;
            if (_hollow != null)
            {
                var block = new MaterialPropertyBlock();
                _hollow.GetPropertyBlock(block);
                block.SetColor("_BaseColor", filled ? new Color(0.36f, 0.31f, 0.24f) : new Color(0.03f, 0.03f, 0.04f));
                _hollow.SetPropertyBlock(block);
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(Transform visual, Renderer hollow)
        {
            _visual = visual;
            _hollow = hollow;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.2f, 0.25f);
            Gizmos.DrawWireSphere(transform.position, _radius);
        }
#endif
    }
}
