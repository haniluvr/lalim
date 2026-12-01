using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Level 3 Zone 1: the Tubod's Baybayin.
    ///  - The six floating tiles (KA · SU · M · PA · A · KO, <i>Kasumpâ akó</i>, the fishers' pact) and the five
    ///    ground stones (TA · LA · WA · HI · G, the broken seventh stone, Talawahig) are painted into the
    ///    fountain textures in Blender (~/Documents/assets/tubod_baybayin_paint.py, on a copy of
    ///    cornucopia.blend; copies that shared a texture patch got their own). This points the Tubod's
    ///    material at those textures.
    ///  - The six standing stones carry the same pact as separate glyph quads, faint, so the game can light
    ///    each one when its tile is set. Tile n matches stone n; the stones go round the circle clockwise
    ///    from the west stone, so the circle reads the pact in order.
    /// Glyph atlas: Tubod_Baybayin.png (~/Documents/assets/tubod_glyph_atlas.py, Takipsilim font).
    /// Safe to run again: it removes the glyphs it made before.
    /// </summary>
    public static class TubodGlyphBuilder
    {
        private const string Root = "[LevelFlow]/Zone1/Tubod";
        private const string Centre = "[LevelFlow]/Zone1/TubodCentre";
        private const string Dir = "Assets/Lalim/Models/Environment/Mindanao/Tubod/";
        private const string TexDir = "Assets/Lalim/Models/Environment/Mindanao/Textures/";
        private const string SrcMat = "Assets/Lalim/Materials/Mindanao/Kit/MK_Cornucopia_Fountain.mat";
        private const string TubodMat = "Assets/Lalim/Materials/Mindanao/Kit/MK_Tubod_Fountain.mat";
        private const string GlyphName = "Glyph";

        // Atlas cells, in the order tubod_glyph_atlas.py draws them (4 columns, 3 rows).
        private static readonly string[] Cells = { "KA", "SU", "M", "PA", "A", "KO", "TA", "LA", "WA", "HI", "G" };
        private const int Cols = 4, Rows = 3;
        /// <summary>A cell's width over its height (the atlas is square, 4 × 3 cells): the quad keeps it, so the glyph isn't stretched.</summary>
        private const float GlyphAspect = (1f / Cols) / (1f / Rows);

        public static readonly Color Bright = new Color(0.55f, 0.95f, 1.15f, 1f);
        public static readonly Color Faint = new Color(0.35f, 0.6f, 0.7f, 0.35f);

        [MenuItem("Tools/Lalim/Level 3/Tubod Baybayin Glyphs")]
        private static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            var report = new System.Text.StringBuilder();
            GameObject root = GameObject.Find(Root);
            if (root == null) return "No " + Root;
            Transform centre = GameObject.Find(Centre) != null ? GameObject.Find(Centre).transform : root.transform;

            // Old glyph quads out (tiles and ground stones no longer have any).
            var old = new List<GameObject>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith(GlyphName + "_")) old.Add(t.gameObject);
            foreach (GameObject g in old) Object.DestroyImmediate(g);
            report.AppendLine("Removed " + old.Count + " old glyph quads");

            // Standing stones: on the face toward the spring, faint until their tile is set.
            GlyphMaterial("M_TubodGlyph", Bright);
            Material faintMat = GlyphMaterial("M_TubodGlyph_Faint", Faint);
            for (int i = 1; i <= 6; i++) PlaceOnStone(root, "Tubod_Stone_" + i, i - 1, centre.position, faintMat, report);

            // The painted textures.
            Material mat = TubodMaterial(report);
            if (mat == null) return report.ToString();
            Material src = AssetDatabase.LoadAssetAtPath<Material>(SrcMat);
            int swapped = 0;
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] ms = r.sharedMaterials;
                bool any = false;
                for (int k = 0; k < ms.Length; k++) if (ms[k] == src) { ms[k] = mat; any = true; }
                if (any) { r.sharedMaterials = ms; swapped++; }
            }
            report.AppendLine(swapped + " more Tubod pieces switched to " + mat.name);

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
            return report.ToString();
        }

        private static Material TubodMaterial(System.Text.StringBuilder report)
        {
            string a = TexDir + "foutain_albedo_baybayin.png", e = TexDir + "foutain_emissive_baybayin.png", n = TexDir + "foutain_normal_baybayin.png";
            CopyImport(TexDir + "foutain_albedo.png", a);
            CopyImport(TexDir + "foutain_emissive.png", e);
            CopyImport(TexDir + "foutain_normal.png", n);
            Texture2D ta = AssetDatabase.LoadAssetAtPath<Texture2D>(a), te = AssetDatabase.LoadAssetAtPath<Texture2D>(e), tn = AssetDatabase.LoadAssetAtPath<Texture2D>(n);
            if (ta == null || te == null || tn == null) { report.AppendLine("Painted textures missing in " + TexDir); return null; }
            Material m = AssetDatabase.LoadAssetAtPath<Material>(TubodMat);
            if (m == null)
            {
                m = new Material(AssetDatabase.LoadAssetAtPath<Material>(SrcMat));
                AssetDatabase.CreateAsset(m, TubodMat);
            }
            m.SetTexture("_BaseMap", ta); m.SetTexture("_MainTex", ta);
            m.SetTexture("_EmissionMap", te); m.SetTexture("_BumpMap", tn);
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
            return m;
        }

        private static void CopyImport(string from, string to)
        {
            var a = AssetImporter.GetAtPath(from) as TextureImporter;
            var b = AssetImporter.GetAtPath(to) as TextureImporter;
            if (a == null || b == null) return;
            b.textureType = a.textureType; b.sRGBTexture = a.sRGBTexture; b.maxTextureSize = a.maxTextureSize;
            b.mipmapEnabled = a.mipmapEnabled; b.wrapMode = a.wrapMode; b.filterMode = a.filterMode;
            b.textureCompression = a.textureCompression;
            b.SetPlatformTextureSettings(a.GetPlatformTextureSettings("Android"));
            b.SetPlatformTextureSettings(a.GetPlatformTextureSettings("iPhone"));
            b.SaveAndReimport();
        }

        // ---------- standing stones ----------

        private static void PlaceOnStone(GameObject root, string piece, int cell, Vector3 centre, Material mat, System.Text.StringBuilder report)
        {
            Transform t = Find(root.transform, piece);
            if (t == null) { report.AppendLine("  " + piece + ": missing"); return; }
            Bounds b = t.GetComponent<MeshRenderer>().bounds;
            float y = b.min.y + b.size.y * 0.42f;
            Vector3 from = new Vector3(centre.x, y, centre.z);
            Vector3 to = new Vector3(b.center.x, y, b.center.z);
            var col = t.gameObject.AddComponent<MeshCollider>();
            col.sharedMesh = t.GetComponent<MeshFilter>().sharedMesh;
            RaycastHit hit;
            bool ok = col.Raycast(new Ray(from, (to - from).normalized), out hit, 200f);
            if (!ok) { Object.DestroyImmediate(col); report.AppendLine("  " + piece + ": face not found"); return; }
            Vector3 n = Vector3.ProjectOnPlane(hit.normal, Vector3.up);
            Vector3 inward = from - to; inward.y = 0f;
            n = n.sqrMagnitude > 0.01f ? Vector3.Slerp(n.normalized, inward.normalized, 0.5f).normalized : inward.normalized;
            float size = Mathf.Clamp(Mathf.Min(b.size.x, b.size.z) * 0.5f, 1.6f, 3f);

            // Fit the glyph to the face under it. The stones are rough and lean, and a flat quad set at one
            // point sank into the rock at its edges, hiding part of the glyph (KA lost its lower loop and read
            // as another letter, 2026-11-26). Sample the face over the quad's area, turn the quad to the face's
            // mean slope, then stand it just in front of the face's most forward point.
            Vector3 pos = hit.point;
            float halfW = size * GlyphAspect * 0.5f, halfH = size * 0.5f;
            var pts = new List<Vector3>();
            for (int pass = 0; pass < 2; pass++)
            {
                Vector3 up = Vector3.ProjectOnPlane(Vector3.up, n).normalized;
                Vector3 right = Vector3.Cross(up, n).normalized;
                pts.Clear();
                Vector3 normalSum = Vector3.zero;
                for (int iy = -3; iy <= 3; iy++)
                    for (int ix = -3; ix <= 3; ix++)
                    {
                        Vector3 o = pos + right * (ix / 3f * halfW) + up * (iy / 3f * halfH) + n * 4f;
                        if (!col.Raycast(new Ray(o, -n), out RaycastHit h, 12f)) continue;
                        pts.Add(h.point);
                        normalSum += h.normal;
                    }
                if (pass == 0 && pts.Count >= 12 && normalSum.sqrMagnitude > 0.01f)
                    n = Vector3.Slerp(normalSum.normalized, n, 0.35f).normalized;   // mostly the face's own slope
            }
            float forward = 0f;
            foreach (Vector3 q in pts) forward = Mathf.Max(forward, Vector3.Dot(q - pos, n));
            Object.DestroyImmediate(col);
            MakeGlyph(t, cell, pos + n * (forward + 0.06f), n, Vector3.up, size, mat);
            report.AppendLine("  " + piece + ": " + Cells[cell] + ", " + size.ToString("F2") + " m");
        }

        private static void MakeGlyph(Transform piece, int cell, Vector3 pos, Vector3 normal, Vector3 up, float size, Material mat)
        {
            var go = new GameObject(GlyphName + "_" + Cells[cell]);
            go.transform.SetParent(piece, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(-normal, up);   // the quad faces -Z, so it looks out
            float s = Mathf.Max(0.0001f, piece.lossyScale.x);
            go.transform.localScale = Vector3.one * (size / s);
            go.AddComponent<MeshFilter>().sharedMesh = QuadFor(cell);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // ---------- assets ----------

        private static Mesh QuadFor(int cell)
        {
            string dir = Dir + "Glyphs";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Dir.TrimEnd('/'), "Glyphs");
            string path = dir + "/TubodGlyph_" + Cells[cell] + ".asset";
            Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = m == null;
            if (isNew) m = new Mesh();
            m.name = "TubodGlyph_" + Cells[cell];
            int col = cell % Cols, row = cell / Cols;
            float u0 = col / (float)Cols, u1 = (col + 1) / (float)Cols;
            float v1 = 1f - row / (float)Rows, v0 = 1f - (row + 1) / (float)Rows;
            m.Clear();
            float hw = GlyphAspect * 0.5f;
            m.vertices = new[] { new Vector3(-hw, -0.5f, 0), new Vector3(hw, -0.5f, 0), new Vector3(-hw, 0.5f, 0), new Vector3(hw, 0.5f, 0) };
            m.uv = new[] { new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u0, v1), new Vector2(u1, v1) };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            m.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        private static Material GlyphMaterial(string name, Color color)
        {
            string path = Dir + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            SetupAtlasImport(Dir + "Tubod_Baybayin.png");
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "Tubod_Baybayin.png"));
            m.SetColor("_BaseColor", color);
            // Transparent, additive (a soft glow like the old painted runes), both sides, no depth write.
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f); m.SetFloat("_Cull", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void SetupAtlasImport(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            if (imp.alphaIsTransparency && imp.wrapMode == TextureWrapMode.Clamp && imp.mipmapEnabled) return;
            imp.textureType = TextureImporterType.Default;
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.mipmapEnabled = true;
            imp.sRGBTexture = true;
            imp.maxTextureSize = 1024;
            imp.SaveAndReimport();
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }
    }
}
