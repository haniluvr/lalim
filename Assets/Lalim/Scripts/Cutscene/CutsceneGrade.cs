using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering;

namespace Lalim.Cutscene
{
    /// <summary>
    /// The intro's colour grade per act (INTRO_CUTSCENE_SHOT_LIST.md, Lighting &amp; Post-Processing): one global
    /// Volume per look (the myth grade, golden hour, cabin night, storm, underwater, the close-up's shallow focus,
    /// the fading-out of shot 19), each weighted in by the Timeline's time with a short blend at its edges. It
    /// reads the director's time, so it holds with the cutscene's holds like everything else. Play mode only
    /// (changing the volumes in edit mode would keep marking the scene as changed).
    /// </summary>
    public class CutsceneGrade : MonoBehaviour
    {
        [Serializable]
        public struct Segment
        {
            public Volume volume;
            public float start, end;
            [Tooltip("Seconds it blends in over (0 = a cut).")]
            public float fadeIn;
            [Tooltip("Seconds it blends out over (0 = a cut).")]
            public float fadeOut;
        }

        [SerializeField] private PlayableDirector _director;
        [SerializeField] private Segment[] _segments = new Segment[0];

        private void Update()
        {
            if (_director == null) return;
            float t = (float)_director.time;
            foreach (Segment s in _segments)
            {
                if (s.volume == null) continue;
                float w = 0f;
                if (t >= s.start && t <= s.end)
                {
                    float inW = s.fadeIn > 0f ? Mathf.Clamp01((t - s.start) / s.fadeIn) : 1f;
                    float outW = s.fadeOut > 0f ? Mathf.Clamp01((s.end - t) / s.fadeOut) : 1f;
                    w = Mathf.SmoothStep(0f, 1f, Mathf.Min(inW, outW));
                }
                s.volume.weight = w;
                s.volume.enabled = w > 0.001f;
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(PlayableDirector director, Segment[] segments)
        {
            _director = director;
            _segments = segments;
        }
#endif
    }
}
