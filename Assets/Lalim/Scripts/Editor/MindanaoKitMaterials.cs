using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Round 2 of the Mindanao sets: URP materials for the new kit pieces in the re-exported Mindanao
    /// FBXs (export_mindanao_v2_unity.py writes Models/Environment/Mindanao/mindanao_materials.json and
    /// the Textures folder). One material per entry in Materials/Mindanao/Kit, with its base, normal
    /// and glow maps; pieces with a cut-out (corals, seaweed, the shrine's ivy) clip on alpha. The
    /// crystals use Maguayan's M_Crystal_Aqua. Every Mindanao FBX is then remapped to these by name.
    /// Tools ▸ Lalim ▸ Level 3 ▸ Build Kit Materials. Safe to run again.
    /// </summary>
    public static class MindanaoKitMaterials
    {
        private const string ModelDir = "Assets/Lalim/Models/Environment/Mindanao";
        private const string TexDir = ModelDir + "/Textures";
        private const string MatDir = "Assets/Lalim/Materials/Mindanao/Kit";
        private const string CrystalMat = "Assets/Lalim/Materials/Environment/M_Crystal_Aqua.mat";
        // The labyrinths in the level's low-poly style (like its arches and rock piles): their rock (the tubes, the rocks over
        // their joints, the stones among their foliage) is one flat, matte colour, faceted, with no photo texture.
        private const string MazeMat = MatDir + "/MK_Mine_Stylized.mat";
        private static readonly string[] MazeFbx = { "Mindanao_Labyrinth_Tunnels_A.fbx", "Mindanao_Labyrinth_Tunnels_B.fbx" };
        private static readonly Color MazeColour = new Color(0.40f, 0.46f, 0.50f);   // slate: the crystals and corals stay the accents

        [System.Serializable] private class Entry { public string albedo, normal, alpha, emissionMap; public float emission; public float[] colour; }

        [MenuItem("Tools/Lalim/Level 3/Build Kit Materials")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            var report = new StringBuilder("[MindanaoKitMaterials]\n");
            string json = File.ReadAllText(ModelDir + "/mindanao_materials.json");
            var entries = ParseManifest(json);
            if (!AssetDatabase.IsValidFolder(MatDir)) { AssetDatabase.CreateFolder("Assets/Lalim/Materials/Mindanao", "Kit"); }
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            var made = new Dictionary<string, Material>();

            // Normal maps marked as normal maps; textures capped at 1024 for phones.
            foreach (var kv in entries)
            {
                Prepare(kv.Value.normal, true);
                foreach (string t in new[] { kv.Value.albedo, kv.Value.emissionMap, kv.Value.alpha }) Prepare(t, false);
            }

            foreach (var kv in entries)
            {
                string name = kv.Key;
                Entry e = kv.Value;
                if (name == "MK_Crystal")
                {
                    made[name] = AssetDatabase.LoadAssetAtPath<Material>(CrystalMat);
                    continue;
                }
                string path = $"{MatDir}/{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(lit) { name = name }; AssetDatabase.CreateAsset(m, path); }
                m.shader = lit;
                m.SetColor("_BaseColor", Color.white);
                Texture2D albedo = Tex(e.albedo);
                // A separate opacity map (the ivy) is baked into the albedo's alpha.
                if (albedo != null && !string.IsNullOrEmpty(e.alpha) && e.alpha != e.albedo) albedo = BakeAlpha(albedo, Tex(e.alpha), name);
                m.SetTexture("_BaseMap", albedo);
                Texture2D normal = Tex(e.normal);
                m.SetTexture("_BumpMap", normal);
                if (normal != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
                m.SetFloat("_Smoothness", name.StartsWith("MK_Mine") || name.StartsWith("MK_Stala") ? 0.45f : 0.25f);
                m.SetFloat("_Metallic", 0f);
                bool clip = !string.IsNullOrEmpty(e.alpha);
                m.SetFloat("_AlphaClip", clip ? 1f : 0f);
                m.SetFloat("_Cutoff", 0.4f);
                if (clip) m.EnableKeyword("_ALPHATEST_ON"); else m.DisableKeyword("_ALPHATEST_ON");
                m.SetFloat("_Cull", clip ? 0f : 2f);   // cards seen from both sides
                Texture2D glow = Tex(e.emissionMap);
                if (glow != null && e.emission > 0f)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetTexture("_EmissionMap", glow);
                    m.SetColor("_EmissionColor", Color.white * Mathf.Min(e.emission, 2f));
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
                else
                {
                    m.DisableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", Color.black);
                }
                EditorUtility.SetDirty(m);
                made[name] = m;
            }
            var maze = AssetDatabase.LoadAssetAtPath<Material>(MazeMat);
            if (maze == null) { maze = new Material(lit) { name = "MK_Mine_Stylized" }; AssetDatabase.CreateAsset(maze, MazeMat); }
            maze.shader = lit;
            maze.SetColor("_BaseColor", MazeColour);
            maze.SetTexture("_BaseMap", null);
            maze.SetTexture("_BumpMap", null); maze.DisableKeyword("_NORMALMAP");
            maze.SetFloat("_Smoothness", 0.1f);
            maze.SetFloat("_Metallic", 0f);
            maze.DisableKeyword("_EMISSION"); maze.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(maze);
            AssetDatabase.SaveAssets();
            report.AppendLine($"  {made.Count} materials in {MatDir} (+ MK_Mine_Stylized for the labyrinths)");

            // Point every Mindanao FBX at them (the labyrinths' rock at the stylized one, faceted).
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { ModelDir }))
            {
                string fbx = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(fbx) as ModelImporter;
                if (importer == null) continue;
                bool isMaze = System.Array.IndexOf(MazeFbx, Path.GetFileName(fbx)) >= 0;
                var map = importer.GetExternalObjectMap();
                int added = 0;
                foreach (var kv in made)
                {
                    Material want = isMaze && kv.Key == "MK_Mine" ? maze : kv.Value;
                    if (want == null) continue;
                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key);
                    if (map.TryGetValue(id, out Object have) && have == want) continue;
                    importer.AddRemap(id, want); added++;
                }
                if (isMaze && (importer.importNormals != ModelImporterNormals.Calculate || importer.normalSmoothingAngle > 0.01f))
                {
                    importer.importNormals = ModelImporterNormals.Calculate;   // hard edges everywhere: flat-shaded facets
                    importer.normalSmoothingAngle = 0f;
                    added++;
                }
                if (added > 0) { importer.SaveAndReimport(); report.AppendLine($"  {Path.GetFileName(fbx)}: {added} remaps/settings"); }
            }
            return report.ToString();
        }

        private static Dictionary<string, Entry> ParseManifest(string json)
        {
            // JsonUtility can't read a dictionary: wrap each "name": {...} pair.
            var result = new Dictionary<string, Entry>();
            int i = json.IndexOf('{') + 1;
            while (true)
            {
                int q1 = json.IndexOf('"', i); if (q1 < 0) break;
                int q2 = json.IndexOf('"', q1 + 1);
                string key = json.Substring(q1 + 1, q2 - q1 - 1);
                int b1 = json.IndexOf('{', q2);
                int depth = 0, b2 = b1;
                for (; b2 < json.Length; b2++) { if (json[b2] == '{') depth++; else if (json[b2] == '}' && --depth == 0) break; }
                result[key] = JsonUtility.FromJson<Entry>(json.Substring(b1, b2 - b1 + 1).Replace("null", "\"\""));
                i = b2 + 1;
            }
            return result;
        }

        private static Texture2D Tex(string file)
        {
            if (string.IsNullOrEmpty(file)) return null;
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{file}");
        }

        private static void Prepare(string file, bool normal)
        {
            if (string.IsNullOrEmpty(file)) return;
            var ti = AssetImporter.GetAtPath($"{TexDir}/{file}") as TextureImporter;
            if (ti == null) return;
            bool dirty = false;
            if (normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; dirty = true; }
            if (ti.maxTextureSize > 1024) { ti.maxTextureSize = 1024; dirty = true; }
            if (dirty) ti.SaveAndReimport();
        }

        /// <summary>A copy of the albedo whose alpha is the opacity map (URP Lit clips on the base map's alpha).</summary>
        private static Texture2D BakeAlpha(Texture2D albedo, Texture2D alpha, string name)
        {
            if (alpha == null) return albedo;
            string outPath = $"{TexDir}/{name}_AlbedoAlpha.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
            if (existing != null) return existing;
            Texture2D a = Readable(albedo), o = Readable(alpha);
            var px = a.GetPixels();
            var op = o.GetPixels();
            for (int k = 0; k < px.Length; k++)
            {
                int x = k % a.width, y = k / a.width;
                int ox = x * o.width / a.width, oy = y * o.height / a.height;
                px[k].a = op[oy * o.width + ox].r;
            }
            var t = new Texture2D(a.width, a.height, TextureFormat.RGBA32, false);
            t.SetPixels(px); t.Apply();
            File.WriteAllBytes(outPath, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(outPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(outPath);
            ti.alphaIsTransparency = true; ti.maxTextureSize = 1024; ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        private static Texture2D Readable(Texture2D src)
        {
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0); t.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            return t;
        }
    }
}
