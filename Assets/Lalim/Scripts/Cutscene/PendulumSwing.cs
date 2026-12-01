using UnityEngine;
using UnityEngine.Playables;

namespace Lalim.Cutscene
{
    /// <summary>
    /// Swings this object round its own pivot like a hanging weight (the dinghy on the stern davit, the cabin
    /// lantern): two slow sines on its local x and z, gentle until <see cref="_roughFrom"/> on the intro Timeline,
    /// then hard and out of step with the boat (it sells the storm). Runs on game time, so it keeps swinging
    /// during line holds and freezes with Pause.
    /// </summary>
    public class PendulumSwing : MonoBehaviour
    {
        [SerializeField] private PlayableDirector _director;
        [SerializeField] private float _roughFrom = 105f;
        [SerializeField] private float _calmDegrees = 3f;
        [SerializeField] private float _roughDegrees = 16f;
        [SerializeField, Min(0.2f)] private float _calmPeriod = 3.4f;
        [SerializeField, Min(0.2f)] private float _roughPeriod = 1.9f;

        private Quaternion _base;
        private float _phase;

        private void Awake() => _base = transform.localRotation;

        private void Update()
        {
            float rough = _director != null ? Mathf.Clamp01(((float)_director.time - _roughFrom) * 0.5f + 0.5f) : 0f;
            _phase += Time.deltaTime * Mathf.PI * 2f / Mathf.Lerp(_calmPeriod, _roughPeriod, rough);
            float deg = Mathf.Lerp(_calmDegrees, _roughDegrees, rough);
            transform.localRotation = _base * Quaternion.Euler(deg * Mathf.Sin(_phase), 0f, deg * 0.6f * Mathf.Sin(_phase * 0.73f + 1.3f));
        }

#if UNITY_EDITOR
        public void EditorSetup(PlayableDirector director, float roughFrom, float calmDegrees, float roughDegrees)
        {
            _director = director;
            _roughFrom = roughFrom;
            _calmDegrees = calmDegrees;
            _roughDegrees = roughDegrees;
        }
#endif
    }
}
