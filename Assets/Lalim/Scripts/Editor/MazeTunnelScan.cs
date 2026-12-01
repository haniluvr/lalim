using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Level 3: reads the two labyrinths' tunnel graphs from the tunnel meshes actually in the scene
    /// and writes them to maze_network.json for <see cref="MindanaoMazeBuilder"/>.
    /// The old file came from export_maze_network.py, which rebuilt the pieces' placement from fixed
    /// numbers in build_mindanao_v2.py; the tunnels in the scene were rebuilt since (bigger, another
    /// layout), so the route, the syokoys and the hiding spots ended up outside the tunnels.
    /// How it reads them:
    ///  1. Swimmable space: points on a 2.5 m grid near the tunnel mesh walled in on both sides along two
    ///     of the three axes within 8 m (a tunnel along x or z, or a shaft between levels), with room for a diver; then the
    ///     junction rooms (wall above and below only), reached from those without crossing a wall.
    ///  2. Key points: junctions (three or more ways out), bends, dead ends, and the two mouths (the
    ///     westmost and eastmost swimmable points), found by counting the separate ways out 12.5–16 m away (past a junction room).
    ///  3. The tunnels between key points, followed through the swimmable space, with a point every
    ///     6 m so a syokoy swimming from one to the next stays inside.
    /// Tools ▸ Lalim ▸ Level 3 ▸ Scan Maze Tunnels. Safe to run again (overwrites the file).
    /// </summary>
    public static class MazeTunnelScan
    {
        private const string NetworkFile = "Assets/Lalim/Models/Environment/Mindanao/maze_network.json";
        private const float S = 2.5f;          // grid step
        private const float Reach = 8f;        // how far a wall may be and still enclose a point
        private const float RoomReach = 14f;   // the same above and below, in a junction room
        private const float ShellIn = 12.5f, ShellOut = 16f;

        [System.Serializable] private class FileData { public List<Maze> mazes = new List<Maze>(); }

        [System.Serializable]
        private class Maze
        {
            public string id;
            public List<float> nodes = new List<float>();
            public List<string> kinds = new List<string>();
            public List<int> edges = new List<int>();
            public int entry, exit;
        }

        [MenuItem("Tools/Lalim/Level 3/Scan Maze Tunnels")]
        public static void ScanMenu() => Debug.Log(Scan());

        public static string Scan()
        {
            var report = new StringBuilder("[MazeTunnelScan]\n");
            var data = new FileData();
            foreach (var (id, folder, prefix) in new[] { ("mazeA", "Labyrinth_Tunnels_A", "MazeA"), ("mazeB", "Labyrinth_Tunnels_B", "MazeB") })
            {
                Maze m = ScanMaze(id, folder, prefix, report);
                if (m == null) return report.Append("  ! stopped").ToString();
                data.mazes.Add(m);
            }
            System.IO.File.WriteAllText(NetworkFile, JsonUtility.ToJson(data));
            AssetDatabase.ImportAsset(NetworkFile);
            report.AppendLine("  wrote " + NetworkFile);
            return report.ToString();
        }

        private struct Cell : System.IEquatable<Cell>
        {
            public int x, y, z;
            public Cell(int x, int y, int z) { this.x = x; this.y = y; this.z = z; }
            public bool Equals(Cell o) => x == o.x && y == o.y && z == o.z;
            public override bool Equals(object o) => o is Cell c && Equals(c);
            public override int GetHashCode() => (x * 73856093) ^ (y * 19349663) ^ (z * 83492791);
            public Cell Step(int d) => d switch
            {
                0 => new Cell(x + 1, y, z), 1 => new Cell(x - 1, y, z), 2 => new Cell(x, y + 1, z),
                3 => new Cell(x, y - 1, z), 4 => new Cell(x, y, z + 1), _ => new Cell(x, y, z - 1),
            };
        }

        private static Maze ScanMaze(string id, string folder, string prefix, StringBuilder report)
        {
            GameObject root = GameObject.Find("Level3_Mindanao/Mindanao_Level/" + folder);
            if (root == null) { report.AppendLine($"  ! no {folder}"); return null; }

            // ── 1. Swimmable space ──
            var meshes = new List<MeshFilter>();
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>())
                if (mf.name.StartsWith(prefix) && mf.sharedMesh != null && mf.GetComponent<Collider>() != null) meshes.Add(mf);
            if (meshes.Count == 0) { report.AppendLine($"  ! no {prefix} tunnel meshes with colliders"); return null; }
            Bounds bounds = meshes[0].GetComponent<Renderer>().bounds;
            var near = new HashSet<Vector3Int>();
            foreach (MeshFilter mf in meshes)
            {
                bounds.Encapsulate(mf.GetComponent<Renderer>().bounds);
                Vector3[] v = mf.sharedMesh.vertices;
                for (int i = 0; i < v.Length; i += 2)
                {
                    Vector3 w = mf.transform.TransformPoint(v[i]);
                    near.Add(new Vector3Int(Mathf.FloorToInt(w.x / 5f), Mathf.FloorToInt(w.y / 5f), Mathf.FloorToInt(w.z / 5f)));
                }
            }
            Vector3 origin = bounds.min;
            Vector3 Pos(Cell c) => origin + new Vector3(c.x * S, c.y * S, c.z * S);

            bool backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            var free = new HashSet<Cell>();
            var maybe = new HashSet<Cell>();
            try
            {
                bool WallWithin(Vector3 p, Vector3 d, float reach) => Physics.Raycast(p, d, out RaycastHit h, reach, ~0, QueryTriggerInteraction.Ignore) && h.collider.name.StartsWith(prefix);
                bool Wall(Vector3 p, Vector3 d) => WallWithin(p, d, Reach);
                int nx = Mathf.CeilToInt(bounds.size.x / S), ny = Mathf.CeilToInt(bounds.size.y / S), nz = Mathf.CeilToInt(bounds.size.z / S);
                for (int x = 0; x <= nx; x++)
                for (int z = 0; z <= nz; z++)
                for (int y = 0; y <= ny; y++)
                {
                    var c = new Cell(x, y, z);
                    Vector3 p = Pos(c);
                    int bx = Mathf.FloorToInt(p.x / 5f), by = Mathf.FloorToInt(p.y / 5f), bz = Mathf.FloorToInt(p.z / 5f);
                    bool close = false;
                    for (int dx = -1; dx <= 1 && !close; dx++)
                    for (int dy = -1; dy <= 1 && !close; dy++)
                    for (int dz = -1; dz <= 1 && !close; dz++)
                        close = near.Contains(new Vector3Int(bx + dx, by + dy, bz + dz));
                    if (!close) continue;
                    // Inside a tunnel, whichever way it runs (along x, along z, or a shaft between
                    // levels): walled in on both sides along two of the three axes.
                    bool ys = Wall(p, Vector3.up) && Wall(p, Vector3.down);
                    bool xs = Wall(p, Vector3.right) && Wall(p, Vector3.left);
                    bool zs = Wall(p, Vector3.forward) && Wall(p, Vector3.back);
                    bool tunnel = (ys ? 1 : 0) + (xs ? 1 : 0) + (zs ? 1 : 0) >= 2;
                    // A junction room: open sideways, up to 14 m of wall above and below.
                    bool room = !tunnel && WallWithin(p, Vector3.up, RoomReach) && WallWithin(p, Vector3.down, RoomReach);
                    if ((!tunnel && !room) || Solid(p)) continue;
                    if (tunnel) free.Add(c); else maybe.Add(c);
                }
                // The junction rooms: wall above and below, joined to the tunnels without a wall between.
                var queue = new Queue<Cell>(free);
                while (queue.Count > 0)
                {
                    Cell c = queue.Dequeue();
                    for (int d = 0; d < 6; d++)
                    {
                        Cell n = c.Step(d);
                        if (!maybe.Contains(n) || free.Contains(n)) continue;
                        if (Blocked(Pos(c), Pos(n))) continue;
                        free.Add(n);
                        queue.Enqueue(n);
                    }
                }
            }
            finally { Physics.queriesHitBackfaces = backfaces; }

            // Neighbours with no wall between them.
            var links = new Dictionary<Cell, List<Cell>>();
            foreach (Cell c in free) links[c] = new List<Cell>();
            Physics.queriesHitBackfaces = true;
            try
            {
                foreach (Cell c in free)
                    for (int d = 0; d < 6; d += 2)
                    {
                        Cell n = c.Step(d);
                        if (!free.Contains(n) || Blocked(Pos(c), Pos(n))) continue;
                        links[c].Add(n);
                        links[n].Add(c);
                    }
            }
            finally { Physics.queriesHitBackfaces = backfaces; }

            // Connected pieces. Where two big pieces come within 5 m with no wall between (a connector
            // tube meeting the grid, where the wall test breaks at the seam), they're joined.
            var comp = new Dictionary<Cell, int>();
            var sizes = new List<int>();
            int best = -1, bestSize = 0, compCount = 0;
            void Components()
            {
                comp.Clear(); sizes.Clear(); best = -1; bestSize = 0; compCount = 0;
                foreach (Cell c in free)
                {
                    if (comp.ContainsKey(c)) continue;
                    int size = 0;
                    var q = new Queue<Cell>();
                    q.Enqueue(c); comp[c] = compCount;
                    while (q.Count > 0) { Cell u = q.Dequeue(); size++; foreach (Cell n in links[u]) if (!comp.ContainsKey(n)) { comp[n] = compCount; q.Enqueue(n); } }
                    sizes.Add(size);
                    if (size > bestSize) { bestSize = size; best = compCount; }
                    compCount++;
                }
            }
            Components();
            int bridges = 0;
            Physics.queriesHitBackfaces = true;
            try
            {
                var bridged = new HashSet<long>();
                foreach (Cell c in free)
                {
                    if (sizes[comp[c]] < 40) continue;
                    for (int dx = -2; dx <= 2; dx++)
                    for (int dy = -2; dy <= 2; dy++)
                    for (int dz = -2; dz <= 2; dz++)
                    {
                        var n = new Cell(c.x + dx, c.y + dy, c.z + dz);
                        if (!free.Contains(n) || comp[n] == comp[c] || sizes[comp[n]] < 40) continue;
                        int a = Mathf.Min(comp[c], comp[n]), b = Mathf.Max(comp[c], comp[n]);
                        if (Blocked(Pos(c), Pos(n))) continue;
                        links[c].Add(n); links[n].Add(c);
                        if (bridged.Add(((long)a << 32) | (uint)b)) bridges++;
                    }
                }
            }
            finally { Physics.queriesHitBackfaces = backfaces; }
            if (bridges > 0) Components();
            report.AppendLine($"  {id}: {bridges} pieces joined across seams");
            for (int ci = 0; ci < compCount; ci++)
            {
                if (sizes[ci] < 40) continue;
                Vector3 lo = Vector3.one * 1e6f, hi = -Vector3.one * 1e6f;
                foreach (Cell c in free) if (comp[c] == ci) { lo = Vector3.Min(lo, Pos(c)); hi = Vector3.Max(hi, Pos(c)); }
                report.AppendLine($"    piece {ci}: {sizes[ci]} points, {lo:F0} … {hi:F0}{(ci == best ? " (the labyrinth)" : "")}");
            }
            var cells = new List<Cell>();
            foreach (Cell c in free) if (comp[c] == best) cells.Add(c);
            var inMaze = new HashSet<Cell>(cells);
            report.AppendLine($"  {id}: {free.Count} swimmable points in {compCount} pieces; the labyrinth is {cells.Count} ({cells.Count * S * S * S:F0} m³)");

            // Clearance: steps to the nearest point outside the swimmable space.
            var clear = new Dictionary<Cell, int>();
            var cq = new Queue<Cell>();
            foreach (Cell c in cells)
            {
                bool edge = links[c].Count < 6;
                if (edge) { clear[c] = 1; cq.Enqueue(c); }
            }
            while (cq.Count > 0)
            {
                Cell u = cq.Dequeue();
                foreach (Cell n in links[u]) if (!clear.ContainsKey(n)) { clear[n] = clear[u] + 1; cq.Enqueue(n); }
            }

            // ── 2. Key points ──
            Cell entry = cells[0], exit = cells[0];
            foreach (Cell c in cells)
            {
                if (Pos(c).x < Pos(entry).x || (Mathf.Approximately(Pos(c).x, Pos(entry).x) && clear[c] > clear[entry])) entry = c;
                if (Pos(c).x > Pos(exit).x || (Mathf.Approximately(Pos(c).x, Pos(exit).x) && clear[c] > clear[exit])) exit = c;
            }
            var keys = new List<(Cell cell, string kind)> { (entry, "mouth"), (exit, "mouth") };
            foreach (Cell c in cells)
            {
                if (clear[c] < 2) continue;
                List<Vector3> ways = WaysOut(c, links, Pos);
                string kind = null;
                if (ways.Count >= 3) kind = "piece";
                else if (ways.Count == 1) kind = "chamber";
                else if (ways.Count == 2 && Vector3.Angle(ways[0], ways[1]) < 140f) kind = "joint";
                if (kind == null) continue;
                // One per spot: the roomiest point within 8 m of others of its kind.
                bool merged = false;
                for (int k = 0; k < keys.Count; k++)
                {
                    if (Vector3.Distance(Pos(keys[k].cell), Pos(c)) > 14f) continue;
                    merged = true;
                    if (keys[k].kind == kind && clear[c] > clear[keys[k].cell] && keys[k].kind != "mouth") keys[k] = (c, kind);
                    else if (Rank(kind) > Rank(keys[k].kind) && keys[k].kind != "mouth") keys[k] = (c, kind);
                    break;
                }
                if (!merged) keys.Add((c, kind));
            }

            // ── 3. Tunnels between key points ──
            var maze = new Maze { id = id };
            int AddNode(Vector3 p, string kind)
            {
                maze.nodes.Add(Mathf.Round(p.x * 100f) / 100f); maze.nodes.Add(Mathf.Round(p.y * 100f) / 100f); maze.nodes.Add(Mathf.Round(p.z * 100f) / 100f);
                maze.kinds.Add(kind);
                return maze.kinds.Count - 1;
            }
            var keyNode = new Dictionary<Cell, int>();
            foreach (var k in keys) keyNode[k.cell] = AddNode(Pos(k.cell), k.kind);
            maze.entry = keyNode[entry];
            maze.exit = keyNode[exit];

            // Which key point owns each cell near it (within 5 m), so a walk stops on reaching one.
            var owner = new Dictionary<Cell, Cell>();
            foreach (var k in keys)
            {
                var q = new Queue<Cell>();
                var depth = new Dictionary<Cell, int> { { k.cell, 0 } };
                q.Enqueue(k.cell);
                while (q.Count > 0)
                {
                    Cell u = q.Dequeue();
                    if (!owner.ContainsKey(u)) owner[u] = k.cell;
                    if (depth[u] >= (k.kind == "piece" ? 4 : k.kind == "joint" ? 3 : 2)) continue;
                    foreach (Cell n in links[u]) if (!depth.ContainsKey(n)) { depth[n] = depth[u] + 1; q.Enqueue(n); }
                }
            }
            var joined = new HashSet<long>();
            int tunnels = 0;
            foreach (var k in keys)
            {
                // Walk out from this key point through cells nobody else owns, preferring the middle of the tunnel.
                var prev = new Dictionary<Cell, Cell>();
                var cost = new Dictionary<Cell, float> { { k.cell, 0f } };
                var open = new List<Cell> { k.cell };
                var reached = new List<Cell>();
                while (open.Count > 0)
                {
                    int bi = 0;
                    for (int i = 1; i < open.Count; i++) if (cost[open[i]] < cost[open[bi]]) bi = i;
                    Cell u = open[bi];
                    open.RemoveAt(bi);
                    if (owner.TryGetValue(u, out Cell o) && !o.Equals(k.cell)) { reached.Add(u); continue; }
                    foreach (Cell n in links[u])
                    {
                        float c2 = cost[u] + 1f + 3f / (clear[n] * clear[n]);
                        if (cost.TryGetValue(n, out float old) && old <= c2) continue;
                        if (!cost.ContainsKey(n)) open.Add(n);
                        cost[n] = c2; prev[n] = u;
                    }
                }
                foreach (Cell hit in reached)
                {
                    Cell other = owner[hit];
                    int a = keyNode[k.cell], b = keyNode[other];
                    long pair = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (a == b || !joined.Add(pair)) continue;
                    // The cells from here back to this key point, as tunnel points every ~6 m.
                    var path = new List<Vector3>();
                    for (Cell c = hit; ; c = prev[c]) { path.Add(Pos(c)); if (c.Equals(k.cell) || !prev.ContainsKey(c)) break; }
                    path.Reverse();
                    int last = a;
                    float since = 0f;
                    for (int i = 1; i < path.Count - 1; i++)
                    {
                        since += Vector3.Distance(path[i - 1], path[i]);
                        if (since < 6f) continue;
                        since = 0f;
                        int t = AddNode(path[i], "tube");
                        maze.edges.Add(last); maze.edges.Add(t);
                        last = t;
                    }
                    maze.edges.Add(last); maze.edges.Add(b);
                    tunnels++;
                }
            }

            int junctions = 0, bends = 0, ends = 0;
            foreach (var k in keys) { if (k.kind == "piece") junctions++; else if (k.kind == "joint") bends++; else if (k.kind == "chamber") ends++; }
            report.AppendLine($"  {id}: {junctions} junctions, {bends} bends, {ends} dead ends, {tunnels} tunnels, {maze.kinds.Count} graph points; mouths {Pos(entry):F0} → {Pos(exit):F0}");
            return maze;
        }

        /// <summary>
        /// A wall between two points. The zone gates' barriers don't count: they stand right on the
        /// seam where a connector tube meets the grid, and they open once the zone is done.
        /// </summary>
        private static bool Blocked(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return false;
            foreach (RaycastHit h in Physics.RaycastAll(a, d / len, len, ~0, QueryTriggerInteraction.Ignore))
                if (!h.collider.name.Contains("Barrier")) return true;
            return false;
        }

        /// <summary>No room for a diver here (the gate barriers don't count, as in <see cref="Blocked"/>).</summary>
        private static bool Solid(Vector3 p)
        {
            foreach (Collider c in Physics.OverlapSphere(p, 1f, ~0, QueryTriggerInteraction.Ignore))
                if (!c.name.Contains("Barrier")) return true;
            return false;
        }

        private static int Rank(string kind) => kind switch { "mouth" => 4, "piece" => 3, "chamber" => 2, "joint" => 1, _ => 0 };

        /// <summary>The separate ways out of a point: groups of swimmable points 12.5–16 m away (along the tunnels).</summary>
        private static List<Vector3> WaysOut(Cell from, Dictionary<Cell, List<Cell>> links, System.Func<Cell, Vector3> pos)
        {
            var dist = new Dictionary<Cell, int> { { from, 0 } };
            var q = new Queue<Cell>();
            q.Enqueue(from);
            int inner = Mathf.RoundToInt(ShellIn / S), outer = Mathf.RoundToInt(ShellOut / S);
            var shell = new HashSet<Cell>();
            while (q.Count > 0)
            {
                Cell u = q.Dequeue();
                int d = dist[u];
                if (d >= inner) shell.Add(u);
                if (d >= outer) continue;
                foreach (Cell n in links[u]) if (!dist.ContainsKey(n)) { dist[n] = d + 1; q.Enqueue(n); }
            }
            var ways = new List<Vector3>();
            var seen = new HashSet<Cell>();
            Vector3 o = pos(from);
            foreach (Cell s in shell)
            {
                if (seen.Contains(s)) continue;
                Vector3 sum = Vector3.zero;
                int count = 0;
                var g = new Queue<Cell>();
                g.Enqueue(s); seen.Add(s);
                while (g.Count > 0)
                {
                    Cell u = g.Dequeue();
                    sum += pos(u); count++;
                    foreach (Cell n in links[u]) if (shell.Contains(n) && seen.Add(n)) g.Enqueue(n);
                }
                if (count >= 3) ways.Add((sum / count - o).normalized);
            }
            return ways;
        }
    }
}
