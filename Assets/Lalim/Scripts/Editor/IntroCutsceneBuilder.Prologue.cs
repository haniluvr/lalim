using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lalim.Cutscene;

namespace Lalim.Editor
{
    /// <summary>
    /// The prologue (0A–0D) in the Realm of Maguayan (the user's call, 2026-11-16): the hub's own environment, copied
    /// from Maguayan.unity at build time (the city model, the temple crystals and god rays, the Heart of the Sea on its
    /// pedestal, the seabed caustics and light shafts, the marine life), stripped of gameplay, and laid on the seabed
    /// behind the boat. Its avenue points at the ship, and the hub's own water surface (32 m over its ground) lands on the
    /// cutscene's sea level, so 0D can rise from the silted avenue end straight up to the boat (one move into shot 1).
    /// It is switched on only for the prologue (activation track "Maguayan_Set").
    /// </summary>
    public static partial class IntroCutsceneBuilder
    {
        private const string MaguayanScenePath = "Assets/Lalim/Scenes/Others/Maguayan/Maguayan.unity";
        /// <summary>Where the Realm's origin (its temple doorway, ground ≈ 0, surface at +32) sits in the cutscene.</summary>
        private static readonly Vector3 MaguayanOrigin = new Vector3(0f, -32f, -185f);   // far enough back that its dunes are not under the 0D → 1 surface break
        private const string FishermenModelPath = "Assets/Lalim/Models/Cutscene/Fishermen/Fishermen.fbx";   // the user's fishermen.blend (export_fishermen_unity.py)
        private const string SquareNetModelPath = "Assets/Lalim/Models/nets/square-net.fbx";
        private const string NetMaterialPath = "Assets/Lalim/Materials/Cutscene/Sets/M_Net_Drag.mat";
        /// <summary>Where the 0C-2 hook's line enters the water (under the middle banca's rod tip), set while building.</summary>
        private static Vector3 _hookAt;

        /// <summary>A point in the Realm's own coordinates (as in Maguayan.unity: the avenue along +z from the temple at z ≈ -12 to the arrival at z ≈ 90, ground ≈ 0, surface at 32), in the cutscene.</summary>
        private static Vector3 M(float x, float y, float z) => MaguayanOrigin + new Vector3(x, y, z);

        private static readonly string[] MaguayanRoots = { "[Realm of Maguayan]", "[Temple Crystals]", "[Temple God Rays]", "[Mutya]", "[Tutorial Look]", "[MarineLife]" };

