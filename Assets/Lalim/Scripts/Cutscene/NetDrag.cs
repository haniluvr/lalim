using UnityEngine;

namespace Lalim.Cutscene
{
    /// <summary>
    /// Drives the "Lalim/Net Drag" shader from the net's own motion: how fast and which way it is being towed sets how
    /// far its belly trails behind (a damped spring, so it swings back when the tow starts and overshoots a little as
    /// it settles), and where its tow corners are sets what counts as "hanging". Cheap enough for phones: the bending
    /// is in the vertex stage, there is no cloth simulation.
    /// </summary>
    public class NetDrag : MonoBehaviour
    {
        [SerializeField] private Renderer _renderer;
        [Tooltip("Metres the belly trails per m/s of tow.")]
        [SerializeField] private float _lagPerSpeed = 0.55f;
        [SerializeField] private float _maxLag = 3f;
        [Tooltip("Spring that pulls the trail toward where the tow speed says it should be.")]
        [SerializeField] private float _stiffness = 14f;
        [SerializeField] private float _damping = 5f;
        [Tooltip("How far the belly hangs under the tow corners, in metres (after scaling).")]
        [SerializeField] private float _depth = 2.4f;

        private static readonly int DragDirId = Shader.PropertyToID("_DragDir");
        private static readonly int LagId = Shader.PropertyToID("_Lag");
        private static readonly int TopYId = Shader.PropertyToID("_TopY");
        private static readonly int DepthId = Shader.PropertyToID("_Depth");

        private MaterialPropertyBlock _block;
        private Vector3 _last;
        private Vector3 _dir = Vector3.forward;
        private float _lag, _lagVelocity;
        private bool _started;

        private void OnEnable() { _started = false; _lag = 0f; _lagVelocity = 0f; }

        private void LateUpdate()
        {
            if (_renderer == null) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector3 pos = transform.position;
            Vector3 v = _started ? (pos - _last) / dt : Vector3.zero;
            _last = pos; _started = true;
            v.y = 0f;
            float speed = Mathf.Min(v.magnitude, 12f);   // a jump on the Timeline is not a tow
            if (speed > 0.05f) _dir = Vector3.Slerp(_dir, v.normalized, 1f - Mathf.Exp(-6f * dt));

            float want = Mathf.Min(speed * _lagPerSpeed, _maxLag);
            _lagVelocity += ((want - _lag) * _stiffness - _lagVelocity * _damping) * dt;
            _lag += _lagVelocity * dt;

            _renderer.GetPropertyBlock(_block);
            _block.SetVector(DragDirId, new Vector4(_dir.x, 0f, _dir.z, 0f));
            _block.SetFloat(LagId, _lag);
            _block.SetFloat(TopYId, pos.y);
            _block.SetFloat(DepthId, _depth);
            _renderer.SetPropertyBlock(_block);
        }

#if UNITY_EDITOR
        public void EditorSetup(Renderer renderer, float depth)
        {
            _renderer = renderer;
            _depth = depth;
        }
#endif
    }
}
