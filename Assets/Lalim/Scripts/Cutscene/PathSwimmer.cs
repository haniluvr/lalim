using UnityEngine;

namespace Lalim.Cutscene
{
    /// <summary>
    /// Swims a character (Sirena, a Kataw) round a slow oval loop with a gentle bob, facing where it
    /// goes. The loop is centred on where the object was placed. Runs on game time.
    /// Pair with <see cref="StandInPose"/> set to the "Swim" state.
    /// </summary>
    public class PathSwimmer : MonoBehaviour
    {
        [SerializeField] private float _radiusX = 6f;
        [SerializeField] private float _radiusZ = 4f;
        [Tooltip("Degrees per second round the loop (negative = the other way).")]
        [SerializeField] private float _degreesPerSecond = 12f;
        [SerializeField] private float _phaseDegrees;
        [SerializeField] private float _bobHeight = 0.6f;
        [SerializeField] private float _bobSeconds = 4f;
        [Tooltip("Turn added to face the direction of travel, if the model's forward isn't +Z.")]
        [SerializeField] private float _modelYaw;

        private Vector3 _center;

        private void Awake() { _center = transform.position; }

        private void Update()
        {
            float a = (_phaseDegrees + Time.time * _degreesPerSecond) * Mathf.Deg2Rad;
            float bob = Mathf.Sin(Time.time * Mathf.PI * 2f / Mathf.Max(0.1f, _bobSeconds) + _phaseDegrees) * _bobHeight;
            Vector3 pos = _center + new Vector3(Mathf.Cos(a) * _radiusX, bob, Mathf.Sin(a) * _radiusZ);
            float dir = Mathf.Sign(_degreesPerSecond == 0f ? 1f : _degreesPerSecond);
            Vector3 tangent = new Vector3(-Mathf.Sin(a) * _radiusX, 0f, Mathf.Cos(a) * _radiusZ) * dir;
            transform.position = pos;
            if (tangent.sqrMagnitude > 1e-6f)
                transform.rotation = Quaternion.LookRotation(tangent.normalized, Vector3.up) * Quaternion.Euler(0f, _modelYaw, 0f);
        }

#if UNITY_EDITOR
        public void EditorSetup(float radiusX, float radiusZ, float degreesPerSecond, float phaseDegrees, float bobHeight, float modelYaw = 0f)
        {
            _radiusX = radiusX; _radiusZ = radiusZ; _degreesPerSecond = degreesPerSecond;
            _phaseDegrees = phaseDegrees; _bobHeight = bobHeight; _modelYaw = modelYaw;
        }
#endif
    }
}