        private static Dictionary<string, GameObject> BuildMaguayanPrologue(Transform parent)
        {
            var parts = new Dictionary<string, GameObject>();
            var root = Group(parent, "Maguayan_Prologue (the Realm, copied from Maguayan.unity)");
            root.position = MaguayanOrigin;
            parts["Maguayan_Set"] = root.gameObject;

            var copies = new Dictionary<string, GameObject>();
            var hub = EditorSceneManager.OpenScene(MaguayanScenePath, OpenSceneMode.Additive);
            try
            {
                foreach (GameObject r in hub.GetRootGameObjects())
                {
                    if (System.Array.IndexOf(MaguayanRoots, r.name) < 0) continue;
                    var copy = Object.Instantiate(r);
                    copy.name = r.name;
                    copy.transform.SetParent(root, false);   // its world placement in the hub becomes local to the Realm's root
                    copies[r.name] = copy;
                }
            }
            finally { EditorSceneManager.CloseScene(hub, true); }

            // gameplay out: the offering bowls, the portal and its exploration logic; the hub's own water plane (the
            // cutscene has its sea); every script except the visual ones (fish schools, wanderers, caustics, halo)
            if (copies.TryGetValue("[Mutya]", out GameObject mutya))
                foreach (string n in new[] { "Offering_Left_Luzon", "Offering_Right_Visayas", "Offering_Doorway_Mindanao", "MaguayanPortal (vortex)", "MaguayanExploration" })
                {
                    Transform t = mutya.transform.Find(n);
                    if (t != null) Object.DestroyImmediate(t.gameObject);
                }
            // the hub's own look stays whole: its water surface seen from below, its sun with the moving caustics
            copies.TryGetValue("[Tutorial Look]", out GameObject look);
            if (look != null)
            {
                Light hubSun = look.GetComponentInChildren<Light>(true);
                if (hubSun != null) parts["Maguayan_Sun"] = hubSun.gameObject;
            }
            var keepScripts = new HashSet<string> { "MarineSchool", "WanderingMarineAnimal", "CreatureRig", "AnimatorRandomStart", "FaceCamera", "SeabedCaustics", "CausticsController", "UniversalAdditionalLightData", "UniversalAdditionalCameraData" };
            foreach (GameObject c in copies.Values)
                foreach (MonoBehaviour mb in c.GetComponentsInChildren<MonoBehaviour>(true))
                    if (mb != null && !keepScripts.Contains(mb.GetType().Name)) Object.DestroyImmediate(mb);
            foreach (GameObject c in copies.Values)
                foreach (Collider col in c.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
            if (copies.TryGetValue("[Realm of Maguayan]", out GameObject realm))
                foreach (Transform t in realm.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);

            // water all round under the surface: walls the underwater fog turns deep blue, so the sky (unfogged) never
            // shows past the dunes; they stop just under the surface
            for (int i = 0; i < 4; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward;
                var wall = Box(root, $"Water_Backdrop_{i + 1}", PrimitiveType.Quad, new Vector3(0f, -18.3f, -18f) + dir * 230f, new Vector3(600f, 100f, 1f), "Myth_WaterBackdrop");
                wall.transform.localRotation = Quaternion.LookRotation(dir, Vector3.up);
                Object.DestroyImmediate(wall.GetComponent<Collider>());
            }

            // the light shafts (the temple's and the big ones from the surface) go out in 0C-1
            var rays = Group(root, "GodRays_0A");
            if (copies.TryGetValue("[Temple God Rays]", out GameObject templeRays)) templeRays.transform.SetParent(rays, true);
            if (look != null) { Transform lr = look.transform.Find("GodRays"); if (lr != null) lr.SetParent(rays, true); }
            parts["GodRays_0A"] = rays.gameObject;

            // life: the hub's fish schools; its wanderers (turtles, stingrays, jellyfish) apart, so they leave later
            var wanderers = Group(root, "Life_Wanderers");
            if (copies.TryGetValue("[MarineLife]", out GameObject life))
            {
                var move = new List<Transform>();
                foreach (Transform t in life.transform) if (t.name.Contains("Wanderer")) move.Add(t);
                foreach (Transform t in move) t.SetParent(wanderers, true);
                life.name = "Life_Fish ([MarineLife])";
                parts["Life_Fish"] = life;
            }
            parts["Life_Wanderers"] = wanderers.gameObject;

            // merfolk swimming slow loops over the avenue and round the temple (models + animators only)
            var merfolk = Group(root, "Life_Merfolk");
            parts["Life_Merfolk"] = merfolk.gameObject;
            Swimmer(SirenaPrefabPath, merfolk, "Sirena (swimming)", M(-6f, 9f, 40f), 8f, 5f, 10f, 0f);
            Swimmer(SirenaPrefabPath, merfolk, "Sirena 2 (swimming)", M(10f, 12f, 18f), 6f, 7f, -12f, 120f);
            Swimmer(KatawPrefabFolder + "PF_Kataw_Female.prefab", merfolk, "Kataw_Female (swimming)", M(8f, 6f, 56f), 5f, 4f, -14f, 90f);
            Swimmer(KatawPrefabFolder + "PF_Kataw_Male.prefab", merfolk, "Kataw_Male (swimming)", M(-12f, 7f, 30f), 4f, 6f, 9f, 200f);
            Swimmer(KatawPrefabFolder + "PF_Kataw_ChildFemale.prefab", merfolk, "Kataw_Child (swimming)", M(4f, 4f, 68f), 3f, 3f, 18f, 40f);
            Swimmer(KatawPrefabFolder + "PF_Kataw_ChildMale.prefab", merfolk, "Kataw_ChildMale (swimming)", M(-4f, 5f, 12f), 3f, 2.5f, -20f, 300f);
            Swimmer(KatawPrefabFolder + "PF_Kataw_OldMale.prefab", merfolk, "Kataw_Elder (swimming)", M(-20f, 10f, 50f), 3f, 4f, 7f, 10f);
            Swimmer(KatawPrefabFolder + "PF_Kataw_OldFemale.prefab", merfolk, "Kataw_OldFemale (swimming)", M(18f, 11f, 62f), 4f, 3f, -8f, 170f);
            // 0B-1: one gliding past the camera along the statues
            Swimmer(KatawPrefabFolder + "PF_Kataw_Female.prefab", merfolk, "Kataw_ByStatues (swimming)", M(6f, 8f, 46f), 4f, 3f, 16f, 250f);
            Swimmer(DugongPrefabPath, merfolk, "Dugong (swimming)", M(-10f, 15f, 45f), 6f, 4f, 8f, 60f);

            // 0C-1: the pacts fray: the Heart of the Sea's glow (its light and halo) goes out as the water turns murky
            if (mutya != null)
            {
                Transform heart = mutya.transform.Find("HeartOfTheSea");
                if (heart != null)
                {
                    var glow = Group(heart, "Heart_Glow");
                    foreach (string n in new[] { "HeartLight", "Halo" }) { Transform g = heart.Find(n); if (g != null) g.SetParent(glow, true); }
                    parts["Heart_Glow"] = glow.gameObject;
                    // not switched off: it fades through 0C-1 (light and halo out, the gem itself down to a dull glint)
                    var dim = new List<CutsceneDimmer.Target>();
                    Light hl = glow.GetComponentInChildren<Light>(true);
                    if (hl != null) dim.Add(new CutsceneDimmer.Target { light = hl, dim = 0f });
                    Transform halo = glow.Find("Halo");
                    if (halo != null) dim.Add(new CutsceneDimmer.Target { renderer = halo.GetComponent<Renderer>(), floatProperty = "_Intensity", dim = 0f });
                    Transform gem = heart.Find("Model");
                    if (gem != null) dim.Add(new CutsceneDimmer.Target { renderer = gem.GetComponent<Renderer>(), emission = true, dim = 0.15f });
                    heart.gameObject.AddComponent<CutsceneDimmer>().EditorSetup(_director, 17.3f, 20.8f, dim);
                }
            }

            // 0C-2: the fishermen (the user's fishermen.blend: a banca with its fisherman, rod and ropes) on the surface
            // over the avenue; from the middle one's rod a line with a baited hook sinks into the Realm.
            var fishers = Group(root, "0C_Fishers (bancas on the surface)");
            var fisherPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FishermenModelPath);
            Vector3 rodTip = M(2f, 32f, 42f);
            (float x, float z, float yaw)[] bancas = { (-9f, 39f, 25f), (1.5f, 45f, -15f), (11f, 51f, 40f) };
            for (int i = 0; i < bancas.Length; i++)
            {
                if (fisherPrefab == null) { Debug.LogWarning($"[IntroCutsceneBuilder] Missing {FishermenModelPath}; no fishermen in 0C-2."); break; }
                var banca = (GameObject)PrefabUtility.InstantiatePrefab(fisherPrefab);
                banca.name = $"Banca_{i + 1} (fishermen.blend)";
                banca.transform.SetParent(fishers, true);
                banca.transform.position = M(bancas[i].x, 32f, bancas[i].z);
                banca.transform.rotation = Quaternion.Euler(0f, bancas[i].yaw, 0f) * banca.transform.rotation;
                // the rod's tip, measured in the .blend (root-relative x -1.855, y -1.655, z 0.939; FBX children keep
                // Blender coords with x flipped)
                if (i == 1) rodTip = banca.transform.TransformPoint(new Vector3(1.855f, -1.655f, 0.939f));
                foreach (Renderer r in banca.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            parts["Fishers_0C"] = fishers.gameObject;
            // the hook: a long line from the rod's tip with a sinker, a bent hook and bait at its end, sinking past the camera
            _hookAt = new Vector3(rodTip.x, 0f, rodTip.z);
            var hook = Group(root, "Hook_0C2 (sinking)");
            float lineUp = rodTip.y + 22f;   // long enough that its top stays at the rod while the hook is deepest
            Box(hook, "Hook_Line", PrimitiveType.Cylinder, new Vector3(0f, lineUp * 0.5f, 0f), new Vector3(0.025f, lineUp * 0.5f, 0.025f), "Rope");
            Box(hook, "Hook_Sinker", PrimitiveType.Sphere, new Vector3(0f, 0.5f, 0f), new Vector3(0.16f, 0.22f, 0.16f), "Rail");
            Box(hook, "Hook_Shank", PrimitiveType.Cylinder, new Vector3(0f, 0.16f, 0f), new Vector3(0.035f, 0.16f, 0.035f), "Rail");
            var bend = Box(hook, "Hook_Bend", PrimitiveType.Cylinder, new Vector3(0.09f, 0.03f, 0f), new Vector3(0.035f, 0.11f, 0.035f), "Rail");
            bend.transform.localRotation = Quaternion.Euler(0f, 0f, 62f);
            var barb = Box(hook, "Hook_Point", PrimitiveType.Cylinder, new Vector3(0.19f, 0.13f, 0f), new Vector3(0.03f, 0.08f, 0.03f), "Rail");
            barb.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            Box(hook, "Hook_Bait", PrimitiveType.Sphere, new Vector3(0.17f, 0.04f, 0f), new Vector3(0.12f, 0.08f, 0.08f), "Coral_Dead");
            foreach (Collider c in hook.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            hook.position = _hookAt + Vector3.up * -2f;
            hook.gameObject.AddComponent<CutsceneKeyframes>().EditorSetup(_director, false, new List<CutsceneKeyframes.Key>
            {
                new CutsceneKeyframes.Key { time = 21f, position = _hookAt + Vector3.up * -6f },
                new CutsceneKeyframes.Key { time = 24.5f, position = _hookAt + Vector3.up * (MaguayanOrigin.y + 13.5f) },
            });
            parts["Hook_0C2"] = hook.gameObject;

            // 0C-3: the project's square net, towed by its four corners over the village's houses, its belly scraping their
            // roofs and trailing behind the pull (Lalim/Net Drag + NetDrag: bent by its own motion, fogged with the water)
            var net = Group(root, "Net_Dragging (0C-3)");
            var netPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SquareNetModelPath);
            if (netPrefab != null)
            {
                var mesh = (GameObject)PrefabUtility.InstantiatePrefab(netPrefab);
                mesh.name = "SquareNet";
                mesh.transform.SetParent(net, false);
                mesh.transform.localScale *= 0.5f;                 // 16 m square → 8 m, belly 2.5 m under its corners
                mesh.transform.localPosition = Vector3.zero;       // its corners are at its origin's height
                Renderer nr = mesh.GetComponentInChildren<Renderer>();
                var netMat = AssetDatabase.LoadAssetAtPath<Material>(NetMaterialPath);
                Shader netShader = Shader.Find("Lalim/Net Drag");
                if (netMat == null && netShader != null) { Directory.CreateDirectory(SetMaterialFolder); netMat = new Material(netShader); AssetDatabase.CreateAsset(netMat, NetMaterialPath); }
                if (netMat != null && netShader != null)
                {
                    netMat.shader = netShader;
                    netMat.SetColor("_BaseColor", new Color(0.62f, 0.56f, 0.36f));   // weathered rope
                    netMat.SetColor("_DeepColor", new Color(0.36f, 0.36f, 0.22f));   // wet and silted in the belly
                    EditorUtility.SetDirty(netMat);
                    nr.sharedMaterial = netMat;
                }
                nr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                net.gameObject.AddComponent<NetDrag>().EditorSetup(nr, 2.5f);
                // tow lines from the four corners up toward the surface, raked forward
                foreach (Vector2 c in new[] { new Vector2(-3.9f, -3.9f), new Vector2(3.9f, -3.9f), new Vector2(-3.9f, 3.9f), new Vector2(3.9f, 3.9f) })
                {
                    var line = Box(net, "Tow_Line", PrimitiveType.Cylinder, new Vector3(c.x * 0.6f, 14f, c.y * 0.6f - 5f), new Vector3(0.04f, 14.6f, 0.04f), "Rope");
                    line.transform.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(-c.x * 0.4f, 28f, -c.y * 0.4f - 10f).normalized);
                    Object.DestroyImmediate(line.GetComponent<Collider>());
                }
            }
            else Debug.LogWarning($"[IntroCutsceneBuilder] Missing {SquareNetModelPath}; no net in 0C-3.");
            // dragged over the houses of the west village, outside the arches, the bridges and the temple: its corners
            // ~2 m over the roofs (House_07 at Realm (-72, 26), roof ~12.5 m; House_24 at (-79, 7), ~12 m), so the belly
            // (2.5 m) scrapes across them, toward -z as before
            net.position = M(-70f, 14.6f, 36f);
            net.gameObject.AddComponent<CutsceneKeyframes>().EditorSetup(_director, false, new List<CutsceneKeyframes.Key>
            {
                new CutsceneKeyframes.Key { time = 24.5f, position = M(-70f, 14.6f, 36f) },
                new CutsceneKeyframes.Key { time = 29f, position = M(-76f, 14.2f, 12f) },
            });
            parts["Net_Dragging"] = net.gameObject;
            return parts;
        }
    }
}
