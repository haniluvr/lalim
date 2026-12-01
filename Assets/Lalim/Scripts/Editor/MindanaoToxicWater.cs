using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lalim.Abilities;
using Lalim.Mechanics.Quest;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Level 3: the polluted water that drains HP. Each zone's toxic volume (which also tells the
    /// level which zone the diver is in) is stretched over the whole zone, and the two maze tunnels
    /// get volumes of their own with the same drain (Light, the level-wide rate). A tunnel stays
    /// polluted until the zone it leads into is cleansed (A with Hinatuan, B with City of Mati), so it
    /// still drains while the diver crosses it. Safe to run again.
    /// Zone 1's drain stops early, when the Tubod is lit (LightTheTubodStep): River Mouth Run is in clean water.
    /// </summary>
    public static class MindanaoToxicWater
    {
        // x from, x to (z covers the whole map, y from above the surface to below the deepest floor)
        private static readonly (string zone, float x0, float x1)[] Zones =
        {
            ("[LevelFlow]/Zone1", -440f, 890f),   // from the west wall: the Tubod (x ≈ -290) and the start lie west of 0
            ("[LevelFlow]/Zone2", 1300f, 2085f),
            ("[LevelFlow]/Zone3", 2495f, 3200f),
        };
        private static readonly (string name, float x0, float x1, string clearsWith)[] Tunnels =
        {
            ("TunnelA_ToxicWater", 885f, 1305f, "[LevelFlow]/Zone2"),
            ("TunnelB_ToxicWater", 2080f, 2500f, "[LevelFlow]/Zone3"),
        };
        // The level's geometry runs x -384…3197, z -30…966, y -258…38 (checked 2026-11-26): a margin all round.
        private const float Top = 60f, Bottom = -320f, Z0 = -80f, Z1 = 1020f;

        [MenuItem("Tools/Lalim/Level 3/Fit Toxic Water (Zones + Tunnels)")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            var report = new StringBuilder("[MindanaoToxicWater]\n");
            GameObject level = GameObject.Find("Level3_Mindanao");
            if (level == null) return "Open 04_Mindanao first.";

            foreach (var z in Zones)
            {
                GameObject zoneGo = GameObject.Find(z.zone);
                ZoneQuest zone = zoneGo != null ? zoneGo.GetComponent<ZoneQuest>() : null;
                if (zone == null || zone.ToxicVolume == null) { report.AppendLine("  ! " + z.zone + " has no toxic volume"); continue; }
                Fit(zone.ToxicVolume.gameObject, z.x0, z.x1);
                report.AppendLine($"  {zone.DisplayName}: x {z.x0}–{z.x1}");
            }

            ToxicWaterVolume template = GameObject.Find(Zones[0].zone).GetComponent<ZoneQuest>().ToxicVolume;
            foreach (var t in Tunnels)
            {
                Transform old = level.transform.Find(t.name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                // A copy of a zone's volume, so the drain settings match exactly.
                GameObject go = Object.Instantiate(template.gameObject, level.transform);
                go.name = t.name;
                go.SetActive(true);
                foreach (Component c in go.GetComponents<Component>())
                    if (!(c is Transform) && !(c is BoxCollider) && !(c is ToxicWaterVolume)) Object.DestroyImmediate(c);
                for (int i = go.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(go.transform.GetChild(i).gameObject);
                Fit(go, t.x0, t.x1);
                go.AddComponent<ToxicClearsWithZone>().EditorSetup(GameObject.Find(t.clearsWith).GetComponent<ZoneQuest>());
                report.AppendLine($"  {t.name}: x {t.x0}–{t.x1}, clears with {t.clearsWith}");
            }
            EditorSceneManager.MarkSceneDirty(level.scene);
            return report.ToString();
        }

        private static void Fit(GameObject go, float x0, float x1)
        {
            go.transform.position = new Vector3((x0 + x1) * 0.5f, (Top + Bottom) * 0.5f, (Z0 + Z1) * 0.5f);
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            var box = go.GetComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = new Vector3(x1 - x0, Top - Bottom, Z1 - Z0);
            box.isTrigger = true;
            Keep(go.transform);
            Keep(box);
        }

        private static void Keep(Object o)
        {
            EditorUtility.SetDirty(o);
            if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o);
        }
    }
}
