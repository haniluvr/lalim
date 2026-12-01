using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Lalim.Editor
{
    /// <summary>
    /// Sets up the intro cutscene's vessel (Models/Cutscene/Vessel/Vessel.fbx, exported from cutscene.blend by
    /// ~/Documents/assets/export_vessel_unity.py): imports its textures (normal maps as normal maps, masks linear,
    /// sizes kept small for phones), builds one URP Lit material per Blender material from the packed maps
    /// (BaseMap, MaskMap = metallic R / smoothness A, Normal, AO, Emission; materials with an opacity map are
    /// transparent) and remaps the FBX's materials to them by name. Safe to run again.
    /// </summary>
    public static class VesselMaterialSetup
    {
        public const string Folder = "Assets/Lalim/Models/Cutscene/Vessel";
        public const string ModelPath = Folder + "/Vessel.fbx";
        private const string TextureFolder = Folder + "/Textures";
        private const string MaterialFolder = "Assets/Lalim/Materials/Cutscene/Vessel";

        [MenuItem("Tools/Lalim/Cutscene/Setup Vessel Materials")]
        public static void Run()
        {
            string json = Path.Combine(Folder, "Vessel_materials.json");
            if (!File.Exists(json)) { Debug.LogWarning($"[VesselMaterialSetup] Missing {json}; run export_vessel_unity.py first."); return; }
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Lalim/Materials/Cutscene")) AssetDatabase.CreateFolder("Assets/Lalim/Materials", "Cutscene");
                AssetDatabase.CreateFolder("Assets/Lalim/Materials/Cutscene", "Vessel");
            }

            // 1. texture import settings
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TextureFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
                string n = Path.GetFileNameWithoutExtension(path);
                bool normal = n.EndsWith("_Normal"), linear = n.EndsWith("_MaskMap") || n.EndsWith("_AO");
                bool big = n.EndsWith("_BaseMap") || normal;
                bool dirty = false;
                if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; dirty = true; }
                if (ti.sRGBTexture == linear) { ti.sRGBTexture = !linear; dirty = true; }
                int max = big ? 2048 : 1024;
                if (ti.maxTextureSize != max) { ti.maxTextureSize = max; dirty = true; }
                if (n.EndsWith("_BaseMap") && ti.alphaIsTransparency != true) { ti.alphaIsTransparency = true; dirty = true; }
                if (dirty) ti.SaveAndReimport();
            }

            // 2. materials, one per Blender material
            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            int made = 0;
            foreach (Match m in Regex.Matches(File.ReadAllText(json), "\"([^\"]+)\":\\s*\\{\\s*\"safe\":\\s*\"([^\"]+)\"([^}]*)\\}"))
            {
                string name = m.Groups[1].Value, safe = m.Groups[2].Value, flags = m.Groups[3].Value;
                string matPath = $"{MaterialFolder}/M_Vessel_{safe}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, matPath); }
                else mat.shader = lit;
                Texture2D T(string suffix) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/{safe}_{suffix}.png");

                mat.SetColor("_BaseColor", Color.white);
                mat.SetTexture("_BaseMap", T("BaseMap"));
                var mask = T("MaskMap");
                mat.SetTexture("_MetallicGlossMap", mask);
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_Smoothness", 1f);          // the map's alpha carries it
                mat.SetFloat("_SmoothnessTextureChannel", 0f);
                Toggle(mat, "_METALLICSPECGLOSSMAP", mask != null);
                if (mask == null) mat.SetFloat("_Smoothness", 0.3f);
                var normal = T("Normal");
                mat.SetTexture("_BumpMap", normal); Toggle(mat, "_NORMALMAP", normal != null);
                var ao = T("AO");
                mat.SetTexture("_OcclusionMap", ao); Toggle(mat, "_OCCLUSIONMAP", ao != null);
                var emis = T("Emission");
                mat.SetTexture("_EmissionMap", emis);
                mat.SetColor("_EmissionColor", emis != null ? Color.white : Color.black);
                Toggle(mat, "_EMISSION", emis != null);
                mat.globalIlluminationFlags = emis != null ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;

                bool transparent = flags.Contains("\"alpha\"");
                mat.SetFloat("_Surface", transparent ? 1f : 0f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", transparent ? (float)UnityEngine.Rendering.BlendMode.SrcAlpha : (float)UnityEngine.Rendering.BlendMode.One);
                mat.SetFloat("_DstBlend", transparent ? (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : (float)UnityEngine.Rendering.BlendMode.Zero);
                mat.SetFloat("_ZWrite", transparent ? 0f : 1f);
                mat.SetFloat("_Cull", transparent ? 0f : 2f);   // smoke cards and glass show from both sides
                Toggle(mat, "_SURFACE_TYPE_TRANSPARENT", transparent);
                mat.renderQueue = transparent ? (int)UnityEngine.Rendering.RenderQueue.Transparent : -1;
                mat.SetOverrideTag("RenderType", transparent ? "Transparent" : "Opaque");
                EditorUtility.SetDirty(mat);
                made++;

                if (importer != null) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), mat);
            }
            if (importer != null)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                importer.importAnimation = false;
                importer.importCameras = false; importer.importLights = false;
                importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[VesselMaterialSetup] {made} materials set up and remapped on {ModelPath}.");
        }

        private static void Toggle(Material m, string keyword, bool on)
        {
            if (on) m.EnableKeyword(keyword); else m.DisableKeyword(keyword);
        }
    }
}
