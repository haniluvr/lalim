using System.IO;
using UnityEditor;
using UnityEngine;
using Lalim.Mechanics;

namespace Lalim.EditorTools
{
    /// <summary>
    /// PF_WaterlinePortal: the Waterline's way out, from the user's portal (teleport_2.blend, exported by
    /// export_portal_unity.py as Models/Environment/Waterline/Portal/Waterline_Portal.fbx).
    ///  - The model imports with a legacy animation (WaterlinePortal samples it by hand); the stones get their
    ///    stone material, the swirl disc an unlit see-through glow (colour + opacity, bright enough to bloom).
    ///  - The prefab's root faces the way through (its forward is the disc's facing), and a trigger across the
    ///    disc is the gate. It is saved with the stones scattered (frame 1).
    /// </summary>
    public static class WaterlinePortalBuilder
    {
        public const string PrefabPath = "Assets/Lalim/Prefabs/Environment/PF_WaterlinePortal.prefab";
        private const string Folder = "Assets/Lalim/Models/Environment/Waterline/Portal";
        private const string Model = Folder + "/Waterline_Portal.fbx";
        private const string MatFolder = "Assets/Lalim/Materials/Environment/Waterline";
        private const string SwirlName = "Circle002_ring_DefaultMaterial_0";
        private const float Scale = 2f;          // the model is 1.9 m tall: ×2 so she swims through with room
        private const float RiseFrom = 184f;     // the first frame the stones move (export_portal_unity.py)
        private const float FormedAt = 500f;     // the ring holds still, the swirl fully open

        [MenuItem("Tools/Lalim/Waterline/Build Portal Prefab")]
        public static void BuildMenu() => Debug.Log("[WaterlinePortal]\n" + Build());

        public static string Build()
        {
            var report = new System.Text.StringBuilder();
            ImportSettings(report);
            Material stone = StoneMaterial(), swirl = SwirlMaterial();
            AssetDatabase.SaveAssets();   // the materials on disk before the prefab points at them

            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            if (modelAsset == null) return $"Missing {Model}.";
            var root = new GameObject("PF_WaterlinePortal");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, root.transform);
            model.transform.localScale = Vector3.one * Scale;

            Animation anim = model.GetComponent<Animation>();
            AnimationClip clip = anim != null ? anim.clip : null;
            if (clip == null) { Object.DestroyImmediate(root); return "The model has no legacy animation clip."; }

            Renderer disc = null;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                bool isSwirl = r.name == SwirlName;
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = isSwirl ? swirl : stone;
                r.sharedMaterials = mats;
                r.shadowCastingMode = isSwirl ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
                if (isSwirl) disc = r;
            }
            if (disc == null) { Object.DestroyImmediate(root); return "No swirl disc found."; }

            // Measure the open disc: its facing (the thin side), centre and size, in the root's space.
            clip.SampleAnimation(model, (FormedAt - 1f) / clip.frameRate);
            Bounds b = DiscBounds(disc, root.transform);
            Vector3 e = b.extents;
            int thin = e.x < e.y && e.x < e.z ? 0 : (e.y < e.z ? 1 : 2);
            // turn the model so the disc faces the root's forward
            if (thin == 0) model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            else if (thin == 1) model.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            b = DiscBounds(disc, root.transform);
            // the model's foot (the pedestal) at the root
            Bounds all = ModelBounds(model, root.transform);
            model.transform.localPosition = new Vector3(-b.center.x, -all.min.y, -b.center.z);
            b = DiscBounds(disc, root.transform);
            report.AppendLine($"Open disc: centre {b.center}, size {b.size} (thin axis was {"xyz"[thin]}).");

            var gate = root.AddComponent<BoxCollider>();
            gate.isTrigger = true;
            gate.center = b.center;
            float d = Mathf.Max(b.size.x, b.size.y);
            gate.size = new Vector3(d * 0.85f, d * 0.85f, 1.4f);

            Transform swirlBone = disc.transform;   // the disc's own transform (the baked animation moves it)
            var portal = root.AddComponent<WaterlinePortal>();
            portal.EditorSetup(anim, clip.name, swirlBone, Vector3.forward, gate, RiseFrom, FormedAt);
            anim.playAutomatically = false;

            clip.SampleAnimation(model, 0f);   // saved with the stones scattered
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            report.AppendLine($"Saved {PrefabPath} (clip '{clip.name}', {clip.length:F1} s at {clip.frameRate} fps, swirl bone {(swirlBone != null ? swirlBone.name : "none")}).");
            return report.ToString();
        }

        private static Bounds DiscBounds(Renderer disc, Transform space) => MeshBounds(disc.GetComponent<MeshFilter>(), space);

        private static Bounds ModelBounds(GameObject model, Transform space)
        {
            bool first = true; var b = new Bounds();
            foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name == SwirlName) continue;
                Bounds m = MeshBounds(mf, space);
                if (first) { b = m; first = false; } else b.Encapsulate(m);
            }
            return b;
        }

        private static Bounds MeshBounds(MeshFilter mf, Transform space)
        {
            Matrix4x4 m = space.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            Vector3[] v = mf.sharedMesh.vertices;
            var b = new Bounds(m.MultiplyPoint3x4(v[0]), Vector3.zero);
            foreach (Vector3 p in v) b.Encapsulate(m.MultiplyPoint3x4(p));
            return b;
        }

        private static void ImportSettings(System.Text.StringBuilder report)
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(Model);
            if (mi != null && (mi.animationType != ModelImporterAnimationType.Legacy || !mi.importAnimation || mi.materialImportMode != ModelImporterMaterialImportMode.None))
            {
                mi.animationType = ModelImporterAnimationType.Legacy;
                mi.importAnimation = true;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.SaveAndReimport();
                report.AppendLine("Model: legacy animation, no imported materials.");
            }
            void Tex(string file, bool normal, bool alpha)
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath($"{Folder}/Textures/{file}");
                if (ti == null) return;
                bool changed = ti.maxTextureSize != 2048 || (normal && ti.textureType != TextureImporterType.NormalMap) || (alpha && !ti.alphaIsTransparency);
                if (!changed) return;
                ti.maxTextureSize = 2048;
                if (normal) ti.textureType = TextureImporterType.NormalMap;
                if (alpha) ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }
            Tex("WL_PortalStone_BaseColor.png", false, false);
            Tex("WL_PortalStone_Normal.png", true, false);
            Tex("WL_PortalSwirl.png", false, true);
            Tex("WL_PortalSwirl_Emission.png", false, false);
        }

        private static Material StoneMaterial()
        {
            string path = MatFolder + "/M_WL_PortalStone.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_WL_PortalStone" };
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/WL_PortalStone_BaseColor.png"));
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/WL_PortalStone_Normal.png"));
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>
        /// The swirl as in the blend: WL_PortalSwirl.png carries its dark colour map with the emission (the glowing
        /// blue arms and rim) baked in, and its opacity (opaque wherever it glows). Unlit, see-through, both sides,
        /// tinted bright enough for the bloom to glow on the arms.
        /// </summary>
        private static Material SwirlMaterial()
        {
            string path = MatFolder + "/M_WL_PortalSwirl.mat";
            const string shader = "Universal Render Pipeline/Unlit";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null || mat.shader.name != shader)
            {
                if (mat != null) mat.shader = Shader.Find(shader);
                else { mat = new Material(Shader.Find(shader)) { name = "M_WL_PortalSwirl" }; AssetDatabase.CreateAsset(mat, path); }
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/WL_PortalSwirl.png"));
            mat.SetColor("_BaseColor", new Color(1.5f, 1.5f, 1.6f, 1f));
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
