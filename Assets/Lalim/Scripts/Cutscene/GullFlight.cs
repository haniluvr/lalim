using UnityEngine;

namespace Lalim.Cutscene
{
    /// <summary>
    /// A seabird (acts 1, the gulls by the boat and the flock round the island): circles slowly round a point high over
    /// the water, banking into the turn. A modelled bird (bird.fbx) plays its own looping flap, desynced per bird; the
    /// old blockout gull flaps its two wing children ("Wing_L" / "Wing_R") instead.
    /// </summary>
    public class GullFlight : MonoBehaviour
    {
        [SerializeField] private Vector3 _centre;
        [SerializeField] private float _radius = 20f;
        [SerializeField] private float _degreesPerSecond = 9f;
        [SerializeField] private float _phase;
        [SerializeField] private float _bob = 1.2f;

        private Transform _left, _right;

        private void Awake()
        {
            _left = transform.Find("Wing_L");
            _right = transform.Find("Wing_R");
        }

        // a modelled bird (bird.fbx): its own looping flap, each bird at its own point in the beat and a little faster
        // or slower, so a flock never flaps in step
        private void Start()
        {
            var anim = GetComponentInChildren<Animation>();
            if (anim == null || anim.clip == null) return;
            anim.wrapMode = WrapMode.Loop;
            anim.Play(anim.clip.name);
            AnimationState st = anim[anim.clip.name];
            if (st == null) return;
            st.time = Mathf.Repeat(_phase * 0.013f, 1f) * anim.clip.length;
            st.speed = 0.8f + Mathf.Repeat(_phase * 0.0071f, 0.45f);
        }

        private void Update()
        {
            float a = (_phase + Time.time * _degreesPerSecond) * Mathf.Deg2Rad;
            Vector3 p = _centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * _radius + Vector3.up * Mathf.Sin(Time.time * 0.7f + _phase) * _bob;
            Vector3 ahead = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * Mathf.Sign(_degreesPerSecond);
            transform.position = p;
            transform.rotation = Quaternion.LookRotation(ahead, Vector3.up) * Quaternion.Euler(0f, 0f, -12f * Mathf.Sign(_degreesPerSecond));
            // a few quick beats, then a glide
            float cycle = Mathf.Repeat(Time.time * 0.45f + _phase * 0.01f, 1f);
            float flap = cycle < 0.45f ? Mathf.Sin(cycle / 0.45f * Mathf.PI * 6f) * 35f : 8f;
            if (_left != null) _left.localRotation = Quaternion.Euler(0f, 0f, flap);
            if (_right != null) _right.localRotation = Quaternion.Euler(0f, 0f, -flap);
        }

#if UNITY_EDITOR
        public void EditorSetup(Vector3 centre, float radius, float degreesPerSecond, float phase)
        {
            _centre = centre;
            _radius = radius;
            _degreesPerSecond = degreesPerSecond;
            _phase = phase;
        }
#endif
    }
}
