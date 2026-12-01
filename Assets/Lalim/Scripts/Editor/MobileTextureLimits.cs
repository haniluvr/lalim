#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Lalim.Editor
{
    /// <summary>
    /// Phone texture budgets. Sets Android and iOS overrides (ASTC, a max size per kind of texture)
    /// on every texture the build uses, so desktop keeps full quality while phones get textures
    /// sized for what they actually show: icons drawn at ~100 px don't need 2048, props don't need
    /// 2048 colour + normal + metallic maps. Run again after adding textures; it only changes
    /// textures whose phone settings differ from the rule.
    /// </summary>
    public static class MobileTextureLimits
    {
        private static readonly string[] Platforms = { "Android", "iPhone" };

        [MenuItem("Tools/Lalim/Performance/Report Phone Texture Limits", false, 200)]
        public static void Report() => Run(apply: false);

        [MenuItem("Tools/Lalim/Performance/Apply Phone Texture Limits", false, 201)]
        public static void Apply() => Run(apply: true);

        /// <summary>The rule for one texture: max size on phones and the ASTC block size.</summary>
        public static (int maxSize, TextureImporterFormat format) RuleFor(string path, TextureImporter ti)
        {
            string p = path.Replace('\\', '/');
            if (ti.textureType == TextureImporterType.Sprite)
            {
                // Full-screen art and long thin bars keep their width; panels and dialogue boxes are
                // half the screen at most; everything else is an icon or button.
                if (p.Contains("/Backgrounds/") || p.Contains("/Logos/") || p.Contains("STORYBOARD") ||
                    p.Contains("Loading Bar") || p.Contains("Long Dialogue Box"))
                    return (2048, TextureImporterFormat.ASTC_5x5);
                if (p.Contains("/Dialogue Boxes/") || p.Contains("/Buttons/") || p.Contains("Modal") || p.Contains("achievement"))
                    return (1024, TextureImporterFormat.ASTC_5x5);
                return (512, TextureImporterFormat.ASTC_5x5);
            }

            bool prop = p.Contains("/Models/tools/") || p.Contains("/Models/trash/") || p.Contains("/Models/items/") ||
                        p.Contains("/Models/relics/") || p.Contains("/Models/nets/") || p.Contains("/sea creatures");
            if (prop) return (512, TextureImporterFormat.ASTC_6x6);
            if (p.Contains("/Textures/Cutscene/Sky/") || p.Contains("/Videos/")) return (2048, TextureImporterFormat.ASTC_6x6);
            // Characters, statues, environment and everything else.
            return (1024, TextureImporterFormat.ASTC_6x6);
        }

        private static void Run(bool apply)
        {
            var used = UsedTexturePaths();
            var log = new StringBuilder();
            int changed = 0, total = 0;
            try
            {
                if (apply) AssetDatabase.StartAssetEditing();
                foreach (string path in used)
                {
                    if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
                    total++;
                    var (max, fmt) = RuleFor(path, ti);
                    bool differs = false;
                    foreach (string platform in Platforms)
                    {
                        TextureImporterPlatformSettings s = ti.GetPlatformTextureSettings(platform);
                        if (s.overridden && s.maxTextureSize == max && s.format == fmt) continue;
                        differs = true;
                        if (!apply) continue;
                        s.overridden = true;
                        s.maxTextureSize = max;
                        s.format = fmt;
                        s.compressionQuality = 50;
                        ti.SetPlatformTextureSettings(s);
                    }
                    if (!differs) continue;
                    changed++;
                    log.AppendLine($"{max,5}  {fmt}  {path}");
                    if (apply) ti.SaveAndReimport();
                }
            }
            finally
            {
                if (apply) AssetDatabase.StopAssetEditing();
            }
            Debug.Log($"[MobileTextureLimits] {(apply ? "Applied" : "Would change")} {changed} of {total} textures used by the build.\n{log}");
        }

        /// <summary>Textures reachable from the enabled build scenes and Resources folders.</summary>
        public static List<string> UsedTexturePaths()
        {
            var roots = new List<string>();
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
                if (s.enabled) roots.Add(s.path);
            foreach (string guid in AssetDatabase.FindAssets("", new[] { "Assets" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (p.Contains("/Resources/") && !AssetDatabase.IsValidFolder(p)) roots.Add(p);
            }
            var result = new List<string>();
            foreach (string d in AssetDatabase.GetDependencies(roots.ToArray(), true))
                if (AssetImporter.GetAtPath(d) is TextureImporter) result.Add(d);
            result.Sort();
            return result;
        }
    }
}
#endif
