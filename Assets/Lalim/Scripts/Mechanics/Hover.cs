using UnityEngine;

namespace Lalim.Mechanics
{
    /// <summary>
    /// Floats an object in place: a slow bob up and down round where it was placed, and an optional slow
    /// turn about its own up axis (the Tubod's crystal, Level 3 Zone 1).
    /// </summary>
    public class Hover : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _bob = 0.35f;        // metres up and down
        [SerializeField, Min(0.01f)] private float _period = 4.5f;   // seconds per bob
        [SerializeField] private float _spin = 8f;                   // degrees per second
        [SerializeField] private float _phase;

        private Vector3 _home;
        private Quaternion _rot;

        private void Awake()
        {
            _home = transform.localPosition;
            _rot = transform.localRotation;
        }

        private void Update()
        {
            float t = Time.time + _phase;
            // The bob is in world metres whatever the parent's scale.
            float scale = transform.parent != null ? Mathf.Max(0.0001f, transform.parent.lossyScale.y) : 1f;
            transform.localPosition = _home + Vector3.up * (Mathf.Sin(t * Mathf.PI * 2f / _period) * _bob / scale);
            transform.localRotation = _rot * Quaternion.Euler(0f, t * _spin, 0f);
        }

#if UNITY_EDITOR
        public void EditorSetup(float bob, float period, float spin) { _bob = bob; _period = period; _spin = spin; }
#endif
    }
}
