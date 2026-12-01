using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Lalim.Mechanics;
using Lalim.Mechanics.Quest;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Level 3 (04_Mindanao), Round 1: the look. Gives Mindanao the Realm of Maguayan's light, and
    /// gives each zone its own water:
    ///  - the sun: Maguayan's pale light with seabed caustics, which fade out with depth (full in
    ///    Laguindingan's shallows, half in Hinatuan's pool, none in the trench off Mati);
    ///  - a global volume with Mindanao's copy of Maguayan's profile (bloom, colour curves);
    ///  - PollutionDirector zones: each zone clears from silt brown to its own water (Laguindingan's
    ///    jade river mouth, Hinatuan's famous blue, Mati's indigo trench), its murk thins, and the
    ///    tunnels between keep the scene's dark teal;
    ///  - the skylight god rays as soft additive shafts (Maguayan's temple rays) instead of solid
    ///    lit columns, and Hinatuan's skylight spots brought down so they pool rather than glare;
    ///  - darker ambient, so the light comes from the sun, the shafts and the glow stones.
    /// Safe to run again. Tools ▸ Lalim ▸ Level 3 ▸ Build Look.
    /// </summary>
    public static class MindanaoLookBuilder
    {
        private const string ProfilePath = "Assets/Lalim/Scenes/Levels/03_Mindanao/Mindanao Volume Profile.asset";
        private const string MaguayanProfile = "Assets/Lalim/Scenes/Others/Maguayan/Maguayan Volume Profile.asset";
        private const string ShaftMesh = "Assets/Lalim/Models/Environment/Maguayan/GodRayShaft.asset";
        private const string RayMaterial = "Assets/Lalim/Materials/VFX/M_MindanaoGodRay.mat";

        // Each zone's clean water. Polluted water is the director's silt brown.
        private struct ZoneWater { public string path; public Color fog; public float density; public float depthFog; }
        private static readonly ZoneWater[] Waters =
        {
            // Cave darkness takes these down under rock, so they are set brighter than they read.
            new ZoneWater { path = "[LevelFlow]/Zone1", fog = new Color(0.10f, 0.56f, 0.54f), density = 0.014f, depthFog = 0.9f },    // Laguindingan: jade river mouth
            new ZoneWater { path = "[LevelFlow]/Zone2", fog = new Color(0.04f, 0.60f, 1.00f), density = 0.009f, depthFog = 0.6f },    // Hinatuan: the blue river
            new ZoneWater { path = "[LevelFlow]/Zone3", fog = new Color(0.05f, 0.18f, 0.46f), density = 0.012f, depthFog = 1.0f },    // thin enough to see gate to gate    // Mati: the deep trench
        };
        private static readonly Color TunnelFog = new Color(0.04f, 0.28f, 0.38f);
        private const float TunnelDensity = 0.018f;
        private static readonly Color SiltFog = new Color(0.30f, 0.29f, 0.16f);
        private const float SiltDensity = 0.026f;   // exp²: about 75 m of murky sight

        [MenuItem("Tools/Lalim/Level 3/Build Look")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            var report = new StringBuilder("[MindanaoLook]\n");
            if (GameObject.Find("[LevelFlow]/Zone1") == null) return "Open 04_Mindanao first.";

            Light sun = Sun(report);
            Volume(report);
            Ambient(report);
            Caves(report);
            CaveSky(report);
            DepthFog(report);
            Pollution(sun, report);
            GodRays(report);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return report.ToString();
        }

        // ───────────────────────── Sun and caustics ─────────────────────────

        private static Light Sun(StringBuilder report)
        {
            Light sun = RenderSettings.sun;
            if (sun == null) { GameObject go = GameObject.Find("Directional Light"); if (go != null) sun = go.GetComponent<Light>(); }
            if (sun == null) { report.AppendLine("  ! no sun"); return null; }
            // Maguayan's strength; a cooler white than its lilac, which suits its warm textured sand
            // but turned Mindanao's pale sand violet.
            sun.color = new Color(0.86f, 0.93f, 1f);
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;

            SeabedCaustics caustics = sun.GetComponent<SeabedCaustics>() ?? sun.gameObject.AddComponent<SeabedCaustics>();
            var so = new SerializedObject(caustics);
            so.FindProperty("_shader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath("c8484b59e48ef4c50ba0f7a7552471e8"));
            so.FindProperty("_causticsTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath("b82a0d2938e72b640901e39b5c7bed56"));
            so.FindProperty("_flowTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath("9b71ddd05f523f549ada3a03e9a65984"));
            so.FindProperty("_tileSize").floatValue = 20f;
            so.FindProperty("_base").floatValue = 0.65f;
            so.FindProperty("_gain").floatValue = 2.4f;
            so.FindProperty("_speed").floatValue = 1f;
            so.FindProperty("_flowIntensity").floatValue = 0.3f;
            so.FindProperty("_fullAboveY").floatValue = -30f;    // Laguindingan's floor sits about −25
            so.FindProperty("_goneBelowY").floatValue = -140f;   // Hinatuan's pool (−80) gets half; Mati (−240) none
            so.ApplyModifiedPropertiesWithoutUndo();
            report.AppendLine("  sun: cool white at Maguayan's 1.5, soft shadows, caustics fading out from y −30 to −140");
            return sun;
        }

        // ───────────────────────── Post-processing ─────────────────────────

        private static void Volume(StringBuilder report)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                AssetDatabase.CopyAsset(MaguayanProfile, ProfilePath);
                profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            }
            GameObject go = null;
            foreach (GameObject r in SceneManager.GetActiveScene().GetRootGameObjects()) if (r.name == "Global Volume") go = r;
            if (go == null) go = new GameObject("Global Volume");
            var v = go.GetComponent<Volume>() ?? go.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 0f;   // the underwater effects volume (priority 1) still layers on top, as in Maguayan
            v.sharedProfile = profile;
            report.AppendLine("  global volume: " + ProfilePath + " (a copy of Maguayan's bloom and colour curves)");
        }

        private static void Ambient(StringBuilder report)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.18f, 0.32f, 0.40f);
            RenderSettings.ambientEquatorColor = new Color(0.10f, 0.18f, 0.22f);
            RenderSettings.ambientGroundColor = new Color(0.05f, 0.06f, 0.07f);
            RenderSettings.ambientIntensity = 1.3f;
            RenderSettings.fogColor = TunnelFog;
            RenderSettings.fogDensity = TunnelDensity;
            report.AppendLine("  ambient: darker trilight; scene fog = the tunnels' dark teal (zones override it)");
        }

        /// <summary>Under rock the caves still darken, but not into a black murk where nothing reads.</summary>
        private static void Caves(StringBuilder report)
        {
            var cave = Object.FindAnyObjectByType<CaveDarkness>(FindObjectsInactive.Include);
            if (cave == null) return;
            var so = new SerializedObject(cave);
            so.FindProperty("_darkness").floatValue = 0.55f;
            so.FindProperty("_fogDarkening").floatValue = 0.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
            report.AppendLine("  cave darkness: 0.85 → 0.55, fog darkening 0.8 → 0.5");
        }

        /// <summary>
        /// The sky dome behind everything shows wherever the camera's far plane (fitted to the fog)
        /// cuts the cave off. The shared dome brightens toward the zenith and draws a surface window,
        /// which in a closed cave showed as dark-blue patches along the ceiling. Mindanao's own copy is
        /// flat fog colour, so a cut-off ceiling just reads as fog.
        /// </summary>
        private static void CaveSky(StringBuilder report)
        {
            var sky = Object.FindAnyObjectByType<UnderwaterSky>(FindObjectsInactive.Include);
            if (sky == null) { report.AppendLine("  ! no UnderwaterSky"); return; }
            var so = new SerializedObject(sky);
            var shared = so.FindProperty("_material").objectReferenceValue as Material;
            const string path = "Assets/Lalim/Materials/M_UnderwaterSky_Cave.mat";
            var cave = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (cave == null)
            {
                if (shared == null) { report.AppendLine("  ! the dome has no material"); return; }
                cave = new Material(shared) { name = "M_UnderwaterSky_Cave" };
                AssetDatabase.CreateAsset(cave, path);
            }
            // Zenith = horizon × boost + tint, deep = horizon × factor: 1, 1 and no tint is the fog colour all round.
            cave.SetFloat("_ZenithBoost", 1f);
            cave.SetFloat("_DeepFactor", 1f);
            cave.SetColor("_SurfaceTint", Color.black);
            cave.SetFloat("_WindowStrength", 0f);
            cave.SetFloat("_RayStrength", 0f);
            EditorUtility.SetDirty(cave);
            so.FindProperty("_material").objectReferenceValue = cave;
            so.ApplyModifiedPropertiesWithoutUndo();
            report.AppendLine("  sky dome: M_UnderwaterSky_Cave (flat fog colour: no zenith, window or rays)");
        }

        /// <summary>
        /// The depth-fog pass darkens far geometry by its depth below the surface, but not the sky dome
        /// behind it; once the far plane is fitted to the fog, a cut-off cave showed a bright gap above a
        /// darker band. Here each zone's water colour and the cave darkness already carry the depth, so
        /// the extra darkening is off (other scenes keep theirs).
        /// </summary>
        private static void DepthFog(StringBuilder report)
        {
            var fog = Object.FindAnyObjectByType<UnderwaterDepthFog>(FindObjectsInactive.Include);
            if (fog == null) return;
            var so = new SerializedObject(fog);
            so.FindProperty("_darkeningPerMetre").floatValue = 0f;
            // Far geometry fades to exactly the dome's colour, so a cut-off ceiling shows no band.
            so.FindProperty("_linearWaterColor").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            report.AppendLine("  depth fog: linear water colour on, darkening with depth off (the zone colours carry it)");
        }

        // ───────────────────────── Each zone's water ─────────────────────────

        private static void Pollution(Light sun, StringBuilder report)
        {
            var director = Object.FindAnyObjectByType<PollutionDirector>(FindObjectsInactive.Include);
            if (director == null) { report.AppendLine("  ! no PollutionDirector"); return; }
            var so = new SerializedObject(director);
            so.FindProperty("_pollutedFogColor").colorValue = SiltFog;
            so.FindProperty("_pollutedFogDensity").floatValue = SiltDensity;
            SerializedProperty lights = so.FindProperty("_lights");
            lights.arraySize = sun != null ? 1 : 0;
            if (sun != null) lights.GetArrayElementAtIndex(0).objectReferenceValue = sun;

            SerializedProperty zones = so.FindProperty("_zones");
            zones.arraySize = Waters.Length;
            for (int i = 0; i < Waters.Length; i++)
            {
                ZoneWater w = Waters[i];
                var quest = GameObject.Find(w.path).GetComponent<ZoneQuest>();
                SerializedProperty z = zones.GetArrayElementAtIndex(i);
                z.FindPropertyRelative("zoneId").stringValue = quest.ZoneId;
                Collider bounds = quest.ToxicVolume != null ? quest.ToxicVolume.GetComponent<Collider>() : null;
                z.FindPropertyRelative("bounds").objectReferenceValue = bounds;
                z.FindPropertyRelative("overrideCleanFog").boolValue = true;
                z.FindPropertyRelative("cleanFogColor").colorValue = w.fog;
                z.FindPropertyRelative("cleanFogDensity").floatValue = w.density;
                z.FindPropertyRelative("depthFogScale").floatValue = w.depthFog;

                // The zone's silt particles thin as it clears. Reef tinting is left off: a property block
                // per coral would take thousands of renderers out of the SRP batcher.
                var murk = new List<ParticleSystem>();
                Transform m = quest.transform.Find("Murk");
                if (m != null && m.GetComponent<ParticleSystem>() != null) murk.Add(m.GetComponent<ParticleSystem>());
                SerializedProperty murkProp = z.FindPropertyRelative("murk");
                murkProp.arraySize = murk.Count;
                for (int k = 0; k < murk.Count; k++) murkProp.GetArrayElementAtIndex(k).objectReferenceValue = murk[k];
                z.FindPropertyRelative("reefRenderers").arraySize = 0;

                report.AppendLine($"  {quest.ZoneId}: clean water {w.fog} density {w.density}, depth fog ×{w.depthFog}, bounds {(bounds != null ? bounds.name : "none!")}, murk {murk.Count}");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ───────────────────────── God rays ─────────────────────────

        private static void GodRays(StringBuilder report)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(RayMaterial);
            if (mat == null) { mat = new Material(Shader.Find("Lalim/Additive Beam")); AssetDatabase.CreateAsset(mat, RayMaterial); }
            mat.SetColor("_Color", new Color(0.72f, 0.9f, 1f));
            mat.SetFloat("_Intensity", 0.3f);
            mat.SetFloat("_FadeTop", 1.4f);
            mat.SetFloat("_FadeBottom", 0.12f);
            mat.SetFloat("_Streaks", 0.25f);
            mat.SetFloat("_StreakSpeed", 0.05f);
            mat.SetFloat("_Edge", 0f);
            mat.SetFloat("_Soft", 1.6f);
            EditorUtility.SetDirty(mat);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ShaftMesh);

            // The old solid columns go.
            int hidden = 0;
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (r.name.StartsWith("VFX_GodRay_Skylight") && r.gameObject.activeSelf) { r.gameObject.SetActive(false); hidden++; }

            GameObject lighting = GameObject.Find("Lighting");
            Transform root = lighting.transform.Find("[GodRays]");
            if (root != null) Object.DestroyImmediate(root.gameObject);
            root = new GameObject("[GodRays]").transform;
            root.SetParent(lighting.transform, false);

            Transform skylights = lighting.transform.Find("Skylights");
            int made = 0, tamed = 0;
            var sources = new List<Transform>();
            foreach (Transform t in skylights) sources.Add(t);
            Transform blueHole = lighting.transform.Find("LIGHT_Z3_BlueHole");   // Mati's blue hole: its solid column is gone (Round 2)
            if (blueHole != null) sources.Add(blueHole);
            int dark = 0;
            foreach (Transform t in sources)
            {
                Light l = t.GetComponent<Light>();
                if (l == null || l.type != LightType.Spot) continue;
                // The labyrinths are closed tubes now (Round 2), lit by the Pearl: their old skylights shone into nothing.
                float x = t.position.x;
                bool inMaze = (x > 890f && x < 1300f) || (x > 2085f && x < 2495f);
                t.gameObject.SetActive(!inMaze);
                if (inMaze) { dark++; continue; }
                // Hinatuan's shafts fall 75 m from the surface; at 2,700+ they burned white discs into the pool floor.
                if (l.intensity > 1000f && t.parent == skylights) { l.intensity *= 0.3f; tamed++; }

                float length = l.range;
                if (Physics.Raycast(t.position, t.forward, out RaycastHit hit, l.range * 1.5f, ~0, QueryTriggerInteraction.Ignore)) length = hit.distance + 2f;
                float radius = Mathf.Tan(l.spotAngle * 0.5f * Mathf.Deg2Rad) * length * 0.85f;

                var go = new GameObject("GodRay_" + t.name.Replace("LIGHT_Skylight_", "").Replace("LIGHT_", ""));
                go.transform.SetParent(root, false);
                go.transform.position = t.position;
                go.transform.rotation = Quaternion.FromToRotation(Vector3.up, t.forward);   // narrow end at the opening, widening downward
                go.transform.localScale = new Vector3(radius, length, radius);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.lightProbeUsage = LightProbeUsage.Off;
                made++;
            }
            report.AppendLine($"  god rays: {hidden} solid columns hidden, {made} soft shafts (M_MindanaoGodRay), {tamed} Hinatuan spots brought down to 30%, {dark} labyrinth skylights off");
        }
    }
}
