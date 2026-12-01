using System.Collections.Generic;
using System.Text;
using Lalim.Mechanics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Builds the swimming residents of the Realm of Maguayan (Maguayan scene, [Residents]/Swimmers):
    /// sirena and syokoy going about their day, each on a <see cref="ResidentSwimmer"/> route.
    ///  - Bridge swimmers go up and down their own bridge (three bridges, never crossing to another);
    ///    at the temple end they go in, float watching the Heart of the Sea, and come back out.
    ///  - Errand swimmers leave a bridge from its outer side for a house on that side of the city and go
    ///    in through the door, visit the temple, come back out to the bridge, go home again.
    ///  - Some swim alone, some in pairs, some in small groups, women and men mixed.
    /// Routes off the bridges follow the sea floor and rise over houses, rocks and coral (from their
    /// bounds), so nobody swims through them. Re-running replaces the swimmers; the floating residents
    /// stay. Menu: Lalim ▸ Maguayan ▸ Build Residents.
    /// </summary>
    public static class MaguayanResidentsBuilder
    {
        private const string Female = "Assets/Lalim/Prefabs/Creatures/PF_Resident_Sirena_Swim.prefab";
        private const string Male = "Assets/Lalim/Prefabs/Creatures/PF_Resident_MaleSirena_Swim.prefab";
        private const float LaneY = 0.9f;          // ~2.2 m over the bridge decks (y −1.3), under the tala spirits
        private const float LaneStart = 15f, LaneEnd = 74f;
        private const float OpenClearance = 3f;    // over the sea floor, off the bridges
        private const float ObstacleClearance = 1.6f;

        /// <summary>Where a bridge can be left for the city: between the guardian statues (x ±19.4) and past both ends.</summary>
        private static readonly float[] Gaps = { 13f, 28.6f, 45.2f, 61.6f, 76.6f };   // 76.6: clear of the entry pillars (z 78)
        private const float GateX = 27f;

        private static readonly string[] ObstacleNames = { "House", "Rock", "Coral", "Ring_Coral", "GlowRock", "Trident", "RockArch", "WhaleBones", "Seaweed", "Edge_Coral", "Edge_Shell" };

        // A stop on a route.
        private struct Node
        {
            public string kind;   // lane, house, temple
            public int side;      // lanes: −1 right bridge (x −7.7), 0 centre, +1 left bridge (x 7.7)
            public float z;
            public string house;
            public ResidentSwimmer.Stop stop;
            public float dx;      // lanes: which side of the bridge (keep right)
            public int spot;      // temple: which watching place
        }

        private static Node Lane(int side, float z, ResidentSwimmer.Stop stop = ResidentSwimmer.Stop.Pass, float dx = 0f) => new Node { kind = "lane", side = side, z = z, stop = stop, dx = dx };
        private static Node House(string name) => new Node { kind = "house", house = name, stop = ResidentSwimmer.Stop.Enter };
        /// <summary>Inside the temple, floating and watching the Heart of the Sea from watching place <paramref name="spot"/>.</summary>
        private static Node Temple(int side, int spot) => new Node { kind = "temple", side = side, spot = spot, stop = ResidentSwimmer.Stop.Observe };

        /// <summary>Where the Heart of the Sea floats (over its pedestal behind the bowl): what the visitors watch.</summary>
        private static readonly Vector3 Heart = new Vector3(-0.04f, 3.0f, -15.0f);
        private static readonly Vector3 BowlCentre = new Vector3(-0.04f, 0f, -9.83f);
        /// <summary>The temple's doorway: companions swim through it in single file.</summary>
        private static readonly Bounds Doorway = new Bounds(new Vector3(0f, 3f, 3f), new Vector3(8f, 8f, 14f));
        private static List<Vector3> _spots;

        private class Plan
        {
            public string name;
            public bool[] male;   // leader first, then companions
            public float speed;
            public Node[] nodes;
            public bool startAtFar;
        }

        private static readonly Vector3[] PairOffsets = { new Vector3(1.3f, 0.1f, -0.3f) };
        private static readonly Vector3[] TrioOffsets = { new Vector3(1.4f, 0.25f, -1.1f), new Vector3(-1.3f, -0.2f, -1.5f) };

        private static List<Renderer> _obstacles;
        private static readonly Dictionary<string, Renderer> Houses = new Dictionary<string, Renderer>();

        [MenuItem("Lalim/Maguayan/Build Residents")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            var log = new StringBuilder();
            GameObject residents = GameObject.Find("[Residents]");
            if (residents == null) return "No [Residents] in the open scene.";
            CollectObstacles();
            _spots = WatchingPlaces(log);

            // The old wanderers drifted across bridges and over the city: replace them.
            var old = new List<GameObject>();
            foreach (Transform t in residents.transform)
            {
                GameObject src = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
                if (src != null && src.name.EndsWith("_Swim")) old.Add(t.gameObject);
                if (t.name == "Swimmers") old.Add(t.gameObject);
            }
            foreach (GameObject g in old) Undo.DestroyObjectImmediate(g);
            var root = new GameObject("Swimmers");
            Undo.RegisterCreatedObjectUndo(root, "Residents");
            root.transform.SetParent(residents.transform, false);

            const ResidentSwimmer.Stop P = ResidentSwimmer.Stop.Pause;
            var plans = new List<Plan>
            {
                // Up and down their own bridge.
                // Up and down their own bridge; at the temple end they go in, float and watch the heart, and come back out.
                new Plan { name = "Bridge_Right_Solo", male = new[] { false }, speed = 1.7f, nodes = LaneLoop(-1, 0) },
                new Plan { name = "Bridge_Left_Pair", male = new[] { false, true }, speed = 1.5f, nodes = LaneLoop(1, 1) },
                new Plan { name = "Bridge_Centre_Group", male = new[] { false, true, false }, speed = 1.3f, nodes = LaneLoop(0, 2), startAtFar = true },
                new Plan { name = "Bridge_Left_Solo", male = new[] { true }, speed = 1.9f, nodes = LaneLoop(1, 3), startAtFar = true },
                // Going about their day.
                // (They leave and join a bridge only between the guardian statues: Gaps.)
                new Plan { name = "Errand_HouseToTemple", male = new[] { false }, speed = 2.2f,
                    nodes = new[] { Lane(1, Gaps[1]), House("House_20"), Lane(1, Gaps[2]), Temple(1, 4), Lane(1, 34f, P) } },
                new Plan { name = "Errand_RightHouse", male = new[] { true }, speed = 2.3f,
                    nodes = new[] { Lane(-1, Gaps[2]), House("House_03"), Lane(-1, Gaps[1]), Lane(-1, 60f, P) } },
                new Plan { name = "Errand_Pair_Temple", male = new[] { true, false }, speed = 1.9f,
                    nodes = new[] { Temple(1, 5), Lane(1, Gaps[3]), House("House_25"), Lane(1, Gaps[3]), Lane(1, 20f, P) } },
                new Plan { name = "Errand_TempleVisit", male = new[] { false }, speed = 2.1f,
                    nodes = new[] { House("House_07"), Lane(-1, Gaps[1]), Temple(-1, 6), Lane(-1, Gaps[1]) } },
                new Plan { name = "Errand_Group_Home", male = new[] { true, false, false }, speed = 1.7f,
                    nodes = new[] { House("House_32"), Lane(-1, Gaps[4]), Lane(-1, 40f, P), Lane(-1, Gaps[4]) } },
                new Plan { name = "Errand_TwoHouses", male = new[] { true }, speed = 2.4f,
                    nodes = new[] { House("House_14"), Lane(1, Gaps[0]), Lane(1, 70f), Lane(1, Gaps[4]), House("House_40") } },
            };

            int bodies = 0;
            foreach (Plan plan in plans)
            {
                var points = new List<Vector3>();
                var stops = new List<ResidentSwimmer.Stop>();
                BuildRoute(plan.nodes, points, stops, log);
                if (points.Count < 2) { log.AppendLine($"{plan.name}: no route"); continue; }

                var group = new GameObject(plan.name);
                group.transform.SetParent(root.transform, false);
                int startIndex = plan.startAtFar ? points.Count / 2 : 0;
                Vector3 start = points[startIndex];
                Vector3 ahead = points[(startIndex + 1) % points.Count] - start; ahead.y = 0f;
                Quaternion facing = ahead.sqrMagnitude > 0.01f ? Quaternion.LookRotation(ahead) : Quaternion.identity;

                Transform leader = Spawn(plan.male[0], group.transform, plan.name + (plan.male[0] ? "_Syokoy" : "_Sirena"), start, facing);
                Vector3[] offsets = plan.male.Length == 2 ? PairOffsets : plan.male.Length == 3 ? TrioOffsets : new Vector3[0];
                var companions = new Transform[plan.male.Length - 1];
                for (int i = 1; i < plan.male.Length; i++)
                    companions[i - 1] = Spawn(plan.male[i], group.transform, plan.name + "_" + i + (plan.male[i] ? "_Syokoy" : "_Sirena"), start + facing * offsets[i - 1], facing);

                var swimmer = leader.gameObject.AddComponent<ResidentSwimmer>();
                swimmer.EditorSetup(points.ToArray(), stops.ToArray(), plan.speed, companions, offsets, Heart, new[] { Doorway });
                bodies += plan.male.Length;
                log.AppendLine($"{plan.name}: {plan.male.Length} swimmer(s), {points.Count} points, {RouteLength(points):F0} m");
            }

            EditorSceneManager.MarkSceneDirty(residents.scene);
            log.Insert(0, $"Built {plans.Count} routes, {bodies} swimmers.\n");
            return log.ToString();
        }

        private static float RouteLength(List<Vector3> p)
        {
            float d = 0f;
            for (int i = 0; i < p.Count; i++) d += Vector3.Distance(p[i], p[(i + 1) % p.Count]);
            return d;
        }

        private static Transform Spawn(bool male, Transform parent, string name, Vector3 pos, Quaternion rot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(male ? Male : Female);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.SetPositionAndRotation(pos, rot);
            foreach (WanderingMarineAnimal w in go.GetComponents<WanderingMarineAnimal>()) w.enabled = false;
            return go.transform;
        }

        // ── Routes ──────────────────────────────────────────

        private static float LaneX(int side) => side * 7.7f;

        /// <summary>Up one side of the bridge, a rest at the far end, back down the other side and into the
        /// temple to watch the heart from <paramref name="spot"/>, then out again.</summary>
        private static Node[] LaneLoop(int side, int spot) => new[]
        {
            Lane(side, (LaneStart + LaneEnd) * 0.5f, ResidentSwimmer.Stop.Pass, 0.6f),
            Lane(side, LaneEnd, ResidentSwimmer.Stop.Pause, 0.6f),
            Lane(side, (LaneStart + LaneEnd) * 0.5f, ResidentSwimmer.Stop.Pass, -0.6f),
            Temple(side, spot),
        };

        /// <summary>Places around the bowl to float and watch the heart from, clear of the columns and of each other.</summary>
        private static List<Vector3> WatchingPlaces(StringBuilder log)
        {
            var found = new List<Vector3>();
            float[] angles = { 150f, 30f, 105f, 75f, 175f, 5f, 128f, 52f, 195f, -15f, 162f, 18f, 140f, 40f, 90f };   // round the bowl from the doorway side
            foreach (float deg in angles)
            {
                foreach (float r in new[] { 5.4f, 5.0f, 5.8f, 4.6f, 3.6f })   // 3.6: floating over the bowl's edge
                {
                    float a = deg * Mathf.Deg2Rad;
                    Vector3 p = BowlCentre + new Vector3(Mathf.Cos(a) * r, (r < 4f ? 3.4f : 2.7f) + 0.15f * (found.Count % 3), Mathf.Sin(a) * r);
                    if (Physics.CheckSphere(p, 0.8f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    bool near = false;
                    foreach (Vector3 q in found) if (Vector3.Distance(p, q) < 2.3f) near = true;
                    if (near) continue;
                    if (!Clear(Approach(p), p)) continue;
                    found.Add(p);
                    break;
                }
            }
            log.AppendLine($"Watching places: {found.Count}");
            return found;
        }

        /// <summary>A point over the bowl on the way to a watching place (open water under the dome).</summary>
        private static Vector3 Approach(Vector3 spot)
        {
            Vector3 d = spot - BowlCentre; d.y = 0f;
            return BowlCentre + d.normalized * 2.6f + Vector3.up * 3.3f;
        }

        private static bool Clear(Vector3 a, Vector3 b)
        {
            foreach (RaycastHit h in Physics.SphereCastAll(a, 0.45f, (b - a).normalized, Vector3.Distance(a, b), ~0, QueryTriggerInteraction.Ignore))
                if (!h.collider.name.Contains("Barrier") && !h.collider.name.StartsWith("Wall_")) return false;
            return true;
        }

        private static Vector3 Spot(int i) => _spots[Mathf.Clamp(i, 0, _spots.Count - 1)];

        private static void BuildRoute(Node[] nodes, List<Vector3> points, List<ResidentSwimmer.Stop> stops, StringBuilder log)
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                Node a = nodes[i], b = nodes[(i + 1) % nodes.Length];
                List<Vector3> leg = Connect(a, b);
                // The leg's first point is node a itself (with its stop); the rest pass.
                for (int k = 0; k < leg.Count; k++)
                {
                    points.Add(leg[k]);
                    stops.Add(k == 0 ? a.stop : ResidentSwimmer.Stop.Pass);
                }
            }
        }

        private static Vector3 LanePoint(int side, float z, float dx = 0f) => new Vector3(LaneX(side) + dx, LaneY, z);
        private static Vector3 ExitPoint(int side, float z) => new Vector3(side * 13.5f, LaneY + 1.2f, z);


        /// <summary>The temple's front: from the end of a bridge over the steps, through the doorway, to a spot inside.</summary>
        private static List<Vector3> TempleWay(int side)
        {
            int s = side == 0 ? -1 : side;
            // Over the steps and through the middle of the doorway (its frame is close on both sides).
            return new List<Vector3>
            {
                new Vector3(LaneX(side), LaneY + 0.5f, 13f),
                new Vector3(s * 1.0f, 2.8f, 11f),
                new Vector3(s * 0.1f, 2.8f, 6f),
                new Vector3(s * 0.1f, 2.8f, 2f),
                new Vector3(s * 2.4f, 2.6f, -2.4f),
            };
        }

        private static Vector3 GatePoint(int side, float z)
        {
            var p = new Vector3(side * GateX, 0f, z);
            p.y = Mathf.Max(GroundY(p) + OpenClearance, LaneY + 1.2f);
            return p;
        }

        /// <summary>Each house's door: on the side facing the avenue, the same whichever way they come.</summary>
        private static Vector3 DoorOf(string house)
        {
            Vector3 c = Houses[house].bounds.center;
            return Door(Houses[house], new Vector3(Mathf.Sign(c.x) * GateX, 0f, Mathf.Clamp(c.z, Gaps[0], Gaps[Gaps.Length - 1])));
        }

        private static Vector3 Door(Renderer house, Vector3 from)
        {
            Bounds b = house.bounds;
            Vector3 dir = from - b.center; dir.y = 0f; dir.Normalize();
            float reach = Mathf.Abs(dir.x) * b.extents.x + Mathf.Abs(dir.z) * b.extents.z;
            Vector3 p = b.center + dir * (reach * 0.8f + 1.5f);
            p.y = GroundY(p) + 1.4f;
            return p;
        }

        private static Vector3 Where(Node n, Vector3 from)
        {
            switch (n.kind)
            {
                case "lane": return LanePoint(n.side, n.z, n.dx);
                case "temple": return Spot(n.spot);
                default: return DoorOf(n.house);
            }
        }

        /// <summary>From node a (included) up to node b (not included).</summary>
        private static List<Vector3> Connect(Node a, Node b)
        {
            var leg = new List<Vector3>();
            if (a.kind == "lane" && b.kind == "lane")
            {
                leg.Add(LanePoint(a.side, a.z, a.dx));   // along the same bridge
            }
            else if (a.kind == "lane" && b.kind == "house")
            {
                leg.Add(LanePoint(a.side, a.z));
                Vector3 exit = ExitPoint(a.side, a.z), gate = GatePoint(a.side, a.z);
                leg.Add(exit);
                leg.AddRange(OpenPath(exit, gate, null, false));
                leg.Add(gate);
                leg.AddRange(OpenPath(gate, DoorOf(b.house), Houses[b.house], false));
            }
            else if (a.kind == "house" && b.kind == "lane")
            {
                Vector3 exit = ExitPoint(b.side, b.z), gate = GatePoint(b.side, b.z);
                Vector3 door = DoorOf(a.house);
                leg.Add(door);
                leg.AddRange(OpenPath(door, gate, Houses[a.house], true));
                leg.Add(gate);
                leg.AddRange(OpenPath(gate, exit, null, false));
                leg.Add(exit);
            }
            else if (a.kind == "house" && b.kind == "house")
            {
                Vector3 doorA = DoorOf(a.house), doorB = DoorOf(b.house);
                leg.Add(doorA);
                leg.AddRange(OpenPath(doorA, doorB, null, true));
            }
            else if (a.kind == "lane" && b.kind == "temple")
            {
                leg.Add(LanePoint(a.side, a.z, a.dx));
                leg.AddRange(TempleWay(a.side));
                leg.Add(Approach(Spot(b.spot)));
            }
            else if (a.kind == "temple" && b.kind == "lane")
            {
                leg.Add(Spot(a.spot));
                leg.Add(Approach(Spot(a.spot)));
                List<Vector3> way = TempleWay(b.side);
                way.Reverse();
                leg.AddRange(way);
            }
            else
            {
                leg.Add(Where(a, Vector3.zero));
            }
            return leg;
        }

        /// <summary>Points between two places off the bridges: over the sea floor, rising over anything in the way.</summary>
        private static List<Vector3> OpenPath(Vector3 from, Vector3 to, Renderer ignore, bool fromIgnore)
        {
            var path = new List<Vector3>();
            float len = Vector3.Distance(new Vector3(from.x, 0, from.z), new Vector3(to.x, 0, to.z));
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 5f));
            var ys = new float[n + 1];
            var ps = new Vector3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n;
                Vector3 p = Vector3.Lerp(from, to, t);
                float y = p.y;
                if (i > 0 && i < n)
                {
                    y = Mathf.Max(y, GroundY(p) + OpenClearance);
                    float near = Mathf.Min(Vector3.Distance(p, from), Vector3.Distance(p, to));
                    y = Mathf.Max(y, ObstacleTop(p, near < 4f ? ignore : null) + ObstacleClearance);
                }
                ys[i] = y; ps[i] = p;
            }
            // Smooth the climbs so they swim up and over instead of hopping.
            for (int pass = 0; pass < 2; pass++)
                for (int i = 1; i < n; i++) ys[i] = Mathf.Max(ys[i], (ys[i - 1] + ys[i + 1]) * 0.5f - 0.5f);
            for (int i = 1; i < n; i++) path.Add(new Vector3(ps[i].x, ys[i], ps[i].z));
            return path;
        }

        // ── The city ───────────────────────────────────────

        private static void CollectObstacles()
        {
            _obstacles = new List<Renderer>();
            Houses.Clear();
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.bounds.size.x > 60f || r.bounds.size.z > 60f) continue;
                foreach (string n in ObstacleNames)
                    if (r.name.StartsWith(n)) { _obstacles.Add(r); break; }
                if (r.name.StartsWith("House_")) Houses[r.name] = r;
            }
        }

        private static float ObstacleTop(Vector3 p, Renderer ignore)
        {
            float top = float.MinValue;
            foreach (Renderer r in _obstacles)
            {
                if (r == ignore) continue;
                Bounds b = r.bounds;
                if (p.x < b.min.x - 1.2f || p.x > b.max.x + 1.2f || p.z < b.min.z - 1.2f || p.z > b.max.z + 1.2f) continue;
                top = Mathf.Max(top, b.max.y);
            }
            return top;
        }

        private static float GroundY(Vector3 p)
        {
            float best = -6f;
            foreach (RaycastHit h in Physics.RaycastAll(new Vector3(p.x, 60f, p.z), Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore))
            {
                string n = h.collider.name;
                if (n.Contains("Barrier")) continue;
                best = Mathf.Max(best, h.point.y);
            }
            return best;
        }
    }
}
