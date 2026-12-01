using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Lalim.Mechanics;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Dresses the Waterline reef like the Realm of Maguayan (WaterlineSceneBuilder calls it; it rebuilds
    /// "[Waterline]/Dressing" each time):
    ///  - dense foliage round the sand's edge and clumps on the open sand, from Maguayan's own kit (its
    ///    corals, seaweed, kelp, shells, urchins and clams in Maguayan.fbx), merged into one mesh per
    ///    material and sector (Models/Environment/Waterline/Dressing) so a phone draws a few dozen meshes;
    ///  - a sunken shipwreck and a whale's bones on open sand away from the circles;
    ///  - glowing crystal clusters (Maguayan's temple crystals);
    ///  - stingrays, jellyfish, turtles and fish schools (the same animated prefabs as Maguayan);
    ///  - the blend's own motes, drifting (FloatingMotes).
    /// Nothing is placed on the circles, the spawn, the Sirena's places or the way between them.
    /// </summary>
    public static class WaterlineDressing
    {
        private const string MaguayanModel = "Assets/Lalim/Models/Environment/Maguayan/Maguayan.fbx";
        private const string Folder = "Assets/Lalim/Models/Environment/Waterline/Dressing";
        private const string CrystalModel = "Assets/Lalim/Models/Crystals/Crystals.fbx";
        private const string WreckModel = "Assets/Lalim/Models/low-poly-ship-wreck/source/Low Poly ShipWreck/Low Poly ShipWreck.obj";
        private const string WreckTexture = "Assets/Lalim/Models/low-poly-ship-wreck/textures/Ship Color Palette.png";
        private const string Davis = "Assets/Davis3D/LowpolyOceanPack/Prefabs/";
        private const string Creatures = "Assets/Lalim/Prefabs/Creatures/";
        private const string Plankton = "Assets/Lalim/Prefabs/Environment/PF_PlanktonParticles.prefab";

        // Maguayan pieces: (mesh name, how often, size). The ring is tall kelp and seaweed with corals at its feet.
        private static readonly (string name, float weight, float size)[] RingKit =
        {
            ("Seaweed_002", 4f, 2.4f), ("Seaweed_003", 4f, 2.4f), ("Seaweed_006", 3.5f, 2.2f), ("Seaweed_001", 2.5f, 2.2f),
            ("Seaweed_005", 2.5f, 2.2f), ("Seaweed_007", 2.5f, 2.2f), ("Seaweed_014", 2.5f, 2.2f), ("Seaweed_015", 1.5f, 2f),
            ("Ring_Seaweed_0089", 1.5f, 1.5f), ("Ring_Seaweed_0004", 1f, 1.4f),
            ("Coral_0001", 1.5f, 1.6f), ("Coral_0057", 1.5f, 1.6f), ("Coral_0027", 1.2f, 1.5f),
            ("Coral_0118", 1.2f, 1.5f), ("Coral_0066", 1.2f, 1.6f), ("Coral_0371", 1f, 1.5f), ("Coral_0006", 1f, 1.5f),
            ("Coral_0060", 1f, 1.5f), ("Ring_Shell_0019", 0.8f, 1.4f), ("Urchins_001", 0.5f, 1.3f), ("Rock_Pile_001", 0.6f, 1.4f),
        };
        private static readonly (string name, float weight, float size)[] PatchKit =
        {
            ("Seaweed_002", 2f, 1.2f), ("Seaweed_014", 2f, 1.2f), ("Ring_Seaweed_0089", 2f, 1.2f), ("Coral_0001", 1.5f, 1.2f),
            ("Coral_0018", 1.5f, 1.3f), ("Coral_0035", 1.5f, 1.2f), ("Coral_0046", 1.5f, 1.2f), ("Coral_0054", 1.2f, 1.3f),
            ("Coral_0064", 1.2f, 1.2f), ("Coral_0079", 1.2f, 1.2f), ("Coral_0086", 1.2f, 1.2f), ("Coral_0155", 1f, 1.2f),
            ("Coral_0196", 1f, 1.2f), ("Coral_0230", 1f, 1.2f), ("Coral_0326", 1f, 1.2f), ("Coral_0384", 1f, 1.3f),
            ("Ring_Shell_0001", 1f, 1.2f), ("Ring_Shell_0037", 1f, 1.2f), ("Ring_Shell_0049", 0.8f, 1.2f), ("Clam_001", 0.6f, 1f),
            ("Urchins_001", 0.6f, 1f),
        };

        private struct Piece { public Mesh mesh; public Material[] mats; public Matrix4x4 basis; }

        public static void Build(Transform root, Transform reef, Vector3 centre, float swimRadius, float sandRadius, float surfaceY,
                                 List<(Vector2 p, float r)> keep, System.Text.StringBuilder report)
        {
            Physics.SyncTransforms();
            var dress = new GameObject("Dressing").transform;
            dress.SetParent(root, false);
            var rng = new System.Random(23);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Vector2 c2 = new Vector2(centre.x, centre.z);

            MeshCollider sand = reef.Find("WL_Sand") != null ? reef.Find("WL_Sand").GetComponent<MeshCollider>() : null;
            float Ground(Vector2 p)
            {
                var ray = new Ray(new Vector3(p.x, centre.y + 80f, p.y), Vector3.down);
                return sand != null && sand.Raycast(ray, out RaycastHit h, 300f) ? h.point.y : centre.y;
            }
            bool OnRock(Vector2 p, float pad)
            {
                for (int k = 0; k < 5; k++)
                {
                    Vector2 q = p + (k == 0 ? Vector2.zero : new Vector2(k == 1 ? pad : k == 2 ? -pad : 0f, k == 3 ? pad : k == 4 ? -pad : 0f));
                    foreach (RaycastHit h in Physics.RaycastAll(new Vector3(q.x, centre.y + 80f, q.y), Vector3.down, 300f))
                        if (h.collider != sand && h.collider.transform.IsChildOf(reef) && h.point.y > Ground(q) + 0.15f) return true;
                }
                return false;
            }
            bool Kept(Vector2 p, float pad) { foreach (var k in keep) if (Vector2.Distance(p, k.p) < k.r + pad) return true; return false; }

            // ── foliage ──
            Dictionary<string, Piece> kit = LoadKit(report);
            var placed = new List<(Piece piece, Matrix4x4 m)>();
            void Place((string name, float weight, float size)[] set, Vector2 p, float sizeScale)
            {
                float total = 0f; foreach (var e in set) total += e.weight;
                float pick = R(0f, total); var chosen = set[0];
                foreach (var e in set) { pick -= e.weight; if (pick <= 0f) { chosen = e; break; } }
                if (!kit.TryGetValue(chosen.name, out Piece piece)) return;
                Matrix4x4 local = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, R(0f, 360f), 0f), Vector3.one * (chosen.size * sizeScale * R(0.8f, 1.25f))) * piece.basis;
                float lowest = LowestY(piece.mesh.bounds, local);
                Matrix4x4 m = Matrix4x4.Translate(new Vector3(p.x, Ground(p) - lowest - 0.05f, p.y)) * local;
                placed.Add((piece, m));
            }

            // the ring: dense, taller toward the sphere
            float inner = swimRadius - 1.5f, outer = sandRadius - 0.6f;
            int ring = 0;
            for (float x = -outer; x <= outer; x += 1.25f)
                for (float z = -outer; z <= outer; z += 1.25f)
                {
                    Vector2 o = new Vector2(x + R(-0.5f, 0.5f), z + R(-0.5f, 0.5f));
                    float d = o.magnitude;
                    if (d < inner || d > outer || rng.NextDouble() < 0.12) continue;
                    Place(RingKit, c2 + o, Mathf.Lerp(0.9f, 1.7f, (d - inner) / (outer - inner)));
                    ring++;
                }
            // clumps on the open sand
            int clumps = 0, clumpPieces = 0;
            for (int tries = 0; tries < 800 && clumps < 48; tries++)
            {
                float a = R(0f, Mathf.PI * 2f), d = Mathf.Sqrt(R(0.08f, 1f)) * (swimRadius - 2f);
                Vector2 cc = c2 + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                if (Kept(cc, 2f) || OnRock(cc, 1f)) continue;
                clumps++;
                int count = rng.Next(6, 13);
                for (int k = 0; k < count; k++)
                {
                    Vector2 p = cc + new Vector2(R(-2.6f, 2.6f), R(-2.6f, 2.6f));
                    if (Kept(p, 0.5f) || OnRock(p, 0.3f)) continue;
                    Place(PatchKit, p, 1f);
                    clumpPieces++;
                }
            }
            int meshes = Merge(placed, dress);
            report.AppendLine($"Foliage: {ring} pieces in the ring ({inner:F0}-{outer:F0} m), {clumpPieces} in {clumps} clumps, merged into {meshes} meshes.");

            // ── reef solids, to keep the wreck and bones clear of the rocks ──
            var solid = new List<Vector2>();
            foreach (MeshFilter mf in reef.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.name.StartsWith("WL_") || mf.name == "WL_Sand" || mf.name == "WL_Background" || mf.name == "WL_LightRay" || mf.name == "WL_Particle") continue;
                Matrix4x4 l2w = mf.transform.localToWorldMatrix; Vector3[] v = mf.sharedMesh.vertices;
                for (int i = 0; i < v.Length; i += 9) { Vector3 w = l2w.MultiplyPoint3x4(v[i]); if (w.y > centre.y + 0.3f) solid.Add(new Vector2(w.x, w.z)); }
            }
            float Clear(Vector2 p) { float best = 1e9f; foreach (Vector2 s in solid) best = Mathf.Min(best, (s - p).sqrMagnitude); return Mathf.Sqrt(best); }
            (Vector2 p, Vector2 along) OpenSpot(float minR, float maxR, float halfLength, Vector2? awayFrom)
            {
                (Vector2, Vector2) bestSpot = (c2 + new Vector2(0f, maxR), Vector2.right); float bestScore = -1f;
                for (float a = 0f; a < 360f; a += 4f)
                    for (float d = minR; d <= maxR; d += 1.5f)
                    {
                        Vector2 dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                        Vector2 p = c2 + dir * d, along = new Vector2(-dir.y, dir.x);
                        if (awayFrom.HasValue && Vector2.Distance(p, awayFrom.Value) < 16f) continue;
                        float score = 1e9f;
                        for (float t = -halfLength; t <= halfLength; t += 2f)
                        {
                            Vector2 q = p + along * t;
                            if (Kept(q, 7f)) { score = -1f; break; }   // well away from the circles and the spawn
                            score = Mathf.Min(score, Clear(q));
                        }
                        if (score > bestScore) { bestScore = score; bestSpot = (p, along); }
                    }
                return bestSpot;
            }

            // ── the shipwreck ──
            var wreckSpot = OpenSpot(20f, swimRadius - 9f, 8f, null);
            GameObject wreck = Wreck(dress, wreckSpot.p, wreckSpot.along, Ground(wreckSpot.p));
            // ── the whale's bones ──
            var boneSpot = OpenSpot(16f, swimRadius - 6f, 7f, wreckSpot.p);
            Bones(dress, boneSpot.p, boneSpot.along, Ground(boneSpot.p), rng);
            report.AppendLine($"Shipwreck at {wreckSpot.p} (clear of rocks {Clear(wreckSpot.p):F1} m){(wreck == null ? " — model missing!" : "")}; whale bones at {boneSpot.p}.");

            // ── crystals ──
            int crystals = Crystals(dress, rng, c2, swimRadius, wreckSpot.p, boneSpot.p, Ground, Kept);
            // ── animals ──
            int animals = Animals(dress, rng, c2, swimRadius, Ground, Kept);
            // ── the blend's motes ──
            int motes = Motes(dress, reef);
            report.AppendLine($"{crystals} crystal clusters, {animals} animals and schools, {motes} drifting motes.");
        }

        /// <summary>
        /// The dressing's own objects (the wreck, the bones, crystals, animals, two levels deep; not the merged
        /// foliage) as they were left, keyed by path and place among same-named siblings, so a rebuild keeps
        /// anything moved by hand.
        /// </summary>
        public static Dictionary<string, (Vector3 pos, Quaternion rot, Vector3 scale)> RecordPoses(Transform dressing)
        {
            var poses = new Dictionary<string, (Vector3, Quaternion, Vector3)>();
            void Walk(Transform t, string path, int depth)
            {
                var seen = new Dictionary<string, int>();
                foreach (Transform c in t)
                {
                    if (c.name.StartsWith("WL_Dressing_")) continue;
                    int k = seen.TryGetValue(c.name, out int n) ? n : 0; seen[c.name] = k + 1;
                    string key = path + "/" + c.name + "#" + k;
                    poses[key] = (c.localPosition, c.localRotation, c.localScale);
                    if (depth < 2) Walk(c, key, depth + 1);
                }
            }
            Walk(dressing, "", 0);
            return poses;
        }

        /// <summary>Puts back the poses <see cref="RecordPoses"/> kept; returns how many objects differed and were moved back.</summary>
        public static int ApplyPoses(Transform dressing, Dictionary<string, (Vector3 pos, Quaternion rot, Vector3 scale)> poses)
        {
            if (dressing == null) return 0;
            int moved = 0;
            void Walk(Transform t, string path, int depth)
            {
                var seen = new Dictionary<string, int>();
                foreach (Transform c in t)
                {
                    if (c.name.StartsWith("WL_Dressing_")) continue;
                    int k = seen.TryGetValue(c.name, out int n) ? n : 0; seen[c.name] = k + 1;
                    string key = path + "/" + c.name + "#" + k;
                    if (poses.TryGetValue(key, out var p))
                    {
                        if ((c.localPosition - p.pos).sqrMagnitude > 1e-6f || Quaternion.Angle(c.localRotation, p.rot) > 0.01f || (c.localScale - p.scale).sqrMagnitude > 1e-6f) moved++;
                        c.localPosition = p.pos; c.localRotation = p.rot; c.localScale = p.scale;
                    }
                    if (depth < 2) Walk(c, key, depth + 1);
                }
            }
            Walk(dressing, "", 0);
            return moved;
        }

        private static float LowestY(Bounds b, Matrix4x4 m)
        {
            float low = float.MaxValue;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                low = Mathf.Min(low, m.MultiplyPoint3x4(corner).y);
            }
            return low;
        }

        /// <summary>The pieces of Maguayan's kit: each mesh, its materials and its import turn and size (no position).</summary>
        private static Dictionary<string, Piece> LoadKit(System.Text.StringBuilder report)
        {
            var kit = new Dictionary<string, Piece>();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MaguayanModel);
            if (model == null) { report.AppendLine($"Missing {MaguayanModel}: no foliage."); return kit; }
            var wanted = new HashSet<string>();
            foreach (var e in RingKit) wanted.Add(e.name);
            foreach (var e in PatchKit) wanted.Add(e.name);
            Matrix4x4 rootInv = model.transform.worldToLocalMatrix;
            foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || !wanted.Contains(mf.sharedMesh.name) || kit.ContainsKey(mf.sharedMesh.name)) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null) continue;
                Matrix4x4 m = rootInv * mf.transform.localToWorldMatrix;
                m.SetColumn(3, new Vector4(0f, 0f, 0f, 1f));
                kit[mf.sharedMesh.name] = new Piece { mesh = mf.sharedMesh, mats = mr.sharedMaterials, basis = m };
            }
            if (kit.Count < wanted.Count) report.AppendLine($"Foliage kit: found {kit.Count} of {wanted.Count} Maguayan pieces.");
            return kit;
        }

        /// <summary>One mesh per material and sector (8 round the reef), saved as assets.</summary>
        private static int Merge(List<(Piece piece, Matrix4x4 m)> placed, Transform parent)
        {
            if (AssetDatabase.IsValidFolder(Folder)) AssetDatabase.DeleteAsset(Folder);
            AssetDatabase.CreateFolder(Path.GetDirectoryName(Folder).Replace('\\', '/'), Path.GetFileName(Folder));
            Vector3 centre = Vector3.zero;
            foreach (var p in placed) centre += (Vector3)p.m.GetColumn(3);
            if (placed.Count > 0) centre /= placed.Count;
            var groups = new Dictionary<(Material, int), List<CombineInstance>>();
            foreach (var (piece, m) in placed)
            {
                Vector3 pos = m.GetColumn(3);
                int sector = Mathf.FloorToInt((Mathf.Atan2(pos.z - centre.z, pos.x - centre.x) / (Mathf.PI * 2f) + 0.5f) * 8f) % 8;
                for (int s = 0; s < piece.mesh.subMeshCount && s < piece.mats.Length; s++)
                {
                    var key = (piece.mats[s], sector);
                    if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = piece.mesh, subMeshIndex = s, transform = m });
                }
            }
            int n = 0;
            foreach (var kv in groups)
            {
                var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, name = $"WL_Dressing_{kv.Key.Item1.name}_{kv.Key.Item2}" };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, $"{Folder}/{mesh.name}.asset");
                var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(parent, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = kv.Key.Item1;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.isStatic = true;
                n++;
            }
            return n;
        }

        private static GameObject Wreck(Transform parent, Vector2 p, Vector2 along, float ground)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(WreckModel);
            if (model == null) return null;
            var holder = new GameObject("Shipwreck").transform;
            holder.SetParent(parent, false);
            var wreck = (GameObject)PrefabUtility.InstantiatePrefab(model, holder);
            const float length = 16f;
            Bounds b = Bounds(wreck);
            float scale = length / Mathf.Max(b.size.x, b.size.z);
            wreck.transform.localScale = Vector3.one * scale;
            bool longZ = b.size.z >= b.size.x;
            wreck.transform.localRotation = Quaternion.Euler(0f, longZ ? 0f : 90f, 0f);
            wreck.transform.localPosition = Vector3.zero;
            b = Bounds(wreck);
            wreck.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);   // its keel at the holder, centred
            // lying along the ring, sunk a little into the sand and listing to one side
            holder.position = new Vector3(p.x, ground - 1.1f, p.y);
            holder.rotation = Quaternion.LookRotation(new Vector3(along.x, 0f, along.y)) * Quaternion.Euler(4f, 0f, 16f);
            Material mat = WreckMaterial();
            foreach (MeshRenderer r in wreck.GetComponentsInChildren<MeshRenderer>())
            {
                var mats = new Material[r.sharedMaterials.Length]; for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.gameObject.isStatic = true;
                r.gameObject.AddComponent<MeshCollider>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
            }
            return wreck;
        }

        private static Material WreckMaterial()
        {
            const string path = "Assets/Lalim/Materials/Environment/Waterline/M_WL_Shipwreck.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_WL_Shipwreck" };
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(WreckTexture));
            mat.SetColor("_BaseColor", new Color(0.78f, 0.8f, 0.82f));   // a little faded by the sea
            mat.SetFloat("_Smoothness", 0.1f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void Bones(Transform parent, Vector2 p, Vector2 along, float ground, System.Random rng)
        {
            var holder = new GameObject("WhaleBones").transform;
            holder.SetParent(parent, false);
            holder.position = new Vector3(p.x, ground - 0.15f, p.y);
            holder.rotation = Quaternion.LookRotation(new Vector3(along.x, 0f, along.y));
            const float s = 1.6f;
            (string prefab, float z, float yaw)[] parts = { ("Prefab_Whale_Skull", 6.5f, 0f), ("Prefab_Whale_Ribs_A", 2f, 6f), ("Prefab_Whale_Ribs_B", -2.2f, -8f), ("Prefab_Whale_Spine", -6.5f, 12f) };
            foreach (var part in parts)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Davis + part.prefab + ".prefab");
                if (prefab == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
                go.transform.localPosition = new Vector3((float)rng.NextDouble() * 0.6f - 0.3f, 0f, part.z * s * 0.5f);
                go.transform.localRotation = Quaternion.Euler(0f, part.yaw, 0f);
                go.transform.localScale = Vector3.one * s;
                foreach (Transform t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            }
            // a chest and clams near the bones
            foreach (var (prefab, off) in new[] { ("SM_Chest", new Vector3(2.8f, 0f, -3.5f)), ("Prefab_Clam_1", new Vector3(-2.4f, 0f, 1.2f)), ("Prefab_Clam2", new Vector3(-2.9f, 0f, -0.8f)) })
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Davis + prefab + ".prefab");
                if (pf == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
                go.transform.localPosition = off;
                go.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                go.transform.localScale = Vector3.one * 1.4f;
            }
        }

        private static int Crystals(Transform parent, System.Random rng, Vector2 c2, float swimRadius, Vector2 wreck, Vector2 bones,
                                    System.Func<Vector2, float> ground, System.Func<Vector2, float, bool> kept)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(CrystalModel);
            if (model == null) return 0;
            var meshes = new List<MeshFilter>(model.GetComponentsInChildren<MeshFilter>());
            string[] colours = { "Aqua", "Violet", "Rose", "Amber", "Emerald", "Aqua", "Violet" };
            var holder = new GameObject("Crystals").transform;
            holder.SetParent(parent, false);
            var spots = new List<(Vector2 p, float size)>();
            for (int i = 0; i < 12; i++)
            {
                float a = (i + (float)rng.NextDouble() * 0.6f) / 12f * Mathf.PI * 2f;
                spots.Add((c2 + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (swimRadius + (float)rng.NextDouble() * 2f - 0.5f), 2.2f + (float)rng.NextDouble() * 1.6f));
            }
            for (int i = 0; i < 3; i++) spots.Add((wreck + new Vector2((float)rng.NextDouble() * 10f - 5f, (float)rng.NextDouble() * 10f - 5f), 1.3f + (float)rng.NextDouble()));
            for (int i = 0; i < 2; i++) spots.Add((bones + new Vector2((float)rng.NextDouble() * 8f - 4f, (float)rng.NextDouble() * 8f - 4f), 1.2f + (float)rng.NextDouble()));
            int n = 0;
            foreach (var (p, size) in spots)
            {
                if (kept(p, 1f)) continue;
                MeshFilter src = meshes[rng.Next(meshes.Count)];
                var go = new GameObject("Crystal_" + n, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(holder, false);
                go.GetComponent<MeshFilter>().sharedMesh = src.sharedMesh;
                go.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Lalim/Materials/Environment/M_Crystal_{colours[n % colours.Length]}.mat");
                go.transform.position = new Vector3(p.x, ground(p) - 0.2f, p.y);
                go.transform.rotation = Quaternion.Euler((float)rng.NextDouble() * 14f - 7f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 14f - 7f) * src.transform.localRotation;
                go.transform.localScale = src.transform.localScale * size;
                go.isStatic = true;
                n++;
            }
            return n;
        }

        private static int Animals(Transform parent, System.Random rng, Vector2 c2, float swimRadius,
                                   System.Func<Vector2, float> ground, System.Func<Vector2, float, bool> kept)
        {
            var holder = new GameObject("MarineLife").transform;
            holder.SetParent(parent, false);
            int n = 0;
            Vector3 Home(float minR, float maxR, float height)
            {
                for (int t = 0; t < 40; t++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = minR + (float)rng.NextDouble() * (maxR - minR);
                    Vector2 p = c2 + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    if (!kept(p, 1f)) return new Vector3(p.x, ground(p) + height, p.y);
                }
                return new Vector3(c2.x, height, c2.y + maxR);
            }
            void Wanderer(string prefab, int count, float speed, float roam, float low, float high, float minR, float maxR)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Creatures + prefab + ".prefab");
                if (pf == null) return;
                for (int i = 0; i < count; i++)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
                    go.transform.position = Home(minR, maxR, (low + high) * 0.5f);
                    go.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                    var w = go.GetComponent<WanderingMarineAnimal>();
                    if (w != null) w.EditorSetup(speed, roam, low, high);
                    n++;
                }
            }
            float far = swimRadius - 12f;
            Wanderer("PF_Wanderer_StingraySwim", 3, 1.4f, 9f, 0.6f, 2.5f, 12f, far);
            Wanderer("PF_Wanderer_Turtle", 2, 1.2f, 11f, 3f, 12f, 10f, far);
            Wanderer("PF_Wanderer_JellyfishBlue", 4, 0.35f, 7f, 6f, 22f, 6f, swimRadius - 8f);
            Wanderer("PF_Wanderer_JellyfishStem", 4, 0.35f, 7f, 6f, 22f, 6f, swimRadius - 8f);
            foreach (string school in new[] { "PF_School_ReefFish", "PF_School_ReefFish", "PF_School_BlueTang", "PF_School_ClownFish" })
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Creatures + school + ".prefab");
                if (pf == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, holder);
                go.transform.position = Home(10f, far, 4f);
                var so = new SerializedObject(go.GetComponent<MarineSchool>());
                so.FindProperty("_roamRadius").floatValue = 9f;
                so.FindProperty("_minHeight").floatValue = 1.5f;
                so.FindProperty("_maxHeight").floatValue = 9f;
                so.ApplyModifiedPropertiesWithoutUndo();
                n++;
            }
            return n;
        }

        /// <summary>The blend's motes (WL_Particle: 100 little spheres of 23 vertices): one drifting particle at each.</summary>
        private static int Motes(Transform parent, Transform reef)
        {
            Transform still = reef.Find("WL_Particle");
            if (still == null) return 0;
            Mesh mesh = still.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] v = mesh.vertices;
            Matrix4x4 l2w = still.localToWorldMatrix;
            // group the vertices into spheres by distance (the import splits vertices at seams, so counts vary)
            var seeds = new List<Vector3>(); var lo = new List<Vector3>(); var hi = new List<Vector3>(); var sums = new List<Vector3>(); var counts = new List<int>();
            foreach (Vector3 lv in v)
            {
                Vector3 w = l2w.MultiplyPoint3x4(lv);
                int found = -1;
                for (int k = 0; k < seeds.Count; k++) if ((seeds[k] - w).sqrMagnitude < 0.6f * 0.6f) { found = k; break; }
                if (found < 0) { seeds.Add(w); lo.Add(w); hi.Add(w); sums.Add(Vector3.zero); counts.Add(0); found = seeds.Count - 1; }
                lo[found] = Vector3.Min(lo[found], w); hi[found] = Vector3.Max(hi[found], w); sums[found] += w; counts[found]++;
            }
            var points = new List<Vector3>(); var sizes = new List<float>();
            for (int k = 0; k < seeds.Count; k++)
            {
                Vector3 e = hi[k] - lo[k];
                points.Add(sums[k] / counts[k]);
                sizes.Add(Mathf.Max(e.x, e.y, e.z) * 1.6f);
            }
            var go = new GameObject("[Blend Motes]", typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = true; main.startSpeed = 0f; main.startLifetime = 1e6f;
            main.maxParticles = points.Count + 10; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var pr = go.GetComponent<ParticleSystemRenderer>();
            var plankton = AssetDatabase.LoadAssetAtPath<GameObject>(Plankton);
            if (plankton != null) pr.sharedMaterial = plankton.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<FloatingMotes>().EditorSetup(points.ToArray(), sizes.ToArray(), still.GetComponent<Renderer>());
            return points.Count;
        }

        private static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
