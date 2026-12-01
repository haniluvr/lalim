using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lalim.Abilities;
using Lalim.Challenges.Mindanao;
using Lalim.DDA;
using Lalim.Mechanics;
using Lalim.Mechanics.Quest;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Level 3, Zone 1 (Laguindingan): Bulalakaw's two games, laid out round the Tubod and down its river
    /// in 04_Mindanao (the Zone 1 rework, 2026-11-22; Outfall Tracker and Silt Wake are retired).
    ///   02a_LightTheTubod — the six glyph tiles lost round the cavern (one wedged in junk, one half in the
    ///                       silt, two in bad water), the six standing stones as mirrors, a shaft of sun
    ///                       on the first stone, the wake pulse and the first geyser.
    ///   02a2_Wake         — Bulalakaw's conversation while the ground shakes (a bark on the statue).
    ///   (then 05_Closing at the mouth of Maze A, the cleanse and the gate; no report, no relic)
    ///   02b_RiverMouthRun — the river: a current found through the cavern's pillars (a grid search at swim
    ///                       height), from the Tubod to the mouth in the Laguindingan basin; geysers on the
    ///                       riverbed (the cave's own vents near the river, plus a few more), eddies to rest
    ///                       and restart at, three junk dams before the mouth, and Bulalakaw's place there.
    /// Run Tools/Lalim/Level 3/Tubod Baybayin Glyphs first (the stones' glyphs). Safe to run again.
    /// (The earlier builder of this name made the retired Outfall Tracker and Silt Wake; a copy is kept at
    /// ~/Documents/assets/legacy/Zone1GamesBuilder_OutfallSilt.cs.txt.)
    /// </summary>
    public static class Zone1GamesBuilder
    {
        private const string ZonePath = "[LevelFlow]/Zone1";
        private const string TubodPath = "[LevelFlow]/Zone1/Tubod";
        private const string MatDir = "Assets/Lalim/Materials/Mindanao";
        private const string ProfileDir = "Assets/Lalim/Data/Difficulty";
        private const string GlyphDir = "Assets/Lalim/Models/Environment/Mindanao/Tubod/";
        private const float SwimHeight = 6f;
        private const float Cell = 4f;
        private const float RiverRadius = 7f;
        private const float BaseCarry = 11f;
        private const float LapRadius = 29f, LapHeight = 14f;   // Bulalakaw's lap round the Tubod

        private static readonly Vector2 RiverStart = new Vector2(-266f, 47f);
        // The river runs to the mouth of Maze A (the gate barrier stands at x 885; the maze's first cell at 891).
        private static readonly Vector2 Mouth = new Vector2(856f, 425f);
        private static readonly Vector3 MazeInside = new Vector3(902f, -46f, 421f);

        // Where the cavern splits round its two rock islands (2026-11-26, from a top-down scan of the floor):
        // one river down the channel, three passages round the islands, one again for the last stretch.
        // The main river (Bulalakaw's) keeps the middle; the side currents take the north and south passages.
        private static readonly Vector2 Fork = new Vector2(318f, 400f);
        private static readonly Vector2 Merge = new Vector2(715f, 430f);
        private static readonly Vector2[] NorthPassage = { new Vector2(347f, 550f), new Vector2(475f, 629f), new Vector2(640f, 535f) };
        private static readonly Vector2[] SouthPassage = { new Vector2(456f, 250f), new Vector2(550f, 164f), new Vector2(655f, 242f), new Vector2(672f, 335f) };

        // Lost tiles: (angle° from +x round the Tubod, metres out). Tile index = glyph (KA SU M PA A KO).
        private static readonly Vector2[] LostAt = { new Vector2(150f, 44f), new Vector2(95f, 52f), new Vector2(40f, 38f), new Vector2(-20f, 58f), new Vector2(-75f, 42f), new Vector2(-140f, 50f) };
        private static readonly int[] HeavyOrder = { 1, 5 };       // the two biggest tiles
        private static readonly int[] ToxicOrder = { 3, 0 };
        private const int Wedged = 2, Silted = 4;

        [MenuItem("Tools/Lalim/Level 3/Build Zone 1 Games")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            var report = new StringBuilder("[Zone1Games]\n");
            GameObject zoneGo = GameObject.Find(ZonePath);
            GameObject tubod = GameObject.Find(TubodPath);
            if (zoneGo == null || tubod == null) return "No " + ZonePath + " / Tubod in the open scene (04_Mindanao).";
            var zone = zoneGo.GetComponent<ZoneQuest>();

            foreach (string retired in new[] { "02a_OutfallTracker", "02b_SiltWake", "02a_LightTheTubod", "02a2_Wake", "02b_RiverMouthRun" })
            {
                Transform old = zoneGo.transform.Find(retired);
                if (old != null) { Object.DestroyImmediate(old.gameObject); report.AppendLine("  removed " + retired); }
            }

            var mats = new Mats();
            var light = BuildTubod(zoneGo.transform, tubod.transform, mats, report);
            var river = BuildRiver(zoneGo.transform, tubod.transform, mats, light, report);

            // Between the games: Bulalakaw's conversation while the ground shakes (it sends her into the current).
            var wakeGo = new GameObject("02a2_Wake");
            wakeGo.transform.SetParent(zoneGo.transform, false);
            var wake = wakeGo.AddComponent<DialogueStep>();
            wake.EditorSetup("mindanao_z1_wake", "");
            wake.EditorSetupDialogue(DialogueStep.Kind.Bark, Level3DialogueScripts.BarkTubodWake);

            SetSteps(zoneGo.transform, zone, light, wake, river, report);
            WriteDialogue(zoneGo, report);
            EditorSceneManager.MarkSceneDirty(zoneGo.scene);
            AssetDatabase.SaveAssets();
            return report.ToString();
        }

        // ───────────────────────── Materials and profiles ─────────────────────────

        private class Mats
        {
            public Material beam = Additive("M_TubodBeam");
            public Material sense = Additive("M_TubodSense");
            public Material column = Beam("M_GeyserColumn", new Color(0.72f, 0.82f, 0.45f), radial: false);
            public Material vent = Beam("M_GeyserVent", new Color(0.72f, 0.82f, 0.45f), radial: true);
            public Material pulse = Beam("M_TubodPulse", new Color(0.7f, 0.95f, 1f), radial: true);
            public Material bubble = AssetDatabase.LoadAssetAtPath<Material>("Assets/Lalim/Materials/Environment/M_Bubbles.mat");
            public Material haze = Haze();
            public Material junk = Lit("M_TideHole_Junk", new Color(0.3f, 0.24f, 0.18f), 0.1f);
            public Material rust = Lit("M_Junk_Rust", new Color(0.42f, 0.2f, 0.1f), 0.25f);
            public Material plastic = Lit("M_Junk_Plastic", new Color(0.55f, 0.6f, 0.62f), 0.5f);
            public Material faint = AssetDatabase.LoadAssetAtPath<Material>(GlyphDir + "M_TubodGlyph_Faint.mat");
            public Material lit = AssetDatabase.LoadAssetAtPath<Material>(GlyphDir + "M_TubodGlyph.mat");
            public Mesh shaft = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Lalim/Models/Environment/Maguayan/GodRayShaft.asset");
            public Material godRay = GodRay();
            public Material fill = FillGlow();
            public Material aura = Aura();
            public AudioClip crack = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Lalim/Audio/SFX/Visayas/PadreBurgos/SFX_PadreBurgos_RockCollapse.mp3");
            public AudioClip burst = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Lalim/Audio/SFX/Tutorial/SFX_Tutorial_WakeBubbles.mp3");
            public RiverQuake quake;
        }

        /// <summary>The interact prompt's font (from the HUD's interact button), so Pull reads the same.</summary>
        private static TMPro.TMP_FontAsset PromptFont()
        {
            var button = Object.FindFirstObjectByType<Lalim.UI.InteractActionButton>(FindObjectsInactive.Include);
            if (button == null) return null;
            var label = new SerializedObject(button).FindProperty("_label");
            var text = label != null ? label.objectReferenceValue as TMPro.TMP_Text : null;
            return text != null ? text.font : null;
        }

        private static Material FillGlow()
        {
            string path = MatDir + "/M_TubodCrystalFill.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Lalim/Fill Glow");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            m.SetColor("_Color", new Color(0.55f, 0.95f, 1.25f, 1f) * 1.6f);
            m.SetFloat("_Edge", 0.08f); m.SetFloat("_Band", 1.8f); m.SetFloat("_Rim", 1.4f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>The junk dams' red aura: the fill-glow shader filled to the top, mostly rim.</summary>
        private static Material Aura()
        {
            string path = MatDir + "/M_JunkDamAura.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Lalim/Fill Glow");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            m.SetColor("_Color", new Color(1f, 0.06f, 0.03f, 1f) * 0.55f);   // faint through the middle, bright at the rim
            m.SetFloat("_Fill", 1f); m.SetFloat("_MinY", -1f); m.SetFloat("_MaxY", 200f);   // the whole shell "below the level"
            m.SetFloat("_Edge", 0.01f); m.SetFloat("_Band", 0f); m.SetFloat("_Rim", 4f); m.SetFloat("_Pulse", 1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material Additive(string name)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f); m.SetFloat("_Cull", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material Beam(string name, Color colour, bool radial)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader sh = Shader.Find("Lalim/Additive Beam");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            m.SetColor("_Color", colour);
            m.SetFloat("_Intensity", 1f);
            m.SetFloat("_Radial", radial ? 1f : 0f);
            if (radial) { m.EnableKeyword("_RADIAL_ON"); m.SetFloat("_RadialSoft", 0.6f); }
            else { m.DisableKeyword("_RADIAL_ON"); m.SetFloat("_FadeTop", 1.3f); m.SetFloat("_FadeBottom", 0.04f); m.SetFloat("_Streaks", 0.85f); m.SetFloat("_StreakSpeed", 2.6f); m.SetFloat("_Soft", 1.4f); m.SetFloat("_Edge", 0f); }
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material Haze()
        {
            GameObject murk = GameObject.Find("[LevelFlow]/Zone1/Murk");
            var r = murk != null ? murk.GetComponent<ParticleSystemRenderer>() : null;
            return r != null ? r.sharedMaterial : AssetDatabase.LoadAssetAtPath<Material>("Assets/Lalim/Materials/Environment/M_Bubbles.mat");
        }

        private static Material GodRay()
        {
            GameObject shaft = GameObject.Find("Level3_Mindanao/Lighting/[Zone1_Holes]/GodRay_Z1_1");
            var r = shaft != null ? shaft.GetComponentInChildren<Renderer>() : null;
            return r != null ? r.sharedMaterial : null;
        }

        private static Material Lit(string name, Color colour, float smooth)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", colour);
            m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static MinigameDifficultyProfile Profile(string name, float expected, float firstAction, params MinigameDifficultyProfile.Knob[] knobs)
        {
            string path = ProfileDir + "/" + name + ".asset";
            var p = AssetDatabase.LoadAssetAtPath<MinigameDifficultyProfile>(path);
            if (p == null) { p = ScriptableObject.CreateInstance<MinigameDifficultyProfile>(); AssetDatabase.CreateAsset(p, path); }
            p.expectedSeconds = expected;
            p.expectedFirstActionSeconds = firstAction;
            p.knobs = new List<MinigameDifficultyProfile.Knob>(knobs);
            EditorUtility.SetDirty(p);
            return p;
        }

        private static MinigameDifficultyProfile.Knob K(string key, float easy, float normal, float hard) => new MinigameDifficultyProfile.Knob(key, easy, normal, hard);

        // ───────────────────────── Ground ─────────────────────────

        private static float Floor(Vector2 xz)
        {
            bool prev = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            float f = float.NaN;
            foreach (RaycastHit h in Physics.RaycastAll(new Vector3(xz.x, -12f, xz.y), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore))
            {
                string n = h.collider.name;
                if (n.Contains("Barrier") || n.Contains("Ceiling")) continue;
                if (h.collider.GetComponentInParent<JunkDam>() != null) continue;   // a dam's top is not the floor
                f = float.IsNaN(f) ? h.point.y : Mathf.Max(f, h.point.y);
            }
            Physics.queriesHitBackfaces = prev;
            return float.IsNaN(f) ? -42f : f;
        }

        private static bool Solid(Vector3 p, float r)
        {
            foreach (Collider c in Physics.OverlapSphere(p, r, ~0, QueryTriggerInteraction.Ignore))
            {
                if (c.name.Contains("Barrier")) continue;
                if (c.GetComponentInParent<PlayerController>() != null) continue;
                return true;
            }
            return false;
        }

        private static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider = false)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.name = name;
            if (!keepCollider) Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            return g;
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        private static LineRenderer Line(Transform parent, string name, Material mat, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.widthMultiplier = width;
            lr.numCapVertices = 3;
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;
            return lr;
        }

        // ───────────────────────── 02a Light the Tubod ─────────────────────────

        private static LightTheTubodStep BuildTubod(Transform zone, Transform tubod, Mats m, StringBuilder report)
        {
            var root = new GameObject("02a_LightTheTubod");
            root.transform.SetParent(zone, false);
            var step = root.AddComponent<LightTheTubodStep>();
            step.EditorSetup("mindanao_z1_tubod", "The standing stones stand bare. Their marks lie lost somewhere in the murk.");
            var profile = Profile("LightTheTubod", 360f, 12f,
                K(Level3DifficultyKnobs.HeavyTiles, 0, 1, 2),
                K(Level3DifficultyKnobs.ToxicTiles, 0, 1, 2),
                K(Level3DifficultyKnobs.Notches, 6, 8, 12),
                K(Level3DifficultyKnobs.ShaftDrift, 0, 0, 0),   // clouds off: turning one stone must never move another (2026-11-26)
                K(Level3DifficultyKnobs.TubodErrorLimit, 4, 3, 2));

            Transform centreT = GameObject.Find(ZonePath + "/TubodCentre") != null ? GameObject.Find(ZonePath + "/TubodCentre").transform : tubod;
            Vector3 centre = centreT.position;

            // Tiles: pick-up colliders, and a lost spot for each round the cavern.
            var tiles = new List<TubodTile>();
            var spots = new List<Transform>();
            var toxic = new List<ToxicWaterVolume>();
            var spotRoot = new GameObject("LostSpots").transform;
            spotRoot.SetParent(root.transform, false);
            for (int g = 0; g < 6; g++)
            {
                Transform t = Find(tubod, "Tubod_Tile_" + (g + 1));
                if (t == null) { report.AppendLine("  ! no Tubod_Tile_" + (g + 1)); return step; }
                foreach (Collider c in t.GetComponents<Collider>()) Object.DestroyImmediate(c);
                var mf = t.GetComponent<MeshFilter>();
                var box = t.gameObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                if (mf != null && mf.sharedMesh != null) { box.center = mf.sharedMesh.bounds.center; box.size = mf.sharedMesh.bounds.size * 1.3f; }
                var tile = t.GetComponent<TubodTile>() ?? t.gameObject.AddComponent<TubodTile>();
                tile.EditorSetup(g, 0.35f);
                tiles.Add(tile);

                // Its lost spot: on the floor, clear of rock, lying flat-ish.
                Vector2 at = LostAt[g];
                Vector3 p = Vector3.zero;
                for (int tries = 0; tries < 12; tries++)
                {
                    float a = (at.x + tries * 11f) * Mathf.Deg2Rad, r = at.y + (tries % 3) * 4f;
                    Vector2 xz = new Vector2(centre.x + Mathf.Cos(a) * r, centre.z + Mathf.Sin(a) * r);
                    p = new Vector3(xz.x, Floor(xz) + 0.5f, xz.y);
                    if (!Solid(p + Vector3.up * 1.5f, 1.4f)) break;
                }
                if (g == Silted) p.y -= 0.35f;                     // half in the silt
                var spot = new GameObject("LostSpot_" + (g + 1)).transform;
                spot.SetParent(spotRoot, false);
                spot.position = p;
                spot.rotation = Quaternion.Euler(78f, g * 57f, (g % 2 == 0 ? 12f : -9f));   // lying on its face-ish
                spots.Add(spot);

                if (g == Wedged)
                {
                    // Wedged in a heap of junk.
                    for (int k = 0; k < 7; k++)
                    {
                        float a = k / 7f * Mathf.PI * 2f;
                        Prim(k % 3 == 0 ? PrimitiveType.Cylinder : PrimitiveType.Cube, "Junk_" + k, spot,
                             Vector3.zero, Vector3.one, k % 2 == 0 ? m.rust : m.junk).transform.SetPositionAndRotation(
                             p + new Vector3(Mathf.Cos(a) * 1.6f, 0.2f + (k % 2) * 0.5f, Mathf.Sin(a) * 1.6f), Quaternion.Euler(k * 31f, k * 53f, k * 17f));
                    }
                    foreach (Transform j in spot) j.localScale = new Vector3(1.4f, 0.5f, 0.8f);
                }

                // Bad water round some (DDA turns them on).
                var tox = new GameObject("BadWater_" + (g + 1));
                tox.transform.SetParent(spot, false);
                tox.transform.position = p + Vector3.up * 1.5f;
                var sphere = tox.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = 6f;
                var vol = tox.AddComponent<ToxicWaterVolume>();
                var cloud = new GameObject("Haze");
                cloud.transform.SetParent(tox.transform, false);
                var ps = cloud.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main; main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6f); main.startSpeed = 0.2f;
                main.startSize = new ParticleSystem.MinMaxCurve(3f, 5f); main.startColor = new Color(0.45f, 0.5f, 0.2f, 0.28f); main.maxParticles = 30;
                var em = ps.emission; em.rateOverTime = 6f;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 5f;
                cloud.GetComponent<ParticleSystemRenderer>().sharedMaterial = m.haze;
                tox.SetActive(false);
                toxic.Add(vol);
            }

            // Stones: a socket at the foot on the spring side, where the light leaves, a beam and a touch zone.
            var stones = new List<TubodStone>();
            for (int g = 0; g < 6; g++)
            {
                Transform s = Find(tubod, "Tubod_Stone_" + (g + 1));
                if (s == null) { report.AppendLine("  ! no Tubod_Stone_" + (g + 1)); return step; }
                foreach (string n in new[] { "Socket", "BeamOrigin", "Beam", "Touch" }) { Transform o = s.Find(n); if (o != null) Object.DestroyImmediate(o.gameObject); }
                Transform glyph = null;
                foreach (Transform c in s) if (c.name.StartsWith("Glyph_")) glyph = c;
                Bounds b = s.GetComponent<Renderer>().bounds;
                Vector3 inward = centre - b.center; inward.y = 0f; inward.Normalize();
                Vector3 face = glyph != null ? glyph.position : b.center - inward * Mathf.Min(b.extents.x, b.extents.z);
                Vector2 footXZ = new Vector2(face.x + inward.x * 2.2f, face.z + inward.z * 2.2f);

                var socket = new GameObject("Socket").transform;
                socket.SetParent(s, true);
                socket.position = new Vector3(footXZ.x, Floor(footXZ) + 0.9f, footXZ.y);
                socket.rotation = Quaternion.LookRotation(inward) * Quaternion.Euler(-70f, 0f, 0f);
                var origin = new GameObject("BeamOrigin").transform;
                origin.SetParent(s, true);
                origin.position = face + inward * 0.5f;
                LineRenderer beam = Line(s, "Beam", m.beam, 0.7f);
                var touch = new GameObject("Touch");
                touch.transform.SetParent(s, true);
                touch.transform.position = origin.position;     // at the glyph, where the prompt shows
                var tc = touch.AddComponent<SphereCollider>();
                tc.isTrigger = true;
                tc.radius = 3f / Mathf.Max(0.0001f, touch.transform.lossyScale.x);
                var stone = s.GetComponent<TubodStone>() ?? s.gameObject.AddComponent<TubodStone>();
                stone.EditorSetup(g, socket, origin, glyph != null ? glyph.GetComponent<Renderer>() : null, m.faint, m.lit, beam);
                stones.Add(stone);
            }

            // Sunlight: a shaft down from the roof onto the first stone (KA, the west stone).
            Vector3 first = stones[0].BeamOrigin;
            var sunRoot = new GameObject("SunShaft").transform;
            sunRoot.SetParent(root.transform, false);
            float roof = -7f;
            foreach (RaycastHit h in Physics.RaycastAll(first + Vector3.up * 2f, Vector3.up, 60f, ~0, QueryTriggerInteraction.Ignore))
                if (!h.collider.name.Contains("Barrier")) roof = Mathf.Min(h.point.y, roof < -6.9f ? h.point.y : roof);
            Vector3 top = new Vector3(first.x - 4f, roof - 0.5f, first.z + 3f);
            sunRoot.position = top;
            if (m.shaft != null && m.godRay != null)
            {
                var ray = new GameObject("GodRay_Tubod");
                ray.transform.SetParent(sunRoot, false);
                Vector3 down = first - top;
                ray.transform.rotation = Quaternion.FromToRotation(Vector3.up, -down.normalized);
                ray.transform.position = first;
                ray.transform.localScale = new Vector3(1.6f, down.magnitude, 1.6f);
                ray.AddComponent<MeshFilter>().sharedMesh = m.shaft;
                var rr = ray.AddComponent<MeshRenderer>();
                rr.sharedMaterial = m.godRay;
                rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            LineRenderer sunBeam = Line(root.transform, "SunBeam", m.beam, 0.9f);

            // The wake: a pulse over the riverbed, and the first geyser just east of the spring.
            var pulse = Prim(PrimitiveType.Quad, "WakePulse", root.transform, Vector3.zero, Vector3.one, m.pulse);
            pulse.transform.position = new Vector3(centre.x, Floor(new Vector2(centre.x, centre.z)) + 0.4f, centre.z);
            pulse.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            pulse.SetActive(false);
            RiverGeyser wake = Geyser(root.transform, "Geyser_Wake", new Vector2(centre.x + 24f, centre.z - 6f), m, report);

            Transform crystal = Find(tubod, "Tubod_Crystal");

            // The crystal's glow: a slightly larger copy of its mesh that fills with light from the bottom up.
            Renderer glow = null;
            if (crystal != null)
            {
                Transform old = crystal.Find("CrystalGlow");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                Mesh cm = crystal.GetComponent<MeshFilter>().sharedMesh;
                var gGo = new GameObject("CrystalGlow");
                gGo.transform.SetParent(crystal, false);
                gGo.transform.localScale = Vector3.one * 1.04f;
                gGo.AddComponent<MeshFilter>().sharedMesh = cm;
                glow = gGo.AddComponent<MeshRenderer>();
                glow.sharedMaterial = m.fill;
                glow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                glow.receiveShadows = false;
                m.fill.SetFloat("_MinY", cm.bounds.min.y);     // (on the material: property blocks aren't saved)
                m.fill.SetFloat("_MaxY", cm.bounds.max.y);
                m.fill.SetFloat("_Fill", 0f);
                EditorUtility.SetDirty(m.fill);
                glow.enabled = false;
            }

            // Bulalakaw laps the Tubod outside its ring of stones (they stand ~20 m out, ~24 m at their edges),
            // high enough to pass over the tallest, clear of rock all the way round (checked at 29 m, 14 m up).
            Transform guide = GameObject.Find(ZonePath + "/Guardian/PF_Bulalakaw") != null ? GameObject.Find(ZonePath + "/Guardian/PF_Bulalakaw").transform : null;
            var circling = guide != null ? guide.GetComponent<GuardianCircling>() : null;
            if (circling != null)
            {
                circling.EditorSetup(centreT, LapRadius, LapHeight, guide.GetComponent<Animator>());
                // Come near it and it stops where it is; the Talk button and the talk's framing travel with it.
                Transform g = guide.parent;
                var router = g.GetComponentInChildren<StatueDialogueRouter>(true);
                circling.EditorSetupTalk(true, 16f, router, g.Find("TalkPoint"), g.Find("TalkCamera"), g.Find("TalkDugong"));
                Keep(circling);
                // The Talk button shows from about as far as it stops (the statue's own collider is small).
                if (router != null)
                {
                    Transform reach = router.transform.Find("TalkReach");
                    if (reach == null)
                    {
                        reach = new GameObject("TalkReach").transform;
                        reach.SetParent(router.transform, false);
                        reach.gameObject.layer = router.gameObject.layer;
                        var sc = reach.gameObject.AddComponent<SphereCollider>();
                        sc.isTrigger = true;
                    }
                    reach.GetComponent<SphereCollider>().radius = 12f / Mathf.Max(0.0001f, router.transform.lossyScale.x);
                    // It meets her anywhere on its lap and at the maze: shot / reverse-shot coverage picked round the pair.
                    router.EditorSetCoverage(true);
                    Keep(router);
                }
            }

            // The quake that starts at the wake and shakes on through River Mouth Run.
            var quakeGo = new GameObject("[RiverQuake]");
            quakeGo.transform.SetParent(root.transform, false);
            var quake = quakeGo.AddComponent<RiverQuake>();
            quake.EditorSetup(m.haze, m.crack);
            var mazeIn = new GameObject("QuakeEnds_InMazeA").transform;
            mazeIn.SetParent(quakeGo.transform, false);
            mazeIn.position = MazeInside;
            quake.EditorSetEnd(mazeIn, 16f);
            m.quake = quake;

            step.EditorSetup(tiles, stones, spots, toxic, new List<int>(ToxicOrder), new List<int>(HeavyOrder),
                             crystal, sunRoot, sunBeam, wake, pulse.transform, m.sense, profile, glow, quake);
            report.AppendLine($"  Light the Tubod: 6 tiles lost round {centre:F0}, 6 stones, sun from {top:F0}, wake geyser {wake.transform.position:F0}");
            return step;
        }

        private static RiverGeyser Geyser(Transform parent, string name, Vector2 xz, Mats m, StringBuilder report)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(xz.x, Floor(xz) + 0.1f, xz.y);
            var g = go.AddComponent<RiverGeyser>();
            g.EditorSetup(3f, 16f, m.column, m.vent, m.bubble, m.haze, m.shaft, null, m.burst);
            // A dark vent mouth (a low cone of rock) so the spot reads before it wakes.
            var mouth = Prim(PrimitiveType.Cylinder, "VentMouth", go.transform, new Vector3(0f, 0.15f, 0f), new Vector3(3.2f, 0.25f, 3.2f), m.junk);
            mouth.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        // ───────────────────────── 02b River Mouth Run ─────────────────────────

        private static RiverMouthRunStep BuildRiver(Transform zone, Transform tubod, Mats m, LightTheTubodStep light, StringBuilder report)
        {
            var root = new GameObject("02b_RiverMouthRun");
            root.transform.SetParent(zone, false);
            var step = root.AddComponent<RiverMouthRunStep>();
            step.EditorSetup("mindanao_z1_river", "Ride Bulalakaw's river to the mouth. Keep clear of the geysers, and break the three junk dams with Surge.");
            var profile = Profile("RiverMouthRun", 200f, 6f,
                K(Level3DifficultyKnobs.RiverSpeed, 9f, 11f, 13f),
                K(Level3DifficultyKnobs.GeysersPerStretch, 1f, 1f, 1f),
                K(Level3DifficultyKnobs.GeyserWarn, 2.2f, 1.5f, 1.1f),
                K(Level3DifficultyKnobs.GeyserErupt, 1.6f, 2f, 2.6f),
                K(Level3DifficultyKnobs.GeyserRestMin, 3f, 2f, 1.2f),
                K(Level3DifficultyKnobs.GeyserRestMax, 7f, 6f, 4f),
                K(Level3DifficultyKnobs.GeyserDamage, 10f, 15f, 22f),
                K(Level3DifficultyKnobs.DamStrength, 1, 1, 1));   // one Surge hit mid-dash collapses a dam (user, 2026-11-26)

            // The route: a grid search through the cavern at swim height, kept away from the pillars; through
            // the middle passage where the cavern splits round its islands.
            List<Vector3> path = RouteVia(report, RiverStart, SnapFree(Merge), Mouth);   // the shortest way is the middle passage
            if (path == null) { report.AppendLine("  ! no river route found"); return step; }
            path = SmoothPath(path, 2.6f, report, "river");
            var current = new GameObject("RiverCurrent");
            current.transform.SetParent(root.transform, false);
            for (int i = 0; i < path.Count; i++)
            {
                var n = new GameObject("Node_" + i);
                n.transform.SetParent(current.transform, false);
                n.transform.position = path[i];
            }
            var tc = current.AddComponent<TideCurrent>();
            Material streaks = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("46d35533f9e1943698eea79d84bf21fe"));
            tc.EditorSetup(BaseCarry, 0f, RiverRadius, streaks);
            var so = new SerializedObject(tc);
            so.FindProperty("_alwaysVisible").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Distances along the polyline (close enough to the smoothed curve for placing things).
            var dist = new List<float> { 0f };
            for (int i = 1; i < path.Count; i++) dist.Add(dist[i - 1] + Vector3.Distance(path[i - 1], path[i]));
            float length = dist[dist.Count - 1];
            System.Func<float, Vector3> at = s =>
            {
                s = Mathf.Clamp(s, 0f, length);
                for (int i = 1; i < path.Count; i++) if (dist[i] >= s) return Vector3.Lerp(path[i - 1], path[i], Mathf.InverseLerp(dist[i - 1], dist[i], s));
                return path[path.Count - 1];
            };
            System.Func<float, Vector3> tangentAt = s => { Vector3 d = at(s + 2f) - at(s - 2f); d.y = 0f; return d.normalized; };
            System.Func<Vector3, float> along = p =>
            {
                float best = float.MaxValue, a = 0f;
                for (int i = 0; i < path.Count - 1; i++)
                {
                    Vector3 ab = path[i + 1] - path[i];
                    float t = Mathf.Clamp01(Vector3.Dot(p - path[i], ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                    float d = (p - (path[i] + ab * t)).sqrMagnitude;
                    if (d < best) { best = d; a = dist[i] + ab.magnitude * t; }
                }
                return a;
            };

            // Dams: the last stretch before the mouth is a wide hall, so each wall goes where it is narrowest
            // (after the branches have merged), at least 24 m apart.
            float mergeAlong = AlongXZ(path, dist, Merge);
            // The last 45 m stay clear: Bulalakaw waits there, by the maze, for the closing talk.
            float[] damAt = NarrowestSpots(at, tangentAt, mergeAlong + 15f, length - 45f, 3, 24f);
            var dams = new List<JunkDam>();
            for (int i = 0; i < damAt.Length; i++) dams.Add(Dam(root.transform, "JunkDam_" + (i + 1), at(damAt[i]), tangentAt(damAt[i]), m, i, report));

            // Eddies: calm water beside the river (the start, two along it, one before the dams).
            float[] eddyAt = { 0f, length * 0.33f, length * 0.62f, length - 150f };
            var eddies = new List<Transform>();
            for (int i = 0; i < eddyAt.Length; i++)
            {
                Vector3 c = at(eddyAt[i]);
                Vector3 side = Vector3.Cross(Vector3.up, tangentAt(eddyAt[i]));
                Vector3 p = c;
                foreach (float off in new[] { RiverRadius + 3f, -(RiverRadius + 3f), RiverRadius * 0.5f, 0f })
                {
                    Vector3 q = c + side * off;
                    if (!Solid(q, 2f)) { p = q; break; }
                }
                var e = new GameObject("Eddy_" + i).transform;
                e.SetParent(root.transform, false);
                e.position = p;
                e.rotation = Quaternion.LookRotation(tangentAt(eddyAt[i]));
                eddies.Add(e);
            }

            // Geysers: the cave's own vents near the river, then more where a stretch has none.
            var geysers = new List<RiverGeyser>();
            if (light != null)
            {
                var so2 = new SerializedObject(light);
                var wake = so2.FindProperty("_wakeGeyser").objectReferenceValue as RiverGeyser;
                if (wake != null) geysers.Add(wake);
            }
            var placed = new List<float>();
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("REF_Geyser")) continue;
                float a = along(t.position);
                if (a < 25f || a > length - 140f) continue;
                Vector3 c = at(a); c.y = t.position.y;
                if ((t.position - c).magnitude > RiverRadius + 1f) continue;
                if (placed.Exists(x => Mathf.Abs(x - a) < 14f)) continue;
                placed.Add(a);
                geysers.Add(Geyser(root.transform, "Geyser_" + t.name.Replace("REF_Geyser_", ""), new Vector2(t.position.x, t.position.z), m, report));
            }
            int extra = 0;
            for (float s = 40f; s < length - 145f; s += 32f)
            {
                if (placed.Exists(x => Mathf.Abs(x - s) < 16f)) continue;
                Vector3 c = at(s) + Vector3.Cross(Vector3.up, tangentAt(s)) * ((extra % 2 == 0) ? 2.5f : -2.5f);
                placed.Add(s);
                geysers.Add(Geyser(root.transform, "Geyser_River_" + (++extra), new Vector2(c.x, c.z), m, report));
            }
            geysers.Sort((x, y) => along(x.transform.position).CompareTo(along(y.transform.position)));

            // Bulalakaw's place at the mouth: facing back up the river, toward where she arrives.
            Vector3 end = path[path.Count - 1];
            Vector3 back = -tangentAt(length - 3f);
            var mouthPose = new GameObject("MouthPose").transform;
            mouthPose.SetParent(root.transform, false);
            // In the widest water just short of the maze mouth (Bulalakaw is ~16 m long, and the talk camera
            // needs room round it): the first spot back along the river with clear water all round.
            Vector2 mxz = new Vector2(end.x, end.z);
            float bestRoom = -1f;
            foreach (float backBy in new[] { 14f, 20f, 26f, 32f })   // past the last dam (it stops 45 m short of the end)
                foreach (float off in new[] { 0f, 8f, -8f, 14f, -14f })
                {
                    Vector3 c = at(length - backBy) + Vector3.Cross(Vector3.up, tangentAt(length - backBy)) * off;
                    Vector2 q = new Vector2(c.x, c.z);
                    float f = Floor(q);
                    float room = 0f;
                    foreach (float r in new[] { 4f, 6f, 8f, 10f })
                    {
                        if (Solid(new Vector3(q.x, f + 4f, q.y), r) || Solid(new Vector3(q.x, f + 9f, q.y), r)) break;
                        room = r;
                    }
                    if (room > bestRoom + 0.1f) { bestRoom = room; mxz = q; }
                }
            mouthPose.position = new Vector3(mxz.x, Floor(mxz), mxz.y);
            Transform guardian = GameObject.Find(ZonePath + "/Guardian") != null ? GameObject.Find(ZonePath + "/Guardian").transform : null;
            Transform guide = guardian != null ? guardian.Find("PF_Bulalakaw") : null;
            // The Guardian's own facing turns with it, so match its yaw relative to "toward the diver".
            mouthPose.rotation = guardian != null ? Quaternion.LookRotation(back) * Quaternion.Inverse(Quaternion.LookRotation(FacingOf(guardian))) * guardian.rotation : Quaternion.LookRotation(back);

            // The side currents: they leave the river where the cavern splits, take the north and south passages
            // round the islands and run back into it before the last stretch (a few metres of overlap at each end,
            // so the carry hands over without a lull).
            var branches = new List<TideCurrent>();
            var currentLines = new List<List<Vector3>> { path };
            float forkAt = AlongXZ(path, dist, Fork), mergeAt = AlongXZ(path, dist, Merge);
            foreach (var (bName, via) in new[] { ("BranchNorth", NorthPassage), ("BranchSouth", SouthPassage) })
            {
                var stops = new List<Vector2>();
                Vector3 from = at(forkAt), to = at(mergeAt);
                stops.Add(new Vector2(from.x, from.z));
                foreach (Vector2 v in via) stops.Add(SnapFree(v, 0.62f));
                stops.Add(new Vector2(to.x, to.z));
                List<Vector3> bp = RouteVia(report, 0.62f, stops.ToArray());
                if (bp == null) { report.AppendLine("  ! no route for " + bName); continue; }
                bp.Insert(0, at(forkAt - 14f));
                bp.Add(at(mergeAt + 14f));
                bp = SmoothPath(bp, 2.6f * 0.62f, report, bName);
                currentLines.Add(bp);
                var bGo = new GameObject(bName);
                bGo.transform.SetParent(root.transform, false);
                for (int i = 0; i < bp.Count; i++)
                {
                    var n = new GameObject("Node_" + i);
                    n.transform.SetParent(bGo.transform, false);
                    n.transform.position = bp[i];
                }
                var btc = bGo.AddComponent<TideCurrent>();
                btc.EditorSetup(BaseCarry, 0f, RiverRadius * 0.7f, streaks);   // the side passages are narrower
                var bso = new SerializedObject(btc);
                bso.FindProperty("_alwaysVisible").boolValue = true;
                bso.ApplyModifiedPropertiesWithoutUndo();
                branches.Add(btc);

                // Its own geysers along the way.
                var bd = new List<float> { 0f };
                for (int i = 1; i < bp.Count; i++) bd.Add(bd[i - 1] + Vector3.Distance(bp[i - 1], bp[i]));
                float bl = bd[bd.Count - 1];
                int k = 0;
                for (float s2 = 34f; s2 < bl - 30f; s2 += 36f)
                {
                    Vector3 c = Polyline(bp, bd, s2);
                    Vector3 t2 = Polyline(bp, bd, s2 + 2f) - Polyline(bp, bd, s2 - 2f); t2.y = 0f;
                    c += Vector3.Cross(Vector3.up, t2.normalized) * ((k % 2 == 0) ? 2.5f : -2.5f);
                    geysers.Add(Geyser(root.transform, "Geyser_" + bName + "_" + (++k), new Vector2(c.x, c.z), m, report));
                }
                report.AppendLine($"  {bName}: {bp.Count} nodes, {bl:F0} m, {k} geysers");
            }

            int cave = ScatterCaveGeysers(root.transform, geysers, currentLines, dams, tubod.position, mouthPose.position, m, report);
            report.AppendLine($"  cave floor: {cave} more geysers off the current");

            step.EditorSetup(tc, geysers, dams, eddies, guide, guide != null ? guide.GetComponent<GuardianCircling>() : null,
                             guide != null ? guide.GetComponent<Animator>() : null, guardian, mouthPose, profile, BaseCarry, m.quake,
                             AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Lalim/Sprites/UI/Game Mechanics/icon_interact.png"), PromptFont(), branches);
            report.AppendLine($"  River Mouth Run: {path.Count} nodes, {length:F0} m, {geysers.Count} geysers, {dams.Count} dams, {eddies.Count} eddies, mouth {mouthPose.position:F0}");
            return step;
        }

        /// <summary>
        /// Geysers across the whole cavern floor, not only along the current (user, 2026-11-26): a jittered grid over
        /// Zone 1, keeping spots with real floor, open water above, rock overhead (inside the cave), at least
        /// 3 m off any current, within 70 m of one (the swimmable cave), 20 m from other geysers, and clear of the
        /// Tubod ring, the dams and Bulalakaw's place at the maze mouth. They erupt at random like the rest.
        /// </summary>
        private static int ScatterCaveGeysers(Transform parent, List<RiverGeyser> geysers, List<List<Vector3>> lines, List<JunkDam> dams,
                                              Vector3 tubod, Vector3 mouth, Mats m, StringBuilder report)
        {
            var rng = new System.Random(77);
            // Every good spot first, then picked in a shuffled order, so the cap spreads them over the whole zone.
            var spots = new List<Vector2>();
            for (float x = -370f; x <= 880f; x += 24f)
                for (float z = -20f; z <= 950f; z += 24f)
                {
                    Vector2 q = new Vector2(x + (float)(rng.NextDouble() - 0.5) * 14f, z + (float)(rng.NextDouble() - 0.5) * 14f);
                    if (!HasFloor(q, out float fy)) continue;
                    Vector3 p = new Vector3(q.x, fy, q.y);
                    if (Solid(p + Vector3.up * 3f, 2.5f) || Solid(p + Vector3.up * 8f, 2.5f)) continue;   // in rock / no room to erupt
                    if (!Physics.Raycast(p + Vector3.up * 3f, Vector3.up, 90f, ~0, QueryTriggerInteraction.Ignore)) continue;   // outside the cave
                    float off = float.MaxValue;
                    foreach (var line in lines) off = Mathf.Min(off, FlatDistance(line, p));
                    if (off < RiverRadius + 3f || off > 70f) continue;   // off the current, but in the swimmable cave
                    if (new Vector2(p.x - tubod.x, p.z - tubod.z).magnitude < 38f) continue;   // the Tubod ring stays clear
                    if (new Vector2(p.x - mouth.x, p.z - mouth.z).magnitude < 25f) continue;   // Bulalakaw's place at the maze
                    if (dams.Exists(d => d != null && Vector3.Distance(d.transform.position, p) < d.WallSize.x * 0.5f + 6f && Mathf.Abs(Vector3.Dot(p - d.transform.position, d.transform.forward)) < 10f)) continue;
                    spots.Add(q);
                }
            for (int i = spots.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = spots[i]; spots[i] = spots[j]; spots[j] = t; }
            int made = 0;
            foreach (Vector2 q in spots)
            {
                if (made >= 45) break;
                Vector3 p = new Vector3(q.x, 0f, q.y);
                if (geysers.Exists(g => g != null && new Vector2(g.transform.position.x - p.x, g.transform.position.z - p.z).sqrMagnitude < 20f * 20f)) continue;
                geysers.Add(Geyser(parent, "Geyser_Cave_" + (++made), q, m, report));
            }
            report.AppendLine($"  cave floor: {spots.Count} good spots");
            return made;
        }

        private static bool HasFloor(Vector2 xz, out float y)
        {
            y = 0f;
            bool prev = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            bool any = false;
            foreach (RaycastHit h in Physics.RaycastAll(new Vector3(xz.x, -12f, xz.y), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore))
            {
                string n = h.collider.name;
                if (n.Contains("Barrier") || n.Contains("Ceiling") || h.collider.GetComponentInParent<JunkDam>() != null) continue;
                if (!any || h.point.y > y) { y = h.point.y; any = true; }
            }
            Physics.queriesHitBackfaces = prev;
            return any;
        }

        private static float FlatDistance(List<Vector3> line, Vector3 p)
        {
            float best = float.MaxValue;
            Vector2 q = new Vector2(p.x, p.z);
            for (int i = 0; i < line.Count - 1; i++)
            {
                Vector2 a = new Vector2(line[i].x, line[i].z), b = new Vector2(line[i + 1].x, line[i + 1].z);
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                best = Mathf.Min(best, Vector2.Distance(q, a + ab * t));
            }
            return best;
        }

        // Which way the Guardian "faces the diver": from it toward its talk point.
        private static Vector3 FacingOf(Transform guardian)
        {
            Transform talk = guardian.Find("TalkPoint");
            Vector3 d = talk != null ? talk.position - guardian.position : guardian.forward;
            d.y = 0f;
            return d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward;
        }

        /// <summary>
        /// A junk dam: a wall that fills the channel from floor to ceiling and wall to wall (user, 2026-11-26). The
        /// channel's cross-section is found by rays across the river and up to the ceiling; the wall is a packed
        /// grid of crates, drums and planks over it, skipping cells inside rock, with a solid box behind it so
        /// nothing slips past. Its pivot is the wall's middle; a Surge strike opens a hole there and it collapses.
        /// </summary>
        private static JunkDam Dam(Transform parent, string name, Vector3 centre, Vector3 tangent, Mats m, int seed, StringBuilder report = null)
        {
            Vector3 fwd = tangent; fwd.y = 0f; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            float floor;

            // The cross-section: floor and ceiling, and the walls left and right (capped: the hall is wide).
            CrossSection(centre, fwd, out float leftX, out float rightX, out float floorY, out float ceilY);
            floor = floorY;
            leftX -= 0.8f; rightX += 0.8f;   // tuck into the rock a little
            float width = rightX - leftX, height = Mathf.Max(6f, ceilY - floorY + 0.6f);
            Vector3 middle = new Vector3(centre.x, floor + height * 0.5f - 0.3f, centre.z) + right * ((leftX + rightX) * 0.5f);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = middle;
            go.transform.rotation = Quaternion.LookRotation(fwd);
            const float depth = 2.6f;

            var rng = new System.Random(1234 + seed);
            Material[] mats = { m.junk, m.rust, m.plastic, m.junk, m.rust };
            int k = 0;
            // About 200 pieces whatever the size (a phone draws every one): bigger junk on a bigger wall.
            float cell = Mathf.Max(2.1f, Mathf.Sqrt(width * height / 200f));
            float grow = cell / 2.1f;
            for (float y = -height * 0.5f + cell * 0.5f; y < height * 0.5f; y += cell)
                for (float x = -width * 0.5f + cell * 0.5f; x < width * 0.5f; x += cell)
                {
                    Vector3 local = new Vector3(x + ((float)rng.NextDouble() - 0.5f) * 0.3f * cell, y + ((float)rng.NextDouble() - 0.5f) * 0.25f * cell, ((float)rng.NextDouble() - 0.5f) * 1.0f);
                    Vector3 world = go.transform.TransformPoint(local);
                    if (Solid(world, 0.35f * cell)) continue;   // inside rock: the wall follows the outline of the hall
                    var type = k % 5 == 0 ? PrimitiveType.Cylinder : PrimitiveType.Cube;
                    var size = new Vector3(2.2f + (float)rng.NextDouble() * 1.2f, 1.7f + (float)rng.NextDouble() * 1.1f, 1.4f + (float)rng.NextDouble() * 1.0f);
                    size = new Vector3(size.x * grow, size.y * grow, size.z * Mathf.Sqrt(grow));
                    var p = Prim(type, "Junk_" + k, go.transform, local, size, mats[k % mats.Length]);
                    p.transform.localRotation = Quaternion.Euler(((float)rng.NextDouble() - 0.5f) * 40f, ((float)rng.NextDouble() - 0.5f) * 40f, ((float)rng.NextDouble() - 0.5f) * 50f);
                    k++;
                }
            // The solid box behind the junk (added after the pieces, so it doesn't count as rock above).
            var box = go.AddComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = new Vector3(width, height, depth);
            var siltGo = new GameObject("Silt");
            siltGo.transform.SetParent(go.transform, false);
            siltGo.transform.localPosition = Vector3.zero;
            var ps = siltGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.playOnAwake = false; main.loop = false; main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 4f); main.startSize = new ParticleSystem.MinMaxCurve(2f, 4.5f);
            main.startColor = new Color(0.36f, 0.3f, 0.22f, 0.4f); main.maxParticles = 80; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(width, height, 2f);
            siltGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = m.haze;
            var dam = go.AddComponent<JunkDam>();
            dam.EditorSetup(width * 0.5f, ps);
            dam.EditorSetWall(new Vector3(width, height, depth));
            dam.EditorSetAura(m.aura);
            report?.AppendLine($"  {name}: wall {width:F0} × {height:F0} m, {k} pieces");
            return dam;
        }

        // ───────────────────────── Steps ─────────────────────────

        /// <summary>
        /// Zone 1's order (2026-11-25): talk, Light the Tubod, the wake talk, River Mouth Run, the closing talk
        /// at Maze A (05_Closing, with the quake on), the cleanse and the gate. No report and no relic: the
        /// Talawahig Stone was removed, so 03_Report and 04_RelicGift are switched off (they belong to the
        /// zone prefab, so they stay in the scene, inactive).
        /// </summary>
        private static void SetSteps(Transform zoneT, ZoneQuest zone, QuestStep light, QuestStep wake, QuestStep river, StringBuilder report)
        {
            QuestStep Get(string n) { Transform t = zoneT.Find(n); return t != null ? t.GetComponent<QuestStep>() : null; }
            var list = new List<QuestStep> { Get("01_Talk"), light, wake, river, Get("05_Closing"), Get("06_Cleanse"), Get("07_Gate") };
            list.RemoveAll(x => x == null);
            foreach (string off in new[] { "03_Report", "04_RelicGift" })
            {
                Transform t = zoneT.Find(off);
                if (t != null && t.gameObject.activeSelf) { t.gameObject.SetActive(false); Keep(t.gameObject); }
            }
            var so = new SerializedObject(zone);
            SerializedProperty steps = so.FindProperty("_steps");
            steps.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++) steps.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            Keep(zone);
            Transform talk = zoneT.Find("01_Talk");
            int at = talk != null ? talk.GetSiblingIndex() + 1 : 0;
            foreach (QuestStep g in new[] { light, wake, river }) g.transform.SetSiblingIndex(at++);
            var names = new List<string>();
            foreach (QuestStep st in list) names.Add(st.name);
            report.AppendLine("  steps: " + string.Join(", ", names) + " (03_Report and 04_RelicGift off)");
        }

        // ───────────────────────── Dialogue ─────────────────────────

        private static void WriteDialogue(GameObject zone, StringBuilder report)
        {
            var router = zone.GetComponentInChildren<StatueDialogueRouter>(true);
            if (router == null) { report.AppendLine("  ! no statue router"); return; }
            router.EditorReplaceScripts(Level3DialogueScripts.Bulalakaw,
                Level3DialogueScripts.BulalakawQuest(), Level3DialogueScripts.BulalakawClosing(),
                Level3DialogueScripts.BulalakawIdle(), Level3DialogueScripts.BulalakawBarks());
            Keep(router);
            report.AppendLine("  Bulalakaw's lines written to " + router.name);

            // Bulalakaw (PF_Bulalakaw under the Guardian) replaces the template's capsule; its collider still takes the talk.
            var capsule = router.GetComponent<MeshRenderer>();
            if (capsule != null && router.transform.parent.Find("PF_Bulalakaw") != null) { capsule.enabled = false; Keep(capsule); }
        }

        /// <summary>The zone is a PF_Zone instance: field writes must be recorded as overrides or a reload drops them.</summary>
        private static void Keep(Object o)
        {
            EditorUtility.SetDirty(o);
            if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o);
        }

        // ───────────────────────── Route search ─────────────────────────

        /// <summary>A route through several stops in turn (each leg a grid search), joined end to end.</summary>
        /// <summary>
        /// One clean line for a current. The grid search leaves a path that steps left and right (cell to cell, and
        /// where its legs join), and the current's streaks followed every step, so the river read as many paths
        /// weaving about (2026-11-26). Resample it evenly, relax it toward a smooth curve many times (each node
        /// only moves where it stays <paramref name="clearance"/> clear of rock), then thin it to a node every
        /// ~12 m for the current's spline. The ends stay where they are.
        /// </summary>
        private static List<Vector3> SmoothPath(List<Vector3> path, float clearance, StringBuilder report, string label)
        {
            if (path == null || path.Count < 3) return path;
            // Even spacing (4 m).
            var pts = new List<Vector3> { path[0] };
            float carry = 0f;
            for (int i = 1; i < path.Count; i++)
            {
                Vector3 a = path[i - 1], b = path[i];
                float seg = Vector3.Distance(a, b);
                float t = 4f - carry;
                while (t <= seg) { pts.Add(Vector3.Lerp(a, b, t / seg)); t += 4f; }
                carry = seg - (t - 4f);
            }
            if ((pts[pts.Count - 1] - path[path.Count - 1]).sqrMagnitude > 0.25f) pts.Add(path[path.Count - 1]);
            float before = Wiggle(pts);
            // Relax: each pass moves every node halfway toward its neighbours' middle, if that stays clear.
            for (int pass = 0; pass < 60; pass++)
            {
                for (int i = 1; i < pts.Count - 1; i++)
                {
                    Vector3 mid = (pts[i - 1] + pts[i + 1]) * 0.5f;
                    Vector3 cand = Vector3.Lerp(pts[i], mid, 0.5f);
                    if (!Solid(cand, clearance)) pts[i] = cand;
                    else
                    {
                        Vector3 half = Vector3.Lerp(pts[i], mid, 0.2f);
                        if (!Solid(half, clearance * 0.8f)) pts[i] = half;
                    }
                }
            }
            // Thin to ~12 m (the current is a spline through its nodes).
            var thin = new List<Vector3> { pts[0] };
            float acc = 0f;
            for (int i = 1; i < pts.Count - 1; i++)
            {
                acc += Vector3.Distance(pts[i - 1], pts[i]);
                if (acc >= 12f) { thin.Add(pts[i]); acc = 0f; }
            }
            thin.Add(pts[pts.Count - 1]);
            report.AppendLine($"  {label}: smoothed, turning {before:F0}° → {Wiggle(pts):F0}° in all, {thin.Count} nodes");
            return thin;
        }

        /// <summary>
        /// The river's cross-section at <paramref name="centre"/> (facing <paramref name="fwd"/>): how far the rock is to
        /// the left and right (negative / positive metres across, each capped at 35 m), and the floor and ceiling
        /// heights (ceiling capped at 40 m up). Rays at a few heights; the widest opening wins, so the wall closes it.
        /// </summary>
        private static void CrossSection(Vector3 centre, Vector3 fwd, out float leftX, out float rightX, out float floorY, out float ceilY)
        {
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            bool prev = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            // From the river's own line (it runs at swim height), the nearest rock below and above: a ray down from
            // high up caught rock over the river (dam 1 ended up in the ceiling).
            floorY = centre.y - 3f;
            float nearDown = float.MaxValue;
            foreach (RaycastHit h in Physics.RaycastAll(centre, Vector3.down, 30f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.GetComponentInParent<JunkDam>() != null || h.collider.name.Contains("Barrier")) continue;
                if (h.distance < nearDown) { nearDown = h.distance; floorY = h.point.y; }
            }
            ceilY = floorY + 16f;
            float nearUp = float.MaxValue;
            foreach (RaycastHit h in Physics.RaycastAll(centre, Vector3.up, 40f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.GetComponentInParent<JunkDam>() != null) continue;
                if (h.distance < nearUp) { nearUp = h.distance; ceilY = Mathf.Min(h.point.y, floorY + 40f); }
            }
            leftX = -RiverRadius * 1.6f; rightX = RiverRadius * 1.6f;
            foreach (float hFrac in new[] { 0.15f, 0.5f, 0.85f })
            {
                Vector3 o = new Vector3(centre.x, Mathf.Lerp(floorY, ceilY, hFrac), centre.z);
                leftX = Mathf.Min(leftX, -Reach(o, -right, 35f));
                rightX = Mathf.Max(rightX, Reach(o, right, 35f));
            }
            Physics.queriesHitBackfaces = prev;
        }

        private static float Reach(Vector3 o, Vector3 dir, float cap)
        {
            float best = cap;
            foreach (RaycastHit h in Physics.RaycastAll(o, dir, cap, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.GetComponentInParent<JunkDam>() != null || h.collider.GetComponentInParent<PlayerController>() != null) continue;
                best = Mathf.Min(best, h.distance);
            }
            return best;
        }

        /// <summary>The <paramref name="count"/> narrowest places (widest opening smallest) between two distances along the river, at least <paramref name="spacing"/> apart, in order.</summary>
        private static float[] NarrowestSpots(System.Func<float, Vector3> at, System.Func<float, Vector3> tangentAt, float from, float to, int count, float spacing)
        {
            var samples = new List<(float s, float w)>();
            for (float s = from; s <= to; s += 3f)
            {
                CrossSection(at(s), tangentAt(s), out float l, out float r, out _, out _);
                samples.Add((s, r - l));
            }
            samples.Sort((a, b) => a.w.CompareTo(b.w));
            var chosen = new List<float>();
            foreach (var x in samples)
            {
                if (chosen.Exists(c => Mathf.Abs(c - x.s) < spacing)) continue;
                chosen.Add(x.s);
                if (chosen.Count == count) break;
            }
            // Not enough room for the spacing: fill in evenly.
            for (int i = chosen.Count; i < count; i++) chosen.Add(Mathf.Lerp(from, to, (i + 0.5f) / count));
            chosen.Sort();
            return chosen.ToArray();
        }

        /// <summary>Total turning along a path (flat, degrees): how much it weaves.</summary>
        private static float Wiggle(List<Vector3> pts)
        {
            float sum = 0f;
            for (int i = 1; i < pts.Count - 1; i++)
            {
                Vector3 a = pts[i] - pts[i - 1], b = pts[i + 1] - pts[i];
                a.y = 0f; b.y = 0f;
                if (a.sqrMagnitude > 1e-4f && b.sqrMagnitude > 1e-4f) sum += Vector3.Angle(a, b);
            }
            return sum;
        }

        private static List<Vector3> RouteVia(StringBuilder report, params Vector2[] stops) => RouteVia(report, 1f, stops);

        /// <summary>As above; <paramref name="narrow"/> below 1 searches a finer grid with less room round the path (the side passages).</summary>
        private static List<Vector3> RouteVia(StringBuilder report, float narrow, params Vector2[] stops)
        {
            var all = new List<Vector3>();
            for (int i = 0; i < stops.Length - 1; i++)
            {
                List<Vector3> leg = Route(stops[i], stops[i + 1], report, narrow);
                if (leg == null) return null;
                if (all.Count > 0) leg.RemoveAt(0);   // the stop itself is already there
                all.AddRange(leg);
            }
            return all;
        }

        /// <summary>The nearest open water (swim height clear of rock) to a hand-placed spot.</summary>
        private static Vector2 SnapFree(Vector2 p, float narrow = 1f)
        {
            for (float r = 0f; r <= 30f; r += 3f)
                for (int a = 0; a < (r == 0f ? 1 : 16); a++)
                {
                    float ang = a * Mathf.PI / 8f;
                    Vector2 q = p + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                    float f = Floor(q);
                    Vector3 w = new Vector3(q.x, f + SwimHeight * Mathf.Lerp(0.7f, 1f, narrow), q.y);
                    if (f > -60f && !Solid(w, 3.2f * narrow) && !Solid(w + Vector3.up * 3f * narrow, 2.5f * narrow)) return q;
                }
            return p;
        }

        private static float AlongXZ(List<Vector3> path, List<float> dist, Vector2 p)
        {
            float best = float.MaxValue, a = 0f;
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector2 a0 = new Vector2(path[i].x, path[i].z), ab = new Vector2(path[i + 1].x, path[i + 1].z) - a0;
                float t = Mathf.Clamp01(Vector2.Dot(p - a0, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                float d = (p - (a0 + ab * t)).sqrMagnitude;
                if (d < best) { best = d; a = Mathf.Lerp(dist[i], dist[i + 1], t); }
            }
            return a;
        }

        private static Vector3 Polyline(List<Vector3> pts, List<float> d, float s)
        {
            s = Mathf.Clamp(s, 0f, d[d.Count - 1]);
            for (int i = 1; i < pts.Count; i++) if (d[i] >= s) return Vector3.Lerp(pts[i - 1], pts[i], Mathf.InverseLerp(d[i - 1], d[i], s));
            return pts[pts.Count - 1];
        }

        private static List<Vector3> Route(Vector2 from, Vector2 to, StringBuilder report, float narrow = 1f)
        {
            float Cell = narrow < 1f ? 2f : Zone1GamesBuilder.Cell;
            float SwimHeight = Zone1GamesBuilder.SwimHeight * Mathf.Lerp(0.7f, 1f, narrow);
            float minX = Mathf.Min(from.x, to.x) - 70f, maxX = Mathf.Max(from.x, to.x) + 70f;
            float minZ = Mathf.Min(from.y, to.y) - 90f, maxZ = Mathf.Max(from.y, to.y) + 90f;
            int w = Mathf.CeilToInt((maxX - minX) / Cell), h = Mathf.CeilToInt((maxZ - minZ) / Cell);
            var floor = new float[w, h];
            var free = new bool[w, h];
            for (int x = 0; x < w; x++)
                for (int z = 0; z < h; z++)
                {
                    Vector2 xz = new Vector2(minX + (x + 0.5f) * Cell, minZ + (z + 0.5f) * Cell);
                    float f = Floor(xz);
                    floor[x, z] = f;
                    Vector3 p = new Vector3(xz.x, f + SwimHeight, xz.y);
                    free[x, z] = f > -60f && !Solid(p, 3.2f * narrow) && !Solid(p + Vector3.up * 3f * narrow, 2.5f * narrow);
                }
            // Clearance (cells to the nearest blocked one), so the river keeps to open water.
            var clear = new int[w, h];
            var q = new Queue<Vector2Int>();
            for (int x = 0; x < w; x++) for (int z = 0; z < h; z++) { clear[x, z] = free[x, z] ? int.MaxValue : 0; if (!free[x, z]) q.Enqueue(new Vector2Int(x, z)); }
            var dirs4 = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            while (q.Count > 0)
            {
                Vector2Int c = q.Dequeue();
                foreach (Vector2Int d in dirs4)
                {
                    Vector2Int n = c + d;
                    if (n.x < 0 || n.y < 0 || n.x >= w || n.y >= h) continue;
                    if (clear[n.x, n.y] <= clear[c.x, c.y] + 1) continue;
                    clear[n.x, n.y] = clear[c.x, c.y] + 1; q.Enqueue(n);
                }
            }
            Vector2Int s = new Vector2Int(Mathf.Clamp((int)((from.x - minX) / Cell), 0, w - 1), Mathf.Clamp((int)((from.y - minZ) / Cell), 0, h - 1));
            Vector2Int g = new Vector2Int(Mathf.Clamp((int)((to.x - minX) / Cell), 0, w - 1), Mathf.Clamp((int)((to.y - minZ) / Cell), 0, h - 1));
            free[s.x, s.y] = true; free[g.x, g.y] = true;

            // A* (8-way), with a cost for hugging rock.
            var cost = new float[w, h];
            var prev = new Vector2Int[w, h];
            for (int x = 0; x < w; x++) for (int z = 0; z < h; z++) cost[x, z] = float.MaxValue;
            var open = new SortedSet<(float, int, int)>();
            cost[s.x, s.y] = 0f;
            open.Add((0f, s.x, s.y));
            var dirs8 = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1) };
            bool found = false;
            Vector2Int nearest = s;   // the reached cell nearest the goal (a goal boxed in by the grid's alignment)
            float nearestD = Vector2Int.Distance(s, g);
            while (open.Count > 0)
            {
                var top = open.Min; open.Remove(top);
                var c = new Vector2Int(top.Item2, top.Item3);
                if (c == g) { found = true; break; }
                float dg = Vector2Int.Distance(c, g);
                if (dg < nearestD) { nearestD = dg; nearest = c; }
                foreach (Vector2Int d in dirs8)
                {
                    Vector2Int n = c + d;
                    if (n.x < 0 || n.y < 0 || n.x >= w || n.y >= h || !free[n.x, n.y]) continue;
                    float step = (d.x != 0 && d.y != 0) ? 1.414f : 1f;
                    float hug = Mathf.Max(0, 4 - Mathf.Min(clear[n.x, n.y], 4)) * 1.6f;
                    float nc = cost[c.x, c.y] + step + hug;
                    if (nc >= cost[n.x, n.y]) continue;
                    if (cost[n.x, n.y] < float.MaxValue) open.Remove((cost[n.x, n.y] + Vector2Int.Distance(n, g), n.x, n.y));
                    cost[n.x, n.y] = nc;
                    prev[n.x, n.y] = c;
                    open.Add((nc + Vector2Int.Distance(n, g), n.x, n.y));
                }
            }
            if (!found)
            {
                if (nearestD > 4f) return null;
                g = nearest;   // within a few cells: end there (the goal point is added after)
            }
            var cells = new List<Vector2Int>();
            for (Vector2Int c = g; c != s; c = prev[c.x, c.y]) cells.Add(c);
            cells.Add(s);
            cells.Reverse();

            // Every few cells a node, then drop nodes the river can skip without touching rock.
            var raw = new List<Vector3>();
            for (int i = 0; i < cells.Count; i += 3)
            {
                Vector2Int c = cells[i];
                raw.Add(new Vector3(minX + (c.x + 0.5f) * Cell, floor[c.x, c.y] + SwimHeight, minZ + (c.y + 0.5f) * Cell));
            }
            Vector2Int last = cells[cells.Count - 1];
            raw.Add(new Vector3(minX + (last.x + 0.5f) * Cell, floor[last.x, last.y] + SwimHeight, minZ + (last.y + 0.5f) * Cell));
            if (!found) raw.Add(new Vector3(to.x, Floor(to) + SwimHeight, to.y));
            var nodes = new List<Vector3> { raw[0] };
            int k0 = 0;
            while (k0 < raw.Count - 1)
            {
                int best = k0 + 1;
                for (int j = raw.Count - 1; j > k0 + 1; j--)
                {
                    Vector3 a = raw[k0], b = raw[j];
                    if (Vector3.Distance(a, b) > 32f) continue;
                    if (!Physics.SphereCast(a, 2.6f * narrow, (b - a).normalized, out _, Vector3.Distance(a, b), ~0, QueryTriggerInteraction.Ignore)) { best = j; break; }
                }
                nodes.Add(raw[best]);
                k0 = best;
            }
            // Smooth the heights a little (no sudden dips over a hollow).
            for (int pass = 0; pass < 2; pass++)
                for (int i = 1; i < nodes.Count - 1; i++)
                    nodes[i] = new Vector3(nodes[i].x, (nodes[i - 1].y + nodes[i].y * 2f + nodes[i + 1].y) / 4f, nodes[i].z);
            report.AppendLine($"  route grid {w}x{h}, {cells.Count} cells, {nodes.Count} nodes");
            return nodes;
        }
    }
}
