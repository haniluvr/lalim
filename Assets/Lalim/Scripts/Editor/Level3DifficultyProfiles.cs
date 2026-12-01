using System.IO;
using UnityEditor;
using UnityEngine;
using Lalim.DDA;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Tools ▸ Lalim ▸ Level 3 ▸ Create Difficulty Profiles makes (or tops up) the six Level 3
    /// MinigameDifficultyProfile assets in Data/Difficulty. Existing assets keep any values you
    /// tuned; only missing knobs are added.
    /// </summary>
    public static class Level3DifficultyProfiles
    {
        private const string Folder = "Assets/Lalim/Data/Difficulty";

        private struct K { public string key; public float e, n, h; public K(string k, float e, float n, float h) { key = k; this.e = e; this.n = n; this.h = h; } }

        [MenuItem("Tools/Lalim/Level 3/Create Difficulty Profiles")]
        public static void CreateAll()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
            }

            Make("OutfallTracker", 240f, 15f,
                new K(Level3DifficultyKnobs.Outfalls, 2, 3, 4),
                new K(Level3DifficultyKnobs.Forks, 2, 3, 5),
                new K(Level3DifficultyKnobs.DecoyBranches, 0, 1, 3),
                new K(Level3DifficultyKnobs.PlantSeconds, 3, 4, 5),
                new K(Level3DifficultyKnobs.OutfallPause, 6, 4, 2.5f));

            Make("SiltWake", 180f, 10f,
                new K(Level3DifficultyKnobs.Clouds, 2, 3, 4),
                new K(Level3DifficultyKnobs.CloudDrift, 0.6f, 1f, 1.5f),
                new K(Level3DifficultyKnobs.PitRadius, 6, 4.5f, 3),
                new K(Level3DifficultyKnobs.CoralHeadsInWay, 2, 4, 7),
                new K(Level3DifficultyKnobs.SiltErrorLimit, 4, 3, 2));

            Make("QuietDive", 200f, 15f,
                new K(Level3DifficultyKnobs.Stakes, 4, 5, 7),
                new K(Level3DifficultyKnobs.SiltFillRate, 0.7f, 1f, 1.4f),
                new K(Level3DifficultyKnobs.CalmPaceLimit, 0.70f, 0.55f, 0.40f),
                new K(Level3DifficultyKnobs.SpringCurrent, 0.5f, 1f, 1.6f),
                new K(Level3DifficultyKnobs.QuietErrorLimit, 4, 3, 2));

            Make("SpringUnblocker", 300f, 20f,
                new K(Level3DifficultyKnobs.BlocksPerPile, 3, 4, 6),
                new K(Level3DifficultyKnobs.HeavyShare, 0.20f, 0.40f, 0.60f),
                new K(Level3DifficultyKnobs.TunnelWidth, 7, 5, 3.5f),
                new K(Level3DifficultyKnobs.ShelteredPerPile, 0, 1, 2),
                new K(Level3DifficultyKnobs.DugongStamina, 55, 45, 40));

            Make("TidegateSteering", 180f, 12f,
                new K(Level3DifficultyKnobs.Gates, 2, 3, 4),
                new K(Level3DifficultyKnobs.TideTurnEvery, 30, 20, 12),
                new K(Level3DifficultyKnobs.TideTurnLasts, 4, 6, 8),
                new K(Level3DifficultyKnobs.JamsPerMinute, 0, 2, 4),
                new K(Level3DifficultyKnobs.StreamSpeed, 1.2f, 1f, 0.8f));

            Make("BlinkRun", 240f, 15f,
                new K(Level3DifficultyKnobs.BlinkEvery, 6, 8, 11),
                new K(Level3DifficultyKnobs.FlashSeconds, 2.2f, 1.5f, 0.9f),
                new K(Level3DifficultyKnobs.RouteMetres, 60, 90, 130),
                new K(Level3DifficultyKnobs.RockStun, 2, 3, 4),
                new K(Level3DifficultyKnobs.ClawShadowSpeed, 4, 6, 8),
                new K(Level3DifficultyKnobs.SenseLightSeconds, 3, 2, 1));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Level3] Difficulty profiles are in " + Folder);
        }

        private static void Make(string name, float expected, float firstAction, params K[] knobs)
        {
            string path = $"{Folder}/{name}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<MinigameDifficultyProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<MinigameDifficultyProfile>();
                profile.expectedSeconds = expected;
                profile.expectedFirstActionSeconds = firstAction;
                AssetDatabase.CreateAsset(profile, path);
            }
            foreach (K k in knobs) profile.EnsureKnob(k.key, k.e, k.n, k.h);
            EditorUtility.SetDirty(profile);
        }
    }
}
