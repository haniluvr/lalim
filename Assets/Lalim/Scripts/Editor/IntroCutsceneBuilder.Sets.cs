using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Lalim.Cutscene;

namespace Lalim.Editor
{
    /// <summary>
    /// The intro's sets (INTRO_CUTSCENE_SHOT_LIST.md):
    ///  - The cabin is the old vessel's own deckhouse room (Vessel.fbx from cutscene.blend), furnished in Blender by
    ///    ~/Documents/assets/furnish_vessel_cabin.py from furniture_set.glb plus the ship's own props: the bunk aft
    ///    starboard, the sea chest with her backpack, the captain's table forward port, crates, a barrel and a bookshelf.
    ///    In the model's units (×BoatScale in the boat): x -1.05 … 1.05, z -1.14 … 3.9, floor 0.63, ceiling 2.04; she comes in through the port aft door
    ///    (Cabin_Door, cut out by export_vessel_unity.py with its origin on its aft hinge), which swings into the
    ///    cabin. Her poses and the cabin cameras are given in boat-local coordinates (<see cref="Cabin"/>).
    ///  - The distant island (~/Documents/assets/build_island_bootybay.py, after the Quill "Booty Bay" reference): a
    ///    faceted spire over a jungle, a beach, palms and sea stacks, turned so its beach faces the camera.
    /// </summary>
    public static partial class IntroCutsceneBuilder
    {
        private const string IslandModelPath = "Assets/Lalim/Models/Cutscene/IslandBootyBay/Island_BootyBay.fbx";
        private const string SetMaterialFolder = "Assets/Lalim/Materials/Cutscene/Sets";
        private const float CabinRange0 = 88f, CabinRange1 = 118f;   // the cabin shots (6A–10)

        // the cabin room, boat-local
        private const float CabinFloorTop = 0.63f, CabinCeiling = 2.04f;
        private static readonly Vector3 CabinDoorOut = new Vector3(-1.45f, 0.63f, -0.3f) * BoatScale;   // on the port side deck, outside the door
        private static readonly Vector3 CabinDoorIn = new Vector3(-0.55f, 0.63f, -0.14f) * BoatScale;   // clear of the leaf's inward swing    // just inside it
        private static readonly Vector3 CabinByBunk = new Vector3(0.15f, 0.63f, -0.45f) * BoatScale;    // beside the lower bunk
        // 10: perched on the lower bunk's edge (its frame starts at boat x 0.63; mattress 0.55 m over the floor), facing the
        // door; then stood up a step in front of it
        private static readonly Vector3 CabinBunkSit = new Vector3(0.80f, 1.32f, -0.90f);
        // 6A2: where she stands to sit down on the bunk's edge (Stand To Sit moves her hips 0.3 m back onto it)
        private static readonly Vector3 CabinBunkStandSpot = new Vector3(0.45f, 0.63f * BoatScale, -0.90f);
        // the upper bunk is raised this much (boat-local metres), so she can sit up, wake and stand without hitting it
        private const float BunkRaise = 0.25f;
        private static readonly Vector3 CabinBunkStand = new Vector3(0.45f, 0.63f * BoatScale, -0.88f);
        private const float BunkX = 0.69f, BunkMattress = 0.935f, BunkUpperUnderside = 1.286f, BunkHeadZ = -1.0f, BunkFootZ = 0.05f;

        private static Transform _boat;

        /// <summary>A point in the cabin, in the model's units (x across, y up, z forward), scaled into the boat's space.</summary>
        private static Vector3 Cabin(float x, float y, float z) => new Vector3(x, y, z) * BoatScale;

