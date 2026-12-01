using UnityEngine;
using UnityEngine.Playables;

namespace Lalim.Cutscene
{
    /// <summary>
    /// Heaves a part back and forth about one of its local axes on the director's clock, by
    /// <c>a1·sin(2π·u) + a2·sin(4π·u + 0.5)</c> degrees, u = (t − <see cref="_origin"/>) / <see cref="_period"/>: the
    /// storm's ship's wheel, in step with the captain's Captain_Steer clip (same curve, same period, cued at the same
    /// time) so his hands stay on its spokes. Still before <see cref="_from"/>.
    /// </summary>
    [ExecuteAlways]
    public class CutsceneSpin : MonoBehaviour
    {
        [SerializeField] private PlayableDirector _director;
        [SerializeField] private Vector3 _axis = Vector3.forward;
        [SerializeField] private float _from = 105f, _origin = 119.6f, _period = 2.4f;
        [SerializeField] private float _a1 = 30f, _a2 = 10f;
        [SerializeField] private Quaternion _rest = Quaternion.identity;

        private void LateUpdate()
        {
            if (_director == null) return;
            float t = (float)_director.time;
            float deg = 0f;
            if (t >= _from)
            {
                float u = (t - _origin) / Mathf.Max(0.05f, _period);
                deg = _a1 * Mathf.Sin(2f * Mathf.PI * u) + _a2 * Mathf.Sin(4f * Mathf.PI * u + 0.5f);
            }
            transform.localRotation = _rest * Quaternion.AngleAxis(deg, _axis);
        }

#if UNITY_EDITOR
        public void EditorSetup(PlayableDirector director, Vector3 axis, float from, float origin, float period, float a1, float a2)
        {
            _director = director; _axis = axis.normalized; _from = from; _origin = origin; _period = period; _a1 = a1; _a2 = a2;
            _rest = transform.localRotation;
        }
#endif
    }
}
