using UnityEngine;
using UnityEngine.Playables;

namespace Lalim.Cutscene
{
    /// <summary>
    /// Rocks the boat on the swell: heave, pitch and roll on slow sine waves. Calm through acts 1–2,
    /// rougher once the intro Timeline reaches the storm (<see cref="_stormFrom"/>), blending over a
    /// couple of seconds. Runs on game time (keeps moving during line holds; freezes with Pause).
    /// Everything parented under the boat (cabin, deck stand-ins, dinghy) moves with it.
    /// On top of that it rides the animated sea that's on (<see cref="WaveCachePlayer.Active"/>): it sits at
    /// the wave height under its bow, stern and sides and tilts with them, so storm crests lift it instead of
    /// passing through the hull.
    /// </summary>
    public class BoatBob : MonoBehaviour
    {
        [SerializeField] private PlayableDirector _director;
        [SerializeField] private float _stormFrom = 105f;
        [SerializeField] private float _blendSeconds = 2f;

        [Header("Calm")]
        [SerializeField] private float _calmHeave = 0.12f;
        [SerializeField] private float _calmPitch = 1.5f;
        [SerializeField] private float _calmRoll = 2.5f;
        [SerializeField] private float _calmPeriod = 6f;

        [Header("Storm")]
        [SerializeField] private float _stormHeave = 0.45f;
        [SerializeField] private float _stormPitch = 5f;
        [SerializeField] private float _stormRoll = 9f;
        [SerializeField] private float _stormPeriod = 3.5f;

        [Header("Riding the waves")]
        [Tooltip("How much of the sea's own motion the boat follows (0 = only the sine bob).")]
        [SerializeField, Range(0f, 1f)] private float _ride = 0.85f;
        [Tooltip("Where the hull is sampled, in the boat's space: half its length (bow / stern) and half its beam.")]
        [SerializeField] private float _halfLength = 5.5f;
        [SerializeField] private float _halfBeam = 2.0f;
        [SerializeField, Min(0.1f)] private float _rideSmoothing = 4f;
        private float _rideHeave, _ridePitch, _rideRoll;

        private Vector3 _basePos;
        private Quaternion _baseRot;
        private float _phase;

        private void Awake()
        {
            _basePos = transform.localPosition;
            _baseRot = transform.localRotation;
        }

        private void Update()
        {
            float storm = 0f;
            if (_director != null)
                storm = Mathf.Clamp01(((float)_director.time - _stormFrom) / Mathf.Max(0.01f, _blendSeconds) + 0.5f);

            float period = Mathf.Lerp(_calmPeriod, _stormPeriod, storm);
            _phase += Time.deltaTime * (Mathf.PI * 2f / Mathf.Max(0.1f, period));

            float heave = Mathf.Lerp(_calmHeave, _stormHeave, storm) * Mathf.Sin(_phase);
            float pitch = Mathf.Lerp(_calmPitch, _stormPitch, storm) * Mathf.Sin(_phase * 0.83f + 1.1f);
            float roll = Mathf.Lerp(_calmRoll, _stormRoll, storm) * Mathf.Sin(_phase * 0.67f + 2.3f);

            // the sea under the hull: its height at bow, stern and both sides
            // (the first sea on that reaches all four points: the prologue's surface is far away)
            WaveCachePlayer sea = null;
            float wantHeave = 0f, wantPitch = 0f, wantRoll = 0f;
            if (_ride > 0f)
            {
                Transform parent = transform.parent;
                Vector3 Base(Vector3 p) => parent != null ? parent.TransformPoint(_basePos + _baseRot * p) : _basePos + _baseRot * p;
                foreach (WaveCachePlayer w in WaveCachePlayer.Active)
                {
                    if (w == null || !w.isActiveAndEnabled) continue;
                    if (!w.TrySampleHeight(Base(Vector3.forward * _halfLength), out float bow) ||
                        !w.TrySampleHeight(Base(Vector3.back * _halfLength), out float stern) ||
                        !w.TrySampleHeight(Base(Vector3.left * _halfBeam), out float port) ||
                        !w.TrySampleHeight(Base(Vector3.right * _halfBeam), out float starboard)) continue;
                    sea = w;
                    float waterline = parent != null ? parent.TransformPoint(_basePos).y : _basePos.y;
                    wantHeave = (bow + stern + port + starboard) * 0.25f - waterline;
                    wantPitch = -Mathf.Atan2(bow - stern, _halfLength * 2f) * Mathf.Rad2Deg;
                    wantRoll = Mathf.Atan2(starboard - port, _halfBeam * 2f) * Mathf.Rad2Deg;   // +z lifts starboard
                    break;
                }
            }
            float k = 1f - Mathf.Exp(-_rideSmoothing * Time.deltaTime);
            _rideHeave = Mathf.Lerp(_rideHeave, wantHeave, k);
            _ridePitch = Mathf.Lerp(_ridePitch, wantPitch, k);
            _rideRoll = Mathf.Lerp(_rideRoll, wantRoll, k);
            float bob = 1f - _ride * (sea != null ? 0.6f : 0f);   // the sine bob eases back while the sea leads

            transform.localPosition = _basePos + new Vector3(0f, heave * bob + _rideHeave * _ride, 0f);
            transform.localRotation = _baseRot * Quaternion.Euler(pitch * bob + _ridePitch * _ride, 0f, roll * bob + _rideRoll * _ride);
        }

#if UNITY_EDITOR
        public void EditorSetup(PlayableDirector director, float stormFrom, float halfLength = 5.5f, float halfBeam = 2.0f)
        {
            _director = director;
            _stormFrom = stormFrom;
            _halfLength = halfLength;
            _halfBeam = halfBeam;
        }
#endif
    }
}