        /// <summary>A heading (yaw in the boat's space) from one point toward another.</summary>
        private static float Heading(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// The vessel's cabin door: swung from a pivot on its hinge, about the boat's up axis (shut behind her in 6A,
        /// shoved open in 10). Returns the pivot.
        /// </summary>
        private static GameObject SetUpVesselCabin(Transform boat, GameObject vessel, Dictionary<string, GameObject> parts)
        {
            _boat = boat;
            Transform door = vessel != null ? vessel.transform.Find("Cabin_Door") : null;
            if (door == null) { Debug.LogWarning("[IntroCutsceneBuilder] Vessel.fbx has no Cabin_Door; the cabin door will not swing."); return null; }
            var pivot = Group(boat, "Cabin_Door_Hinge");
            pivot.position = door.position;
            pivot.localRotation = Quaternion.identity;
            door.SetParent(pivot, true);
            DetachDoorFittings(vessel, door, pivot);
            AddInsideFaces(door);
            // shut, the leaf runs forward from the hinge along the port wall; open, it swings INTO the cabin (+x), where the
            // cabin cameras see it: she pushes it shut behind her in 6A, and in 10 she wrenches it open so hard it bounces
            CutsceneKeyframes.Key D(float t, float yaw) => new CutsceneKeyframes.Key { time = t, position = pivot.localPosition, euler = new Vector3(0f, yaw, 0f) };
            const float open = 100f;
            pivot.gameObject.AddComponent<CutsceneKeyframes>().EditorSetup(_director, true, new List<CutsceneKeyframes.Key>
            {
                // 6A: shut; she pushes it open (Opening Door Inwards), walks in, turns and swings it shut behind her
                D(0f, 0f), D(88.65f, 0f), D(89.6f, open), D(90.9f, open), D(91.75f, -4f), D(91.95f, 0f),
                D(114.92f, 0f), D(115.12f, 122f), D(115.3f, 88f), D(115.48f, 110f), D(115.7f, 97f), D(115.95f, open), D(163f, open),   // 10: after she's up and over to it
            });
            parts["Cabin_Door"] = pivot.gameObject;
            return pivot.gameObject;
        }

        private const string VesselGeneratedFolder = "Assets/Lalim/Models/Cutscene/Vessel/Generated";

        /// <summary>
        /// The door leaf was modelled to be seen from the deck: its faces all point outward, so from inside the cabin
        /// it was culled and only its window and knob showed. A child carries the same faces turned inward (winding
        /// reversed, normals flipped), so the leaf reads solid from both sides.
        /// </summary>
        private static void AddInsideFaces(Transform door)
        {
            var mf = door.GetComponent<MeshFilter>();
            var mr = door.GetComponent<MeshRenderer>();
            if (mf == null || mf.sharedMesh == null || mr == null) return;
            Mesh src = mf.sharedMesh;
            using (Mesh.MeshDataArray data = Mesh.AcquireReadOnlyMeshData(src))
            {
                Mesh.MeshData md = data[0];
                var pos = new Unity.Collections.NativeArray<Vector3>(md.vertexCount, Unity.Collections.Allocator.Temp); md.GetVertices(pos);
                var back = new Mesh { name = src.name + "_Inside", indexFormat = md.vertexCount > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                back.SetVertices(pos); pos.Dispose();
                if (md.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal))
                {
                    var n = new Unity.Collections.NativeArray<Vector3>(md.vertexCount, Unity.Collections.Allocator.Temp); md.GetNormals(n);
                    var flipped = new Vector3[n.Length]; for (int i = 0; i < n.Length; i++) flipped[i] = -n[i];
                    n.Dispose(); back.normals = flipped;
                }
                if (md.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))
                {
                    var uv = new Unity.Collections.NativeArray<Vector2>(md.vertexCount, Unity.Collections.Allocator.Temp); md.GetUVs(0, uv); back.SetUVs(0, uv); uv.Dispose();
                }
                back.subMeshCount = md.subMeshCount;
                for (int s = 0; s < md.subMeshCount; s++)
                {
                    var idx = new Unity.Collections.NativeArray<int>(md.GetSubMesh(s).indexCount, Unity.Collections.Allocator.Temp); md.GetIndices(idx, s);
                    var tris = idx.ToArray(); idx.Dispose();
                    for (int i = 0; i + 2 < tris.Length; i += 3) { int t = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = t; }
                    back.SetTriangles(tris, s);
                }
                back.RecalculateBounds();
                back.RecalculateTangents();
                if (!AssetDatabase.IsValidFolder(VesselGeneratedFolder)) Directory.CreateDirectory(VesselGeneratedFolder);
                back = SaveGeneratedMesh(back, $"{VesselGeneratedFolder}/Cabin_Door_Inside.asset");
                var go = new GameObject("Cabin_Door_Inside", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(door, false);
                go.GetComponent<MeshFilter>().sharedMesh = back;
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterials = mr.sharedMaterials;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;   // the leaf already casts
            }
        }

        /// <summary>
        /// The door's window (frame, glass) and knob are baked into big merged meshes of the vessel, so they'd stay behind
        /// when the leaf swings. Every triangle lying inside the shut leaf's slab (a little thicker than the leaf, inset from
        /// its edges so the frame stays) moves to a "Door_Fittings_*" mesh on the hinge; the rest of that mesh is saved
        /// without them (Models/Cutscene/Vessel/Generated, rebuilt every build).
        /// </summary>
        private static void DetachDoorFittings(GameObject vessel, Transform door, Transform pivot)
        {
            var doorFilter = door.GetComponent<MeshFilter>();
            if (doorFilter == null || doorFilter.sharedMesh == null) return;
            // the leaf's slab in its own space: thicken the thinnest axis (knob, window frame stand proud), inset the others
            Bounds lb = doorFilter.sharedMesh.bounds;
            Vector3 size = lb.size;
            int thin = size.x <= size.y && size.x <= size.z ? 0 : size.y <= size.z ? 1 : 2;
            for (int i = 0; i < 3; i++) size[i] = i == thin ? size[i] + 0.29f / Mathf.Max(1e-4f, door.lossyScale[i]) : size[i] - 0.04f / Mathf.Max(1e-4f, door.lossyScale[i]);
            var slab = new Bounds(lb.center, size);
            Bounds world = door.GetComponent<Renderer>().bounds;
            world.Expand(0.4f);

            if (!AssetDatabase.IsValidFolder(VesselGeneratedFolder)) Directory.CreateDirectory(VesselGeneratedFolder);
            foreach (MeshFilter mf in vessel.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf == doorFilter || mf.sharedMesh == null || mf.transform.IsChildOf(pivot)) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.bounds.Intersects(world)) continue;
                Mesh src = mf.sharedMesh;
                using (Mesh.MeshDataArray data = Mesh.AcquireReadOnlyMeshData(src))   // works on non-readable meshes in the editor
                {
                    Mesh.MeshData md = data[0];
                    var pos = new Unity.Collections.NativeArray<Vector3>(md.vertexCount, Unity.Collections.Allocator.Temp);
                    md.GetVertices(pos);
                    Vector3[] p = pos.ToArray();
                    pos.Dispose();
                    Matrix4x4 toDoor = door.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    int subs = md.subMeshCount;
                    var keep = new List<int>[subs];
                    var moved = new List<int>[subs];
                    int movedCount = 0;
                    for (int s = 0; s < subs; s++)
                    {
                        keep[s] = new List<int>();
                        moved[s] = new List<int>();
                        var idx = new Unity.Collections.NativeArray<int>(md.GetSubMesh(s).indexCount, Unity.Collections.Allocator.Temp);
                        md.GetIndices(idx, s);
                        for (int i = 0; i + 2 < idx.Length; i += 3)
                        {
                            bool inside = slab.Contains(toDoor.MultiplyPoint3x4(p[idx[i]])) && slab.Contains(toDoor.MultiplyPoint3x4(p[idx[i + 1]]))
                                       && slab.Contains(toDoor.MultiplyPoint3x4(p[idx[i + 2]]));
                            List<int> to = inside ? moved[s] : keep[s];
                            to.Add(idx[i]); to.Add(idx[i + 1]); to.Add(idx[i + 2]);
                            if (inside) movedCount++;
                        }
                        idx.Dispose();
                    }
                    if (movedCount == 0) continue;

                    // the vertex streams, once
                    Vector3[] n = null; Vector4[] tan = null; Vector2[] uv = null; Color[] col = null;
                    if (md.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal)) { var a = new Unity.Collections.NativeArray<Vector3>(md.vertexCount, Unity.Collections.Allocator.Temp); md.GetNormals(a); n = a.ToArray(); a.Dispose(); }
                    if (md.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent)) { var a = new Unity.Collections.NativeArray<Vector4>(md.vertexCount, Unity.Collections.Allocator.Temp); md.GetTangents(a); tan = a.ToArray(); a.Dispose(); }
                    if (md.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)) { var a = new Unity.Collections.NativeArray<Vector2>(md.vertexCount, Unity.Collections.Allocator.Temp); md.GetUVs(0, a); uv = a.ToArray(); a.Dispose(); }
                    if (md.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)) { var a = new Unity.Collections.NativeArray<Color>(md.vertexCount, Unity.Collections.Allocator.Temp); md.GetColors(a); col = a.ToArray(); a.Dispose(); }

                    // what stays: the same vertices, without the door's triangles
                    var rest = new Mesh { name = src.name + "_NoDoor", indexFormat = p.Length > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                    rest.vertices = p;
                    if (n != null) rest.normals = n;
                    if (tan != null) rest.tangents = tan;
                    if (uv != null) rest.uv = uv;
                    if (col != null) rest.colors = col;
                    rest.subMeshCount = subs;
                    for (int s = 0; s < subs; s++) rest.SetTriangles(keep[s], s);
                    rest.RecalculateBounds();

                    // what swings: only the vertices those triangles use
                    var remap = new Dictionary<int, int>();
                    var fp = new List<Vector3>(); var fn = new List<Vector3>(); var ft = new List<Vector4>(); var fu = new List<Vector2>(); var fc = new List<Color>();
                    var fsub = new List<int>[subs];
                    for (int s = 0; s < subs; s++)
                    {
                        fsub[s] = new List<int>();
                        foreach (int i in moved[s])
                        {
                            if (!remap.TryGetValue(i, out int j))
                            {
                                j = fp.Count; remap[i] = j; fp.Add(p[i]);
                                if (n != null) fn.Add(n[i]);
                                if (tan != null) ft.Add(tan[i]);
                                if (uv != null) fu.Add(uv[i]);
                                if (col != null) fc.Add(col[i]);
                            }
                            fsub[s].Add(j);
                        }
                    }
                    var fit = new Mesh { name = "Door_Fittings_" + src.name };
                    fit.SetVertices(fp);
                    if (n != null) fit.SetNormals(fn);
                    if (tan != null) fit.SetTangents(ft);
                    if (uv != null) fit.SetUVs(0, fu);
                    if (col != null) fit.SetColors(fc);
                    fit.subMeshCount = subs;
                    for (int s = 0; s < subs; s++) fit.SetTriangles(fsub[s], s);
                    fit.RecalculateBounds();

                    string safe = src.name.Replace('.', '_');
                    rest = SaveGeneratedMesh(rest, $"{VesselGeneratedFolder}/{safe}_NoDoor.asset");
                    fit = SaveGeneratedMesh(fit, $"{VesselGeneratedFolder}/{safe}_DoorFittings.asset");
                    mf.sharedMesh = rest;

                    var go = new GameObject("Door_Fittings_" + mf.name, typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(mf.transform.parent, false);
                    go.transform.localPosition = mf.transform.localPosition;
                    go.transform.localRotation = mf.transform.localRotation;
                    go.transform.localScale = mf.transform.localScale;
                    go.transform.SetParent(pivot, true);
                    go.GetComponent<MeshFilter>().sharedMesh = fit;
                    var fr = go.GetComponent<MeshRenderer>();
                    fr.sharedMaterials = mr.sharedMaterials;
                    fr.shadowCastingMode = mr.shadowCastingMode;
                    Debug.Log($"[IntroCutsceneBuilder] Door fittings: {movedCount} triangles of {src.name} now swing with the cabin door.");
                }
            }
        }

        /// <summary>
        /// Raises the upper bunk: every vertex of the bunk frame above <paramref name="aboveY"/> (boat-local) goes up by
        /// <see cref="BunkRaise"/> (the posts stretch, the lower bunk stays), and so does anything resting up there.
        /// </summary>
        private static void RaiseUpperBunk(GameObject vessel, Transform boat, float aboveY)
        {
            Transform bunk = vessel != null ? FindDeep(vessel.transform, "Cabin_Bunk") : null;
            var mf = bunk != null ? bunk.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null) { Debug.LogWarning("[IntroCutsceneBuilder] No Cabin_Bunk to raise."); return; }
            Bounds bb = mf.GetComponent<Renderer>().bounds;
            Vector3 bmin = boat.InverseTransformPoint(bb.min), bmax = boat.InverseTransformPoint(bb.max);
            Mesh src = mf.sharedMesh;
            using (Mesh.MeshDataArray data = Mesh.AcquireReadOnlyMeshData(src))
            {
                Mesh.MeshData md = data[0];
                var pos = new Unity.Collections.NativeArray<Vector3>(md.vertexCount, Unity.Collections.Allocator.Temp);
                md.GetVertices(pos);
                Vector3[] p = pos.ToArray(); pos.Dispose();
                Matrix4x4 toBoat = boat.worldToLocalMatrix * mf.transform.localToWorldMatrix, back = toBoat.inverse;
                int moved = 0;
                for (int i = 0; i < p.Length; i++)
                {
                    Vector3 b = toBoat.MultiplyPoint3x4(p[i]);
                    if (b.y <= aboveY) continue;
                    p[i] = back.MultiplyPoint3x4(b + Vector3.up * BunkRaise); moved++;
                }
                Mesh m = Object.Instantiate(src);
                m.name = src.name + "_Raised";
                m.vertices = p;
                m.RecalculateBounds();
                mf.sharedMesh = SaveGeneratedMesh(m, $"{VesselGeneratedFolder}/Cabin_Bunk_Raised.asset");
                Debug.Log($"[IntroCutsceneBuilder] Upper bunk raised {BunkRaise} m ({moved} vertices).");
            }
            // things lying on the upper bunk (its mattress, a blanket, a pillow) go up with it
            foreach (Renderer r in vessel.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform == bunk) continue;
                Vector3 c = boat.InverseTransformPoint(r.bounds.center), lo = boat.InverseTransformPoint(r.bounds.min);
                if (lo.y > aboveY && c.x > bmin.x && c.x < bmax.x && c.z > Mathf.Min(bmin.z, bmax.z) && c.z < Mathf.Max(bmin.z, bmax.z) && c.y < bmax.y + 0.2f)
                    r.transform.position += boat.up * BunkRaise;
            }
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        /// <summary>
        /// Cuts a mesh in two at a height (boat-local): the triangles above go to one new object, those below to another,
        /// each keeping the original's transform and materials (saved under Models/Cutscene/Vessel/Generated). The
        /// original object is left as it is. For the dinghy's rope parting where it snaps.
        /// </summary>
        private static (GameObject upper, GameObject lower) SplitAtHeight(MeshFilter mf, Transform boat, float cutY, string name)
        {
            Mesh src = mf.sharedMesh;
            var mr = mf.GetComponent<MeshRenderer>();
            using (Mesh.MeshDataArray data = Mesh.AcquireReadOnlyMeshData(src))
            {
                Mesh.MeshData md = data[0];
                var pos = new Unity.Collections.NativeArray<Vector3>(md.vertexCount, Unity.Collections.Allocator.Temp); md.GetVertices(pos);
                Vector3[] p = pos.ToArray(); pos.Dispose();
                Vector3[] n = null; Vector2[] uv = null;
                if (md.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal)) { var a = new Unity.Collections.NativeArray<Vector3>(md.vertexCount, Unity.Collections.Allocator.Temp); md.GetNormals(a); n = a.ToArray(); a.Dispose(); }
                if (md.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)) { var a = new Unity.Collections.NativeArray<Vector2>(md.vertexCount, Unity.Collections.Allocator.Temp); md.GetUVs(0, a); uv = a.ToArray(); a.Dispose(); }
                Matrix4x4 toBoat = boat.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                int subs = md.subMeshCount;
                var up = new List<int>[subs]; var dn = new List<int>[subs];
                for (int s = 0; s < subs; s++)
                {
                    up[s] = new List<int>(); dn[s] = new List<int>();
                    var idx = new Unity.Collections.NativeArray<int>(md.GetSubMesh(s).indexCount, Unity.Collections.Allocator.Temp); md.GetIndices(idx, s);
                    for (int i = 0; i + 2 < idx.Length; i += 3)
                    {
                        float cy = (toBoat.MultiplyPoint3x4(p[idx[i]]).y + toBoat.MultiplyPoint3x4(p[idx[i + 1]]).y + toBoat.MultiplyPoint3x4(p[idx[i + 2]]).y) / 3f;
                        List<int> to = cy >= cutY ? up[s] : dn[s];
                        to.Add(idx[i]); to.Add(idx[i + 1]); to.Add(idx[i + 2]);
                    }
                    idx.Dispose();
                }
                GameObject Make(List<int>[] tris, string part)
                {
                    var m = new Mesh { name = name + "_" + part, indexFormat = p.Length > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                    m.vertices = p; if (n != null) m.normals = n; if (uv != null) m.uv = uv;
                    m.subMeshCount = subs;
                    for (int s = 0; s < subs; s++) m.SetTriangles(tris[s], s);
                    m.RecalculateBounds();
                    m = SaveGeneratedMesh(m, $"{VesselGeneratedFolder}/{name}_{part}.asset");
                    var go = new GameObject(name + "_" + part, typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(mf.transform.parent, false);
                    go.transform.localPosition = mf.transform.localPosition; go.transform.localRotation = mf.transform.localRotation; go.transform.localScale = mf.transform.localScale;
                    go.GetComponent<MeshFilter>().sharedMesh = m;
                    go.GetComponent<MeshRenderer>().sharedMaterials = mr.sharedMaterials;
                    return go;
                }
                return (Make(up, "Upper"), Make(dn, "Lower"));
            }
        }

        private static Mesh SaveGeneratedMesh(Mesh mesh, string path)
        {
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            var so = new SerializedObject(mesh);   // as the vessel's own meshes: GPU only at runtime
            so.FindProperty("m_IsReadable").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            return mesh;
        }

        /// <summary>The distant island, its beach turned toward a point (the camera that sees it).</summary>
        private static GameObject PlaceIsland(Transform parent, string name, Vector3 at, float scale, Vector3 faceToward)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(IslandModelPath);
            if (prefab == null) { Debug.LogWarning($"[IntroCutsceneBuilder] Missing {IslandModelPath}; using the old islands."); return PlaceModel(IslandsModelPath, parent, name, Quaternion.identity, scale * 7f, at, groundToZero: true); }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            Vector3 d = faceToward - at; d.y = 0f;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;   // the model's beach faces +Z
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.localRotation;
            go.transform.localScale = go.transform.localScale * scale;
            go.transform.position = at;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                string key = r.name.Replace("Island_", "");
                r.sharedMaterial = IslandMaterial(key);
                r.shadowCastingMode = key == "Foam" || key == "Shallow" || key == "Sand" ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
            foreach (Transform t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return go;
        }

        private static readonly Dictionary<string, Color> IslandPalette = new Dictionary<string, Color>
        {
            { "Rock", new Color(0.52f, 0.38f, 0.21f) }, { "RockLight", new Color(0.66f, 0.52f, 0.31f) }, { "RockDark", new Color(0.36f, 0.26f, 0.15f) },
            { "Jungle", new Color(0.30f, 0.55f, 0.18f) }, { "JungleLt", new Color(0.46f, 0.68f, 0.24f) }, { "JungleDk", new Color(0.18f, 0.38f, 0.14f) },
            { "Sand", new Color(0.96f, 0.88f, 0.70f) }, { "Foam", new Color(0.86f, 0.97f, 0.99f) }, { "Shallow", new Color(0.36f, 0.74f, 0.80f) },
            { "PalmTrunk", new Color(0.48f, 0.36f, 0.22f) }, { "PalmLeaf", new Color(0.55f, 0.78f, 0.25f) }, { "Wood", new Color(0.50f, 0.33f, 0.20f) },
            { "Roof", new Color(0.80f, 0.60f, 0.36f) },
        };

        private static Material IslandMaterial(string key)
        {
            Color c = IslandPalette.TryGetValue(key, out Color col) ? col : Color.gray;
            return SetMaterial("M_Island_" + key, m =>
            {
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Smoothness", key == "Shallow" || key == "Foam" ? 0.6f : 0.05f);
                m.SetFloat("_Cull", key == "PalmLeaf" ? 0f : 2f);   // the palm fronds are single quads
            });
        }

        private static Material SetMaterial(string name, System.Action<Material> fill)
        {
            Directory.CreateDirectory(SetMaterialFolder);
            string path = $"{SetMaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            fill(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
