using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Round 2 of the Mindanao sets: mesh colliders on the new solid pieces of the re-exported
    /// environment (the cave walls, the labyrinth tubes and their connectors, the stalactites,
    /// stalagmites and pillars, the Oracle's shrine, Mati's houses and Tambanokano's platform).
    /// Corals, crystals, mushrooms and seaweed stay swim-through dressing, as the old reef was.
    /// Tools ▸ Lalim ▸ Level 3 ▸ Set Colliders. Safe to run again.
    /// </summary>
    public static class MindanaoSetColliders
    {
        // The maze tubes (and the rocks over their joints, MazeX_GapRocks), the zone tunnels, the cave walls (outline and
        // Laguindingan's inner edges); Dress_MazeX (the foliage inside the mazes) stays swim-through.
        private static readonly string[] SolidPrefixes = { "Cave_Wall_", "MazeA_", "MazeB_", "Z2_Oracle_", "Z3_Mati_", "Z1_Tunnels_", "Z2_Tunnels_", "Z3_Tunnels_" };
        // Chunks merged by material: only their rock is solid (Laguindingan's west cavern: its walls, roof, floor and rockfall;
        // Laguindingan's rock columns; the Cave of Eternity's shell). Its corals, seaweed and crystals stay swim-through.
        private static readonly (string prefix, string[] endings)[] SolidChunks =
        {
            ("Z1_Extension_", new[] { "_MK_Mine", "_MK_Sandstone", "_MAT_Seabed_Visayas" }),
            ("Z1_Reef_", new[] { "_MK_Mine" }),
            ("Z3_Eternity_", new[] { "_MK_Mine" }),
        };
        private static readonly string[] SolidKit = { "MK_Stalactites", "MK_StalactitesW", "MK_Stalagmites1", "MK_Stalagmites2", "MK_Stalagmites3", "MK_Pillars" };
        private static readonly string[] SoftOracle = { "MK_Oracle_Ivy", "MK_Oracle_Rug", "MK_Oracle_Pottery" };

        [MenuItem("Tools/Lalim/Level 3/Set Colliders")]
        public static void Menu() => Debug.Log(Apply());

        public static string Apply()
        {
            GameObject level = GameObject.Find("Level3_Mindanao/Mindanao_Level");
            if (level == null) return "Open 04_Mindanao first.";
            int added = 0, kept = 0;
            foreach (MeshFilter mf in level.GetComponentsInChildren<MeshFilter>(true))
            {
                string n = mf.gameObject.name;
                bool solid = false;
                foreach (string p in SolidPrefixes) if (n.StartsWith(p)) solid = true;
                foreach (var (prefix, endings) in SolidChunks)
                    if (n.StartsWith(prefix)) foreach (string e in endings) if (n.EndsWith(e)) solid = true;
                if (n.StartsWith("Z1_Cave_") || n.StartsWith("Z2_Cave_") || n.StartsWith("Z3_Cave_"))
                    foreach (string k in SolidKit) if (n.EndsWith(k)) solid = true;
                foreach (string k in SoftOracle) if (n.EndsWith(k)) solid = false;
                if (!solid) continue;
                var mc = mf.GetComponent<MeshCollider>();
                if (mc != null) { kept++; continue; }
                mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mf.gameObject.isStatic = true;
                added++;
            }
            EditorSceneManager.MarkSceneDirty(level.scene);
            return $"[MindanaoSetColliders] {added} mesh colliders added, {kept} already there";
        }
    }
}
