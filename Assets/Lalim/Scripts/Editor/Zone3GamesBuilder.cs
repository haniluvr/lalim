using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lalim.Challenges.Mindanao;
using Lalim.DDA;
using Lalim.Mechanics;
using Lalim.Mechanics.Quest;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Level 3, Zone 3 (City of Mati): the zone's two games, laid out in the trench basin of 04_Mindanao,
    /// and the guardian Yúmud's lines (the Level 3 rework, 2026-11-21: Yúmud keeps the still trench here;
    /// Tambanokano moved to Zone 2).
    ///   02a_QuietDive        — survey-stake sockets and pale crusts on the trench floor west of Yúmud,
    ///                          with two trickles of the returning tide across it (built by
    ///                          <see cref="Zone2GamesBuilder.BuildQuietDiveIn"/>).
    ///   02b_TidegateSteering — a sea inlet in the north, up to four stone tide-gates zig-zagging
    ///                          south, and the mouth of the still deep; one stream per segment.
    /// Blink Run is retired (its pieces go into Moon Lure); an old 02b_BlinkRun is removed.
    /// Positions are (x, z); heights come from the floor. Safe to run again.
    /// </summary>
    public static class Zone3GamesBuilder
    {
        private const string ZonePath = "[LevelFlow]/Zone3";
        private const string MatDir = "Assets/Lalim/Materials/Mindanao";
        private const string ProfileDir = "Assets/Lalim/Data/Difficulty";
        private const float SwimHeight = 3f;

        private static readonly Vector2 Inlet = V(2760, 700);
        private static readonly Vector2[] Gates = { V(2760, 600), V(2880, 560), V(2960, 460), V(2990, 360) };
        private static readonly Vector2 Hole = V(2930, 300);

        // Quiet Dive: the trench floor (about y −250) west of Yúmud at (2850, 390), clear of the tide-gate
        // streams on the east side and of the rocks. First five are the default stakes.
        private static readonly Vector2[] Sockets = { V(2800, 445), V(2760, 410), V(2790, 360), V(2830, 330), V(2750, 470), V(2820, 480), V(2700, 400) };
        private static readonly Vector2[] Crusts = { V(2780, 430), V(2815, 405), V(2770, 385), V(2810, 355), V(2735, 440), V(2790, 470), V(2725, 400), V(2840, 450) };
        private static readonly float[] CrustRadius = { 6f, 5f, 6f, 5f, 4.5f, 5f, 4f, 4.5f };
        private static readonly Vector2[][] Trickles =
        {
            new[] { V(2700, 440), V(2780, 448), V(2860, 470) },
            new[] { V(2860, 330), V(2780, 338), V(2700, 370) },
        };

        private static Vector2 V(float x, float z) => new Vector2(x, z);

        [MenuItem("Tools/Lalim/Level 3/Build Zone 3 Games")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            var report = new StringBuilder("[Zone3Games]\n");
            GameObject zoneGo = GameObject.Find(ZonePath);
            if (zoneGo == null) return "No " + ZonePath + " in the open scene (04_Mindanao).";
            var zone = zoneGo.GetComponent<ZoneQuest>();

            Material stone = Lit("M_TideGate_Stone", new Color(0.42f, 0.44f, 0.46f), 0.2f, Color.black);
            Material arrow = Lit("M_TideGate_Arrow", new Color(0.95f, 0.8f, 0.35f), 0.4f, new Color(0.9f, 0.7f, 0.2f) * 1.5f);
            Material dark = Lit("M_SiltPit_Hollow", new Color(0.03f, 0.03f, 0.04f), 0f, Color.black);
            Material junk = Lit("M_TideHole_Junk", new Color(0.3f, 0.24f, 0.18f), 0.1f, Color.black);
            Material streaks = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("46d35533f9e1943698eea79d84bf21fe"));

            foreach (string retired in new[] { "02b_BlinkRun", "02a_TidegateSteering" })
            {
                Transform old = zoneGo.transform.Find(retired);
                if (old != null) { Object.DestroyImmediate(old.gameObject); report.AppendLine("  removed " + retired); }
            }
            var quiet = Zone2GamesBuilder.BuildQuietDiveIn(zoneGo.transform, "mindanao_z3_quiet",
                "Plant the survey stakes across Yúmud's trench floor. Swim gently; don't stir the silt.",
                Sockets, Crusts, CrustRadius, Trickles, report);
            var tides = BuildTidegates(zoneGo.transform, stone, arrow, dark, junk, streaks,
                AssetDatabase.LoadAssetAtPath<MinigameDifficultyProfile>(ProfileDir + "/TidegateSteering.asset"), report);
            Zone2GamesBuilder.RewireSteps(zone, new List<QuestStep> { quiet, tides }, report);
            WriteDialogue(zoneGo, report);
            EditorSceneManager.MarkSceneDirty(zoneGo.scene);
            return report.ToString();
        }

        private static float Floor(Vector2 xz, StringBuilder report, string what)
        {
            bool prev = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            float f = float.NaN;
            foreach (RaycastHit h in Physics.RaycastAll(new Vector3(xz.x, 80f, xz.y), Vector3.down, 600f, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider.name.StartsWith("Terrain_Mindanao_Floor")) f = float.IsNaN(f) ? h.point.y : Mathf.Max(f, h.point.y);
            Physics.queriesHitBackfaces = prev;
            if (float.IsNaN(f)) { report.AppendLine($"  ! no floor at {xz}"); return -230f; }
            return f;
        }

        private static Vector3 Swim(Vector2 xz, StringBuilder r, string what) => new Vector3(xz.x, Floor(xz, r, what) + SwimHeight, xz.y);

        private static Material Lit(string name, Color colour, float smooth, Color emission)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", colour);
            m.SetFloat("_Smoothness", smooth);
            if (emission.maxColorComponent > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.name = name;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            return g;
        }

        // ───────────────────────── 02a Tidegate Steering ─────────────────────────

        private static TidegateSteeringStep BuildTidegates(Transform zone, Material stone, Material arrow, Material dark, Material junk,
                                                           Material streaks, MinigameDifficultyProfile profile, StringBuilder report)
        {
            Transform old = zone.Find("02b_TidegateSteering");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("02b_TidegateSteering");
            root.transform.SetParent(zone, false);
            var step = root.AddComponent<TidegateSteeringStep>();
            step.EditorSetup("mindanao_z3_tides", "Turn the old stone gates to let the tide into Yúmud's still deep.");

            // The sea inlet: a ring of stones the tide pours in through.
            var inlet = new GameObject("SeaInlet").transform;
            inlet.SetParent(root.transform, false);
            inlet.position = Swim(Inlet, report, "inlet");
            for (int k = 0; k < 8; k++)
            {
                float a = k / 8f * Mathf.PI * 2f;
                Prim(PrimitiveType.Sphere, "Stone_" + k, inlet, new Vector3(Mathf.Cos(a) * 5f, -SwimHeight + 0.8f, Mathf.Sin(a) * 5f), new Vector3(2.2f, 1.6f, 2f), stone);
            }

            var gates = new List<TideGate>();
            for (int i = 0; i < Gates.Length; i++)
            {
                var g = new GameObject($"TideGate_{i + 1}");
                g.transform.SetParent(root.transform, false);
                g.transform.position = Swim(Gates[i], report, g.name);
                var sphere = g.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = 3f;
                Prim(PrimitiveType.Cylinder, "Pivot", g.transform, new Vector3(0f, -SwimHeight + 0.4f, 0f), new Vector3(4.5f, 0.4f, 4.5f), stone);
                var slab = new GameObject("Slab").transform;
                slab.SetParent(g.transform, false);
                slab.localPosition = new Vector3(0f, -SwimHeight + 2.6f, 0f);
                Prim(PrimitiveType.Cube, "Stone", slab, Vector3.zero, new Vector3(0.7f, 4f, 3.2f), stone);
                GameObject shaft = Prim(PrimitiveType.Cube, "Arrow", slab, new Vector3(0f, 2.15f, 0.2f), new Vector3(0.35f, 0.25f, 2.4f), arrow);
                GameObject head = Prim(PrimitiveType.Cube, "ArrowHead", slab, new Vector3(0f, 2.15f, 1.45f), new Vector3(0.9f, 0.25f, 0.9f), arrow);
                head.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                var jam = new GameObject("Jam").transform;
                jam.SetParent(g.transform, false);
                for (int k = 0; k < 5; k++)
                    Prim(PrimitiveType.Cube, "Junk_" + k, jam, new Vector3((k - 2) * 0.7f, -SwimHeight + 1f + (k % 2) * 0.8f, 1.2f - k * 0.5f), new Vector3(1.2f, 0.4f, 0.7f), junk).transform.localRotation = Quaternion.Euler(k * 17f, k * 41f, k * 23f);
                var gate = g.AddComponent<TideGate>();
                gate.EditorSetup(slab, shaft.GetComponent<Renderer>(), jam.gameObject);
                gates.Add(gate);
            }

            // The mouth of the still deep (built as the old tide-hole): dark, half buried in wreckage.
            var hole = new GameObject("TideHole").transform;
            hole.SetParent(root.transform, false);
            hole.position = Swim(Hole, report, "hole");
            Prim(PrimitiveType.Cylinder, "Mouth", hole, new Vector3(0f, -SwimHeight + 0.1f, 0f), new Vector3(12f, 0.1f, 12f), dark);
            for (int k = 0; k < 9; k++)
            {
                float a = k / 9f * Mathf.PI * 2f + 0.3f;
                Prim(PrimitiveType.Cube, "Wreck_" + k, hole, new Vector3(Mathf.Cos(a) * 6.5f, -SwimHeight + 0.6f + (k % 3) * 0.4f, Mathf.Sin(a) * 6.5f),
                     new Vector3(2.5f + k % 2, 0.8f, 1.2f), junk).transform.localRotation = Quaternion.Euler(k * 13f, k * 47f, k * 9f);
            }
            ParticleSystem flush = BuildFlush(hole);

            // One stream per segment; the step re-routes them as the gates turn.
            var streams = new List<TideCurrent>();
            for (int s = 0; s <= Gates.Length; s++)
            {
                var go = new GameObject($"TideStream_{s}");
                go.transform.SetParent(root.transform, false);
                Vector3 a = s == 0 ? inlet.position : gates[s - 1].transform.position;
                Vector3 b = s < Gates.Length ? gates[s].transform.position : hole.position;
                for (int n = 0; n < 3; n++)
                {
                    var node = new GameObject("Node_" + n);
                    node.transform.SetParent(go.transform, false);
                    node.transform.position = Vector3.Lerp(a, b, n / 2f);
                }
                var tc = go.AddComponent<TideCurrent>();
                tc.EditorSetup(9f, 0f, 4.5f, streaks);
                var so = new SerializedObject(tc);
                so.FindProperty("_alwaysVisible").boolValue = true;   // the game's streams show without Moontide
                so.ApplyModifiedPropertiesWithoutUndo();
                streams.Add(tc);
            }

            step.EditorSetup(inlet, hole, gates, streams, flush, profile);
            report.AppendLine($"  Tidegate Steering: inlet {inlet.position:F0}, {gates.Count} gates, hole {hole.position:F0}, {streams.Count} streams");
            return step;
        }

        private static ParticleSystem BuildFlush(Transform hole)
        {
            var go = new GameObject("Flush");
            go.transform.SetParent(hole, false);
            go.transform.localPosition = new Vector3(0f, -SwimHeight + 0.5f, 0f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.5f);
            main.startColor = new Color(0.8f, 0.95f, 1f, 0.8f);
            main.maxParticles = 400;
            var emission = ps.emission;
            emission.rateOverTime = 80f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 5f;
            GameObject murk = GameObject.Find("[LevelFlow]/Zone1/Murk");
            if (murk != null) go.GetComponent<ParticleSystemRenderer>().sharedMaterial = murk.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            return ps;
        }

        // ───────────────────────── Dialogue ─────────────────────────

        private static void WriteDialogue(GameObject zone, StringBuilder report)
        {
            var router = zone.GetComponentInChildren<StatueDialogueRouter>(true);
            if (router == null) { report.AppendLine("  ! no statue router"); return; }
            router.EditorReplaceScripts(Level3DialogueScripts.Yumud,
                Level3DialogueScripts.YumudQuest(), Level3DialogueScripts.YumudClosing(),
                Level3DialogueScripts.YumudIdle(), Level3DialogueScripts.YumudBarks());
            Keep(router);
            var capsule = router.GetComponent<MeshRenderer>();
            if (capsule != null && router.transform.parent.Find("PF_Yumud") != null) { capsule.enabled = false; Keep(capsule); }
            report.AppendLine("  Yúmud's lines written to " + router.name);
        }

        private static void Keep(Object o)
        {
            EditorUtility.SetDirty(o);
            if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o);
        }
    }
}
