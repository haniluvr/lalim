using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lalim.Mechanics
{
    /// <summary>
    /// Brings the Level 3 environment's sea life to life (user, 2026-11-26: "the marine animals are not
    /// moving"). The Mindanao level model carries hundreds of fish, turtles, rays, eels, squid, sharks and
    /// whales as plain meshes. Each school (same kind, within a few metres) swims a gentle loop that passes
    /// through where it was placed, facing the way it swims, with a tail sway and a slow bob; a loner swims
    /// its own loop, and one with no room to loop hovers and sways in place. Crabs and lobsters shuffle a
    /// little on the seabed. The loops are checked against the rock when built
    /// (<c>AmbientSwimmersBuilder</c>), so nothing swims through walls. Only what is near the camera moves.
    /// No colliders, no physics: transforms only.
    /// </summary>
    public class AmbientSwimmers : MonoBehaviour
    {
        [Serializable]
        public class School
        {
            public string kind;
            public Vector3 centre;     // of the loop (or the hover point when radius is 0)
            public float radius;
            public float speed;        // m/s along the loop
            public float theta0;       // where on the loop it starts (radians, from +X toward +Z)
            public int dir = 1;        // +1 or -1 round the loop
            public float bob = 0.25f;
            public float swayDegrees = 6f;
            public float swayHz = 2f;
            public int first, count;   // its members in the arrays below
        }

        [Serializable]
        public class Crawler
        {
            public Transform t;
            public Vector3 home;
            public Vector3 axis;       // horizontal, along which it shuffles
            public float amplitude = 0.4f;
            public float period = 7f;
            public float phase;
        }

        [SerializeField] private List<School> _schools = new List<School>();
        [SerializeField] private List<Transform> _members = new List<Transform>();
        [SerializeField] private List<Vector3> _offsets = new List<Vector3>();      // from the school's point at build
        [SerializeField] private List<Quaternion> _baseRots = new List<Quaternion>();
        [SerializeField] private List<float> _phases = new List<float>();
        [SerializeField] private List<Crawler> _crawlers = new List<Crawler>();
        [Tooltip("Only what is this close to the camera moves (metres).")]
        [SerializeField, Min(10f)] private float _activeRange = 120f;

        public int SchoolCount => _schools.Count;
        public int MemberCount => _members.Count;

        private void Update()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 eye = cam.transform.position;
            float range2 = _activeRange * _activeRange;
            float t = Time.time;

            foreach (School s in _schools)
            {
                if ((s.centre - eye).sqrMagnitude > (_activeRange + s.radius) * (_activeRange + s.radius)) continue;
                Vector3 point;
                float turn;   // degrees the school has turned since it was placed
                if (s.radius > 0.01f)
                {
                    float theta = s.theta0 + s.dir * s.speed / s.radius * t;
                    point = s.centre + new Vector3(Mathf.Cos(theta), 0f, Mathf.Sin(theta)) * s.radius;
                    turn = -(theta - s.theta0) * Mathf.Rad2Deg;   // Unity's yaw turns +X toward -Z
                }
                else
                {
                    point = s.centre;
                    turn = Mathf.Sin(t * 0.21f + s.theta0) * 12f;   // hovering: a slow look about
                }
                point.y += Mathf.Sin(t * 0.55f + s.theta0) * s.bob;
                Quaternion q = Quaternion.Euler(0f, turn, 0f);
                for (int i = s.first; i < s.first + s.count; i++)
                {
                    Transform m = _members[i];
                    if (m == null) continue;
                    float ph = _phases[i];
                    float sway = s.swayDegrees > 0f ? Mathf.Sin(t * s.swayHz * 6.2832f + ph) * s.swayDegrees : 0f;
                    Vector3 p = point + q * _offsets[i];
                    p.y += Mathf.Sin(t * 0.9f + ph) * s.bob * 0.4f;
                    m.SetPositionAndRotation(p, Quaternion.Euler(0f, sway, 0f) * q * _baseRots[i]);
                }
            }

            foreach (Crawler c in _crawlers)
            {
                if (c.t == null || (c.home - eye).sqrMagnitude > range2) continue;
                float k = Mathf.Sin((t / c.period + c.phase) * 6.2832f);
                c.t.position = c.home + c.axis * (k * c.amplitude);
            }
        }

#if UNITY_EDITOR
        public void EditorClear()
        {
            _schools.Clear(); _members.Clear(); _offsets.Clear(); _baseRots.Clear(); _phases.Clear(); _crawlers.Clear();
        }

        public void EditorAddSchool(School s, List<Transform> members, Vector3 schoolPoint, System.Random rng)
        {
            s.first = _members.Count;
            s.count = members.Count;
            foreach (Transform m in members)
            {
                _members.Add(m);
                _offsets.Add(m.position - schoolPoint);
                _baseRots.Add(m.rotation);
                _phases.Add((float)rng.NextDouble() * 6.2832f);
            }
            _schools.Add(s);
        }

        public void EditorAddCrawler(Crawler c) => _crawlers.Add(c);

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.6f);
            foreach (School s in _schools)
            {
                if (s.radius <= 0.01f) { Gizmos.DrawWireSphere(s.centre, 0.6f); continue; }
                Vector3 prev = s.centre + new Vector3(s.radius, 0f, 0f);
                for (int i = 1; i <= 24; i++)
                {
                    float a = i / 24f * 6.2832f;
                    Vector3 p = s.centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * s.radius;
                    Gizmos.DrawLine(prev, p);
                    prev = p;
                }
            }
        }
#endif
    }
}
