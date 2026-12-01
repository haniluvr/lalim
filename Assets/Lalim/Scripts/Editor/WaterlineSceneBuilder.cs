using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Lalim.Mechanics;
using Lalim.Mechanics.Branch;
using Lalim.UI;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Builds the Waterline (Ang Hangganan), the branch-scene set used after each island group
    /// (Story/plot-outline.md). The whole set is the user's reef (waterline_rebuilt.blend, exported as
    /// Waterline_Reef by export_waterline_unity.py): the coral island on its sand disc inside its blue
    /// sphere, under the water's surface. Nothing else is in the scene but the Sirena, the diver and the dugong.
    /// The reef keeps its own colours (clear light, little depth fog); each branch's time of day is in its sky
    /// (dusk, full moon, dawn: the sphere's colours).
    ///  - The diver can only swim over the reef: the map bounds are an upright cylinder over the sand.
    ///  - Of the HUD only the joystick shows (HudJoystickOnly).
    ///  - The circles, the spawn and the Sirena's places are found on the reef's open sand (clear of its
    ///    rocks, wall, corals and crystals), the same layout for every branch; each branch keeps its
    ///    own light (dusk, full moon, dawn), and a searchlight / moonlight falls on its circle.
    ///  - After the choice, the mutya she receives (PF_Mutya) and the teleport light (PF_TeleportBeam,
    ///    as in Maguayan's vortex) carry her back to Maguayan (BranchSceneDirector).
    /// Running it again rebuilds only the "[Waterline]" root; the player, camera, HUD and managers are added once.
    /// The reef's place, turn and size, and the water surface's height and size, are kept from the scene (so
    /// they can be moved by hand), and everything else is laid out around them again.
    /// </summary>
    public static class WaterlineSceneBuilder
    {
        public const string ScenePath = "Assets/Lalim/Scenes/Others/Waterline/Waterline.unity";
        private const string MaterialFolder = "Assets/Lalim/Materials/Environment";
        private const string SirenaPrefab = "Assets/Lalim/Prefabs/Characters/PF_Sirena.prefab";
        private const string ReefModel = "Assets/Lalim/Models/Environment/Waterline/Waterline_Reef.fbx";
        private const string MutyaPrefab = "Assets/Lalim/Prefabs/Props/PF_Mutya.prefab";
        private const string TeleportPrefab = "Assets/Lalim/Prefabs/VFX/PF_TeleportBeam.prefab";

        private const float ReefScale = 36f;      // the 1 m model as a ~37 m reef
        private const float SwimHeight = 16f;     // how high over the sand she can swim (the rocks reach ~14.7 m)
        private const float SurfaceY = 18f;       // the water's surface over the reef
        private const float CircleRadius = 1.3f;  // the stone platforms
        private const string LabelFont = "Assets/Lalim/Fonts/PlusJakartaSans-Bold SDF.asset";
        private const string Root = "[Waterline]";

        // The user's places (2026-11-14, marked on the scene view), in metres from the reef's centre, so they
        // follow the reef if it is moved again. Circles left to right as seen from the spawn, facing them.
        private static readonly Vector2[] PinnedCircles = { new Vector2(12.0f, -21.76f), new Vector2(-2.33f, -24.27f), new Vector2(-13.44f, -16.81f) };
        private static readonly Vector2 PinnedSpawn = new Vector2(0.93f, -13.75f);
        private static readonly Vector2 PinnedPortal = new Vector2(2.48f, -0.22f);   // the way out, under the reef's arch
        private const float RingWidth = 11f;   // the dense foliage round the sand's edge, inside the sphere

        [MenuItem("Tools/Lalim/Waterline/Build Waterline Scene")]
        public static void BuildMenu() => Debug.Log("[Waterline]\n" + Build());

        public static string Build()
        {
            var report = new System.Text.StringBuilder();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return "Cancelled.";

            Scene scene;
            if (File.Exists(ScenePath))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                report.AppendLine($"Opened {ScenePath}.");
            }
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                report.AppendLine($"Created {ScenePath}.");
            }

            // Where the reef and the water's surface are kept from the scene (moved or scaled by hand in the
            // editor): the rebuild lays everything out around them instead of putting them back.
            Vector3 reefPos = Vector3.zero; Quaternion reefRot = Quaternion.identity; float reefScale = ReefScale;
            float surfaceY = SurfaceY, surfaceSize = -1f;
            Vector2? surfaceXZ = null;   // the surface's place across, if it was moved by hand
            var pieces = new Dictionary<string, (Vector3 pos, Quaternion rot, Vector3 scale)>();   // the reef's pieces, as left
            Dictionary<string, (Vector3 pos, Quaternion rot, Vector3 scale)> dressingPoses = null;   // the dressing's objects, as left
            foreach (GameObject r in scene.GetRootGameObjects())
            {
                if (r.name == Root)
                {
                    Transform old = r.transform.Find("Reef");
                    if (old != null)
                    {
                        reefPos = old.position; reefRot = old.rotation; reefScale = old.lossyScale.x;
                        foreach (Transform p in old) pieces[p.name] = (p.localPosition, p.localRotation, p.localScale);
                    }
                    Transform oldDressing = r.transform.Find("Dressing");
                    if (oldDressing != null) dressingPoses = WaterlineDressing.RecordPoses(oldDressing);
                    Object.DestroyImmediate(r);
                }
                else if (r.name == "WaterSurface" && r.GetComponent<MeshRenderer>() != null)
                {
                    surfaceY = r.transform.position.y; surfaceSize = r.transform.localScale.x * 10f;   // kept (the plane is 10 m)
                    surfaceXZ = new Vector2(r.transform.position.x, r.transform.position.z);
                }
                else if (r.name == "WaterSurface") Object.DestroyImmediate(r);   // the old blockout's surface
            }

            var root = new GameObject(Root);
            Transform reef = Reef(root.transform, reefPos, reefRot, reefScale, pieces, out float radius);
            Vector3 centre = reef.position;
            float swimHeight = surfaceY - centre.y - (SurfaceY - SwimHeight);   // up to 2 m under the surface
            if (surfaceSize < 0f) surfaceSize = radius * 4.2f;
            // The sand may be spread wider than the reef's own disc (by hand): she swims over all of it but a
            // ring at the edge, which is dense foliage.
            Transform sandT = reef.Find("WL_Sand");
            float sandRadius = sandT != null ? sandT.GetComponent<Renderer>().bounds.extents.x : radius;
            float swimRadius = Mathf.Max(radius, sandRadius - RingWidth);
            report.AppendLine($"Reef at {centre} ×{reefScale:0.##}, sand radius {sandRadius:F1} m (its own disc {radius:F1} m), swim radius {swimRadius:F1} m; surface at y {surfaceY:0.0}.");
            Layout layout = FindLayout(reef, centre, swimRadius, report);

            LevelTemplateBuilder.InstallCore(layout.spawn, report, out PlayerController player, out Light sun);
            Material stone = StoneMaterial(), glow = GlowMaterial();

            var sets = new BranchSceneDirector.BranchSet[3];
            sets[0] = FirstCatch(root.transform, layout);
            sets[1] = MoonEater(root.transform, layout);
            sets[2] = SunRise(root.transform, layout);

            var director = root.AddComponent<BranchSceneDirector>();
            var mutyaGo = AssetDatabase.LoadAssetAtPath<GameObject>(MutyaPrefab);
            Renderer sky = null;
            foreach (MeshRenderer mr in reef.GetComponentsInChildren<MeshRenderer>()) if (mr.name == "WL_Background") sky = mr;
            KeepInsideTheReef(centre, swimRadius, swimHeight, report);
            report.Append(UnderwaterSurfaceBuilder.BuildWaterSurface(surfaceXZ ?? new Vector2(centre.x, centre.z), surfaceY, surfaceSize, surfaceY - centre.y - swimHeight));
            Renderer surface = null;
            foreach (GameObject r in scene.GetRootGameObjects()) if (r.name == "WaterSurface") surface = r.GetComponent<MeshRenderer>();
            if (surface != null) surface.sharedMaterial = WaterlineSurfaceMaterial();
            Transform raysT = reef.Find("WL_LightRay");
            FitSky(sky, surfaceY, report);

            director.EditorSetup(sets, sun, stone, glow,
                mutyaGo != null ? mutyaGo.GetComponent<Lalim.Mechanics.Mutya.MutyaOrb>() : null,
                TeleportBeam(), sky, AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(LabelFont), CircleRadius, surface,
                raysT != null ? raysT.GetComponent<Renderer>() : null, ExitPortal(scene, centre, layout.spawn, report));
            // In the editor only the first branch's set shows (the director turns the right one on when it plays),
            // so its Sirena isn't doubled by the other branches' Sirenas.
            sets[1].root.SetActive(false);
            sets[2].root.SetActive(false);

            // What keeps clear of the dressing: the circles, the spawn, the Sirena's places and the way between them.
            var keep = new List<(Vector2 p, float r)>();
            Vector2 Flat(Vector3 w) => new Vector2(w.x, w.z);
            foreach (Vector3 c in layout.circles) { keep.Add((Flat(c), 4.5f)); for (float t = 0.2f; t < 0.85f; t += 0.15f) keep.Add((Vector2.Lerp(Flat(layout.spawn), Flat(c), t), 2f)); }
            keep.Add((Flat(layout.secret), 4f));
            keep.Add((Flat(layout.spawn), 4f));
            keep.Add((Flat(layout.sirena), 2f));
            keep.Add((Flat(layout.sirenaDeep), 2f));
            keep.Add((new Vector2(centre.x + PinnedPortal.x, centre.z + PinnedPortal.y), 5f));   // the portal and its scattered stones
            WaterlineDressing.Build(root.transform, reef, centre, swimRadius, sandRadius, surfaceY, keep, report);
            if (dressingPoses != null) report.AppendLine($"Kept {WaterlineDressing.ApplyPoses(root.transform.Find("Dressing"), dressingPoses)} hand-placed dressing objects where they were left.");
            LookLikeMaguayan(sun, report);
            JoystickOnly(report);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild(report);
            report.AppendLine("Built the three branch sets on the reef. Play the scene with [Waterline] › Debug Branch set to 0, 1 or 2 to test one.");
            return report.ToString();
        }

        // ───────────────────────── The reef ─────────────────────────

        private static readonly HashSet<string> Solid = new HashSet<string>
            { "WL_Rock", "WL_BigRock", "WL_Wall", "WL_BlueCoral", "WL_OrangeCoral", "WL_TubeSponge", "WL_PurpleCoral", "WL_AntlerCoral", "WL_Crystal" };

        /// <summary>
        /// The reef (at the origin ×36 the first time, then wherever it was left in the scene): rocks, the arch,
        /// the wall and the sand get colliders.
        /// </summary>
        private static Transform Reef(Transform root, Vector3 position, Quaternion rotation, float scale,
                                      Dictionary<string, (Vector3 pos, Quaternion rot, Vector3 scale)> pieces, out float radius)
        {
            radius = 0.52f * scale;
            RayAndMoteMaterials();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ReefModel);
            if (model == null) { Debug.LogError($"[Waterline] Missing {ReefModel}."); return root; }
            var reef = (GameObject)PrefabUtility.InstantiatePrefab(model, root);
            reef.name = "Reef";
            reef.transform.SetPositionAndRotation(position, rotation);
            reef.transform.localScale = Vector3.one * scale;
            foreach (MeshFilter mf in reef.GetComponentsInChildren<MeshFilter>())
            {
                mf.gameObject.isStatic = true;
                bool blocks = mf.name == "WL_Rock" || mf.name == "WL_BigRock" || mf.name == "WL_Wall" || mf.name == "WL_Sand";
                if (blocks) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                var r = mf.GetComponent<Renderer>();
                if (mf.name == "WL_LightRay" || mf.name == "WL_Particle") { mf.gameObject.isStatic = false; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; continue; }
                r.shadowCastingMode = blocks && mf.name != "WL_Sand" ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                if (mf.name == "WL_Background") r.receiveShadows = false;
                if (mf.name == "WL_Sand") radius = r.bounds.extents.x;   // the reef's own sand disc: where she may swim
            }
            // pieces moved or scaled by hand (e.g. the sand spread wider) keep that; the swim area stays the reef's own disc
            foreach (Transform p in reef.transform)
                if (pieces.TryGetValue(p.name, out var t)) { p.localPosition = t.pos; p.localRotation = t.rot; p.localScale = t.scale; }
            return reef.transform;
        }

        private struct Layout
        {
            public Vector3[] circles;   // three, in choice order
            public Vector3 secret, spawn, sirena, sirenaDeep;
            public Quaternion facing;
        }

        /// <summary>
        /// Open sand for the circles: a clearance map of the reef (distance to its rocks, wall, corals and
        /// crystals, and to the sand's rim), then three circles well apart, a faint fourth, the spawn a little
        /// back from them facing them, and the Sirena's places.
        /// </summary>
        private static Layout FindLayout(Transform reef, Vector3 centre, float radius, System.Text.StringBuilder report)
        {
            const float cell = 0.5f;
            int n = Mathf.CeilToInt(radius * 2f / cell);
            var blocked = new bool[n, n];
            var rng = new System.Random(5);
            foreach (MeshFilter mf in reef.GetComponentsInChildren<MeshFilter>())
            {
                if (!Solid.Contains(mf.name)) continue;
                Matrix4x4 m = mf.transform.localToWorldMatrix;
                Vector3[] v = mf.sharedMesh.vertices; int[] t = mf.sharedMesh.triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = m.MultiplyPoint3x4(v[t[i]]), b = m.MultiplyPoint3x4(v[t[i + 1]]), e = m.MultiplyPoint3x4(v[t[i + 2]]);
                    int samples = 4 + Mathf.CeilToInt(Vector3.Cross(b - a, e - a).magnitude * 2f);
                    for (int k = 0; k < samples; k++)
                    {
                        float u = (float)rng.NextDouble(), w = (float)rng.NextDouble();
                        if (u + w > 1f) { u = 1f - u; w = 1f - w; }
                        Vector3 p = a + (b - a) * u + (e - a) * w - centre;   // from the sand's centre
                        if (p.y < 0.2f) continue;   // lying flat on the sand doesn't block
                        int gx = (int)((p.x + radius) / cell), gz = (int)((p.z + radius) / cell);
                        if (gx >= 0 && gx < n && gz >= 0 && gz < n) blocked[gx, gz] = true;
                    }
                }
            }
            // distance to the nearest blocked cell or the sand's rim (two-pass chamfer)
            var dist = new float[n, n];
            for (int x = 0; x < n; x++)
                for (int z = 0; z < n; z++)
                {
                    Vector2 p = Cell(x, z, cell, radius);
                    dist[x, z] = blocked[x, z] ? 0f : Mathf.Max(0f, radius - p.magnitude);
                }
            float d1 = cell, d2 = cell * 1.4142f;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int x = 0; x < n; x++) for (int z = 0; z < n; z++)
                {
                    float d = dist[x, z];
                    if (x > 0) d = Mathf.Min(d, dist[x - 1, z] + d1);
                    if (z > 0) d = Mathf.Min(d, dist[x, z - 1] + d1);
                    if (x > 0 && z > 0) d = Mathf.Min(d, dist[x - 1, z - 1] + d2);
                    if (x < n - 1 && z > 0) d = Mathf.Min(d, dist[x + 1, z - 1] + d2);
                    dist[x, z] = d;
                }
                for (int x = n - 1; x >= 0; x--) for (int z = n - 1; z >= 0; z--)
                {
                    float d = dist[x, z];
                    if (x < n - 1) d = Mathf.Min(d, dist[x + 1, z] + d1);
                    if (z < n - 1) d = Mathf.Min(d, dist[x, z + 1] + d1);
                    if (x < n - 1 && z < n - 1) d = Mathf.Min(d, dist[x + 1, z + 1] + d2);
                    if (x > 0 && z < n - 1) d = Mathf.Min(d, dist[x - 1, z + 1] + d2);
                    dist[x, z] = d;
                }
            }

            // the three circles and the spawn: where the user put them
            Vector2[] c = { PinnedCircles[0], PinnedCircles[1], PinnedCircles[2] };
            float best = float.MaxValue;
            foreach (Vector2 q in c)
            {
                Vector2Int g = new Vector2Int(Mathf.Clamp((int)((q.x + radius) / cell), 0, n - 1), Mathf.Clamp((int)((q.y + radius) / cell), 0, n - 1));
                best = Mathf.Min(best, dist[g.x, g.y]);
            }
            if (best < CircleRadius + 0.5f) report.AppendLine($"Warning: a circle is only {best:F1} m from the reef's rocks or the edge.");
            Vector2 mid = (c[0] + c[1] + c[2]) / 3f;

            // the faint fourth: clear, away from the three, not far from them
            Vector2 secret = mid; float bs = -1f;
            for (int x = 0; x < n; x++) for (int z = 0; z < n; z++)
            {
                if (dist[x, z] < 2.8f) continue;
                Vector2 p = Cell(x, z, cell, radius);
                if (Vector2.Distance(p, mid) > 14f) continue;
                bool apart = Vector2.Distance(p, PinnedSpawn) >= 5f; foreach (Vector2 q in c) if (Vector2.Distance(p, q) < 5.5f) apart = false;
                if (apart && dist[x, z] > bs) { bs = dist[x, z]; secret = p; }
            }
            if (bs < 0f) report.AppendLine("No open sand for the secret circle: it sits in the middle.");

            Vector2 spawn = PinnedSpawn;   // the user's X, looking at the circles

            Vector2 Near(Vector2 from, float minD, float maxD)
            {
                Vector2 bp = from; float bc = -1f;
                for (int x = 0; x < n; x++) for (int z = 0; z < n; z++)
                {
                    if (dist[x, z] < 1.5f) continue;
                    Vector2 p = Cell(x, z, cell, radius);
                    float d = Vector2.Distance(p, from); if (d < minD || d > maxD) continue;
                    bool apart = Vector2.Distance(p, secret) > 3f;
                    foreach (Vector2 q in c) if (Vector2.Distance(p, q) < 3f) apart = false;
                    if (apart && dist[x, z] > bc) { bc = dist[x, z]; bp = p; }
                }
                return bp;
            }
            Vector2 sirena = Near(spawn, 3f, 5f);
            Vector2 sirenaDeep = Near(c[2], 3.2f, 5f);

            report.AppendLine($"Layout on the reef (from its centre): circles {c[0]}, {c[1]}, {c[2]} (clear {best:F1} m), secret {secret}, spawn {spawn}.");
            Vector3 W(Vector2 p, float y) => centre + new Vector3(p.x, y, p.y);
            Vector3 face = new Vector3(mid.x - spawn.x, 0f, mid.y - spawn.y);
            return new Layout
            {
                circles = new[] { W(c[0], 0f), W(c[1], 0f), W(c[2], 0f) },
                secret = W(secret, 0f),
                spawn = W(spawn, 2.5f),
                sirena = W(sirena, 2.6f),
                sirenaDeep = W(sirenaDeep, 2.6f),
                facing = face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : Quaternion.identity,
            };
        }

        private static Vector2 Cell(int x, int z, float cell, float radius) => new Vector2(x * cell - radius + cell * 0.5f, z * cell - radius + cell * 0.5f);

        /// <summary>The diver stays over the reef: an upright cylinder over the sand, no water-surface visual.</summary>
        private static void KeepInsideTheReef(Vector3 centre, float radius, float swimHeight, System.Text.StringBuilder report)
        {
            UnderwaterBounds bounds = Object.FindAnyObjectByType<UnderwaterBounds>(FindObjectsInactive.Include);
            if (bounds == null) { report.AppendLine("No MapBounds in the scene."); return; }
            bounds.transform.SetPositionAndRotation(centre, Quaternion.identity);   // _boundsCenter is relative to it
            var so = new SerializedObject(bounds);
            float r = radius - 0.8f;
            so.FindProperty("_useCylinderBounds").boolValue = true;
            so.FindProperty("_useSphericalBounds").boolValue = false;
            so.FindProperty("_boundsCenter").vector3Value = new Vector3(0f, swimHeight * 0.5f, 0f);
            so.FindProperty("_boundsSize").vector3Value = new Vector3(r * 2f, swimHeight, r * 2f);
            so.FindProperty("_renderBarriers").boolValue = false;
            so.FindProperty("_createSurfaceVisual").boolValue = false;
            so.FindProperty("_generateColliders").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            Transform surface = bounds.transform.Find("[Water_Surface_Ceiling]");
            if (surface != null) Object.DestroyImmediate(surface.gameObject);
            bounds.EnsureColliders();
            report.AppendLine($"Bounds: a cylinder of radius {r:F1} m, {swimHeight:0.0} m high, over the reef.");
        }

        /// <summary>
        /// The sphere's colours run from its bottom to its top, wherever it is and however big: the sea below the
        /// water's surface (the same in every branch), the sky above it (the branch's, set when it plays).
        /// </summary>
        private static void FitSky(Renderer sky, float surfaceY, System.Text.StringBuilder report)
        {
            if (sky == null || sky.sharedMaterial == null || !sky.sharedMaterial.HasProperty("_Bottom")) return;
            Bounds b = sky.bounds;
            Material m = sky.sharedMaterial;
            m.SetFloat("_Bottom", b.min.y);
            m.SetFloat("_Top", b.max.y);
            m.SetFloat("_WaterLevel", surfaceY);
            // the editor shows the first branch's (dusk) water; each branch sets its own when it plays. Above the
            // waterline the sphere is only glimpsed past the surface's edge, so it is far water there too.
            Color shallow = new Color(0.16f, 0.24f, 0.48f);
            m.SetColor("_WaterDeep", new Color(0.02f, 0.035f, 0.11f));
            m.SetColor("_WaterShallow", shallow);
            m.SetColor("_Low", shallow);
            m.SetColor("_Mid", shallow);
            m.SetColor("_High", shallow);
            EditorUtility.SetDirty(m);
            report.AppendLine($"Sphere from y {b.min.y:0.0} to {b.max.y:0.0}, the water's colour (the branch's) all round.");
        }

        /// <summary>
        /// The way out to Maguayan: a root object named "ExitPortal" (kept outside "[Waterline]", so rebuilds leave
        /// it alone). It stays off until the mutya is in her hands; the director then switches it on, and it calls
        /// BranchSceneDirector.Leave().
        /// </summary>
        private static GameObject ExitPortal(Scene scene, Vector3 centre, Vector3 spawn, System.Text.StringBuilder report)
        {
            foreach (GameObject r in scene.GetRootGameObjects())
            {
                if (r.name != "ExitPortal") continue;
                if (r.GetComponent<WaterlinePortal>() != null) { r.SetActive(true); report.AppendLine($"Exit portal kept where it is ({r.transform.position})."); }
                else { r.SetActive(false); report.AppendLine("Exit portal: ExitPortal (switched on once the mutya is in her hands)."); }
                return r;
            }
            // the user's portal (teleport_2.blend) at their X, facing the way she comes from
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WaterlinePortalBuilder.PrefabPath);
            if (prefab == null) { report.Append(WaterlinePortalBuilder.Build()); prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WaterlinePortalBuilder.PrefabPath); }
            if (prefab == null) { report.AppendLine("No portal prefab: after the mutya she stays in the Waterline."); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            go.name = "ExitPortal";
            Vector3 at = new Vector3(centre.x + PinnedPortal.x, centre.y + 30f, centre.z + PinnedPortal.y);
            float ground = centre.y;
            Physics.SyncTransforms();
            foreach (RaycastHit h in Physics.RaycastAll(at, Vector3.down, 80f))
                if (h.collider.name == "WL_Sand") ground = h.point.y;
            at.y = ground - 0.05f;
            Vector3 face = spawn - at; face.y = 0f;
            go.transform.SetPositionAndRotation(at, face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face) : Quaternion.identity);
            report.AppendLine($"Exit portal placed at {at}, facing the spawn; its stones lie scattered until the mutya.");
            return go;
        }

        /// <summary>
        /// The Waterline's own copy of the levels' water surface: the sky through its window is softened by the water
        /// (the director sets it per branch), and it fades into the far water, so the plane shows no edge.
        /// </summary>
        private static Material WaterlineSurfaceMaterial()
        {
            const string path = MaterialFolder + "/Waterline/M_WL_WaterSurface.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(UnderwaterSurfaceBuilder.WaterSurfaceMaterial()) { name = "M_WL_WaterSurface" };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetFloat("_WindowBrightness", 2.6f);   // the window is brighter than the water round it (the shader scales it by the water's brightness)
            mat.SetFloat("_MirrorDarken", 1.3f);       // outside the window: the far water's own colour, no dark ring
            mat.SetFloat("_WindowSoftness", 0.14f);
            mat.SetFloat("_FadeStart", 12f);
            mat.SetFloat("_FadeEnd", 38f);
            mat.SetColor("_FadeColor", new Color(0.16f, 0.24f, 0.48f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Maguayan's look: caustics from the surface waves on the sand (on the sun) and its bloom and grade.</summary>
        private static void LookLikeMaguayan(Light sun, System.Text.StringBuilder report)
        {
            if (sun != null)
            {
                SeabedCaustics caustics = sun.GetComponent<SeabedCaustics>() ?? sun.gameObject.AddComponent<SeabedCaustics>();
                var so = new SerializedObject(caustics);
                so.FindProperty("_shader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath("c8484b59e48ef4c50ba0f7a7552471e8"));
                so.FindProperty("_causticsTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath("b82a0d2938e72b640901e39b5c7bed56"));
                so.FindProperty("_flowTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath("9b71ddd05f523f549ada3a03e9a65984"));
                so.FindProperty("_tileSize").floatValue = 20f;
                so.FindProperty("_base").floatValue = 0.65f;
                so.FindProperty("_gain").floatValue = 2.4f;
                so.FindProperty("_speed").floatValue = 1f;
                so.FindProperty("_flowIntensity").floatValue = 0.3f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            GameObject volume = null;
            foreach (GameObject r in SceneManager.GetActiveScene().GetRootGameObjects()) if (r.name == "Global Volume") volume = r;
            if (volume == null) volume = new GameObject("Global Volume");
            var v = volume.GetComponent<UnityEngine.Rendering.Volume>() ?? volume.AddComponent<UnityEngine.Rendering.Volume>();
            v.isGlobal = true;
            v.sharedProfile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>("Assets/Lalim/Scenes/Others/Maguayan/Maguayan Volume Profile.asset");
            report.AppendLine("Maguayan's look: seabed caustics on the sun, its global volume (bloom, colour curves).");
        }

        /// <summary>The blend's light rays (Lalim/Light Ray) and motes (shown still in the editor; they drift when playing).</summary>
        private static void RayAndMoteMaterials()
        {
            Material Ensure(string name, string shader, System.Action<Material> setup)
            {
                string path = $"{MaterialFolder}/Waterline/{name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) { mat = new Material(Shader.Find(shader)) { name = name }; setup(mat); AssetDatabase.CreateAsset(mat, path); }
                return mat;
            }
            Material ray = Ensure("M_WL_LightRay", "Lalim/Light Ray", m => { m.SetColor("_Color", new Color(0.75f, 0.9f, 1f)); m.SetFloat("_Intensity", 0.6f); });
            Material mote = Ensure("M_WL_Particle", "Universal Render Pipeline/Unlit", m => m.SetColor("_BaseColor", new Color(0.9f, 0.97f, 1f)));
            var importer = (ModelImporter)AssetImporter.GetAtPath(ReefModel);
            var map = importer.GetExternalObjectMap();
            bool changed = false;
            foreach (var (name, mat) in new[] { ("WL_LightRay", ray), ("WL_Particle", mote) })
            {
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), name);
                if (map.TryGetValue(id, out Object have) && have == mat) continue;
                importer.AddRemap(id, mat); changed = true;
            }
            if (changed) importer.SaveAndReimport();
        }

        private static void JoystickOnly(System.Text.StringBuilder report)
        {
            HUDController hud = Object.FindAnyObjectByType<HUDController>(FindObjectsInactive.Include);
            if (hud == null) { report.AppendLine("No GameHUD in the scene."); return; }
            if (hud.GetComponent<HudJoystickOnly>() == null) hud.gameObject.AddComponent<HudJoystickOnly>();
            // No act title here: a branch scene belongs to the act it follows.
            ActToastUI toast = Object.FindAnyObjectByType<ActToastUI>(FindObjectsInactive.Include);
            if (toast != null)
            {
                var so = new SerializedObject(toast);
                so.FindProperty("_playOnStart").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>PF_TeleportBeam: the teleport effect from Maguayan's vortex, as a prefab (made once).</summary>
        private static TeleportBeamVfx TeleportBeam()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(TeleportPrefab);
            if (existing != null) return existing.GetComponent<TeleportBeamVfx>();
            Directory.CreateDirectory(Path.GetDirectoryName(TeleportPrefab));
            var go = new GameObject("PF_TeleportBeam");
            var vfx = go.AddComponent<TeleportBeamVfx>();
            const string vd = "Assets/Lalim/Materials/VFX/";
            vfx.EditorSetup(AssetDatabase.LoadAssetAtPath<Material>(vd + "M_TeleportBeam.mat"), AssetDatabase.LoadAssetAtPath<Material>(vd + "M_TeleportSleeve.mat"),
                            AssetDatabase.LoadAssetAtPath<Material>(vd + "M_TeleportDisc.mat"), AssetDatabase.LoadAssetAtPath<Material>(vd + "M_TeleportSparkle.mat"));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, TeleportPrefab);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<TeleportBeamVfx>();
        }

        // ───────────────────────── Branch 1: The First Catch ─────────────────────────

        private static BranchSceneDirector.BranchSet FirstCatch(Transform parent, Layout l)
        {
            Transform root = NewChild(parent, "Branch1_FirstCatch");
            var set = NewSet(BranchId.FirstCatch, root, l);
            // Dusk: the reef in its own colours under a clear light; the dusk is in the sky.
            set.sunColor = new Color(1f, 0.92f, 0.82f);
            set.sunIntensity = 1.15f;
            set.sunEuler = new Vector3(55f, -60f, 0f);
            set.ambient = new Color(0.34f, 0.4f, 0.52f);
            set.circleLight = new Color(1f, 0.86f, 0.66f);
            set.waterColor = new Color(0.1f, 0.17f, 0.38f);       // dusk turns the water violet-blue
            set.waterShallow = new Color(0.16f, 0.24f, 0.48f);
            set.waterDeep = new Color(0.02f, 0.035f, 0.11f);
            set.skyThroughSurface = 0.35f;
            set.rayColor = new Color(1f, 0.78f, 0.62f);            // low golden light
            set.rayIntensity = 0.5f;
            set.exposure = 0f;
            set.colorFilter = new Color(1f, 0.98f, 0.96f);
            set.skyLow = new Color(1f, 0.62f, 0.38f);     // above the water: orange horizon,
            set.skyMid = new Color(0.92f, 0.45f, 0.52f);  // pink,
            set.skyHigh = new Color(0.32f, 0.22f, 0.5f);  // dusky violet overhead

            set.circles[BranchChoices.Sea] = Marker(root, "Circle_Sea", l.circles[0]);
            set.circles[BranchChoices.Shore] = Marker(root, "Circle_Searchlight", l.circles[1]);
            Spot(root, "Searchlight", l.circles[1] + Vector3.up * 15f, l.circles[1], new Color(1f, 0.97f, 0.88f), 30f, 24f);
            set.circles[BranchChoices.Take] = Marker(root, "Circle_WarmSand", l.circles[2]);
            Sirena(root, l.sirena, l.spawn);
            return set;
        }

        // ───────────────────────── Branch 2: The Moon-Eater ─────────────────────────

        private static BranchSceneDirector.BranchSet MoonEater(Transform parent, Layout l)
        {
            Transform root = NewChild(parent, "Branch2_MoonEater");
            var set = NewSet(BranchId.MoonEater, root, l);
            // Full moon: darker and bluer, but the reef still reads; a pale moonlit sky.
            set.sunColor = new Color(0.72f, 0.82f, 1f);
            set.sunIntensity = 0.5f;
            set.sunEuler = new Vector3(62f, 20f, 0f);
            set.ambient = new Color(0.2f, 0.26f, 0.42f);
            set.circleLight = new Color(0.8f, 0.9f, 1f);
            set.waterColor = new Color(0.015f, 0.035f, 0.09f);    // night: the water near black
            set.waterShallow = new Color(0.035f, 0.07f, 0.16f);
            set.waterDeep = new Color(0.004f, 0.01f, 0.03f);
            set.skyThroughSurface = 0.45f;
            set.rayColor = new Color(0.6f, 0.72f, 1f);             // only a faint moonlit shimmer
            set.rayIntensity = 0.08f;
            set.exposure = -0.45f;
            set.colorFilter = new Color(0.86f, 0.92f, 1f);
            set.skyLow = new Color(0.3f, 0.38f, 0.6f);    // above the water: moonlit haze at the horizon,
            set.skyMid = new Color(0.1f, 0.14f, 0.32f);
            set.skyHigh = new Color(0.02f, 0.03f, 0.1f);   // night overhead

            set.circles[BranchChoices.Sea] = Marker(root, "Circle_MoonReflection", l.circles[0]);
            Spot(root, "Moonlight", l.circles[0] + Vector3.up * 15f, l.circles[0], new Color(0.8f, 0.88f, 1f), 30f, 24f);
            set.circles[BranchChoices.Shore] = Marker(root, "Circle_Pier", l.circles[1]);
            set.circles[BranchChoices.Take] = Marker(root, "Circle_Dark", l.circles[2]);
            Sirena(root, l.sirena, l.spawn);
            return set;
        }

        // ───────────────────────── Branch 3: Where the Sun First Rises ─────────────────────────

        private static BranchSceneDirector.BranchSet SunRise(Transform parent, Layout l)
        {
            Transform root = NewChild(parent, "Branch3_SunRise");
            var set = NewSet(BranchId.SunRise, root, l);
            // Dawn: bright and clear, a rose-gold sky.
            set.sunColor = new Color(1f, 0.9f, 0.82f);
            set.sunIntensity = 1.2f;
            set.sunEuler = new Vector3(40f, -90f, 0f);
            set.ambient = new Color(0.36f, 0.4f, 0.5f);
            set.circleLight = new Color(1f, 0.93f, 0.78f);
            set.waterColor = new Color(0.08f, 0.26f, 0.42f);      // dawn: clear teal
            set.waterShallow = new Color(0.17f, 0.38f, 0.54f);
            set.waterDeep = new Color(0.02f, 0.06f, 0.14f);
            set.skyThroughSurface = 0.35f;
            set.rayColor = new Color(1f, 0.9f, 0.76f);             // bright morning light
            set.rayIntensity = 0.75f;
            set.exposure = 0.1f;
            set.colorFilter = new Color(1f, 0.97f, 0.97f);
            set.skyLow = new Color(1f, 0.8f, 0.55f);      // above the water: gold horizon,
            set.skyMid = new Color(1f, 0.62f, 0.62f);     // rose,
            set.skyHigh = new Color(0.5f, 0.65f, 0.95f);  // morning blue overhead

            set.circles[BranchChoices.Guardian] = Marker(root, "Circle_AmansinayasLight", l.circles[0]);
            Point(root, "AmansinayasLight", l.circles[0] + Vector3.up * 5f, new Color(1f, 0.95f, 0.8f), 2.5f, 14f);
            set.circles[BranchChoices.Home] = Marker(root, "Circle_SunriseRoad", l.circles[1]);
            set.circles[BranchChoices.Deep] = Marker(root, "Circle_BesideSirena", l.circles[2]);
            Sirena(root, l.sirenaDeep, l.circles[2]);
            set.secretCircle = Marker(root, "Circle_Secret", l.secret);
            return set;
        }

        // ───────────────────────── Pieces ─────────────────────────

        private static BranchSceneDirector.BranchSet NewSet(BranchId branch, Transform root, Layout l)
        {
            var set = new BranchSceneDirector.BranchSet { branch = branch, root = root.gameObject, circles = new Transform[3] };
            var spawn = new GameObject("Spawn").transform;
            spawn.SetParent(root, false);
            spawn.SetPositionAndRotation(l.spawn, l.facing);   // facing the circles
            set.spawn = spawn;
            return set;
        }

        private static Transform NewChild(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static Transform Marker(Transform parent, string name, Vector3 floorPoint)
        {
            Transform m = NewChild(parent, name);
            m.position = floorPoint;
            return m;
        }

        private static GameObject Place(string assetPath, Transform parent, string name, Vector3 position)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) { Debug.LogWarning($"[Waterline] Missing {assetPath}."); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.position = position;
            return go;
        }

        private static void Sirena(Transform parent, Vector3 position, Vector3 lookAt)
        {
            GameObject s = Place(SirenaPrefab, parent, "Sirena", position);
            if (s == null) return;
            Vector3 look = lookAt - position; look.y = 0f;
            if (look.sqrMagnitude > 0.01f) s.transform.rotation = Quaternion.LookRotation(look);
            // Here she only watches: no hub guide behaviour (she never steps into a circle).
            foreach (SirenaGuide guide in s.GetComponentsInChildren<SirenaGuide>(true)) Object.DestroyImmediate(guide);
        }

        private static void Spot(Transform parent, string name, Vector3 from, Vector3 at, Color colour, float angle, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = from;
            go.transform.rotation = Quaternion.LookRotation(at - from);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = colour;
            l.spotAngle = angle;
            l.range = range;
            l.intensity = 6f;
            l.shadows = LightShadows.None;
        }

        private static void Point(Transform parent, string name, Vector3 position, Color colour, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = colour;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        // ───────────────────────── Materials and build settings ─────────────────────────

        private static Material StoneMaterial() => LitMaterial("M_WaterlineStone", new Color(0.52f, 0.56f, 0.6f));

        private static Material LitMaterial(string name, Color colour)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            mat.SetColor("_BaseColor", colour);
            mat.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material GlowMaterial()
        {
            string path = $"{MaterialFolder}/M_WaterlineGlow.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "M_WaterlineGlow" };
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void AddToBuild(System.Text.StringBuilder report)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (EditorBuildSettingsScene s in scenes) if (s.path == ScenePath) return;
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            report.AppendLine("Added the Waterline to Build Settings.");
        }
    }
}
