using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lalim.Abilities;
using Lalim.Challenges.Gathering;
using Lalim.Challenges.Mindanao;
using Lalim.Mechanics;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Level 3: fills a Mindanao maze tunnel with its syokoy guards. Reads the maze from the
    /// terrain (a 5 m grid of where the floor and ceiling leave room to swim), finds the main way
    /// through it from the west side to the east (preferring roomy corridors), then places:
    ///   - guards, each swimming back and forth along a stretch of that way,
    ///   - crevices to hide in, in the narrow side pockets near each stretch,
    ///   - checkpoints at the entrance, the middle and the exit,
    ///   - the scene's Pearl light (once).
    /// Since Round 2 the labyrinths are the All_mine tube network (Models/Environment/Mindanao/
    /// maze_network.json, from export_maze_network.py): when that file has the maze, the main way is
    /// the network's own centreline from mouth to mouth and the crevices are its dead-end chambers;
    /// the 5 m grid scan is only the fallback for the old rock-filled tunnels.
    /// Safe to run again: it replaces the maze's previous build.
    /// </summary>
    public static class MindanaoMazeBuilder
    {
        private class MazeSpec
        {
            public string name, id;
            public Rect area;          // the maze (x, z)
            public Rect grid;          // what's scanned: the maze plus the open water either side
            public float fromX, toX;   // the route runs from cells west of fromX to cells east of toX
            public float[] guardAt;    // fractions along the route (the old grid fallback)
            public float minGap = 6f;  // metres of water from floor to ceiling a cell needs

            // The maze rebuild (2026-11-21), used with the tube network:
            public GuardSpec[] guards;
            public float patrolSpeed = 2.5f, chaseSpeed = 5.1f, sight = 15f;
            public float thicketGap = 45f;   // metres of main way with no cover before a thicket is added
            public float[] checkpointAt = { 0.05f, 0.5f, 0.96f };
            public string[] checkpointNames = { "Entrance", "Middle", "Exit" };

            // Dressing (2026-11-21): hide the glowing crystal meshes in the maze, and put foliage that
            // doesn't glow on the tunnel floors instead.
            public bool hideCrystals, foliage;
            public float foliageSpacing = 22f;   // metres of tunnel between clumps (phones: keep it sparse)
        }

        private enum GuardKind { Pacer, Sentry, Wanderer }

        /// <summary>One syokoy: what it does and where (a fraction along the main way).</summary>
        private struct GuardSpec
        {
            public GuardKind kind;
            public float at;
            public float size;      // pacer: half its stretch (m); wanderer: how far it roams (m of tunnel)
            public bool reverse;    // pacer: starts at the far end, so two pacers don't move in step
            public GuardSpec(GuardKind kind, float at, float size = 0f, bool reverse = false) { this.kind = kind; this.at = at; this.size = size; this.reverse = reverse; }
        }

        // Zone 1 (Laguindingan) to Zone 2 (Hinatuan): five syokoys that roam the tunnels like Pac-Man ghosts
        // and swim off to the chambers now and then, leaving gaps to slip through (user, 2026-11-26: the
        // sentries that held a junction made it impassable without abilities). Slower, with more cover.
        private static readonly MazeSpec TunnelsA = new MazeSpec
        {
            name = "Labyrinth_Tunnels_A", id = "mazeA",
            area = new Rect(870f, 360f, 445f, 320f),
            grid = new Rect(860f, 120f, 480f, 570f),
            fromX = 882f, toX = 1305f,
            guardAt = new[] { 0.16f, 0.3f, 0.44f, 0.58f, 0.72f, 0.86f },
            guards = new[]
            {
                new GuardSpec(GuardKind.Wanderer, 0.18f, WholeMaze),
                new GuardSpec(GuardKind.Wanderer, 0.33f, WholeMaze),
                new GuardSpec(GuardKind.Wanderer, 0.46f, WholeMaze),
                new GuardSpec(GuardKind.Wanderer, 0.64f, WholeMaze),
                new GuardSpec(GuardKind.Wanderer, 0.84f, WholeMaze),
            },
            patrolSpeed = 2.4f, chaseSpeed = 5.0f, sight = 15f, thicketGap = 40f,
            checkpointAt = new[] { 0.04f, 0.5f, 0.74f, 0.96f },
            checkpointNames = new[] { "Entrance", "Middle", "Straight", "Exit" },
            hideCrystals = true, foliage = true,
        };

        // Zone 2 (Hinatuan) to Zone 3 (City of Mati): the test. Seven roaming syokoys (Pac-Man ghosts with
        // chamber visits, like Maze A), a little faster and sharper-eyed, with less cover.
        private static readonly MazeSpec TunnelsB = new MazeSpec
        {
            name = "Labyrinth_Tunnels_B", id = "mazeB",
            area = new Rect(2040f, 330f, 470f, 320f),
            grid = new Rect(2050f, 190f, 475f, 420f),
            fromX = 2085f, toX = 2495f,
            guardAt = new[] { 0.15f, 0.29f, 0.43f, 0.57f, 0.71f, 0.85f },
            minGap = 4f,
            guards = new[]
            {
                new GuardSpec(GuardKind.Wanderer, 0.1f, WholeMaze),
                new GuardSpec(GuardKind.Wanderer, 0.2f, WholeMaze),
                new GuardSpec(GuardKind.Wanderer, 0.34f, WholeMaze),
                new GuardSpec(GuardKind.Wanderer, 0.46f, WholeMaze),
                new GuardSpec(GuardKind.Wanderer, 0.6f, WholeMaze),
                new GuardSpec(GuardKind.Wanderer, 0.76f, WholeMaze),
                new GuardSpec(GuardKind.Wanderer, 0.92f, WholeMaze),
            },
            patrolSpeed = 2.7f, chaseSpeed = 5.4f, sight = 16f, thicketGap = 50f,
            checkpointAt = new[] { 0.04f, 0.5f, 0.74f, 0.96f },
            checkpointNames = new[] { "Entrance", "Middle", "Straight", "Exit" },
        };

        private const float WholeMaze = 100000f;   // a wanderer's range: every tunnel it can reach
        private const float Cell = 5f;
        private const float SyokoyScale = 1.6f;
        private const string SyokoyPrefab = "Assets/Lalim/Prefabs/Characters/PF_Syokoy.prefab";
        private const string Root = "Level3_Mindanao";

        [MenuItem("Tools/Lalim/Level 3/Build Maze A Syokoys")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build() => Build(TunnelsA);

        [MenuItem("Tools/Lalim/Level 3/Build Maze B Syokoys")]
        public static void BuildMenuB() => Debug.Log(BuildB());

        public static string BuildB() => Build(TunnelsB);

        /// <summary>
        /// Only the syokoys of both mazes, rebuilt in place (2026-11-26): the checkpoints, cover, spring and
        /// dressing stay as they are, and so does everything that points at them. The main way is read back
        /// from the maze's "MainRoute (editor reference)".
        /// </summary>
        [MenuItem("Tools/Lalim/Level 3/Rebuild Maze Syokoys Only (A and B)")]
        public static void RebuildGuardsMenu() => Debug.Log(RebuildGuards());

        public static string RebuildGuards() => RebuildGuards(TunnelsA) + RebuildGuards(TunnelsB);

        private static string RebuildGuards(MazeSpec spec)
        {
            var report = new StringBuilder($"[Maze {spec.name}: syokoys only]\n");
            GameObject level = GameObject.Find(Root);
            if (level == null) return "No " + Root + " in the open scene (04_Mindanao).";
            Transform root = level.transform.Find("[Maze_" + spec.id + "]");
            SyokoyMaze maze = root != null ? root.GetComponent<SyokoyMaze>() : null;
            Transform routeGo = root != null ? root.Find("MainRoute (editor reference)") : null;
            Network net = Network.Load(spec.id);
            if (maze == null || routeGo == null || net == null) return report.Append("  ! maze, main route or network missing: run the full build\n").ToString();

            var path = new List<Vector3>();
            for (int i = 0; i < routeGo.childCount; i++) path.Add(routeGo.GetChild(i).position);
            var adj = net.Adjacency();
            List<int> nodes = net.Path(net.entry, net.exit, adj);
            var checkpoints = new List<Checkpoint>(maze.EditorCheckpoints);
            Vector3 springAt = checkpoints.Count > 1 && checkpoints[1] != null ? checkpoints[1].transform.position : At(path, 0.5f, out _);

            var old = new List<GameObject>();
            foreach (Syokoy s in root.GetComponentsInChildren<Syokoy>(true)) old.Add(s.gameObject);
            foreach (GameObject o in old) Object.DestroyImmediate(o);
            report.AppendLine($"  removed {old.Count} old syokoys");

            List<Syokoy> guards = BuildRoleGuards(root, spec, net, adj, nodes, path, springAt, report);
            maze.EditorSetGuards(guards);
            EditorUtility.SetDirty(maze);
            EditorSceneManager.MarkSceneDirty(level.scene);
            return report.ToString();
        }

        private static string Build(MazeSpec spec)
        {
            var report = new StringBuilder($"[Maze {spec.name}]\n");
            GameObject level = GameObject.Find(Root);
            if (level == null) return "No " + Root + " in the open scene (04_Mindanao).";

            Network net = Network.Load(spec.id);
            if (net != null) return BuildFromNetwork(spec, net, level, report);

            bool backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            try
            {
                var g = new Grid(spec.grid, spec.minGap);
                g.Scan();
                g.Clearance();
                List<int> route = g.Route(spec.fromX, spec.toX);
                if (route == null) return report.Append("  ! no way through the maze on the grid").ToString();
                List<Vector3> path = Unsnag(g.ToWorld(route), out int moved, out int blocked);
                float length = Length(path);
                report.AppendLine($"  route clearance: {moved} points nudged off rock, {blocked} tight spots left");
                int tight = route[0];
                foreach (int c in route) if (g.Gap[c] < g.Gap[tight]) tight = c;
                report.AppendLine($"  grid {g.W}x{g.H}, open {g.OpenCount}, route {route.Count} cells, {length:F0} m, lowest water {g.Gap[tight]:F1} m at {g.CellCentre(tight):F0}");

                Transform old = level.transform.Find("[Maze_" + spec.id + "]");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var root = new GameObject("[Maze_" + spec.id + "]").transform;
                root.SetParent(level.transform, false);

                var routeGo = new GameObject("MainRoute (editor reference)").transform;
                routeGo.SetParent(root, false);
                for (int i = 0; i < path.Count; i++)
                {
                    var n = new GameObject("R" + i).transform;
                    n.SetParent(routeGo, false);
                    n.position = path[i];
                }

                List<Checkpoint> checkpoints = BuildCheckpoints(root, spec, path, report);
                BuildSpring(root, spec, checkpoints[1].transform.position, report);
                List<Syokoy> guards = BuildGuards(root, spec, g, route, path, report);
                int nooks = BuildNooks(root, spec, g, route, guards, report);

                var maze = root.gameObject.AddComponent<SyokoyMaze>();
                maze.EditorSetup(spec.name, spec.area, guards, checkpoints);
                EnsurePearlLight(level.transform, report);

                report.AppendLine($"  {guards.Count} syokoys, {nooks} crevices, {checkpoints.Count} checkpoints");
                EditorSceneManager.MarkSceneDirty(level.scene);
            }
            finally
            {
                Physics.queriesHitBackfaces = backfaces;
            }
            return report.ToString();
        }

        // ───────────────────────── The tube network (Round 2) ─────────────────────────

        private const string NetworkFile = "Assets/Lalim/Models/Environment/Mindanao/maze_network.json";

        [System.Serializable] private class NetworkFileData { public List<Network> mazes; }

        [System.Serializable]
        private class Network
        {
            public string id;
            public List<float> nodes;   // x, y, z per node (Unity)
            public List<string> kinds;  // joint, piece, chamber (a dead end), tube, mouth
            public List<int> edges;     // pairs
            public int entry, exit;

            public int Count => kinds.Count;
            public Vector3 Node(int i) => new Vector3(nodes[i * 3], nodes[i * 3 + 1], nodes[i * 3 + 2]);

            public static Network Load(string id)
            {
                if (!System.IO.File.Exists(NetworkFile)) return null;
                var data = JsonUtility.FromJson<NetworkFileData>(System.IO.File.ReadAllText(NetworkFile));
                if (data == null || data.mazes == null) return null;
                foreach (Network n in data.mazes) if (n.id == id) return n;
                return null;
            }

            public List<int>[] Adjacency()
            {
                var adj = new List<int>[Count];
                for (int i = 0; i < Count; i++) adj[i] = new List<int>();
                for (int e = 0; e + 1 < edges.Count; e += 2) { adj[edges[e]].Add(edges[e + 1]); adj[edges[e + 1]].Add(edges[e]); }
                return adj;
            }

            /// <summary>Node indices from a to b (Dijkstra on centreline length).</summary>
            public List<int> Path(int a, int b, List<int>[] adj)
            {
                var dist = new float[Count]; var prev = new int[Count];
                for (int i = 0; i < Count; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
                dist[a] = 0f;
                var open = new List<int> { a };
                while (open.Count > 0)
                {
                    int u = open[0];
                    foreach (int o in open) if (dist[o] < dist[u]) u = o;
                    open.Remove(u);
                    if (u == b) break;
                    foreach (int v in adj[u])
                    {
                        float d = dist[u] + Vector3.Distance(Node(u), Node(v));
                        if (d < dist[v]) { if (dist[v] == float.MaxValue) open.Add(v); dist[v] = d; prev[v] = u; }
                    }
                }
                if (prev[b] < 0 && a != b) return null;
                var path = new List<int>();
                for (int c = b; c >= 0; c = prev[c]) path.Add(c);
                path.Reverse();
                return path;
            }
        }

        private static string BuildFromNetwork(MazeSpec spec, Network net, GameObject level, StringBuilder report)
        {
            var adj = net.Adjacency();
            List<int> nodes = net.Path(net.entry, net.exit, adj);
            if (nodes == null) return report.Append("  ! the network doesn't join its two mouths").ToString();
            // The centreline, every ~4 m.
            var path = new List<Vector3>();
            for (int i = 0; i < nodes.Count; i++)
            {
                Vector3 p = net.Node(nodes[i]);
                if (i > 0)
                {
                    Vector3 q = net.Node(nodes[i - 1]);
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(q, p) / 4f));
                    for (int k = 1; k < steps; k++) path.Add(Vector3.Lerp(q, p, k / (float)steps));
                }
                path.Add(p);
            }
            // Junction centres and bends can sit against the tube wall: nudge each point until a diver fits.
            bool backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            path = Unsnag(path, out int moved, out int blocked);
            Physics.queriesHitBackfaces = backfaces;
            report.AppendLine($"  tube network: {net.Count} nodes, main way {nodes.Count} nodes, {Length(path):F0} m, mouths {path[0]:F0} → {path[path.Count - 1]:F0}; {moved} points nudged off the walls, {blocked} tight spots left");

            Transform old = level.transform.Find("[Maze_" + spec.id + "]");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("[Maze_" + spec.id + "]").transform;
            root.SetParent(level.transform, false);
            var routeGo = new GameObject("MainRoute (editor reference)").transform;
            routeGo.SetParent(root, false);
            for (int i = 0; i < path.Count; i++)
            {
                var n = new GameObject("R" + i).transform;
                n.SetParent(routeGo, false);
                n.position = path[i];
            }

            List<Checkpoint> checkpoints = BuildCheckpoints(root, spec, path, report);
            Vector3 springAt = checkpoints[1].transform.position;
            BuildSpring(root, spec, springAt, report);

            // Crevices: every dead end off the main way (the chambers and the blind tube ends).
            var onWay = new HashSet<int>(nodes);
            var cover = new List<Vector3> { springAt };
            // How far each node is along the tunnels from the main way, and where its branch leaves it:
            // a dead end only counts as cover for the stretch of main way it can be reached from (a
            // tunnel crossing 10 m overhead is no hiding place).
            var fromWay = new Dictionary<int, float>();
            var leaves = new Dictionary<int, int>();
            var frontier = new List<int>();
            foreach (int w in nodes) { fromWay[w] = 0f; leaves[w] = w; frontier.Add(w); }
            while (frontier.Count > 0)
            {
                int u = frontier[0];
                foreach (int o in frontier) if (fromWay[o] < fromWay[u]) u = o;
                frontier.Remove(u);
                foreach (int v in adj[u])
                {
                    float d = fromWay[u] + Vector3.Distance(net.Node(u), net.Node(v));
                    if (fromWay.TryGetValue(v, out float seen) && seen <= d) continue;
                    if (!fromWay.ContainsKey(v)) frontier.Add(v);
                    fromWay[v] = d; leaves[v] = leaves[u];
                }
            }
            int count = 0;
            for (int i = 0; i < net.Count; i++)
            {
                if (onWay.Contains(i) || net.kinds[i] == "mouth") continue;
                if (net.kinds[i] != "chamber" && adj[i].Count != 1) continue;
                var go = new GameObject($"Crevice_{spec.id}_{++count}");
                go.transform.SetParent(root, false);
                go.transform.position = net.Node(i);
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(8f, 6f, 8f);
                go.AddComponent<HidingZone>().EditorSetup(HidingZone.Kind.Crevice);
                if (fromWay.TryGetValue(i, out float off) && off <= 30f) cover.Add(net.Node(leaves[i]));
            }
            int thickets = BuildThickets(root, spec, path, cover, report);
            if (spec.hideCrystals) HideCrystals(spec, report);
            if (spec.foliage) BuildFoliage(root, spec, net, report);

            List<Syokoy> guards = spec.guards != null
                ? BuildRoleGuards(root, spec, net, adj, nodes, path, springAt, report)
                : BuildGuards(root, spec, null, null, path, report);

            var maze = root.gameObject.AddComponent<SyokoyMaze>();
            maze.EditorSetup(spec.name, spec.area, guards, checkpoints);
            EnsurePearlLight(level.transform, report);
            report.AppendLine($"  {guards.Count} syokoys, {count} crevices (dead ends), {thickets} thickets, {checkpoints.Count} checkpoints");
            EditorSceneManager.MarkSceneDirty(level.scene);
            return report.ToString();
        }

        private const float DiverRadius = 1.1f;

        /// <summary>
        /// The grid only knows floor and ceiling; dressing rocks and arches also stick into the
        /// tunnels. Moves each route point (up, then sideways) until a diver-sized sphere fits there
        /// and passes from the previous point, so the main way (and the guards on it) never snags.
        /// </summary>
        private static List<Vector3> Unsnag(List<Vector3> pts, out int moved, out int blocked)
        {
            moved = 0; blocked = 0;
            var result = new List<Vector3>();
            var offsets = new List<Vector3> { Vector3.zero };
            foreach (float up in new[] { 0f, 1.5f, 3f, -1.5f, 4.5f, -3f })
                foreach (float side in new[] { 0f, 2f, -2f, 4f, -4f, 6f, -6f })
                    if (up != 0f || side != 0f) offsets.Add(new Vector3(side, up, 0f));
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 p = pts[i];
                Vector3 dir = pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)];
                dir.y = 0f;
                Vector3 right = dir.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, dir.normalized) : Vector3.right;
                Vector3 chosen = p;
                bool ok = false;
                foreach (Vector3 o in offsets)
                {
                    Vector3 c = p + right * o.x + Vector3.up * o.y;
                    if (Physics.CheckSphere(c, DiverRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    if (result.Count > 0 && SegmentBlocked(result[result.Count - 1], c)) continue;
                    chosen = c; ok = true;
                    break;
                }
                if (!ok && result.Count > 0)
                {
                    // Over or under an arch: a lifted (or lowered) waypoint between the two.
                    Vector3 prev = result[result.Count - 1];
                    foreach (float up in new[] { 3f, 5f, -2.5f })
                    {
                        Vector3 mid = (prev + p) * 0.5f + Vector3.up * up;
                        if (Physics.CheckSphere(mid, DiverRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                        if (SegmentBlocked(prev, mid) || SegmentBlocked(mid, p)) continue;
                        result.Add(mid);
                        ok = true;
                        moved++;
                        break;
                    }
                }
                if (!ok) blocked++;
                else if (chosen != p) moved++;
                result.Add(chosen);
            }
            return result;
        }

        private static bool SegmentBlocked(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            return len > 0.01f && Physics.SphereCast(a, DiverRadius * 0.9f, d / len, out _, len, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private static float Length(List<Vector3> p)
        {
            float l = 0f;
            for (int i = 1; i < p.Count; i++) l += Vector3.Distance(p[i - 1], p[i]);
            return l;
        }

        /// <summary>The point at a fraction of the way along a path, and the index of the segment it's on.</summary>
        private static Vector3 At(List<Vector3> p, float fraction, out int segment)
        {
            float want = Length(p) * Mathf.Clamp01(fraction), acc = 0f;
            for (int i = 1; i < p.Count; i++)
            {
                float d = Vector3.Distance(p[i - 1], p[i]);
                if (acc + d >= want) { segment = i - 1; return Vector3.Lerp(p[i - 1], p[i], d > 0f ? (want - acc) / d : 0f); }
                acc += d;
            }
            segment = p.Count - 2;
            return p[p.Count - 1];
        }

        // ───────────────────────── Pieces ─────────────────────────

        private static List<Checkpoint> BuildCheckpoints(Transform root, MazeSpec spec, List<Vector3> path, StringBuilder report)
        {
            var list = new List<Checkpoint>();
            float[] at = spec.checkpointAt;
            string[] names = spec.checkpointNames;
            for (int i = 0; i < at.Length; i++)
            {
                Vector3 p = At(path, at[i], out int seg);
                Vector3 dir = path[Mathf.Min(seg + 1, path.Count - 1)] - path[seg];
                dir.y = 0f;
                var go = new GameObject($"Checkpoint_{spec.id}_{names[i]}");
                go.transform.SetParent(root, false);
                go.transform.position = p;
                go.transform.rotation = Quaternion.LookRotation(dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.right);
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(16f, 14f, 3f);
                var cp = go.AddComponent<Checkpoint>();
                var so = new SerializedObject(cp);
                so.FindProperty("_checkpointId").stringValue = $"mindanao_{spec.id}_{names[i].ToLowerInvariant()}";
                so.FindProperty("_sectionId").stringValue = "mindanao_" + spec.id;
                so.ApplyModifiedPropertiesWithoutUndo();
                list.Add(cp);
            }
            return list;
        }

        private static List<Syokoy> BuildGuards(Transform root, MazeSpec spec, Grid g, List<int> route, List<Vector3> path, StringBuilder report)
        {
            var guards = new List<Syokoy>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SyokoyPrefab);
            if (prefab == null) { report.AppendLine("  ! no PF_Syokoy"); return guards; }
            float total = Length(path);
            const float half = 24f;   // each guard's stretch: about 48 m of tunnel
            for (int i = 0; i < spec.guardAt.Length; i++)
            {
                float f = spec.guardAt[i];
                var stretch = new List<Vector3>();
                for (float d = -half; d <= half + 0.01f; d += 6f)
                    stretch.Add(At(path, f + d / total, out _));
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                go.name = $"Syokoy_{spec.id}_{i + 1}";
                go.transform.position = stretch[0];
                go.transform.localScale = Vector3.one * SyokoyScale;
                Vector3 dir = stretch[1] - stretch[0]; dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(dir.normalized);
                var s = go.AddComponent<Syokoy>();
                s.EditorSetup(stretch, go.GetComponent<Animator>());
                guards.Add(s);
                report.AppendLine($"  {go.name}: {f:P0} of the way, from {stretch[0]:F0} to {stretch[stretch.Count - 1]:F0}");
            }
            return guards;
        }

        // ───────────────────────── The maze rebuild: guards by role ─────────────────────────

        /// <summary>
        /// Places each syokoy of <see cref="MazeSpec.guards"/>: a pacer on a stretch of the main way, a
        /// sentry at the junction nearest its spot (looking down each branch; in a plain tunnel, both
        /// ways along it), a wanderer over the tunnels within its range of tunnel (the mouths kept out).
        /// </summary>
        private static List<Syokoy> BuildRoleGuards(Transform root, MazeSpec spec, Network net, List<int>[] adj, List<int> wayNodes, List<Vector3> path, Vector3 springAt, StringBuilder report)
        {
            var guards = new List<Syokoy>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SyokoyPrefab);
            if (prefab == null) { report.AppendLine("  ! no PF_Syokoy"); return guards; }
            float total = Length(path);
            Vector3 mouthA = path[0], mouthB = path[path.Count - 1];
            // Wanderers keep away from where the diver comes back after a catch (the checkpoints)
            // and from the mouths, so a respawn is never straight into a syokoy's arms.
            // Only the mouths now (2026-11-26): the old clear zones round the checkpoints and the spring cut the
            // tunnels into pockets (two Maze A syokoys were penned in ~20 m of tunnel). The ghosts roam all of
            // it; a catch still sends them back with a pause before they can chase again (ResetToRoute).
            var keepClear = new List<(Vector3 at, float radius)> { (mouthA, 20f), (mouthB, 20f) };
            var usedJunctions = new HashSet<int>();

            for (int gi = 0; gi < spec.guards.Length; gi++)
            {
                GuardSpec g = spec.guards[gi];
                Vector3 spot = At(path, g.at, out _);
                List<Vector3> route = null, lookAt = null, roamNodes = null;
                List<int> roamLinks = null, dens = null;
                Syokoy.Role role;
                float sight = spec.sight, half = 55f;
                string where;

                switch (g.kind)
                {
                    case GuardKind.Sentry:
                    {
                        role = Syokoy.Role.Sentry;
                        sight = spec.sight * 1.5f; half = 32f;
                        int j = -1; float bestD = 45f;
                        for (int i = 0; i < net.Count; i++)
                        {
                            if ((adj[i].Count < 3 && net.kinds[i] != "piece") || usedJunctions.Contains(i)) continue;
                            if (Vector3.Distance(net.Node(i), springAt) < 25f) continue;   // the spring is for resting
                            float d = Vector3.Distance(net.Node(i), spot);
                            if (d < bestD) { bestD = d; j = i; }
                        }
                        lookAt = new List<Vector3>();
                        if (j >= 0)
                        {
                            usedJunctions.Add(j);
                            route = new List<Vector3> { Nudge(net.Node(j)) };
                            foreach (int n in adj[j]) lookAt.Add(Nudge(DownBranch(net, adj, j, n, 16f)));
                            where = $"junction of {adj[j].Count} at {route[0]:F0}";
                        }
                        else
                        {
                            // A plain tunnel: it watches back and forth along it (not over the spring).
                            float at = g.at;
                            while (Vector3.Distance(At(path, at, out _), springAt) < 25f && at > 0.05f) at -= 5f / total;
                            spot = At(path, at, out _);
                            route = new List<Vector3> { spot };
                            lookAt.Add(At(path, at - 18f / total, out _));
                            lookAt.Add(At(path, at + 18f / total, out _));
                            where = $"tunnel at {spot:F0}";
                        }
                        break;
                    }
                    case GuardKind.Wanderer:
                    {
                        role = Syokoy.Role.Wanderer;
                        half = 60f;
                        int start = 0; float bestD = float.MaxValue;
                        foreach (int i in wayNodes)
                        {
                            float d = Vector3.Distance(net.Node(i), spot);
                            if (d < bestD) { bestD = d; start = i; }
                        }
                        // Every node within its range of tunnel from the start (Dijkstra), away from the mouths.
                        var dist = new Dictionary<int, float> { { start, 0f } };
                        var open = new List<int> { start };
                        while (open.Count > 0)
                        {
                            int u = open[0];
                            foreach (int o in open) if (dist[o] < dist[u]) u = o;
                            open.Remove(u);
                            foreach (int v in adj[u])
                            {
                                float d = dist[u] + Vector3.Distance(net.Node(u), net.Node(v));
                                if (d > g.size || net.kinds[v] == "mouth") continue;
                                bool tooNear = false;
                                foreach (var (at, radius) in keepClear) if (Vector3.Distance(net.Node(v), at) < radius) { tooNear = true; break; }
                                if (tooNear) continue;
                                if (!dist.TryGetValue(v, out float old) || d < old) { if (!dist.ContainsKey(v)) open.Add(v); dist[v] = d; }
                            }
                        }
                        var index = new Dictionary<int, int>();
                        roamNodes = new List<Vector3>();
                        foreach (int i in dist.Keys) { index[i] = roamNodes.Count; roamNodes.Add(Nudge(net.Node(i))); }
                        roamLinks = new List<int>();
                        for (int e = 0; e + 1 < net.edges.Count; e += 2)
                            if (index.TryGetValue(net.edges[e], out int a) && index.TryGetValue(net.edges[e + 1], out int b)) { roamLinks.Add(a); roamLinks.Add(b); }
                        route = new List<Vector3> { roamNodes[index[start]] };
                        // The chambers (and blind tube ends) it can reach: where it goes to linger now and then.
                        dens = new List<int>();
                        foreach (var kv in index)
                        {
                            int node = kv.Key;
                            if (net.kinds[node] != "chamber" && adj[node].Count != 1) continue;
                            bool dup = false;
                            foreach (int d in dens) if (Vector3.Distance(roamNodes[d], roamNodes[kv.Value]) < 15f) { dup = true; break; }
                            if (!dup) dens.Add(kv.Value);
                        }
                        where = g.size >= WholeMaze
                            ? $"{roamNodes.Count} tunnel points (all it can reach) from {route[0]:F0}, {dens.Count} chambers to visit"
                            : $"{roamNodes.Count} tunnel points within {g.size:F0} m of {route[0]:F0}";
                        break;
                    }
                    default:
                    {
                        role = Syokoy.Role.Pacer;
                        route = new List<Vector3>();
                        for (float d = -g.size; d <= g.size + 0.01f; d += 6f) route.Add(At(path, g.at + d / total, out _));
                        if (g.reverse) route.Reverse();
                        where = $"{g.size * 2f:F0} m from {route[0]:F0} to {route[route.Count - 1]:F0}";
                        break;
                    }
                }

                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
                go.name = $"Syokoy_{spec.id}_{gi + 1}_{role}";
                go.transform.position = route[0];
                go.transform.localScale = Vector3.one * SyokoyScale;
                Vector3 face = (lookAt != null && lookAt.Count > 0 ? lookAt[0] : route.Count > 1 ? route[1] : route[0] + Vector3.right) - route[0];
                face.y = 0f;
                if (face.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(face.normalized);
                var s = go.AddComponent<Syokoy>();
                s.EditorSetup(role, route, lookAt, roamNodes, roamLinks, go.GetComponent<Animator>(),
                    spec.patrolSpeed, spec.chaseSpeed, sight, half, dens);
                guards.Add(s);
                report.AppendLine($"  {go.name}: {g.at:P0} of the way, {where}");
            }
            return guards;
        }

        /// <summary>A point about <paramref name="metres"/> down the branch from a junction through one neighbour (or the branch's end).</summary>
        private static Vector3 DownBranch(Network net, List<int>[] adj, int junction, int first, float metres)
        {
            int prev = junction, cur = first;
            float acc = Vector3.Distance(net.Node(junction), net.Node(first));
            while (acc < metres && adj[cur].Count == 2)
            {
                int next = adj[cur][0] == prev ? adj[cur][1] : adj[cur][0];
                acc += Vector3.Distance(net.Node(cur), net.Node(next));
                prev = cur; cur = next;
            }
            return net.Node(cur);
        }

        /// <summary>A tunnel point moved (up first, then sideways) until a syokoy fits there.</summary>
        private static Vector3 Nudge(Vector3 p)
        {
            bool backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            try
            {
                foreach (float up in new[] { 0f, 1.5f, 3f, -1.5f })
                    foreach (Vector3 side in new[] { Vector3.zero, Vector3.right * 2f, Vector3.left * 2f, Vector3.forward * 2f, Vector3.back * 2f })
                    {
                        Vector3 c = p + Vector3.up * up + side;
                        if (!Physics.CheckSphere(c, DiverRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return c;
                    }
                return p;
            }
            finally { Physics.queriesHitBackfaces = backfaces; }
        }

        private static readonly string[] ThicketPlants =
        {
            "Assets/Davis3D/LowpolyOceanPack/Prefabs/Foliage/SM_Plant_Kelp_1 Variant.prefab",
            "Assets/Davis3D/LowpolyOceanPack/Prefabs/Foliage/SM_Plant_Kelp_2 Variant.prefab",
            "Assets/Davis3D/LowpolyOceanPack/Prefabs/Foliage/SM_Plant_Seaweed_A Variant.prefab",
            "Assets/Davis3D/LowpolyOceanPack/Prefabs/Foliage/SM_Plant_Seaweed_B1 Variant.prefab",
            "Assets/Davis3D/LowpolyOceanPack/Prefabs/Foliage/SM_Plant_Seaweed_B2 Variant.prefab",
        };

        /// <summary>
        /// Seaweed thickets on the main way wherever it runs more than <see cref="MazeSpec.thicketGap"/>
        /// metres with no cover near it (the long straights): a tall clump against one side of the
        /// tunnel, alternating sides, to hide in while a pacer swims past down the middle.
        /// </summary>
        private static int BuildThickets(Transform root, MazeSpec spec, List<Vector3> path, List<Vector3> cover, StringBuilder report)
        {
            int count = 0;
            float since = 0f;
            bool left = true;
            for (int i = 1; i < path.Count; i++)
            {
                since += Vector3.Distance(path[i - 1], path[i]);
                bool near = false;
                foreach (Vector3 c in cover) if (Vector3.Distance(c, path[i]) < 25f) { near = true; break; }
                if (near) { since = 0f; continue; }
                if (since < spec.thicketGap || i > path.Count - 4) continue;
                since = 0f;

                Vector3 dir = path[Mathf.Min(i + 1, path.Count - 1)] - path[i - 1];
                dir.y = 0f;
                Vector3 side = Vector3.Cross(Vector3.up, dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward) * (left ? -1f : 1f);
                left = !left;
                Vector3 at = path[i] + side * 1.8f;
                float floor = at.y - 4f;
                if (Physics.SphereCast(at + Vector3.up, 1.5f, Vector3.down, out RaycastHit hit, 14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) floor = hit.point.y;

                var go = new GameObject($"Thicket_{spec.id}_{++count}");
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(at.x, floor + 3f, at.z);
                go.transform.rotation = Quaternion.LookRotation(dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward);
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(4f, 5f, 5f);
                go.AddComponent<HidingZone>().EditorSetup(HidingZone.Kind.Thicket);
                cover.Add(at);

                var dress = new GameObject("Dressing").transform;
                dress.SetParent(go.transform, false);
                for (int k = 0; k < 7; k++)
                {
                    var plant = AssetDatabase.LoadAssetAtPath<GameObject>(ThicketPlants[(k + count) % ThicketPlants.Length]);
                    if (plant == null) continue;
                    var p = (GameObject)PrefabUtility.InstantiatePrefab(plant, dress);
                    float a = k / 7f * Mathf.PI * 2f + count;
                    float r = 0.6f + (k % 3) * 0.8f;
                    p.transform.position = new Vector3(at.x + Mathf.Cos(a) * r, floor, at.z + Mathf.Sin(a) * r);
                    p.transform.rotation = Quaternion.Euler(0f, k * 53f + count * 17f, 0f);
                    p.transform.localScale = Vector3.one * (1.8f + (k % 4) * 0.35f);
                    foreach (Collider c in p.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                }
                report.AppendLine($"  {go.name} at {at:F0} (floor {floor:F0})");
            }
            return count;
        }

        // ───────────────────────── Dressing ─────────────────────────

        /// <summary>Hides the maze's glowing crystal dressing (<c>Dress_MazeX_*_MK_Crystal</c>, from the Blender build).</summary>
        private static void HideCrystals(MazeSpec spec, StringBuilder report)
        {
            GameObject tunnels = GameObject.Find("Level3_Mindanao/Mindanao_Level/" + spec.name);
            if (tunnels == null) { report.AppendLine("  ! no " + spec.name + " (crystals)"); return; }
            string prefix = "Dress_Maze" + spec.id.Substring(4).ToUpperInvariant() + "_";
            int n = 0;
            foreach (Transform t in tunnels.transform)
            {
                if (!t.name.StartsWith(prefix) || !t.name.EndsWith("_MK_Crystal") || !t.gameObject.activeSelf) continue;
                t.gameObject.SetActive(false);
                EditorUtility.SetDirty(t.gameObject);
                if (PrefabUtility.IsPartOfPrefabInstance(t)) PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
                n++;
            }
            report.AppendLine($"  hid {n} glowing crystal meshes");
        }

        private struct Plant { public string path; public float min, max, weight; }

        // Non-glowing foliage (checked: no emissive materials).
        private static readonly Plant[] Plants =
        {
            new Plant { path = "Assets/Davis3D/LowpolyOceanPack/Prefabs/Foliage/SM_Plant_Seaweed_A Variant.prefab", min = 1.6f, max = 2.6f, weight = 3f },
            new Plant { path = "Assets/Davis3D/LowpolyOceanPack/Prefabs/Foliage/SM_Plant_Seaweed_B1 Variant.prefab", min = 1.6f, max = 2.6f, weight = 3f },
            new Plant { path = "Assets/Davis3D/LowpolyOceanPack/Prefabs/Foliage/SM_Plant_Seaweed_B2 Variant.prefab", min = 1.6f, max = 2.6f, weight = 3f },
            new Plant { path = "Assets/Davis3D/LowpolyOceanPack/Prefabs/Foliage/SM_Plant_Kelp_1 Variant.prefab", min = 0.35f, max = 0.55f, weight = 1.5f },
            new Plant { path = "Assets/Davis3D/LowpolyOceanPack/Prefabs/Foliage/SM_Plant_Kelp_2 Variant.prefab", min = 0.35f, max = 0.55f, weight = 1.5f },
            new Plant { path = "Assets/Davis3D/LowpolyOceanPack/Prefabs/Foliage/SM_Plant_Cluster_A Variant.prefab", min = 0.8f, max = 1.2f, weight = 1f },
            new Plant { path = "Assets/Davis3D/LowpolyOceanPack/Prefabs/Foliage/SM_Plant_Cluster_B Variant.prefab", min = 0.8f, max = 1.2f, weight = 1f },
            new Plant { path = "Assets/Davis3D/LowpolyOceanPack/Prefabs/Foliage/SM_Plant_Funnel Variant.prefab", min = 0.9f, max = 1.3f, weight = 0.7f },
            new Plant { path = "Assets/Davis3D/LowpolyOceanPack/Prefabs/Foliage/SM_Plant_Sponge_1 Variant 1.prefab", min = 0.8f, max = 1.2f, weight = 0.7f },
            new Plant { path = "Assets/Davis3D/LowpolyOceanPack/Prefabs/Foliage/SM_Plant_Anemone Variant.prefab", min = 1.5f, max = 2.2f, weight = 0.7f },
            new Plant { path = "Assets/Lalim/Prefabs/Corals/PF_Reef_plantcoral_1.prefab", min = 0.9f, max = 1.4f, weight = 0.6f },
            new Plant { path = "Assets/Lalim/Prefabs/Corals/PF_Reef_plantcoral_3.prefab", min = 0.9f, max = 1.4f, weight = 0.6f },
            new Plant { path = "Assets/Lalim/Prefabs/Corals/PF_Reef_plantsponge_1.prefab", min = 0.9f, max = 1.3f, weight = 0.6f },
        };

        /// <summary>
        /// Clumps of foliage along the tunnel floors, every <see cref="MazeSpec.foliageSpacing"/> metres of the
        /// tunnel network, to one side or the other of the middle. A clump goes only where there is tunnel
        /// floor below and tunnel roof above (inside a tunnel). No colliders: it is swim-through dressing.
        /// </summary>
        private static void BuildFoliage(Transform root, MazeSpec spec, Network net, StringBuilder report)
        {
            var prefabs = new List<(GameObject go, Plant p)>();
            float total = 0f;
            foreach (Plant p in Plants)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p.path);
                if (go == null) { report.AppendLine("  ! missing " + p.path); continue; }
                prefabs.Add((go, p)); total += p.weight;
            }
            if (prefabs.Count == 0) return;
            string prefix = "Maze" + spec.id.Substring(4).ToUpperInvariant();
            var rng = new System.Random(spec.id.GetHashCode());
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            bool Tunnel(RaycastHit h) => h.collider.name.StartsWith(prefix);

            var parent = new GameObject("Foliage").transform;
            parent.SetParent(root, false);
            var placed = new List<Vector3>();
            int clumps = 0, plants = 0;
            bool backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            try
            {
                float carry = 0f;
                bool left = true;
                for (int e = 0; e + 1 < net.edges.Count; e += 2)
                {
                    Vector3 a = net.Node(net.edges[e]), b = net.Node(net.edges[e + 1]);
                    float len = Vector3.Distance(a, b);
                    Vector3 flat = b - a; flat.y = 0f;
                    Vector3 side = flat.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, flat.normalized) : Vector3.right;
                    for (float d = carry; d < len; d += spec.foliageSpacing)
                    {
                        Vector3 p = Vector3.Lerp(a, b, len > 0f ? d / len : 0f) + side * (left ? -1f : 1f) * R(1.2f, 2.4f);
                        left = !left;
                        if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out RaycastHit floor, 9f, ~0, QueryTriggerInteraction.Ignore) || !Tunnel(floor)) continue;
                        if (!Physics.Raycast(floor.point + Vector3.up * 0.3f, Vector3.up, out RaycastHit roof, 14f, ~0, QueryTriggerInteraction.Ignore) || !Tunnel(roof)) continue;
                        bool near = false;
                        foreach (Vector3 q in placed) if ((q - floor.point).sqrMagnitude < 100f) { near = true; break; }
                        if (near) continue;
                        placed.Add(floor.point);
                        clumps++;
                        int count = 1 + rng.Next(2);
                        for (int k = 0; k < count; k++)
                        {
                            float pick = R(0f, total);
                            var choice = prefabs[0];
                            foreach (var c in prefabs) { pick -= c.p.weight; if (pick <= 0f) { choice = c; break; } }
                            Vector3 at = floor.point + new Vector3(R(-1f, 1f), 0f, R(-1f, 1f));
                            if (Physics.Raycast(at + Vector3.up * 1f, Vector3.down, out RaycastHit h2, 3f, ~0, QueryTriggerInteraction.Ignore) && Tunnel(h2)) at = h2.point;
                            var plant = (GameObject)PrefabUtility.InstantiatePrefab(choice.go, parent);
                            plant.transform.position = at;
                            plant.transform.rotation = Quaternion.Euler(0f, R(0f, 360f), 0f);
                            plant.transform.localScale = Vector3.one * R(choice.p.min, choice.p.max);
                            foreach (Collider col in plant.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
                            foreach (Transform t in plant.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                            plants++;
                        }
                    }
                    carry = 0f;
                }
            }
            finally { Physics.queriesHitBackfaces = backfaces; }
            report.AppendLine($"  foliage: {clumps} clumps, {plants} plants (no glow, no colliders)");
        }

        /// <summary>Crevices: the narrowest side pockets off the main way, near each guard's stretch.</summary>
        private static int BuildNooks(Transform root, MazeSpec spec, Grid g, List<int> route, List<Syokoy> guards, StringBuilder report)
        {
            var onRoute = new HashSet<int>(route);
            var used = new List<Vector3>();
            int count = 0;
            foreach (Syokoy s in guards)
            {
                for (int pick = 0; pick < 2; pick++)
                {
                    Vector3 centre = s.Route[pick == 0 ? 0 : s.Route.Count - 1];   // one near each end of the stretch
                    int best = -1;
                    float bestScore = float.MaxValue;
                    for (int c = 0; c < g.Count; c++)
                    {
                        if (!g.Open[c] || onRoute.Contains(c)) continue;
                        Vector3 w = g.CellCentre(c);
                        float d = Vector2.Distance(new Vector2(w.x, w.z), new Vector2(centre.x, centre.z));
                        if (d < 8f || d > 30f) continue;
                        if (g.RouteDistance(c, onRoute) > 3) continue;            // just off the way, not lost in the maze
                        bool taken = false;
                        foreach (Vector3 u in used) if (Vector2.Distance(new Vector2(u.x, u.z), new Vector2(w.x, w.z)) < 15f) { taken = true; break; }
                        if (taken) continue;
                        float score = g.Clear[c] * 10f + g.OpenNeighbours(c) * 4f + d * 0.2f;   // narrow, dead-end, close
                        if (score < bestScore) { bestScore = score; best = c; }
                    }
                    if (best < 0) continue;
                    Vector3 at = g.CellCentre(best);
                    used.Add(at);
                    var go = new GameObject($"Crevice_{spec.id}_{++count}");
                    go.transform.SetParent(root, false);
                    go.transform.position = at;
                    var box = go.AddComponent<BoxCollider>();
                    box.isTrigger = true;
                    box.size = new Vector3(6f, Mathf.Min(6f, g.Gap[best] * 0.8f), 6f);
                    go.AddComponent<HidingZone>().EditorSetup(HidingZone.Kind.Crevice);
                }
            }
            return count;
        }

        private static readonly string[] SpringStones =
        {
            "Assets/Davis3D/LowpolyOceanPack/Prefabs/Rocks/SM_Rock_Flat_1 Variant.prefab",
            "Assets/Davis3D/LowpolyOceanPack/Prefabs/Rocks/SM_Rock_Flat_2 Variant.prefab",
            "Assets/Davis3D/LowpolyOceanPack/Prefabs/Rocks/SM_Rock_Flat_3 Variant.prefab",
        };
        private static readonly string[] SpringLife =
        {
            "Assets/Lalim/Prefabs/Corals/PF_Reef_plantanemone_1.prefab",
            "Assets/Lalim/Prefabs/Corals/PF_Reef_plantcoral_1.prefab",
            "Assets/Lalim/Prefabs/Corals/PF_Reef_plantcoral_3.prefab",
            "Assets/Lalim/Prefabs/Corals/PF_Reef_plantsponge_1.prefab",
        };

        /// <summary>
        /// The tunnel's rest stop, at its middle checkpoint: clean spring water (no toxic drain) that
        /// is also cover from the syokoys, marked by glowing stones, living coral and rising bubbles.
        /// </summary>
        private static void BuildSpring(Transform root, MazeSpec spec, Vector3 at, StringBuilder report)
        {
            var go = new GameObject($"CleanSpring_{spec.id}");
            go.transform.SetParent(root, false);
            go.transform.position = at;
            var sphere = go.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.radius = 6f;
            Material murk = null;
            GameObject murkGo = GameObject.Find("[LevelFlow]/Zone1/Murk");
            if (murkGo != null) murk = murkGo.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            go.AddComponent<CleanWaterSpring>().EditorSetup(murk, 2.5f);
            go.AddComponent<HidingZone>().EditorSetup(HidingZone.Kind.Thicket);

            float floor = at.y - 3f;
            if (Physics.Raycast(at, Vector3.down, out RaycastHit hit, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) floor = hit.point.y;
            var glow = AssetDatabase.LoadAssetAtPath<Material>("Assets/Lalim/Materials/Mindanao/M_GlowStone_Mint.mat");
            var dress = new GameObject("Dressing").transform;
            dress.SetParent(go.transform, false);
            for (int i = 0; i < 7; i++)
            {
                bool stone = i % 2 == 0;
                string path = stone ? SpringStones[i % SpringStones.Length] : SpringLife[i % SpringLife.Length];
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, dress);
                float a = i / 7f * Mathf.PI * 2f;
                float r = stone ? 4.2f : 3f;
                Vector3 p = new Vector3(at.x + Mathf.Cos(a) * r, floor, at.z + Mathf.Sin(a) * r);
                if (Physics.Raycast(p + Vector3.up * 4f, Vector3.down, out RaycastHit h2, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) p.y = h2.point.y;
                g.transform.position = p;
                g.transform.rotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg + 31f * i, 0f);
                g.transform.localScale = Vector3.one * (stone ? 0.55f : 1.4f);
                if (stone && glow != null) foreach (Renderer rr in g.GetComponentsInChildren<Renderer>()) rr.sharedMaterial = glow;
                foreach (Collider c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            }
            report.AppendLine($"  clean spring at {at:F0} (floor {floor:F0})");
        }

        private static void EnsurePearlLight(Transform level, StringBuilder report)
        {
            if (Object.FindAnyObjectByType<PearlLight>(FindObjectsInactive.Include) != null) return;
            var go = new GameObject("[PearlLight]");
            go.transform.SetParent(level, false);
            go.AddComponent<PearlLight>();
            report.AppendLine("  added [PearlLight]");
        }

        // ───────────────────────── The grid ─────────────────────────

        private class Grid
        {
            public readonly int W, H;
            private readonly Rect _r;
            public bool[] Open;
            public float[] FloorY, Gap;
            public bool[] Rocky;   // dressing rock (a wall rock, an arch) within a diver's reach of the cell's swim height
            public int[] Clear;   // cells to the nearest rock
            public int Count => W * H;
            public int OpenCount { get; private set; }

            private readonly float _minGap;

            public Grid(Rect r, float minGap)
            {
                _r = r;
                _minGap = minGap;
                W = Mathf.CeilToInt(r.width / Cell);
                H = Mathf.CeilToInt(r.height / Cell);
            }

            public Vector3 CellCentre(int c)
            {
                int x = c % W, z = c / W;
                float wx = _r.xMin + (x + 0.5f) * Cell, wz = _r.yMin + (z + 0.5f) * Cell;
                return new Vector3(wx, FloorY[c] + Mathf.Min(3f, Gap[c] * 0.45f), wz);
            }

            public void Scan()
            {
                Open = new bool[Count]; FloorY = new float[Count]; Gap = new float[Count]; Rocky = new bool[Count];
                for (int c = 0; c < Count; c++)
                {
                    int x = c % W, z = c / W;
                    float wx = _r.xMin + (x + 0.5f) * Cell, wz = _r.yMin + (z + 0.5f) * Cell;
                    float f = float.NaN, ceil = float.NaN;
                    foreach (RaycastHit h in Physics.RaycastAll(new Vector3(wx, 80f, wz), Vector3.down, 600f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        string n = h.collider.name;
                        if (n.StartsWith("Terrain_Mindanao_Floor")) f = float.IsNaN(f) ? h.point.y : Mathf.Max(f, h.point.y);
                        else if (n.StartsWith("Terrain_Mindanao_Ceiling")) ceil = float.IsNaN(ceil) ? h.point.y : Mathf.Min(ceil, h.point.y);
                    }
                    bool ok = !float.IsNaN(f) && !float.IsNaN(ceil) && ceil - f >= _minGap;
                    Open[c] = ok;
                    FloorY[c] = float.IsNaN(f) ? 0f : f;
                    Gap[c] = ok ? ceil - f : 0f;
                    if (ok)
                    {
                        OpenCount++;
                        Vector3 swim = new Vector3(wx, f + Mathf.Min(3f, (ceil - f) * 0.45f), wz);
                        foreach (Collider col in Physics.OverlapSphere(swim, 2f, ~0, QueryTriggerInteraction.Ignore))
                            if (!col.name.StartsWith("Terrain_Mindanao")) { Rocky[c] = true; break; }
                    }
                }
            }

            private IEnumerable<int> Neighbours(int c)
            {
                int x = c % W, z = c / W;
                if (x > 0) yield return c - 1;
                if (x < W - 1) yield return c + 1;
                if (z > 0) yield return c - W;
                if (z < H - 1) yield return c + W;
            }

            /// <summary>Including the diagonals: some corridors only touch at a corner on a 5 m grid.</summary>
            private IEnumerable<int> Neighbours8(int c)
            {
                int x = c % W, z = c / W;
                for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    int nx = x + dx, nz = z + dz;
                    if (nx < 0 || nz < 0 || nx >= W || nz >= H) continue;
                    yield return nz * W + nx;
                }
            }

            public int OpenNeighbours(int c)
            {
                int n = 0;
                foreach (int o in Neighbours(c)) if (Open[o]) n++;
                return n;
            }

            public void Clearance()
            {
                Clear = new int[Count];
                var q = new Queue<int>();
                for (int c = 0; c < Count; c++)
                {
                    if (!Open[c]) { Clear[c] = 0; q.Enqueue(c); }
                    else Clear[c] = int.MaxValue;
                }
                while (q.Count > 0)
                {
                    int c = q.Dequeue();
                    foreach (int o in Neighbours(c))
                        if (Clear[o] > Clear[c] + 1) { Clear[o] = Clear[c] + 1; q.Enqueue(o); }
                }
                for (int c = 0; c < Count; c++) if (Clear[c] == int.MaxValue) Clear[c] = 99;   // no rock in the scan at all
            }

            /// <summary>How many steps a cell is from the nearest route cell (capped).</summary>
            public int RouteDistance(int c, HashSet<int> route)
            {
                var seen = new HashSet<int> { c };
                var frontier = new List<int> { c };
                for (int d = 0; d <= 6; d++)
                {
                    var next = new List<int>();
                    foreach (int f in frontier)
                    {
                        if (route.Contains(f)) return d;
                        foreach (int o in Neighbours(f)) if (Open[o] && seen.Add(o)) next.Add(o);
                    }
                    frontier = next;
                }
                return 99;
            }

            /// <summary>Cheapest way from any open cell west of fromX to one east of toX; tight spots cost more.</summary>
            public List<int> Route(float fromX, float toX)
            {
                var cost = new float[Count];
                var prev = new int[Count];
                for (int c = 0; c < Count; c++) { cost[c] = float.MaxValue; prev[c] = -1; }
                var heap = new MinHeap();
                for (int c = 0; c < Count; c++)
                {
                    if (!Open[c] || CellCentre(c).x > fromX) continue;
                    cost[c] = 0f;
                    heap.Push(c, 0f);
                }
                int goal = -1;
                while (heap.Count > 0)
                {
                    heap.Pop(out int c, out float k);
                    if (k > cost[c]) continue;
                    if (CellCentre(c).x >= toX) { goal = c; break; }
                    foreach (int o in Neighbours8(c))
                    {
                        if (!Open[o]) continue;
                        bool diagonal = o % W != c % W && o / W != c / W;
                        float step = (1f + 6f / (Clear[o] * Clear[o]) + (Rocky[o] ? 3f : 0f)) * (diagonal ? 1.414f : 1f);   // keep to the middle of corridors, off the rocks
                        float nk = k + step;
                        if (nk < cost[o]) { cost[o] = nk; prev[o] = c; heap.Push(o, nk); }
                    }
                }
                if (goal < 0) return null;
                var path = new List<int>();
                for (int c = goal; c >= 0; c = prev[c]) path.Add(c);
                path.Reverse();
                return path;
            }

            public List<Vector3> ToWorld(List<int> cells)
            {
                var pts = new List<Vector3>();
                foreach (int c in cells) pts.Add(CellCentre(c));
                return pts;
            }
        }

        private class MinHeap
        {
            private readonly List<KeyValuePair<float, int>> _h = new List<KeyValuePair<float, int>>();
            public int Count => _h.Count;

            public void Push(int item, float key)
            {
                _h.Add(new KeyValuePair<float, int>(key, item));
                int i = _h.Count - 1;
                while (i > 0)
                {
                    int p = (i - 1) / 2;
                    if (_h[p].Key <= _h[i].Key) break;
                    var t = _h[p]; _h[p] = _h[i]; _h[i] = t; i = p;
                }
            }

            public void Pop(out int item, out float key)
            {
                item = _h[0].Value; key = _h[0].Key;
                int last = _h.Count - 1;
                _h[0] = _h[last];
                _h.RemoveAt(last);
                int i = 0;
                while (true)
                {
                    int l = i * 2 + 1, r = l + 1, m = i;
                    if (l < _h.Count && _h[l].Key < _h[m].Key) m = l;
                    if (r < _h.Count && _h[r].Key < _h[m].Key) m = r;
                    if (m == i) break;
                    var t = _h[m]; _h[m] = _h[i]; _h[i] = t; i = m;
                }
            }
        }
    }
}
