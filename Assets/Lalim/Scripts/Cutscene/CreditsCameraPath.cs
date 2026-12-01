using UnityEngine;

namespace Lalim.Cutscene
{
    /// <summary>
    /// Glides the camera through the credits scene, the way ABZÛ's end credits drift through the reef.
    /// The path is two lists of empty objects under this one: <see cref="points"/> (where the camera is) and
    /// <see cref="lookTargets"/> (what it looks at), one look target per point. Both are joined by Catmull-Rom
    /// curves and travelled over <see cref="duration"/> seconds, easing in at the start and out at the end. Each point
    /// can set how fast the camera goes there (<see cref="pointSpeeds"/>, relative: 0.5 is half the average,
    /// so tight places like the temple can be slower while the total time stays the same). Move the points in
    /// the Scene view to reshape the path; the gizmos show it.
    /// </summary>
    public class CreditsCameraPath : MonoBehaviour
    {
        [Tooltip("The camera to move (the Main Camera when empty).")]
        public Camera target;
        [Tooltip("Where the camera is, in order.")]
        public Transform[] points;
        [Tooltip("What the camera looks at, one for each point.")]
        public Transform[] lookTargets;
        [Tooltip("Seconds from the first point to the last (match it to the credits music).")]
        public float duration = 240f;
        [Tooltip("Seconds to speed up at the start and slow down at the end.")]
        public float easeTime = 8f;
        [Tooltip("Field of view through the whole glide.")]
        public float fieldOfView = 45f;
        [Tooltip("How fast the camera goes at each point, relative to the others (empty: the same everywhere).")]
        public float[] pointSpeeds;
        public bool playOnStart = true;
        [Tooltip("Speed of time along the path (the credits can raise it while the screen is held).")]
        public float speed = 1f;
        [HideInInspector, Tooltip("The route the builder laid out (so a rebuild keeps hand edits only while that route is unchanged).")]
        public string builtRoute;

        private const int SamplesPerSegment = 64;
        private float[] _arc;      // cumulative length at each sample, 0..1
        private float[] _progress; // cumulative time at each sample (length ÷ the speed there), 0..1
        private float _time;
        private bool _playing;

        public float Elapsed => _time;
        public bool Finished => _time >= duration;

        private void Awake() => BuildArcTable();   // early, so others can ask where the path goes (PositionAt)

        private void Start()
        {
            if (target == null) target = Camera.main;
            if (target != null) target.fieldOfView = fieldOfView;
            Apply(0f);
            if (playOnStart) Play();
        }

        public void Play() { _playing = true; }
        public void Pause() { _playing = false; }

        private void LateUpdate()
        {
            if (!_playing || target == null) return;
            _time = Mathf.Min(_time + Time.deltaTime * speed, duration);
            Apply(DistanceAt(_time));
        }

        /// <summary>Places the camera at a fraction (0..1) of the way through the glide (in time, not length).</summary>
        private void Apply(float progress)
        {
            if (target == null || !Valid) return;
            float s = ParamAt(_progress ?? _arc, progress);
            Vector3 pos = Sample(points, s);
            Vector3 look = Sample(lookTargets, s);
            Vector3 forward = look - pos;
            target.transform.SetPositionAndRotation(pos, forward.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(forward, Vector3.up) : target.transform.rotation);
        }

        /// <summary>Where the camera will be at a time (seconds into the glide). The path is clear of solid things.</summary>
        public Vector3 PositionAt(float time)
        {
            if (!Valid) return transform.position;
            return Sample(points, ParamAt(_progress ?? _arc, DistanceAt(Mathf.Clamp(time, 0f, duration))));
        }

        private bool Valid => points != null && points.Length >= 2 && lookTargets != null && lookTargets.Length == points.Length;

