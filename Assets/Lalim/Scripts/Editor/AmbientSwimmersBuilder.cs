using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lalim.Mechanics;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Sets up <see cref="AmbientSwimmers"/> for the Mindanao level model's sea life (Level 3, 2026-11-26):
    /// finds the animal meshes by name (Z1fish_X_TunaFish_…, Z2life_X_Turtle_…, Z3giant_X_Whale_…, the seabed
    /// crabs and lobsters), groups each kind into schools (within 5 m of each other), and gives every school a
    /// loop through where it was placed, facing its head. The loop is checked against the rock (sphere and
    /// line casts round it, both sides tried, smaller loops if needed); with no room it hovers in place.
    /// Shells and starfish stay still. Run again after re-importing the level: it rebuilds from scratch.
    /// </summary>
    public static class AmbientSwimmersBuilder
    {
        private const string LevelPath = "Level3_Mindanao/Mindanao_Level";
        private const string HostName = "[AmbientSwimmers]";
        private static readonly Regex Animal = new Regex(@"^Z(\d)(fish|life|giant)_X_([A-Za-z]+)_\d+$");
        private static readonly Regex Seabed = new Regex(@"^Z(\d)_Seabed_X_(Crab|Lobster)_\d+$");

        private struct Kind
        {
            public float speed, sway, swayHz;
            public float[] radii;
            public bool headMinusY;   // the mesh's head is at local -Y (else +Y)
            public bool hover;        // never loops (the octopus drifts in place)
            public Kind(float speed, float sway, float swayHz, float[] radii, bool headMinusY = false, bool hover = false)
            { this.speed = speed; this.sway = sway; this.swayHz = swayHz; this.radii = radii; this.headMinusY = headMinusY; this.hover = hover; }
        }

        private static readonly float[] FishLoops = { 7f, 5f, 3.5f, 2.2f };
        private static readonly float[] BigLoops = { 9f, 6f, 4f };
        private static readonly float[] GiantLoops = { 18f, 12f, 8f };

        private static Kind KindOf(string group, string name)
        {
            switch (name)
            {
                case "TunaFish": return new Kind(2.2f, 5f, 2.8f, FishLoops);
                case "ClownFish": return new Kind(1.2f, 8f, 2.4f, FishLoops);
                case "BrownFish":
                case "DoryFish": return new Kind(1.5f, 7f, 2.2f, FishLoops);
                case "StingRay": return new Kind(1.1f, 2f, 0.5f, BigLoops);
                case "Turtle": return group == "giant" ? new Kind(1.0f, 2f, 0.4f, GiantLoops) : new Kind(0.8f, 3f, 0.6f, BigLoops);
                case "Eel": return new Kind(0.7f, 14f, 1.2f, new[] { 3.5f, 2.2f }, headMinusY: true);
                case "Squid": return new Kind(1.4f, 0f, 1f, new[] { 5f, 3f }, headMinusY: true);
                case "Hammerhead": return new Kind(2.0f, 5f, 1.1f, GiantLoops);
                case "Whale": return new Kind(1.4f, 2f, 0.45f, GiantLoops);
                case "Octopus": return new Kind(0f, 0f, 0f, null, hover: true);
                default: return new Kind(1.4f, 6f, 2f, FishLoops);
            }
        }

        [MenuItem("Tools/Lalim/Level 3/Build Ambient Swimmers (sea life)")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            var report = new StringBuilder("[AmbientSwimmers]\n");
            GameObject level = GameObject.Find(LevelPath);
            if (level == null) return "No " + LevelPath + " in the open scene (04_Mindanao).";
            Transform parent = level.transform.parent;
            Transform host = parent.Find(HostName);
            if (host == null) { host = new GameObject(HostName).transform; host.SetParent(parent, false); }
            var swim = host.GetComponent<AmbientSwimmers>() ?? host.gameObject.AddComponent<AmbientSwimmers>();
            swim.EditorClear();
            var rng = new System.Random(4242);

            // Gather by zone and kind.
            var groups = new Dictionary<string, List<Transform>>();
            int crawlers = 0;
            foreach (Transform zone in level.transform)
                foreach (Transform t in zone)
                {
                    Match m = Animal.Match(t.name);
                    if (m.Success)
                    {
                        string key = m.Groups[1].Value + "|" + m.Groups[2].Value + "|" + m.Groups[3].Value;
                        if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<Transform>();
                        list.Add(t);
                        continue;
                    }
                    Match c = Seabed.Match(t.name);
                    if (c.Success)
                    {
                        Vector3 side = t.right; side.y = 0f;
                        if (side.sqrMagnitude < 0.01f) side = Vector3.right;
                        swim.EditorAddCrawler(new AmbientSwimmers.Crawler
                        {
                            t = t, home = t.position, axis = side.normalized,
                            amplitude = c.Groups[2].Value == "Crab" ? 0.45f : 0.3f,
                            period = 6f + (float)rng.NextDouble() * 5f,
                            phase = (float)rng.NextDouble(),
                        });
                        crawlers++;
                    }
                }

            bool backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            Physics.SyncTransforms();
            int schools = 0, looping = 0, hovering = 0, animals = 0;
            try
            {
                foreach (var kv in groups)
                {
                    string[] parts = kv.Key.Split('|');
                    Kind kind = KindOf(parts[1], parts[2]);
                    foreach (List<Transform> school in Cluster(kv.Value, 5f))
                    {
                        animals += school.Count;
                        schools++;
                        Vector3 point = Vector3.zero;
                        Vector3 head = Vector3.zero;
                        float extent = 0f;
                        foreach (Transform t in school) point += t.position;
                        point /= school.Count;
                        foreach (Transform t in school)
                        {
                            Vector3 h = t.rotation * (kind.headMinusY ? Vector3.down : Vector3.up);
                            h.y = 0f;
                            head += h.normalized;
                            Renderer r = t.GetComponent<Renderer>();
                            float size = r != null ? r.bounds.extents.magnitude : 1f;
                            extent = Mathf.Max(extent, Vector3.Distance(t.position, point) + size * 0.6f);
                        }
                        if (head.sqrMagnitude < 0.0001f) head = Vector3.forward;
                        head.Normalize();

                        var s = new AmbientSwimmers.School
                        {
                            kind = parts[2], speed = kind.speed, swayDegrees = kind.sway, swayHz = kind.swayHz,
                            bob = kind.hover ? 0.35f : 0.25f, theta0 = (float)rng.NextDouble() * 6.2832f,
                            centre = point, radius = 0f, dir = 1,
                        };
                        if (!kind.hover && kind.radii != null && FindLoop(point, head, Mathf.Max(0.8f, extent), kind.radii, rng, out Vector3 centre, out float radius, out float theta0, out int dir))
                        {
                            s.centre = centre; s.radius = radius; s.theta0 = theta0; s.dir = dir;
                            looping++;
                        }
                        else hovering++;
                        swim.EditorAddSchool(s, school, point, rng);
                    }
                }
            }
            finally { Physics.queriesHitBackfaces = backfaces; }

            EditorUtility.SetDirty(swim);
            EditorSceneManager.MarkSceneDirty(level.scene);
            report.AppendLine($"  {animals} animals in {schools} schools: {looping} swim loops, {hovering} hover in place (no room or octopus); {crawlers} crabs and lobsters shuffle");
            return report.ToString();
        }

        /// <summary>Single-link groups: each member within <paramref name="link"/> m of another.</summary>
        private static List<List<Transform>> Cluster(List<Transform> all, float link)
        {
            var result = new List<List<Transform>>();
            var left = new List<Transform>(all);
            while (left.Count > 0)
            {
                var group = new List<Transform> { left[0] };
                left.RemoveAt(0);
                for (int g = 0; g < group.Count; g++)
                    for (int i = left.Count - 1; i >= 0; i--)
                        if (Vector3.Distance(group[g].position, left[i].position) <= link) { group.Add(left[i]); left.RemoveAt(i); }
                result.Add(group);
            }
            return result;
        }

        /// <summary>
        /// A level loop through <paramref name="start"/> whose tangent there is <paramref name="head"/>: its centre
        /// on the left or the right of the heading (both tried, random first), the largest radius that clears
        /// the rock all the way round.
        /// </summary>
        private static bool FindLoop(Vector3 start, Vector3 head, float clearance, float[] radii, System.Random rng,
                                     out Vector3 centre, out float radius, out float theta0, out int dir)
        {
            centre = start; radius = 0f; theta0 = 0f; dir = 1;
            int firstDir = rng.Next(2) == 0 ? 1 : -1;
            foreach (float r in radii)
                for (int k = 0; k < 2; k++)
                {
                    int d = k == 0 ? firstDir : -firstDir;
                    // Tangent of (cos θ, sin θ) going +θ is (-sin θ, cos θ); going -θ it's (sin θ, -cos θ).
                    float th = d > 0 ? Mathf.Atan2(-head.x, head.z) : Mathf.Atan2(head.x, -head.z);
                    Vector3 c = start - new Vector3(Mathf.Cos(th), 0f, Mathf.Sin(th)) * r;
                    if (!LoopClear(c, r, clearance)) continue;
                    centre = c; radius = r; theta0 = th; dir = d;
                    return true;
                }
            return false;
        }

        private static bool LoopClear(Vector3 c, float r, float clearance)
        {
            int samples = Mathf.Clamp(Mathf.CeilToInt(r * 6.2832f / 1.2f), 16, 96);
            float probe = Mathf.Min(clearance, 3f);
            Vector3 prev = c + new Vector3(r, 0f, 0f);
            for (int i = 1; i <= samples; i++)
            {
                float a = i / (float)samples * 6.2832f;
                Vector3 p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                if (Physics.CheckSphere(p, probe, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
                if (Physics.Linecast(prev, p, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
                // Bobbing room above and below.
                if (Physics.CheckSphere(p + Vector3.up * 0.5f, probe * 0.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
                prev = p;
            }
            return true;
        }
    }
}
