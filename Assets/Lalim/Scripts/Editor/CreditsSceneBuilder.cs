using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Lalim.Cutscene;
using Lalim.Mechanics;
using TMPro;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Builds the end credits scene: a copy of the Realm of Maguayan (its city, temple, residents, fish and
    /// light) with the gameplay taken out (player, HUD, dialogue, Sirena's arrival talk, map bounds, the temple's
    /// portal and offerings), and the camera handed to <see cref="CreditsCameraPath"/>, as in ABZÛ's credits:
    ///  1. the arrival end, low, looking through the arches, then through the middle one (the title shows here);
    ///  2. low between the trident guardians, over the bridges;
    ///  3. up the temple stairs and in through the door; a first circle round the bowl on the Heart of the Sea,
    ///     a second, higher one looking up at the ceilings and the dome; back out;
    ///  4. rising past the temple and round its dome;
    ///  5. down along the west row of guardians;
    ///  6. out among the houses on the west side;
    ///  7. on through all the houses, round the city: the house loop is laid out from the houses themselves
    ///     (between and beside them, low over the sea floor), from the west side through the south and east
    ///     to the north-east, ending with a look back over the city to the temple.
    /// The camera slows inside the temple and among the houses and speeds up over open water (same total time),
    /// through a 45° lens.
    /// "[Credits Life]" fills the city for the credits: more fish schools, turtles, stingrays, jellyfish, whale
    /// sharks, whales and sharks along the route; floating sirena and syokoy in the temple, on the bridges and
    /// by the houses; Kataw villagers in groups among the houses; Manunubo, Bulalakaw and Yumud on the way; the
    /// Bakunawa circling far out in the fog.
    /// Running it again makes a fresh copy of Maguayan, so changes made to Maguayan reach the credits. A camera
    /// path moved by hand in the old credits scene is put back when it has as many points as the new route.
    /// </summary>
    public static class CreditsSceneBuilder
    {
        public const string ScenePath = "Assets/Lalim/Scenes/Others/Credits/Credits.unity";
        private const string MaguayanPath = "Assets/Lalim/Scenes/Others/Maguayan/Maguayan.unity";
        private const string PathRoot = "[Credits Camera Path]";
        private const string LifeRoot = "[Credits Life]";
        private const float CruiseSpeed = 2.2f;   // metres per second along the route (sets the duration)

        private const string Creatures = "Assets/Lalim/Prefabs/Creatures/";
        private const string Characters = "Assets/Lalim/Prefabs/Characters/";
        private const string SeaModels = "Assets/Lalim/Models/sea creatures + elements (fbx)/";

        // Whole roots that are gameplay only.
        private static readonly string[] RemovedRoots =
            { "Player", "GameHUD", "PF_DialogueSystem", "UnderwaterBounds", "[DevBootstrapper]", "Sirena", "--- SIRENA ---" };

        // Scripts that would start the hub's gameplay; their objects stay for their looks.
        private static readonly HashSet<string> RemovedScripts = new HashSet<string>
            { "CameraController", "MaguayanPortal", "MaguayanExploration", "OfferingPedestal" };

        // The route's fixed part: (camera, look at). The arrival end of the avenue is +Z; the temple's
        // centre is (0, 0, −10), its door faces +Z at z ≈ 3 (open to ~7 m), its inner pillars stand at x ±6.6,
        // the Heart of the Sea floats at (0, 3, −15); the dome is ~27 m up; the water's surface is at y 32.
        private static readonly Vector3[,] DefaultPath =
        {
            { new Vector3(0f, 8f, 104f),    new Vector3(0f, 4.5f, 60f) },  // 1. title: low, looking through the arches
            { new Vector3(0f, 4.5f, 88f),   new Vector3(0f, 4f, 40f) },    //    through the middle arch (open ~4 m wide, to ~9 m up)
            { new Vector3(0f, 3.5f, 68f),   new Vector3(0f, 4f, 20f) },    // 2. low between the guardians, over the bridges
            { new Vector3(0f, 3.2f, 40f),   new Vector3(0f, 4f, 0f) },
            { new Vector3(0f, 3.2f, 16f),   new Vector3(0f, 5f, 0f) },     // 3. to the foot of the temple stairs
            { new Vector3(0f, 4.5f, 9f),    new Vector3(0f, 5.5f, -4f) },  //    up the stairs
            { new Vector3(0.2f, 5.6f, 3.5f), new Vector3(1f, 5f, -8f) },   //    through the door (clear to ~8.5 m at its middle)
            { new Vector3(3f, 5.5f, -5f),   new Vector3(0f, 3.2f, -15f) },  //   first circle: round the bowl, on the Heart of the Sea
            { new Vector3(4.3f, 5.5f, -9.5f), new Vector3(0f, 3.2f, -15f) },  //  (pillars at x ±5, z −4.5 and −14.5); kept ~3.5 m
            { new Vector3(2.8f, 6f, -11.8f), new Vector3(0f, 3.2f, -15f) },   //  back and a little above the Heart, over the
            { new Vector3(-2.8f, 6f, -11.8f), new Vector3(0f, 3.2f, -15f) },  //  crystals round its pedestal
            { new Vector3(-4.3f, 5.5f, -9.5f), new Vector3(0f, 3.2f, -15f) },
            { new Vector3(-3f, 5.5f, -5.5f), new Vector3(0f, 12f, -10f) },  //   rising into the second circle
            { new Vector3(1.5f, 8f, -6f),   new Vector3(0f, 16f, -10f) },   //   second circle: higher, looking up at the ceilings
            { new Vector3(4f, 9f, -9.5f),   new Vector3(0f, 17f, -10f) },   //   and the open dome over the bowl (~22 m)
            { new Vector3(2.5f, 9f, -13.5f), new Vector3(0f, 17f, -10f) },
            { new Vector3(-2.5f, 9f, -13.5f), new Vector3(0f, 17f, -10f) },
            { new Vector3(-4f, 9f, -9.5f),  new Vector3(0f, 16f, -8f) },
            { new Vector3(-3f, 7.5f, -5.5f), new Vector3(0f, 6f, 4f) },     //   down, turning to the door
            { new Vector3(-2.5f, 6f, -2f),  new Vector3(0f, 6f, 10f) },     //   left of the statue inside the door
            { new Vector3(-0.3f, 5.8f, 3.5f), new Vector3(0f, 7f, 16f) },   //   and back out
            { new Vector3(0f, 7.5f, 11f),   new Vector3(16f, 10f, 14f) },   //   turning round by the right
            { new Vector3(6f, 12f, 18f),    new Vector3(2f, 14f, 0f) },     // 4. rising past the temple
            { new Vector3(14f, 20f, 6f),    new Vector3(0f, 14f, -10f) },
            { new Vector3(20f, 28f, -25f),  new Vector3(0f, 14f, -10f) },  //    round the dome
            { new Vector3(-12f, 27f, -36f), new Vector3(0f, 12f, -10f) },
            { new Vector3(-32f, 16f, -14f), new Vector3(-19f, 10f, 15f) }, // 5. down to the west row of guardians
            { new Vector3(-31f, 10f, 14f),  new Vector3(-19f, 9f, 40f) },
            { new Vector3(-32f, 9f, 42f),   new Vector3(-20f, 9f, 64f) },
            { new Vector3(-50f, 8f, 52f),   new Vector3(-63f, 4f, 47f) },  // 6. among the houses
            { new Vector3(-60f, 9f, 32f),   new Vector3(-72f, 6f, 26f) },
            { new Vector3(-60f, 9f, 10f),   new Vector3(-79f, 6f, 7f) },
            // 7. then on through all the houses, round the city (HouseLoop, laid out from the houses themselves).
        };

        [MenuItem("Tools/Lalim/Credits/Build Credits Scene")]
        public static void BuildMenu() => Debug.Log("[Credits]\n" + Build());

        public static string Build()
        {
            var report = new System.Text.StringBuilder();
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    return "Cancelled: save or discard the changes in '" + SceneManager.GetSceneAt(i).name + "' first.";

            // Keep a hand-placed path from the last build (only one made for the current route).
            var keptPoints = new List<Vector3>();
            var keptLooks = new List<Vector3>();
            string keptRoute = null;
            if (System.IO.File.Exists(ScenePath))
            {
                Scene old = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                var oldPath = old.GetRootGameObjects().Select(r => r.GetComponent<CreditsCameraPath>()).FirstOrDefault(p => p != null);
                if (oldPath != null && oldPath.points != null && oldPath.lookTargets != null && oldPath.lookTargets.Length == oldPath.points.Length)
                {
                    keptPoints.AddRange(oldPath.points.Select(p => p.position));
                    keptLooks.AddRange(oldPath.lookTargets.Select(p => p.position));
                    keptRoute = oldPath.builtRoute;
                }
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ScenePath));
            if (System.IO.File.Exists(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
            if (!AssetDatabase.CopyAsset(MaguayanPath, ScenePath)) return "Couldn't copy " + MaguayanPath + ".";
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            foreach (var root in scene.GetRootGameObjects())
                if (RemovedRoots.Contains(root.name)) { report.AppendLine("Removed " + root.name); Object.DestroyImmediate(root); }

            int scripts = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                    if (mb != null && RemovedScripts.Contains(mb.GetType().Name)) { Object.DestroyImmediate(mb); scripts++; }
            report.AppendLine($"Removed {scripts} gameplay scripts (camera control, portal, offerings, exploration).");

            Camera cam = scene.GetRootGameObjects().Select(r => r.GetComponent<Camera>()).FirstOrDefault(c => c != null && c.CompareTag("MainCamera"));
            if (cam == null) return "No Main Camera in the copied scene.";

            var path = BuildPath(cam, keptPoints, keptLooks, keptRoute, report);
            report.AppendLine($"Camera path: {path.points.Length} points, {path.duration:0} s.");

            Populate(path, report);
            BuildCreditsText(path, report);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AddToBuildSettings();
            report.AppendLine("Saved " + ScenePath + " (in Build Settings).");
            return report.ToString();
        }

        private static CreditsCameraPath BuildPath(Camera cam, List<Vector3> keptPoints, List<Vector3> keptLooks, string keptRoute, System.Text.StringBuilder report)
        {
            var route = new List<Vector3>();
            var looks = new List<Vector3>();
            for (int i = 0; i < DefaultPath.GetLength(0); i++) { route.Add(DefaultPath[i, 0]); looks.Add(DefaultPath[i, 1]); }
            HouseLoop(route, looks);
            // Hand edits are kept only while the builder's own route is the one they were made on.
            string signature = string.Join(";", route.Concat(looks).Select(v => $"{v.x:0.0},{v.y:0.0},{v.z:0.0}"));
            bool kept = keptPoints.Count == route.Count && keptRoute == signature;
            report.AppendLine(kept ? $"Kept the camera path ({route.Count} points) from the last build."
                                   : keptPoints.Count > 0 ? "The old camera path was for another route: using the new route." : "");

            var pathGo = new GameObject(PathRoot);
            var path = pathGo.AddComponent<CreditsCameraPath>();
            path.target = cam;
            path.fieldOfView = 45f;   // ~83° across on a phone: natural, not stretched at the edges
            path.pointSpeeds = new float[route.Count];
            for (int i = 0; i < route.Count; i++) path.pointSpeeds[i] = PointSpeed(route[i], i >= DefaultPath.GetLength(0));
            path.builtRoute = signature;
            int count = route.Count;
            path.points = new Transform[count];
            path.lookTargets = new Transform[count];
            var pointsParent = new GameObject("Points").transform; pointsParent.SetParent(pathGo.transform, false);
            var looksParent = new GameObject("LookTargets").transform; looksParent.SetParent(pathGo.transform, false);
            for (int i = 0; i < count; i++)
            {
                path.points[i] = new GameObject($"Point_{i:00}").transform;
                path.points[i].SetParent(pointsParent, false);
                path.points[i].position = kept ? keptPoints[i] : route[i];
                path.lookTargets[i] = new GameObject($"Look_{i:00}").transform;
                path.lookTargets[i].SetParent(looksParent, false);
                path.lookTargets[i].position = kept ? keptLooks[i] : looks[i];
            }
            float length = 0f;
            for (int i = 1; i <= 1000; i++) length += Vector3.Distance(SamplePath(path.points, (i - 1) / 1000f), SamplePath(path.points, i / 1000f));
            path.duration = Mathf.Round(length / CruiseSpeed);
            cam.transform.SetPositionAndRotation(path.points[0].position, Quaternion.LookRotation(path.lookTargets[0].position - path.points[0].position));
            return path;
        }

        /// <summary>
        /// Lays the route on from its last point through the houses, all the way round the city (west, south,
        /// east, to the north-east by the avenue's arrival end): one point every 14° round the centre, at the
        /// distance and height (low over the sea floor) that keeps ~5 m from the nearest house without touching
        /// anything, and close to the last point's distance so the glide doesn't zigzag. Each look target is turned
        /// toward the house beside the next point; the last one looks back over the city to the temple.
        /// </summary>
        private static void HouseLoop(List<Vector3> route, List<Vector3> looks)
        {
            var houses = new List<Bounds>();
            foreach (var t in Object.FindObjectsByType<Transform>())
            {
                if (!System.Text.RegularExpressions.Regex.IsMatch(t.name, @"^House_\d+$")) continue;
                var rs = t.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                Bounds b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                houses.Add(b);
            }
            if (houses.Count == 0) return;
            System.Func<Vector3, float> houseDist = p => houses.Min(b => Vector3.Distance(b.ClosestPoint(p), p));
            System.Func<Vector3, Bounds> nearestHouse = p => houses.OrderBy(b => Vector3.Distance(b.ClosestPoint(p), p)).First();

            Vector3 from = route[route.Count - 1];
            float startDeg = Mathf.Atan2(from.z, from.x) * Mathf.Rad2Deg;
            if (startDeg < 0f) startDeg += 360f;
            float lastR = new Vector2(from.x, from.z).magnitude;
            var loop = new List<Vector3>();
            for (float deg = startDeg + 14f; deg <= 422f; deg += 14f)
            {
                float a = deg * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 best = Vector3.zero;
                float bestScore = float.MinValue;
                for (float r = 48f; r <= 105f; r += 2.5f)
                    foreach (float h in new[] { 4.5f, 6f, 8f, 10f })
                    {
                        Vector3 p = dir * r;
                        p.y = Floor(p) + h;
                        if (Solid(p, 3f)) continue;
                        float score = -Mathf.Abs(houseDist(p) - 5f) - 0.12f * Mathf.Abs(r - lastR) - 0.25f * h;
                        if (score > bestScore) { bestScore = score; best = p; }
                    }
                if (bestScore == float.MinValue) continue;
                loop.Add(best);
                lastR = new Vector2(best.x, best.z).magnitude;
            }
            for (int i = 0; i < loop.Count; i++)
            {
                Vector3 ahead = i + 2 < loop.Count ? loop[i + 2]
                    : loop[loop.Count - 1] + (loop[loop.Count - 1] - loop[Mathf.Max(0, loop.Count - 2)]).normalized * 15f * (i + 3 - loop.Count);
                // Turned toward the house beside the next point, so the houses fill the frame as they pass.
                Bounds house = nearestHouse(loop[Mathf.Min(i + 1, loop.Count - 1)]);
                Vector3 look = Vector3.Lerp(ahead, house.center, 0.5f);
                look.y = Mathf.Lerp(loop[i].y - 1f, house.center.y, 0.5f);
                if (i == loop.Count - 1) look = new Vector3(0f, 10f, 0f);   // the last look: back over the city to the temple
                route.Add(loop[i]);
                looks.Add(look);
            }
        }

        /// <summary>The lowest surface under a point (the sea floor, not a roof).</summary>
        private static float Floor(Vector3 p)
        {
            var hits = Physics.RaycastAll(new Vector3(p.x, 60f, p.z), Vector3.down, 120f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            return hits.Length == 0 ? 0f : hits.Min(h => h.point.y);
        }

        /// <summary>A solid thing within <paramref name="radius"/> (the avenue's invisible walls don't count).</summary>
        private static bool Solid(Vector3 p, float radius)
        {
            foreach (var c in Physics.OverlapSphere(p, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!c.name.StartsWith("Wall_")) return true;
            return false;
        }

        /// <summary>
        /// How fast the camera goes at each route point, relative to the rest: slower where it is close to
        /// things (inside the temple, among the houses), faster over open water, the total time unchanged.
        /// </summary>
        private static float PointSpeed(Vector3 p, bool houseLoop)
        {
            if (InTemple(p)) return 0.5f;                                          // inside the temple
            if (Mathf.Abs(p.x) < 4f && p.z >= 5f && p.z < 17f && p.y < 9f) return 0.7f;   // the stairs and the door
            if (houseLoop) return 0.8f;                                            // the loop through the houses
            if (p.x < -45f) return 0.65f;                                          // the west houses
            if (p.y > 11f) return 1.25f;                                           // rising past the temple, round the dome
            return 1.1f;                                                           // the avenue, the west guardians
        }

        /// <summary>Inside the temple (walls at x ±7, from the door at z ≈ 4 to the back at z ≈ −19).</summary>
        private static bool InTemple(Vector3 p) => Mathf.Abs(p.x) < 8f && p.z < 4.5f && p.z > -20f && p.y < 13f;

        // ───────────────────────── Life ─────────────────────────

        private static System.Random _rng;
        private static List<Vector3> _route;   // samples along the camera path, to keep everything off it
        private static Transform _life;

        private static float Rand(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

        private static void Populate(CreditsCameraPath path, System.Text.StringBuilder report)
        {
            _rng = new System.Random(7);
            _life = new GameObject(LifeRoot).transform;
            _route = new List<Vector3>();
            for (int i = 0; i <= 1500; i++) _route.Add(SamplePath(path.points, i / 1500f));   // ~0.5 m apart, so nothing slips between samples

            var counts = new Dictionary<string, int>();
            System.Action<string> count = k => counts[k] = counts.TryGetValue(k, out int n) ? n + 1 : 1;
            var schools = new[] { "PF_School_ReefFish", "PF_School_BlueTang", "PF_School_ClownFish", "PF_School_Tuna" };
            var jellies = new[] { "PF_Wanderer_JellyfishBlue", "PF_Wanderer_JellyfishStem" };
            Transform marine = Group("Marine Life"), people = Group("Sirena and Syokoy"), kataw = Group("Kataw"), spirits = Group("Spirits");

            // Fish schools, turtles, stingrays, jellyfish and whale sharks all along the route.
            // Route points outside the temple (the inside, points 3–12, is for the floating sirena and syokoy).
            int[] stops = Enumerable.Range(1, path.points.Length - 1).Where(k => !InTemple(path.points[k].position) && path.points[k].position.z < 80f).ToArray();
            for (int i = 0; i < stops.Length; i++)
            {
                Vector3 at = path.points[stops[i]].position;
                if (Near(at, out Vector3 s, 6f, 12f, 3f, 9f)) { Place(Creatures + schools[i % schools.Length], s, marine); count("fish schools"); }
                if (i % 3 == 0 && Near(at, out s, 8f, 16f, 2f, 5f)) { Place(Creatures + "PF_Wanderer_Turtle", s, marine); count("turtles"); }
                if (i % 3 != 0 && Near(at, out s, 8f, 16f, 1f, 2.2f)) { Place(Creatures + "PF_Wanderer_StingraySwim", s, marine); count("stingrays"); }
                for (int j = 0; j < 2; j++)
                    if (Near(at, out s, 5f, 14f, 5f, 14f)) { Place(Creatures + jellies[(i + j) % 2], s, marine); count("jellyfish"); }
            }
            foreach (var at in new[] { new Vector3(22f, 16f, 50f), new Vector3(-40f, 18f, -30f) })
            { Place(Creatures + "PF_Wanderer_WhaleShark", at, marine); count("whale sharks"); }

            // Whales up high, sharks patrolling lower.
            foreach (var at in new[] { new Vector3(18f, 24f, 70f), new Vector3(-30f, 25f, 10f) })
                if (RiggedSwimmer("Whale", "Armature|Swim", at, 14f, 0.9f, 30f, 14f, 26f, 0f, marine)) count("whales");
            foreach (var at in new[] { new Vector3(25f, 12f, 30f), new Vector3(-45f, 10f, 40f), new Vector3(30f, 14f, -40f) })
                if (RiggedSwimmer("Shark", "Armature|ArmatureAction", at, 3.5f, 1.8f, 18f, 5f, 14f, 180f, marine)) count("sharks");   // the shark model faces −Z

            // Floating sirena and syokoy: in the temple, on the bridges, by the houses; a few more swimming about.
            var floats = new[] { Creatures + "PF_Resident_Sirena_Float", Creatures + "PF_Resident_MaleSirena_Float" };
            var swims = new[] { Creatures + "PF_Resident_Sirena_Swim", Creatures + "PF_Resident_MaleSirena_Swim" };
            Vector3 heart = new Vector3(0f, 3f, -15f);
            // Inside the temple: open spots on a grid (clear of its walls, pillars and the camera), spread apart.
            var templeSpots = new List<Vector3>();
            for (float y = 2.5f; y <= 9f; y += 3f)
                for (float x = -6f; x <= 6f; x += 1.5f)
                    for (float z = -18.5f; z <= -1f; z += 1.5f)
                    {
                        var p = new Vector3(x + Rand(-0.3f, 0.3f), y + Rand(-0.5f, 0.5f), z + Rand(-0.3f, 0.3f));
                        if (Clear(p, 0.9f, 3.5f) && templeSpots.All(q => (q - p).sqrMagnitude > 2.6f * 2.6f)) templeSpots.Add(p);   // 3.5 m: not filling the frame
                    }
            foreach (var p in templeSpots.OrderBy(_ => _rng.Next()).Take(16))
            { FacingPlace(floats[_rng.Next(2)], p, heart, people); count("sirena/syokoy in the temple"); }
            float[] bridges = { -7.7f, 0f, 7.7f };
            for (int b = 0; b < bridges.Length; b++)
                for (float z = 18f; z < 74f; z += 9f)
                {
                    Vector3 p = new Vector3(bridges[b] + Rand(-1.4f, 1.4f), Rand(0.2f, 1.6f), z + Rand(-2.5f, 2.5f));
                    if (!Clear(p, 1.6f)) continue;
                    FacingPlace(floats[_rng.Next(2)], p, p + new Vector3(Rand(-1f, 1f), 0f, Rand(-1f, 1f)), people);
                    count("sirena/syokoy on the bridges");
                }
            var houses = Object.FindObjectsByType<Renderer>()
                .Where(r => r.name.StartsWith("House_") && r.bounds.size.magnitude > 10f)
                .GroupBy(r => r.name).Select(g => g.First()).ToList();
            foreach (var h in houses)
            {
                Bounds hb = h.bounds;
                float dist = new Vector2(hb.center.x, hb.center.z).magnitude;
                int n = dist < 60f ? 3 : dist < 90f ? 2 : 0;
                for (int k = 0; k < n; k++)
                {
                    float a = Rand(0f, Mathf.PI * 2f);
                    float r = Mathf.Max(hb.extents.x, hb.extents.z) + Rand(1.5f, 4f);
                    Vector3 p = new Vector3(hb.center.x + Mathf.Cos(a) * r, 0f, hb.center.z + Mathf.Sin(a) * r);
                    p.y = Ground(p) + Rand(1.5f, 4.5f);
                    if (!Clear(p, 1.6f)) continue;
                    if (k == 2 && Clear(p, 2f)) { Place(swims[_rng.Next(2)], p, people); count("swimming sirena/syokoy by the houses"); }
                    else { FacingPlace(floats[_rng.Next(2)], p, new Vector3(hb.center.x, p.y, hb.center.z), people); count("sirena/syokoy by the houses"); }
                }
            }

            // Kataw villagers in groups among the houses the camera passes.
            var katawKinds = new[] { "Male", "Female", "OldMale", "OldFemale", "ChildMale", "ChildFemale" };
            // Camps beside the route where it runs among the houses (the west side, then round the city).
            var katawCamps = new List<Vector3> { new Vector3(-56f, 0f, 40f), new Vector3(-66f, 0f, 16f), new Vector3(-40f, 0f, 60f) };
            for (int k = DefaultPath.GetLength(0); k < path.points.Length; k += 4)   // along the house loop
            {
                Vector3 p = path.points[k].position;
                Vector3 outward = new Vector3(p.x, 0f, p.z).normalized;
                katawCamps.Add(new Vector3(p.x, 0f, p.z) + outward * 7f);
            }
            foreach (var camp in katawCamps)
                for (int k = 0; k < 8; k++)
                {
                    Vector3 c = camp + new Vector3(Rand(-4f, 4f), 0f, Rand(-4f, 4f));
                    c.y = Ground(c) + Rand(2f, 5f);
                    if (!Clear(c, 1f)) continue;
                    var go = Place(Characters + "Kataw/PF_Kataw_" + katawKinds[_rng.Next(katawKinds.Length)], c, kataw);
                    if (go == null) continue;
                    foreach (var v in go.GetComponentsInChildren<KatawVillager>(true)) Object.DestroyImmediate(v);
                    go.AddComponent<PathSwimmer>().EditorSetup(Rand(1.5f, 4f), Rand(1.5f, 3.5f), Rand(8f, 18f) * (_rng.Next(2) == 0 ? 1f : -1f), Rand(0f, 360f), Rand(0.2f, 0.5f));
                    go.AddComponent<StandInPose>().EditorSetup("Swim", null, 0f, false, Color.white, Rand(0.85f, 1.15f));
                    count("Kataw");
                }

            // The spirits.
            var manunubo = SpiritModel("Assets/Lalim/Models/Manunubo/Manunubo.fbx", "Manunubo", new Vector3(10f, 22f, -14f), 1.6f, spirits);
            if (manunubo != null)
            {
                var anim = manunubo.GetComponentInChildren<Animator>() ?? manunubo.AddComponent<Animator>();
                anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Lalim/Models/Manunubo/AC_Manunubo.controller");
                manunubo.AddComponent<PathSwimmer>().EditorSetup(17f, 17f, 9f, 0f, 1.2f);
                count("Manunubo");
            }
            var bulalakaw = SpiritModel(Characters + "PF_Bulalakaw.prefab", "Bulalakaw", new Vector3(0f, 19f, 50f), 1f, spirits);
            if (bulalakaw != null)
            {
                bulalakaw.AddComponent<PathSwimmer>().EditorSetup(26f, 36f, 4.5f, 90f, 1.5f);
                bulalakaw.AddComponent<StandInPose>().EditorSetup("Bulalakaw_Swim", null, 0f, false, Color.white);
                count("Bulalakaw");
            }
            Vector3 yumudAt = new Vector3(-54f, 0f, 24f); yumudAt.y = Ground(yumudAt) + 3f;
            var yumud = SpiritModel(Characters + "PF_Yumud.prefab", "Yumud", yumudAt, 1f, spirits);
            if (yumud != null)
            {
                foreach (var t in yumud.GetComponentsInChildren<YumudTransformation>(true)) Object.DestroyImmediate(t);
                yumud.transform.rotation = Quaternion.LookRotation(new Vector3(-50f, yumudAt.y, 52f) - yumudAt);
                count("Yumud");
            }
            var bakunawa = SpiritModel(Creatures + "PF_Bakunawa_Model.prefab", "Bakunawa (far, in the fog)", new Vector3(0f, 15f, -10f), 0.3f, spirits);   // ~60 m long, under the surface
            if (bakunawa != null)
            {
                bakunawa.AddComponent<PathSwimmer>().EditorSetup(100f, 100f, 2.2f, 200f, 4f);
                bakunawa.AddComponent<StandInPose>().EditorSetup("Swim", null, 0f, false, Color.white, 0.6f);
                count("Bakunawa");
            }

            foreach (var kv in counts) report.AppendLine($"  {kv.Key}: {kv.Value}");
        }

        private static Transform Group(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(_life, false);
            return t;
        }

        private static GameObject Place(string assetPath, Vector3 at, Transform parent)
        {
            string file = assetPath.EndsWith(".prefab") || assetPath.EndsWith(".fbx") ? assetPath : assetPath + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(file);
            if (prefab == null) { Debug.LogWarning("[Credits] Missing " + file); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, Rand(0f, 360f), 0f));
            return go;
        }

        private static void FacingPlace(string assetPath, Vector3 at, Vector3 lookAt, Transform parent)
        {
            var go = Place(assetPath, at, parent);
            if (go == null) return;
            Vector3 d = lookAt - at; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) go.transform.rotation = Quaternion.LookRotation(d);
        }

        private static GameObject SpiritModel(string assetPath, string name, Vector3 at, float scale, Transform parent)
        {
            var go = Place(assetPath, at, parent);
            if (go == null) return null;
            go.name = name;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * scale;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            return go;
        }

        /// <summary>A rigged model (no prefab) as a wandering animal: a root that roams, the model under it playing its swim clip.</summary>
        private static bool RiggedSwimmer(string model, string clipName, Vector3 at, float length, float speed, float radius, float low, float high, float modelYaw, Transform parent)
        {
            string file = SeaModels + model + ".fbx";
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(file);
            var clip = AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().FirstOrDefault(c => c.name == clipName);
            if (fbx == null || clip == null) { Debug.LogWarning("[Credits] Missing " + file + " or its clip " + clipName); return false; }
            var root = new GameObject(model);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, Rand(0f, 360f), 0f));
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
            Bounds b = inst.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
            float longest = Mathf.Max(b.size.x, b.size.y, b.size.z);
            inst.transform.localScale = Vector3.one * (length / Mathf.Max(longest, 0.01f));
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.Euler(0f, modelYaw, 0f);   // head along the root's +Z
            inst.AddComponent<CreatureRig>().EditorSetup(clip, Rand(0.85f, 1.1f));
            root.AddComponent<WanderingMarineAnimal>().EditorSetup(speed, radius, low, high);
            return true;
        }

        /// <summary>A spot
        /// <paramref name="minDist"/>–<paramref name="maxDist"/> m beside a route point, at a height over the
        /// sea floor, clear of solid things and of the camera's path.</summary>
        private static bool Near(Vector3 at, out Vector3 spot, float minDist, float maxDist, float lowOverGround, float highOverGround)
        {
            for (int tries = 0; tries < 16; tries++)
            {
                float a = Rand(0f, Mathf.PI * 2f), d = Rand(minDist, maxDist);
                Vector3 p = at + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                p.y = Ground(p) + Rand(lowOverGround, highOverGround);
                if (p.y > 30f || !Clear(p, Mathf.Min(2f, lowOverGround * 0.6f))) continue;
                spot = p;
                return true;
            }
            spot = default;
            return false;
        }

        private static float Ground(Vector3 p)
        {
            return Physics.Raycast(new Vector3(p.x, 60f, p.z), Vector3.down, out RaycastHit hit, 120f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? hit.point.y : 0f;
        }

        /// <summary>No solid thing within <paramref name="radius"/>, and at least <paramref name="routeGap"/> m from the camera's path.</summary>
        private static bool Clear(Vector3 p, float radius, float routeGap = 2.5f)
        {
            foreach (var c in Physics.OverlapSphere(p, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!c.name.StartsWith("Wall_")) return false;
            foreach (var r in _route) if ((r - p).sqrMagnitude < routeGap * routeGap) return false;
            return true;
        }

        /// <summary>The camera path's own curve (as <see cref="CreditsCameraPath"/> draws it), s from 0 to 1.</summary>
        private static Vector3 SamplePath(Transform[] list, float s)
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

        // ───────────────────────── Credits text ─────────────────────────

        private const string CreditsFile = "CREDITS.md";   // project root
        private const string LogoFolder = "Assets/Lalim/Sprites/Logos/";
        private const string CreditsAssets = "Assets/Lalim/UI/Credits/";
        private const string RegularTtf = "Assets/Lalim/Fonts/PlusJakartaSans-Regular.ttf";
        // Placeholder credits music until "Whalefall Melody" is cleared for use (then point this at it and rebuild).
        private const string MusicPath = "Assets/NekoLegends/Music/PianoSoloSingles/Fairy Water Cave.wav";
        private const string SkipSpritePath = "Assets/Lalim/Sprites/UI/Buttons/rounded-btn-secondary.png";   // as the intro's secondary buttons
        private const string ButtonFontPath = "Assets/Lalim/Fonts/PlusJakartaSans-ExtraBold SDF.asset";

        // The single-title cards after "Game Directed by" (role, names), as chosen for the credits.
        private static readonly string[,] TitleCards =
        {
            { "Creative Director", "Hannah Ysabelle C. Marquez" },
            { "Lead Engineer", "Kurt Stephen G. Hombre" },
            { "Studio Manager", "Mary E. Filio" },
            { "Graphics Engineer", "Hannah Ysabelle C. Marquez" },
            { "Technical Artist", "Jan Carlo L. Rentoy" },
            { "Gameplay Engineers", "Hannah Ysabelle C. Marquez\nKurt Stephen G. Hombre" },
            { "Sound Designers", "Mary E. Filio\nJan Carlo L. Rentoy" },
            { "Environment Artist", "Hannah Ysabelle C. Marquez" },
            { "Music Composed by", "Hannah Ysabelle C. Marquez" },   // last, as ABZÛ ends its cards with the composer
        };

        private static TMP_FontAsset _font;
        private const float RollWidth = 1500f;

        /// <summary>
        /// The credits canvas: the fading cards in the middle of the screen, the roll (every credit from
        /// "Game Design" on to the copyright line, read from CREDITS.md at the project root, so editing that file and
        /// rebuilding updates the credits), the closing card (the studio's logo), the fade from black, and
        /// <see cref="CreditsRoll"/> to time them.
        /// Text is plain white Plus Jakarta Sans Regular in capitals, no outline or shadow, as in ABZÛ: headings
    /// smaller and a little dimmer, names larger.
        /// </summary>
        private static void BuildCreditsText(CreditsCameraPath path, System.Text.StringBuilder report)
        {
            System.IO.Directory.CreateDirectory(CreditsAssets);
            _font = DynamicFont(RegularTtf, "PlusJakartaSans-Regular Credits SDF");

            var canvasGo = new GameObject("CreditsUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));   // the raycaster: for Skip
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)canvasGo.transform;

            // The cards.
            var cards = new List<CreditsRoll.Card>();
            Sprite lalim = AssetDatabase.LoadAssetAtPath<Sprite>(LogoFolder + "T_LalimLogo_Water.png");
            cards.Add(MakeCard(root, "Card_Title", null, null, lalim, 330f, 6f));
            cards.Add(MakeCard(root, "Card_Studio", "A Capstone Project by", "Black Cat Creative Studio", null, 0f, 5f));
            cards.Add(MakeCard(root, "Card_DevelopedAt", "Developed at", "Technological Institute of the Philippines — Quezon City\nBachelor of Science in Information Technology", null, 0f, 5f, 40f));
            cards.Add(MakeCard(root, "Card_Partner", "In Partnership with", "the Bureau of Fisheries and Aquatic Resources", null, 0f, 4.5f));
            cards.Add(MakeCard(root, "Card_ProducedBy", "Produced by", "Hannah Ysabelle C. Marquez", null, 0f, 4f));
            cards.Add(MakeCard(root, "Card_DirectedBy", "Game Directed by", "Hannah Ysabelle C. Marquez", null, 0f, 4f));
            for (int i = 0; i < TitleCards.GetLength(0); i++)
                cards.Add(MakeCard(root, "Card_" + TitleCards[i, 0].Replace(" ", ""), TitleCards[i, 0], TitleCards[i, 1], null, 0f, 4f));

            // The roll.
            var viewport = Stretch(new GameObject("RollViewport", typeof(RectTransform)).GetComponent<RectTransform>(), root);
            var roll = new GameObject("Roll", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            roll.SetParent(viewport, false);
            roll.anchorMin = roll.anchorMax = new Vector2(0.5f, 0f);
            roll.pivot = new Vector2(0.5f, 1f);
            roll.sizeDelta = new Vector2(RollWidth, 0f);
            roll.anchoredPosition = Vector2.zero;
            var layout = roll.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            layout.spacing = 6f;
            roll.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            int lines = FillRoll(roll, report);

            // The closing card: the studio's logo.
            var end = MakeCard(root, "Card_StudioLogo", null, null, OwnLogo("black_cat_inverted", "black_cat"), 380f, 6f);

            // Black over everything at the start, fading out as the credits begin.
            var black = Stretch(new GameObject("FadeFromBlack", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>(), root);
            black.GetComponent<Image>().color = Color.black;
            black.GetComponent<Image>().raycastTarget = false;
            black.SetAsLastSibling();

            // Skip, bottom right, in the game's secondary button style (shown when the screen is tapped).
            var skipGo = new GameObject("Btn_Skip", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CanvasGroup));
            var skipRt = (RectTransform)skipGo.transform;
            skipRt.SetParent(root, false);
            skipRt.anchorMin = skipRt.anchorMax = skipRt.pivot = new Vector2(1f, 0f);
            skipRt.anchoredPosition = new Vector2(-70f, 56f);
            skipRt.sizeDelta = new Vector2(250f, 58f);   // the intro button's shape (360 × 84), smaller
            var skipImg = skipGo.GetComponent<Image>();
            skipImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkipSpritePath);
            skipImg.type = Image.Type.Simple;   // drawn whole, as the intro draws it
            skipGo.GetComponent<Button>().targetGraphic = skipImg;
            var skipLabel = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            Stretch(skipLabel.rectTransform, skipRt);
            skipLabel.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ButtonFontPath);
            skipLabel.text = "SKIP";
            skipLabel.fontSize = 28f;
            skipLabel.characterSpacing = 4f;
            skipLabel.alignment = TextAlignmentOptions.Center;
            skipLabel.raycastTarget = false;
            skipGo.GetComponent<CanvasGroup>().alpha = 0f;

            var director = canvasGo.AddComponent<CreditsRoll>();
            var so = new SerializedObject(director);
            so.FindProperty("_path").objectReferenceValue = path;
            so.FindProperty("_black").objectReferenceValue = black.GetComponent<Image>();
            so.FindProperty("_music").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
            so.FindProperty("_skipButton").objectReferenceValue = skipGo.GetComponent<Button>();
            so.FindProperty("_skipGroup").objectReferenceValue = skipGo.GetComponent<CanvasGroup>();
            so.FindProperty("_roll").objectReferenceValue = roll;
            so.FindProperty("_viewport").objectReferenceValue = viewport;
            var cardsProp = so.FindProperty("_cards");
            cardsProp.arraySize = cards.Count;
            for (int i = 0; i < cards.Count; i++)
            {
                cardsProp.GetArrayElementAtIndex(i).FindPropertyRelative("group").objectReferenceValue = cards[i].group;
                cardsProp.GetArrayElementAtIndex(i).FindPropertyRelative("hold").floatValue = cards[i].hold;
            }
            so.FindProperty("_endCard").FindPropertyRelative("group").objectReferenceValue = end.group;
            so.FindProperty("_endCard").FindPropertyRelative("hold").floatValue = end.hold;
            so.ApplyModifiedPropertiesWithoutUndo();
            LayoutRebuilder.ForceRebuildLayoutImmediate(roll);
            report.AppendLine($"Credits text: {cards.Count} cards, a roll of {lines} lines ({roll.rect.height:0} px), the closing card.");
        }

        private static CreditsRoll.Card MakeCard(RectTransform root, string name, string heading, string body, Sprite logo, float logoHeight, float hold, float bodySize = 52f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
            var rt = (RectTransform)go.transform;
            rt.SetParent(root, false);
            rt.anchorMin = new Vector2(0.1f, 0.15f); rt.anchorMax = new Vector2(0.9f, 0.85f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var layout = go.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            layout.spacing = 18f;
            if (heading != null) Line(rt, heading, false, 30f, 0.85f, 2f);
            if (logo != null)
            {
                var img = new GameObject("Logo", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                img.transform.SetParent(rt, false);
                var image = img.GetComponent<Image>();
                image.sprite = logo; image.preserveAspect = true; image.raycastTarget = false;
                img.GetComponent<LayoutElement>().preferredHeight = logoHeight;
            }
            if (body != null) Line(rt, body, true, bodySize, 1f, 1f);
            go.GetComponent<CanvasGroup>().alpha = 0f;
            go.GetComponent<CanvasGroup>().blocksRaycasts = false;
            return new CreditsRoll.Card { group = go.GetComponent<CanvasGroup>(), hold = hold };
        }

        /// <summary>A centred line of capitals (names large, headings smaller and dimmer: the "light" flag picks names).</summary>
        private static TextMeshProUGUI Line(RectTransform parent, string text, bool light, float size, float alpha, float spacing, bool capitals = true)
        {
            var go = new GameObject(text.Length > 24 ? text.Substring(0, 24) : text, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = _font;
            tmp.fontSharedMaterial = _font.material;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.characterSpacing = spacing;
            tmp.lineSpacing = 10f;
            tmp.fontStyle = capitals ? FontStyles.UpperCase : FontStyles.Normal;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 1f, 1f, alpha);
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static void Gap(RectTransform parent, float height)
        {
            var go = new GameObject("Gap", typeof(RectTransform), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = height;
        }

        /// <summary>
        /// The roll from CREDITS.md, from "## GAME DESIGN" down to the copyright line, laid out like a film's end
        /// credits:
        ///  - "## Section" → a centred heading;
        ///  - "Role — Names" → one row: the role right-aligned left of the centre, the names left-aligned right of it,
        ///    one name per line ("Role —" with no names is left out); a "**Group**" with plain lines under it is a
        ///    row too (the group as the role); a plain line on its own is centred;
        ///  - Special Thanks: a centred list right after the team (before Academic & Advisory); "Name — what for"
        ///    puts what for in small letters under the name;
        ///  - Partner Organization: one line each, without the title after a comma;
        ///  - 3D models and fonts: a grid of three columns, each "ASSET NAME / by Artist" (the store left out);
        ///  - audio: blocks two to a row, each "TITLE / by Artist / licence", background music first, then
        ///    ambience, then sound effects;
        ///  - fonts: the same, two to a row;
        ///  - the end, as in ABZÛ: the Unity logo (moved from "Built with"), small legal lines, the copyright.
        /// A heading with nothing under it (a list still to be filled in) is left out.
        /// </summary>
        private static int FillRoll(RectTransform roll, System.Text.StringBuilder report)
        {
            if (!System.IO.File.Exists(CreditsFile)) { report.AppendLine("CREDITS.md not found: the roll is empty."); return 0; }
            var raw = System.IO.File.ReadAllLines(CreditsFile).Select(l => l.TrimEnd()).ToList();
            int start = raw.FindIndex(l => l.StartsWith("## GAME DESIGN"));
            int stop = raw.FindIndex(l => l.StartsWith("©"));
            if (start < 0) { report.AppendLine("No \"## GAME DESIGN\" in CREDITS.md: the roll is empty."); return 0; }
            string copyright = stop >= 0 ? raw[stop].Trim() : null;
            if (stop < 0) stop = raw.Count;

            var blocks = new List<RollBlock>();
            string section = "", group = null;
            RollBlock open = null;   // the row a group's plain lines go into
            for (int i = start; i < stop; i++)
            {
                string l = raw[i].Trim();
                if (l.Length == 0 || l == "---") continue;
                if (l.StartsWith("## ")) { section = l.Substring(3).Trim(); group = null; open = null; blocks.Add(new RollBlock { kind = "section", a = section }); continue; }
                if (l.StartsWith("### ") || (l.StartsWith("**") && l.EndsWith("**") && l.Length > 4))
                {
                    group = l.TrimStart('#').Trim().Trim('*').Trim();
                    open = null;
                    blocks.Add(new RollBlock { kind = "group", a = group });
                    continue;
                }
                bool thirdParty = section.StartsWith("THIRD PARTY");
                // "Built with [Unity Logo]" moves to the closing block at the end of the roll, as ABZÛ puts its engine there.
                if (l == "[Unity Logo]") { if (blocks.Count > 0 && blocks[blocks.Count - 1].kind == "group" && blocks[blocks.Count - 1].a.StartsWith("Built with")) blocks.RemoveAt(blocks.Count - 1); continue; }

                if (thirdParty && group != null && (group.StartsWith("3D") || group.StartsWith("Fonts")))
                {
                    var m = System.Text.RegularExpressions.Regex.Match(l, @"^(.*?) by (.*?)(?: via .*)?$");
                    blocks.Add(m.Success ? new RollBlock { kind = "asset", a = m.Groups[1].Value.Trim(), b = m.Groups[2].Value.Trim(), grp = group }
                                         : new RollBlock { kind = "asset", a = l, grp = group });
                    continue;
                }
                if (thirdParty && group != null && group.StartsWith("Audio"))
                {
                    var m = System.Text.RegularExpressions.Regex.Match(l, "^\"(.+)\" by (.+?) \\((.+)\\)$");
                    if (m.Success) blocks.Add(new RollBlock { kind = "track", a = m.Groups[1].Value, b = m.Groups[2].Value, c = m.Groups[3].Value });
                    continue;
                }

                int dash = l.IndexOf(" — ", System.StringComparison.Ordinal);
                if (dash > 0 || l.EndsWith("—"))
                {
                    string left = (dash > 0 ? l.Substring(0, dash) : l.TrimEnd('—', ' ')).Trim();
                    string right = dash > 0 ? l.Substring(dash + 3).Trim() : "";
                    if (right.Length == 0) continue;
                    open = null;
                    if (section.StartsWith("SPECIAL THANKS"))   // centred, with what for in small letters under the name
                    {
                        blocks.Add(new RollBlock { kind = "center", a = left });
                        blocks.Add(new RollBlock { kind = "note", a = right });
                    }
                    else blocks.Add(new RollBlock { kind = "row", a = left, names = right.Split(new[] { ", " }, System.StringSplitOptions.RemoveEmptyEntries).Select(n => n.Trim()).ToList() });
                    continue;
                }

                if (section.StartsWith("PARTNER")) { int comma = l.IndexOf(", ", System.StringComparison.Ordinal); if (comma > 0) l = l.Substring(0, comma); }
                if (group != null && !thirdParty)
                {
                    // Plain lines under a group heading: one row with the group as its role.
                    if (open == null)
                    {
                        if (blocks.Count > 0 && blocks[blocks.Count - 1].kind == "group" && blocks[blocks.Count - 1].a == group) blocks.RemoveAt(blocks.Count - 1);
                        open = new RollBlock { kind = "row", a = group, names = new List<string>() };
                        blocks.Add(open);
                    }
                    open.names.Add(l);
                    continue;
                }
                blocks.Add(new RollBlock { kind = "center", a = l });
            }

            // Special Thanks right after the team (before Academic & Advisory), as ABZÛ thanks people after its team.
            int thanks = blocks.FindIndex(b => b.kind == "section" && b.a.StartsWith("SPECIAL THANKS"));
            int academic = blocks.FindIndex(b => b.kind == "section" && b.a.StartsWith("ACADEMIC"));
            if (thanks > academic && academic >= 0)
            {
                int end = blocks.FindIndex(thanks + 1, b => b.kind == "section");
                if (end < 0) end = blocks.Count;
                var part = blocks.GetRange(thanks, end - thanks);
                blocks.RemoveRange(thanks, end - thanks);
                blocks.InsertRange(academic, part);
            }

            // Audio: background music, then ambience, then sound effects, each under its own heading.
            int firstTrack = blocks.FindIndex(b => b.kind == "track");
            if (firstTrack >= 0)
            {
                var tracks = blocks.Where(b => b.kind == "track").ToList();
                blocks.RemoveAll(b => b.kind == "track");
                var sorted = new List<RollBlock>();
                foreach (var cat in new[] { "Background Music", "Ambience", "Sound Effects" })
                {
                    var these = tracks.Where(t => TrackCategory(t) == cat).ToList();
                    if (these.Count == 0) continue;
                    sorted.Add(new RollBlock { kind = "subgroup", a = cat });
                    sorted.AddRange(these);
                }
                blocks.InsertRange(Mathf.Min(firstTrack, blocks.Count), sorted);
            }

            // Headings with nothing under them go.
            for (int pass = 0; pass < 2; pass++)
                for (int i = blocks.Count - 1; i >= 0; i--)
                {
                    string k = blocks[i].kind;
                    if (k != "section" && k != "group") continue;
                    string next = i + 1 < blocks.Count ? blocks[i + 1].kind : null;
                    bool empty = next == null || next == "section" || (k == "group" && next == "group");
                    if (empty) blocks.RemoveAt(i);
                }
            blocks.Add(new RollBlock { kind = "closing", a = copyright });

            // Lay them out.
            Sprite unity = OwnLogo("unity_logo_inverted", "unity_logo");
            string previous = null;
            int count = 0;
            for (int i = 0; i < blocks.Count; i++)
            {
                var b = blocks[i];
                switch (b.kind)
                {
                    case "section":
                        if (previous != null) Gap(roll, 90f);
                        Line(roll, b.a, false, 30f, 1f, 3f);
                        Gap(roll, 14f);
                        break;
                    case "group":
                    case "subgroup":
                        if (previous != null && previous != "section") Gap(roll, b.kind == "subgroup" ? 36f : 30f);
                        Line(roll, b.a, false, 24f, 0.8f, 2f);
                        Gap(roll, 8f);
                        break;
                    case "row":
                        if (previous == "center" || previous == "asset" || previous == "track") Gap(roll, 20f);
                        // One name per line in the right column; a name never breaks inside itself.
                        Row(roll, b.a, string.Join("\n", b.names.Select(n => n.Replace(' ', '\u00A0')).ToArray()));
                        break;
                    case "center":
                        Line(roll, b.a, true, 30f, 1f, 1f);
                        break;
                    case "note":
                        Line(roll, b.a, false, 20f, 0.75f, 1.5f);
                        Gap(roll, 6f);
                        break;
                    case "unity":
                        var img = new GameObject("UnityLogo", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                        img.transform.SetParent(roll, false);
                        img.GetComponent<Image>().sprite = unity;
                        img.GetComponent<Image>().preserveAspect = true;
                        img.GetComponent<Image>().raycastTarget = false;
                        img.GetComponent<LayoutElement>().preferredHeight = 90f;
                        break;
                    case "asset":
                    case "track":
                        // A run of assets (three to a row) or tracks (two to a row) as one grid.
                        var run = new List<RollBlock>();
                        while (i < blocks.Count && blocks[i].kind == b.kind) run.Add(blocks[i++]);
                        i--;
                        Grid(roll, run, b.kind == "asset" && !(b.grp ?? "").StartsWith("Fonts") ? 3 : 2);   // fonts two to a row
                        break;
                    case "closing":
                        // As ABZÛ ends: the engine's logo, then small legal lines, then the copyright.
                        Gap(roll, 130f);
                        // "Powered by": Unity is the engine the game runs on (as ABZÛ's "Powered by Wwise").
                        Line(roll, "Powered by", false, 22f, 0.8f, 2f);
                        Gap(roll, 10f);
                        var logo = new GameObject("UnityLogo", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                        logo.transform.SetParent(roll, false);
                        logo.GetComponent<Image>().sprite = unity;
                        logo.GetComponent<Image>().preserveAspect = true;
                        logo.GetComponent<Image>().raycastTarget = false;
                        logo.GetComponent<LayoutElement>().preferredHeight = 150f;
                        Gap(roll, 40f);
                        foreach (var para in ClosingLines)
                        {
                            foreach (var line in para) Line(roll, line, false, 19f, 0.75f, 1f);
                            Gap(roll, 22f);
                        }
                        if (b.a != null) Line(roll, b.a, false, 19f, 0.75f, 1f);
                        break;
                }
                previous = b.kind;
                count++;
            }
            return count;
        }

        // The closing block's small print (before the copyright line from CREDITS.md), a paragraph per array.
        private static readonly string[][] ClosingLines =
        {
            new[] { "Unity, Unity logos, and other Unity trademarks are trademarks or registered trademarks",
                    "of Unity Technologies or its affiliates in the U.S. and elsewhere." },
            new[] { "Developed at the Technological Institute of the Philippines — Quezon City",
                    "in partnership with the Bureau of Fisheries and Aquatic Resources (BFAR)." },
        };

        private class RollBlock
        {
            public string kind, a, b, c, grp;
            public List<string> names;
        }

        // What each listed track is used as (the rest are sound effects).
        private static readonly HashSet<string> MusicTracks = new HashSet<string>
            { "Fairy Water Cave", "Double Bass Sequence", "Drone Horror and Suspense Ambient Background Loop" };
        private static readonly HashSet<string> AmbienceTracks = new HashSet<string>
        {
            "Underwater sound effect", "Under the Water's Surface [ Diving & Underwater Ambience ] Forbidden West",
            "Underwater Ocean Sounds • Dark Aquarium Ambience • Incredibly Immersive",
            "Underwater Ambience Sound Effect | Relaxing Ocean sounds For Stress relief",
            "1 Minute Underwater Relaxing Scenery with ambience sound | 4K", "The Tree That Builds Its Own Underwater Forest",
            "Rain (loopable)", "Rain + Long Thunder", "wind1", "Windy Ambient Noise", "Beach Ocean Waves", "Water Waves", "Fairy Dream",
        };

        private static string TrackCategory(RollBlock t) =>
            MusicTracks.Contains(t.a) ? "Background Music" : AmbienceTracks.Contains(t.a) ? "Ambience" : "Sound Effects";

        /// <summary>A film-credits row: the role right-aligned left of the centre, the names left-aligned right of it.</summary>
        private static void Row(RectTransform parent, string role, string names)
        {
            var row = new GameObject("Row " + (role.Length > 20 ? role.Substring(0, 20) : role), typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(parent, false);
            var h = row.GetComponent<HorizontalLayoutGroup>();
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = true; h.childForceExpandHeight = false;
            h.childAlignment = TextAnchor.UpperCenter;
            h.spacing = 36f;
            var left = Line((RectTransform)row.transform, role, false, 22f, 0.8f, 1.5f);
            left.alignment = TextAlignmentOptions.TopRight;
            left.margin = new Vector4(0f, 6f, 0f, 0f);   // sits on the names' baseline
            var right = Line((RectTransform)row.transform, names, true, 30f, 1f, 1f);
            right.alignment = TextAlignmentOptions.TopLeft;
            foreach (var t in new[] { left, right })
            {
                var le = t.gameObject.AddComponent<LayoutElement>();
                le.flexibleWidth = 1f; le.preferredWidth = 0f; le.minWidth = 0f;
            }
        }

        /// <summary>
        /// Centred blocks in columns of equal width: assets as "ASSET NAME / by Artist", tracks as
        /// "TITLE / by Artist / licence". Each row is as tall as its tallest block; a last row that isn't full
        /// is centred.
        /// </summary>
        private static void Grid(RectTransform parent, List<RollBlock> items, int columns)
        {
            for (int start = 0; start < items.Count; start += columns)
            {
                var row = new GameObject("GridRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                row.transform.SetParent(parent, false);
                var h = row.GetComponent<HorizontalLayoutGroup>();
                h.childControlWidth = true; h.childControlHeight = true;
                h.childForceExpandWidth = false; h.childForceExpandHeight = false;
                h.childAlignment = TextAnchor.UpperCenter;   // a short last row sits in the middle
                h.spacing = 40f;
                h.padding = new RectOffset(0, 0, 10, 18);
                float cellWidth = (RollWidth - h.spacing * (columns - 1)) / columns;
                for (int c = 0; c < columns && start + c < items.Count; c++)
                {
                    var cell = new GameObject("Cell", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
                    cell.transform.SetParent(row.transform, false);
                    var v = cell.GetComponent<VerticalLayoutGroup>();
                    v.childControlWidth = true; v.childControlHeight = true;
                    v.childForceExpandWidth = true; v.childForceExpandHeight = false;
                    v.childAlignment = TextAnchor.UpperCenter;
                    v.spacing = 2f;
                    var le = cell.GetComponent<LayoutElement>();
                    le.flexibleWidth = 0f; le.preferredWidth = cellWidth; le.minWidth = cellWidth;   // every column the same width
                    var it = items[start + c];
                    var rt = (RectTransform)cell.transform;
                    if (it.kind == "track")
                    {
                        Line(rt, "\u201C" + it.a + "\u201D", true, 26f, 1f, 1f);
                        Line(rt, "by " + it.b, true, 22f, 0.9f, 0f, false);
                        Line(rt, it.c, true, 20f, 0.75f, 0f, false);
                    }
                    else
                    {
                        Line(rt, it.a, true, 25f, 1f, 1f);
                        if (!string.IsNullOrEmpty(it.b)) Line(rt, "by " + it.b, true, 21f, 0.8f, 0f, false);
                    }
                }
            }
        }

        private static RectTransform Stretch(RectTransform rt, RectTransform parent)
        {
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>
        /// A dynamic copy of a Plus Jakarta Sans weight for the credits: the project's font assets have fixed
        /// character sets without — © • é, which the credits use. Made once and kept.
        /// </summary>
        private static TMP_FontAsset DynamicFont(string ttfPath, string name)
        {
            string assetPath = CreditsAssets + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            var fa = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, false);
            fa.name = name;
            AssetDatabase.CreateAsset(fa, assetPath);
            fa.atlasTextures[0].name = name + " Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            fa.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            fa.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,;:'\"!?&()-—–•·©|/#+_ÛÑñéÉáíóú");
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }

        /// <summary>
        /// A white logo made for the credits (Sprites/Logos/<paramref name="logo"/>.png: the studio's and Unity's,
        /// inverted by hand), imported as one sprite; without it, a white version made from <paramref name="fallback"/>.
        /// </summary>
        private static Sprite OwnLogo(string logo, string fallback)
        {
            string path = LogoFolder + logo + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return WhiteLogo(fallback);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single || !importer.alphaIsTransparency)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>
        /// A white version of a dark line-art logo (Black Cat, Unity) for the blue water: dark lines become
        /// white, white fills become see-through. Saved next to the credits assets; made once.
        /// </summary>
        private static Sprite WhiteLogo(string logo)
        {
            string outPath = CreditsAssets + logo + "_White.png";
            if (!System.IO.File.Exists(outPath))
            {
                var src = new Texture2D(2, 2);
                src.LoadImage(System.IO.File.ReadAllBytes(LogoFolder + logo + ".png"));
                float scale = Mathf.Min(1f, 1024f / Mathf.Max(src.width, src.height));
                int w = Mathf.RoundToInt(src.width * scale), h = Mathf.RoundToInt(src.height * scale);
                var dst = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var px = new Color[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Color c = src.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h);
                        float lum = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
                        px[y * w + x] = new Color(1f, 1f, 1f, c.a * Mathf.Clamp01(1f - lum));
                    }
                dst.SetPixels(px);
                System.IO.File.WriteAllBytes(outPath, dst.EncodeToPNG());
                Object.DestroyImmediate(src); Object.DestroyImmediate(dst);
                AssetDatabase.ImportAsset(outPath);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(outPath);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single || !importer.alphaIsTransparency)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;   // one sprite (the project's default would cut a sheet)
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(outPath);
        }

        private static void AddToBuildSettings()
        {
            var list = EditorBuildSettings.scenes.ToList();
            if (list.Any(s => s.path == ScenePath)) return;
            list.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
