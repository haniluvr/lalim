using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;

namespace Lalim.Cutscene
{
    /// <summary>
    /// The storm's lightning and the cutscene's jolts, at set times on the intro Timeline:
    ///  - Each flash: the flash lights (a cold directional light outside, a light at the cabin's portholes) and
    ///    the sky (<see cref="CutsceneEnvironment.Flash"/>) burst bright and fall back over a quarter second, with a
    ///    double flicker, and the camera takes a small jolt.
    ///  - Jolts: a stronger shake on a beat (waking to the alarm in shot 8, the wave over the deck, the splash).
    /// It reads the director's time and fires each beat once as the time passes it (again after a jump back),
    /// so it holds and pauses with the cutscene. The jolts are Cinemachine impulses (every shot camera listens).
    /// </summary>
    public class CutsceneLightning : MonoBehaviour
    {
        [System.Serializable]
        public struct Jolt
        {
            public float time;
            public float force;
        }

        [SerializeField] private PlayableDirector _director;
        [SerializeField] private Light[] _flashLights = new Light[0];
        [SerializeField] private float[] _flashIntensity = new float[0];
        [SerializeField] private float[] _flashTimes = new float[0];
        [SerializeField] private Jolt[] _jolts = new Jolt[0];
        [SerializeField] private CinemachineImpulseSource _impulse;
        [SerializeField, Min(0f)] private float _skyFlash = 1.6f;
        [SerializeField, Min(0.05f)] private float _flashSeconds = 0.35f;
        [SerializeField, Min(0f)] private float _flashJolt = 0.25f;

        private float _last = -1f;
        private float _flashAt = -100f;

        private void OnDisable()
        {
            CutsceneEnvironment.Flash = 0f;
            foreach (Light l in _flashLights) if (l != null) l.intensity = 0f;
        }

        private void Update()
        {
            if (_director == null) return;
            float t = (float)_director.time;
            if (t < _last) _last = t - 0.001f;   // jumped back: beats fire again
            foreach (float f in _flashTimes)
                if (_last < f && t >= f) { _flashAt = Time.time; Shake(_flashJolt); }
            foreach (Jolt j in _jolts)
                if (_last < j.time && t >= j.time) Shake(j.force);
            _last = t;

            // a bright strike that falls away, with a second flicker
            float age = Time.time - _flashAt;
            float k = 0f;
            if (age >= 0f && age < _flashSeconds)
            {
                float u = age / _flashSeconds;
                k = Mathf.Max(1f - u * 2.2f, 0f) + (u > 0.45f && u < 0.7f ? 0.6f * (1f - (u - 0.45f) / 0.25f) : 0f);
            }
            CutsceneEnvironment.Flash = k * _skyFlash;
            for (int i = 0; i < _flashLights.Length; i++)
            {
                if (_flashLights[i] == null) continue;
                float max = i < _flashIntensity.Length ? _flashIntensity[i] : 3f;
                _flashLights[i].intensity = k * max;
                _flashLights[i].enabled = k > 0.001f;
            }
        }

        private void Shake(float force)
        {
            if (_impulse != null && force > 0f) _impulse.GenerateImpulseWithForce(force);
        }

#if UNITY_EDITOR
        public void EditorSetup(PlayableDirector director, Light[] lights, float[] intensities, float[] flashTimes, Jolt[] jolts, CinemachineImpulseSource impulse)
        {
            _director = director;
            _flashLights = lights;
            _flashIntensity = intensities;
            _flashTimes = flashTimes;
            _jolts = jolts;
            _impulse = impulse;
        }
#endif
    }
}
