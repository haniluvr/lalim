using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

namespace Lalim.Cutscene
{
    /// <summary>
    /// Moves this object along keyframes timed to the intro Timeline (camera dollies and push-ins,
    /// characters walking, falling, sinking). It reads the PlayableDirector's time, so it holds when
    /// the cutscene holds on a line and freezes with Pause / Settings, exactly like the Timeline.
    /// Between keys it eases (smoothstep). A key can aim the object at a point instead of using its
    /// own rotation (used by cameras), and roll it (a Dutch angle).
    /// With <see cref="_curve"/> on, the keys are one smooth move instead: eased only at the first and last key,
    /// passing through the ones between on a curve without stopping (an orbit, a rise through the surface).
    /// </summary>
    [ExecuteAlways]
    public class CutsceneKeyframes : MonoBehaviour
    {
        [Serializable]
        public struct Key
        {
            public float time;
            public Vector3 position;
            public Vector3 euler;
            public bool aim;           // true: face lookAt instead of using euler
            public Vector3 lookAt;
            public float roll;         // degrees round the view axis, on top of the aim (a Dutch angle)
        }

        [SerializeField] private PlayableDirector _director;
        [Tooltip("Positions/rotations are in the parent's space (actors on the bobbing boat) or world space (cameras).")]
        [SerializeField] private bool _local = true;
        [SerializeField] private List<Key> _keys = new List<Key>();
        [Tooltip("One smooth move through all the keys (eased at the ends only), instead of easing in and out of each key.")]
        [SerializeField] private bool _curve;

        private static readonly List<CutsceneKeyframes> All = new List<CutsceneKeyframes>();

        private void OnEnable() { if (!All.Contains(this)) All.Add(this); Apply(); }
        private void OnDisable() { All.Remove(this); }
        private void Update() { Apply(); }

        /// <summary>Editor previews call this after evaluating the Timeline by hand.</summary>
        public static void ApplyAll()
        {
            foreach (CutsceneKeyframes k in All) if (k != null) k.Apply();
        }

        public void Apply()
        {
            if (_director == null || _keys.Count == 0) return;
            float t = (float)_director.time;
            if (_curve && _keys.Count > 2) { ApplyCurve(t); return; }

            Key a = _keys[0], b = _keys[0];
            if (t >= _keys[_keys.Count - 1].time) a = b = _keys[_keys.Count - 1];
            else if (t > _keys[0].time)
            {
                for (int i = 0; i < _keys.Count - 1; i++)
                {
                    if (t >= _keys[i].time && t <= _keys[i + 1].time) { a = _keys[i]; b = _keys[i + 1]; break; }
                }
            }
            float span = b.time - a.time;
            float u = span > 0.0001f ? Mathf.SmoothStep(0f, 1f, (t - a.time) / span) : 0f;

            Vector3 pos = Vector3.LerpUnclamped(a.position, b.position, u);
            Quaternion rot;
            if (a.aim || b.aim)
            {
                Vector3 look = Vector3.LerpUnclamped(a.aim ? a.lookAt : b.lookAt, b.aim ? b.lookAt : a.lookAt, u);
                Vector3 dir = look - pos;
                rot = dir.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : transform.rotation;
            }
            else rot = Quaternion.Slerp(Quaternion.Euler(a.euler), Quaternion.Euler(b.euler), u);
            rot *= Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(a.roll, b.roll, u));
            Set(pos, rot);
        }

        /// <summary>The keys as one move: time eased over the whole span, positions on a Catmull-Rom curve.</summary>
        private void ApplyCurve(float t)
        {
            float t0 = _keys[0].time, t1 = _keys[_keys.Count - 1].time;
            float te = t0 + Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(t0, t1, t)) * (t1 - t0);
            int i = 0;
            while (i < _keys.Count - 2 && te > _keys[i + 1].time) i++;
            Key a = _keys[i], b = _keys[i + 1];
            float u = b.time > a.time ? Mathf.Clamp01((te - a.time) / (b.time - a.time)) : 0f;
            Vector3 p0 = _keys[Mathf.Max(0, i - 1)].position, p3 = _keys[Mathf.Min(_keys.Count - 1, i + 2)].position;
            Vector3 pos = CatmullRom(p0, a.position, b.position, p3, u);
            Quaternion rot;
            if (a.aim || b.aim)
            {
                Vector3 look = Vector3.LerpUnclamped(a.aim ? a.lookAt : b.lookAt, b.aim ? b.lookAt : a.lookAt, u);
                Vector3 dir = look - pos;
                rot = dir.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : transform.rotation;
            }
            else rot = Quaternion.Slerp(Quaternion.Euler(a.euler), Quaternion.Euler(b.euler), u);
            rot *= Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(a.roll, b.roll, u));
            Set(pos, rot);
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u)
        {
            float u2 = u * u, u3 = u2 * u;
            return 0.5f * (2f * p1 + (p2 - p0) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 + (3f * p1 - p0 - 3f * p2 + p3) * u3);
        }

        private void Set(Vector3 pos, Quaternion rot)
        {
            if (_local) { transform.localPosition = pos; transform.localRotation = rot; }
            else { transform.position = pos; transform.rotation = rot; }
        }

#if UNITY_EDITOR
        public void EditorSetup(PlayableDirector director, bool local, List<Key> keys, bool curve = false)
        {
            _director = director;
            _local = local;
            _curve = curve;
            _keys = keys;
            _keys.Sort((x, y) => x.time.CompareTo(y.time));
        }
#endif
    }
}