        /// <summary>The fraction of the glide done at a time: steady between an ease-in and an ease-out.</summary>
        private float DistanceAt(float t)
        {
            float T = Mathf.Max(duration, 0.01f);
            float a = Mathf.Clamp(easeTime, 0f, T * 0.5f);
            if (a <= 0f) return Mathf.Clamp01(t / T);
            float v = 1f / (T - a);
            if (t < a) return 0.5f * v * t * t / a;
            if (t > T - a) { float r = T - t; return 1f - 0.5f * v * r * r / a; }
            return 0.5f * v * a + v * (t - a);
        }

        private void BuildArcTable()
        {
            if (!Valid) return;
            int segments = points.Length - 1;
            int n = segments * SamplesPerSegment;
            _arc = new float[n + 1];
            Vector3 prev = Sample(points, 0f);
            float total = 0f;
            for (int i = 1; i <= n; i++)
            {
                Vector3 p = Sample(points, (float)i / n);
                total += Vector3.Distance(prev, p);
                _arc[i] = total;
                prev = p;
            }
            if (total > 0f) for (int i = 0; i <= n; i++) _arc[i] /= total;

            // Time through each sample: its length divided by the speed set for that part of the path.
            _progress = null;
            if (pointSpeeds == null || pointSpeeds.Length != points.Length) return;
            _progress = new float[n + 1];
            float time = 0f;
            for (int i = 1; i <= n; i++)
            {
                float x = (i - 0.5f) / n * segments;
                int k = Mathf.Min((int)x, segments - 1);
                float w = Mathf.Lerp(pointSpeeds[k], pointSpeeds[k + 1], Mathf.SmoothStep(0f, 1f, x - k));
                time += (_arc[i] - _arc[i - 1]) / Mathf.Max(w, 0.05f);
                _progress[i] = time;
            }
            if (time > 0f) for (int i = 0; i <= n; i++) _progress[i] /= time;
        }

        private float ParamAtDistance(float d) => ParamAt(_arc, d);

        /// <summary>The curve parameter where a cumulative table (length or time, 0..1) reaches <paramref name="d"/>.</summary>
        private static float ParamAt(float[] table, float d)
        {
            if (table == null || table.Length < 2) return Mathf.Clamp01(d);
            d = Mathf.Clamp01(d);
            int lo = 0, hi = table.Length - 1;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (table[mid] < d) lo = mid; else hi = mid; }
            float span = table[hi] - table[lo];
            float f = span > 1e-6f ? (d - table[lo]) / span : 0f;
            return (lo + f) / (table.Length - 1);
        }

        /// <summary>A point on the Catmull-Rom curve through the list, s from 0 (first) to 1 (last).</summary>
        private static Vector3 Sample(Transform[] list, float s)
        {
            int segments = list.Length - 1;
            float x = Mathf.Clamp01(s) * segments;
            int i = Mathf.Min((int)x, segments - 1);
            float t = x - i;
            Vector3 p1 = list[i].position, p2 = list[i + 1].position;
            Vector3 p0 = i > 0 ? list[i - 1].position : p1 + (p1 - p2);
            Vector3 p3 = i + 2 < list.Length ? list[i + 2].position : p2 + (p2 - p1);
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        private void OnDrawGizmos()
        {
            if (points == null || points.Length < 2) return;
            foreach (var p in points) if (p == null) return;
            Gizmos.color = new Color(1f, 0.85f, 0.3f);
            Vector3 prev = Sample(points, 0f);
            for (int i = 1; i <= 200; i++) { Vector3 q = Sample(points, i / 200f); Gizmos.DrawLine(prev, q); prev = q; }
            if (lookTargets == null || lookTargets.Length != points.Length) return;
            Gizmos.color = new Color(0.4f, 0.9f, 1f, 0.6f);
            for (int i = 0; i < points.Length; i++)
                if (lookTargets[i] != null) { Gizmos.DrawLine(points[i].position, lookTargets[i].position); Gizmos.DrawWireSphere(lookTargets[i].position, 0.6f); }
        }
    }
}
