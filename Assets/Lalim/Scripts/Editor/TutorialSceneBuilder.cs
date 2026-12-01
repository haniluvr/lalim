using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;
using Lalim.Abilities;
using Lalim.Core;
using Lalim.Mechanics;
using Lalim.Tutorial;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Wires 01_Tutorial for the tutorial (TUTORIAL_IMPLEMENTATION_PLAN §5). Safe to run again: it
    /// finds what it made before and updates it instead of adding a second one.
    ///  - [Tutorial] with TutorialDirector and its opening shot;
    ///  - the Sirena (PF_Sirena without SirenaGuide, with TutorialSirena), out in the murk to the west;
    ///  - one toxic volume over the whole map and a PollutionDirector with Luzon's polluted look;
    ///  - the player and cp_spawn floating above the seabed in the middle of the map.
    /// Open 01_Tutorial first.
    /// </summary>
    public static class TutorialSceneBuilder
    {
        private const string SirenaPrefab = "Assets/Lalim/Prefabs/Characters/PF_Sirena.prefab";
        private const string DugongPrefab = "Assets/Lalim/Prefabs/Characters/PF_Dugong.prefab";   // spawned by the Tidebond lesson
        private const string ToxicPrefab = "Assets/Lalim/Prefabs/Hazards/PF_ToxicWaterVolume.prefab";
        // Spirit Sense's lesson target: a shell, since stamina is a row of shells. Moved ahead of the player at run time.
        // Shot 22's distant whale call (INTRO_CUTSCENE_SHOT_LIST.md: reuse the Visayas one), set up like Visayas' WhaleCalls.
        // Shot 22's bubbles as the player wakes ("Bubbles from the Deep" by SoundReality, Pixabay).
        private const string WakeBubbles = "Assets/Lalim/Audio/SFX/Tutorial/SFX_Tutorial_WakeBubbles.mp3";
        private const string WhaleCall = "Assets/Lalim/Audio/SFX/Visayas/PadreBurgos/SFX_PadreBurgos_WhaleCall.mp3";
        // The water surface the pack's WaterPlane lost its mesh for (Unreal export): its material, at its height.
        private const float WaterSurfaceY = 18.7f;
        private const float CeilingBelowSurface = 1.2f;   // the player stays under the surface

        // The pack's layout is a diorama, open on most sides. A ring of its cliffs just outside the
        // playable area closes it: wide (×2) and tall enough (×2.6) to reach from the seabed past the surface.
        private static readonly string[] EdgeCliffs =
        {
            "Assets/Davis3D/LowpolyOceanPack/Prefabs/Rocks/SM_Rock_Cliff_1 Variant.prefab",
            "Assets/Davis3D/LowpolyOceanPack/Prefabs/Rocks/SM_Rock_Cliff_2 Variant.prefab",
            "Assets/Davis3D/LowpolyOceanPack/Prefabs/Rocks/SM_Rock_Cliff_3 Variant.prefab",
        };
        private static readonly Vector3 EdgeScale = new Vector3(2f, 2.6f, 2f);
        private const float PlayHalf = 60f;        // PF_MapBounds is 120 × 120 around MapCentre
        private const float EdgeOutside = 8f;      // the ring stands this far outside it
        private const float EdgeSpacing = 18f;     // narrower than the narrowest scaled cliff (≈ 43 m): they overlap
        private const int EdgeSeed = 1729;         // same ring every rebuild
        // Where a gap still shows after the ring (a seam, a corner), a big boulder closes it.
        private const string PatchRock = "Assets/Davis3D/LowpolyOceanPack/Prefabs/Rocks/SM_Rock_Large_9 Variant.prefab";
        private static readonly Vector3 PatchScale = new Vector3(3f, 3f, 3f);   // ≈ 36 × 54 × 37 m
        private const float PatchSpacing = 10f;

        // The HDRP demo's clean water (Demo_HDPR's RenderSettings): the fog the PollutionDirector clears to.
        private static readonly Color CleanFog = new Color(0.051886797f, 0.7043887f, 1f, 1f);
        // The Sirena's lost Water Sampling Kit: Spirit Sense leads to it, the inventory lesson picks it up.
        private const string HiddenModel = "Assets/Lalim/Models/tools/water sampling kit.fbx";
        public const string ZoneId = "tutorial_reef";

        // The ground's middle (its bounds centre), and how high the player floats above the seabed.
        private static readonly Vector2 MapCentre = new Vector2(-48.04f, -28.87f);
        private const float FloatHeight = 2.4f;
        // The Sirena comes in from the west, the most open side (about 30 m clear).
        private const float SirenaYaw = 270f, SirenaDistance = 26f;

        // Covers the whole map, like Luzon's zone volumes (162 × 103 × …).
        private static readonly Vector3 ToxicCentre = new Vector3(-48.04f, -6.5f, -28.87f);
        private static readonly Vector3 ToxicSize = new Vector3(126f, 103f, 126f);

        // What the reef is made of here: tinted bleached while the water is sick.
        private static readonly string[] ReefRoots = { "Plant", "Clam", "Funnel", "SM_sponge_1b8_2" };

        [MenuItem("Tools/Lalim/Tutorial/Build Tutorial Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "01_Tutorial") { Debug.LogError("[TutorialSceneBuilder] Open 01_Tutorial first."); return; }

            GameObject player = Root("Player_final_final");
            if (player == null) { Debug.LogError("[TutorialSceneBuilder] No Player_final_final in the scene."); return; }

            // Player: floating above the seabed in the middle of the map.
            Vector3 centre = OnSeabed(MapCentre, FloatHeight);
            player.transform.position = centre;

            // [Tutorial]. The opening starts in the gameplay camera (no high shot any more).
            GameObject tutorial = Root("[Tutorial]") ?? new GameObject("[Tutorial]");
            var director = Get<TutorialDirector>(tutorial);
            Transform oldShot = tutorial.transform.Find("OpeningShot");
            if (oldShot != null) Object.DestroyImmediate(oldShot.gameObject);
            Vector3 toSirena = Quaternion.Euler(0f, SirenaYaw, 0f) * Vector3.forward;

            // The Sirena.
            GameObject sirena = Root("Sirena_Tutorial");
            if (sirena == null)
            {
                sirena = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SirenaPrefab), scene);
                sirena.name = "Sirena_Tutorial";
            }
            foreach (SirenaGuide guide in sirena.GetComponentsInChildren<SirenaGuide>(true)) Object.DestroyImmediate(guide);
            var tutorialSirena = Get<TutorialSirena>(sirena);
            tutorialSirena.EditorSetup(sirena.GetComponentInChildren<Animator>(true));
            sirena.transform.position = OnSeabed(MapCentre + new Vector2(toSirena.x, toSirena.z) * SirenaDistance, FloatHeight + 0.3f);
            sirena.transform.rotation = Quaternion.LookRotation(-toSirena);
            HiddenObject hidden = BuildKitTarget(tutorial, scene);
            director.EditorSetup(tutorialSirena, hidden, AssetDatabase.LoadAssetAtPath<GameObject>(DugongPrefab),
                AssetDatabase.LoadAssetAtPath<AudioClip>(WakeBubbles));

            // One toxic volume over the whole map: a fixed level drain (plan §2.5).
            GameObject toxic = Root("ToxicWater");
            if (toxic == null)
            {
                toxic = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ToxicPrefab), scene);
                toxic.name = "ToxicWater";
            }
            toxic.transform.SetPositionAndRotation(ToxicCentre, Quaternion.identity);
            toxic.transform.localScale = Vector3.one;
            var box = toxic.GetComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = ToxicSize;
            box.isTrigger = true;
            var volume = new SerializedObject(toxic.GetComponent<ToxicWaterVolume>());
            volume.FindProperty("_severity").enumValueIndex = (int)ToxicSeverity.Light;
            volume.FindProperty("_useLevelRate").boolValue = true;
            volume.FindProperty("_slowsStaminaRegen").boolValue = false;   // level-wide pollution, like Luzon's
            volume.ApplyModifiedPropertiesWithoutUndo();

            // Luzon's polluted look over one zone (its component defaults are Luzon's values).
            GameObject pollution = Root("[Pollution]") ?? new GameObject("[Pollution]");
            var director2 = Get<PollutionDirector>(pollution);
            var pd = new SerializedObject(director2);
            SerializedProperty zones = pd.FindProperty("_zones");
            zones.arraySize = 1;
            SerializedProperty zone = zones.GetArrayElementAtIndex(0);
            zone.FindPropertyRelative("zoneId").stringValue = ZoneId;
            zone.FindPropertyRelative("bounds").objectReferenceValue = box;
            Fill(zone.FindPropertyRelative("reefRenderers"), ReefRenderers());
            Fill(zone.FindPropertyRelative("murk"), new List<Object>(toxic.GetComponentsInChildren<ParticleSystem>(true)));
            zone.FindPropertyRelative("life").arraySize = 0;
            var lights = new List<Object>();
            GameObject lighting = Root("Lighting");
            if (lighting != null) foreach (Light l in lighting.GetComponentsInChildren<Light>(true)) lights.Add(l);
            Fill(pd.FindProperty("_lights"), lights);
            pd.ApplyModifiedPropertiesWithoutUndo();

            BuildRockColliders();          // before the cave (it clears rocks by their colliders) and the checkpoints
            SolidRounded("Rocks", "Plant", "Rock", "Clam");
            BuildCave(tutorial.GetComponent<TutorialDirector>());
            BuildCheckpoints(centre);
            BuildWhaleCalls(tutorial.transform);
            BuildWaterSurface();
            BuildCaustics();
            BuildMarineLife();
            BuildEdgeRocks();
            SolidRounded("EdgeRocks");
            RenderSettings.fogColor = CleanFog;   // read by PollutionDirector as the clean water
            Camera mainCam = Root("Main Camera") != null ? Root("Main Camera").GetComponent<Camera>() : null;
            if (mainCam != null) mainCam.backgroundColor = CleanFog;   // UnderwaterSky keeps it on the fog at run time

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[TutorialSceneBuilder] Built: player at {centre}, Sirena at {sirena.transform.position}, " +
                      $"{zone.FindPropertyRelative("reefRenderers").arraySize} reef renderers, {lights.Count} lights.");
        }

        /// <summary>A plane at the pack's water height, facing down, and the map's ceiling just under it.</summary>
        private static void BuildWaterSurface()
        {
            UnderwaterSurfaceBuilder.BuildWaterSurface(MapCentre, WaterSurfaceY, 400f, CeilingBelowSurface);   // 400 m: past the fog everywhere

            // The pack's own WaterPlane has no mesh (lost in the Unreal export): leave it off.
            GameObject plant = Root("Plant");
            Transform broken = plant != null ? plant.transform.Find("WaterPlane") : null;
            if (broken != null) broken.gameObject.SetActive(false);
        }

        /// <summary>
        /// Moving caustics on the seabed (SeabedCaustics on the sun, see UnderwaterSurfaceBuilder). They fade
        /// out inside the cave's tunnel.
        /// </summary>
        private static void BuildCaustics()
        {
            Renderer shell = null;
            var cave = Object.FindFirstObjectByType<TutorialCave>(FindObjectsInactive.Include);
            if (cave != null)
                foreach (Renderer r in cave.GetComponentsInChildren<Renderer>(true))
                    if (r.name == "Z4_Cave_Shell") { shell = r; break; }
            UnderwaterSurfaceBuilder.BuildCaustics(shell);
        }

        /// <summary>
        /// The Sirena's lost kit (SpiritSense_Target): the kit model, hidden until Spirit Sense reveals it,
        /// with TutorialKitPickup and a trigger box for the interact search. The lessons place it at run time.
        /// </summary>
        private static HiddenObject BuildKitTarget(GameObject tutorial, UnityEngine.SceneManagement.Scene scene)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(HiddenModel);
            Transform target = tutorial.transform.Find("SpiritSense_Target");
            if (target != null && PrefabUtility.GetCorrespondingObjectFromSource(target.gameObject) != model)
            {
                Object.DestroyImmediate(target.gameObject);   // the old shell
                target = null;
            }
            if (target == null)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
                go.name = "SpiritSense_Target";
                go.transform.SetParent(tutorial.transform, false);
                target = go.transform;
            }
            target.position = OnSeabed(MapCentre, 0.3f);
            var hidden = Get<HiddenObject>(target.gameObject);
            Get<TutorialKitPickup>(target.gameObject);

            // A trigger box around the model, at least a metre across so it's easy to reach.
            var box = Get<BoxCollider>(target.gameObject);
            box.isTrigger = true;
            Bounds b = new Bounds(target.position, Vector3.zero);
            foreach (Renderer r in target.GetComponentsInChildren<Renderer>(true)) b.Encapsulate(r.bounds);
            Vector3 lossy = target.lossyScale;
            box.center = target.InverseTransformPoint(b.center);
            box.size = new Vector3(Mathf.Max(b.size.x, 1f) / lossy.x, Mathf.Max(b.size.y, 1f) / lossy.y, Mathf.Max(b.size.z, 1f) / lossy.z);

            var so = new SerializedObject(hidden);
            so.FindProperty("_stayRevealedPermanently").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            return hidden;
        }

        /// <summary>Cliffs all round, just outside the playable area, sunk into the seabed; rebuilt from the same seed each time.</summary>
        // The pack's rocks came with no collision (the player swam through them). Its solid pieces get a
        // MeshCollider from their own mesh, so arches stay open; seagrass, coral and other plants stay swim-through.
        private const string PackRocks = "Assets/Davis3D/LowpolyOceanPack/Meshes/Rocks/";
        private static readonly string[] PackSolids = { "SM_Whale_", "SM_Chest", "SM_Clam" };

        // ── The cave the ending leaves through (plan §2.6): the first stretch of Level 2's exit cave
        //    (Visayas_Zone4_Cave_Tunnel: its entrance arch, its shell cut short, the mouth rocks and the
        //    stalactites, crystals and coral inside), scaled down and set into the north cliff. ──
        private const float CaveYaw = 345f, CaveDistance = 43f;       // the mouth, at the foot of the north cliff (~44 m out): the tunnel lies inside it
        private const string L2Cave = "Assets/Lalim/Models/Environment/Visayas/Visayas_Zone4_Cave_Tunnel.fbx";
        private const string CaveShellAsset = "Assets/Lalim/Models/Environment/Tutorial/TutorialCaveShell.asset";
        private const float CaveScale = 0.4f;
        // Level 2's cave in its model's space: the floor at the entrance and the way in for its first stretch.
        private static readonly Vector3 L2Entrance = new Vector3(-1795f, -21f, -14f);
        private static readonly Vector3 L2Inward = new Vector3(-55f, 0f, -10f);
        private const float L2Keep = 70f;       // metres of tunnel kept past the entrance (model space)
        private const float L2Front = 22f;      // metres of mouth kept in front of it
        private const float L2HalfWidth = 30f;  // sideways from the tunnel's line
        // After scaling, the passage starts ~3 m left of that line and bends right as it goes in: centred here.
        private static readonly Vector3 TunnelShift = new Vector3(3.5f, 0f, 0f);
        // The reef's ground climbs ~4 m in the first 6 m inside the cliff and ~6 m by the far end: the tunnel
        // tilts up from its mouth to climb with it, as a cave would slope up into a cliff.
        private const float TunnelPitch = 15f;
        private const string SealModel = "Assets/Davis3D/LowpolyOceanPack/Meshes/Rocks/SM_Rock_Large_5.obj";
        private const string CaveRumble = "Assets/Lalim/Audio/SFX/Visayas/PadreBurgos/SFX_PadreBurgos_RockCollapse.mp3";
        private const string BubblesMaterial = "Assets/Lalim/Materials/Environment/M_Bubbles.mat";
        private const string CaveInteriorMaterial = "Assets/Lalim/Materials/Environment/M_TutorialCaveDarkness.mat";
        private const string CaveGlowMaterial = "Assets/Lalim/Materials/Environment/M_TutorialCaveGlow.mat";
        private const string CaveGradient = "Assets/Lalim/Materials/Environment/T_TutorialCaveGradient.png";

        /// <summary>
        /// TutorialCave (+Z faces the reef): the short Level 2 cave, the seal boulder in its mouth, the
        /// light and the dark at its far end (the deep road goes on), the trigger near the end, a camera
        /// shot of the mouth, and where the Sirena waits and swims in. Reef rocks standing inside the
        /// tunnel are switched off, and the map's bounds reach far enough north to swim it.
        /// </summary>
        private static void BuildCave(TutorialDirector director)
        {
            GameObject old = Root("TutorialCave");
            if (old != null)
            {
                // Put back whatever the last build cleared out of its tunnel.
                var oldCave = old.GetComponent<TutorialCave>();
                if (oldCave != null) foreach (GameObject g in oldCave.Cleared) if (g != null) g.SetActive(true);
                Object.DestroyImmediate(old);
            }

            Vector3 toCave = Quaternion.Euler(0f, CaveYaw, 0f) * Vector3.forward;
            // The floor height from the reef's ground at the mouth (rocks ignored: at the cliff foot a probe
            // could land on one); the sand rises here, so the cave sits on it rather than under it.
            Vector2 mouthXZ = MapCentre + new Vector2(toCave.x, toCave.z) * CaveDistance;
            Vector3 mouth = new Vector3(mouthXZ.x, GroundAt(mouthXZ), mouthXZ.y);
            var root = new GameObject("TutorialCave");
            root.transform.SetPositionAndRotation(mouth, Quaternion.LookRotation(-toCave));
            var cave = root.AddComponent<TutorialCave>();

            float depth = BuildTunnel(root.transform) * Mathf.Cos(TunnelPitch * Mathf.Deg2Rad);   // flat metres to the cut end
            Physics.SyncTransforms();
            float endX = PassageCentre(root.transform, -depth, -depth + 6f);   // where the passage is at its far end
            float endY = MidHeight(root.transform, endX, -depth + 3f);         // and how high (it slopes up)

            // The seal: a boulder filling the mouth until the ending.
            var seal = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SealModel), root.scene);
            seal.name = "Seal";
            seal.transform.SetParent(root.transform, false);
            seal.transform.localScale = Vector3.one * 1.7f;
            seal.transform.localPosition = new Vector3(0f, -1f, 1.5f);
            foreach (MeshFilter mf in seal.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;

            // The far end: the tunnel goes on into the dark, with the deep road's light in it.
            Quad(root.transform, "Darkness", new Vector3(endX, endY, -depth + 0.5f), new Vector2(16f, 13f), CaveMaterial(CaveInteriorMaterial, false));
            Renderer glowSprite = Quad(root.transform, "GlowSprite", new Vector3(endX, endY - 0.3f, -depth + 0.8f), new Vector2(6f, 5f), CaveMaterial(CaveGlowMaterial, true));
            var glowGo = new GameObject("Glow", typeof(Light));
            glowGo.transform.SetParent(root.transform, false);
            glowGo.transform.localPosition = new Vector3(endX, endY, -depth + 3f);
            var glow = glowGo.GetComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(0.35f, 0.8f, 1f);
            glow.range = 24f;
            glow.intensity = 0f;
            glow.shadows = LightShadows.None;

            ParticleSystem bubbles = CaveBubbles(root.transform);

            // Near the far end: swimming in here leaves the reef. On the root, so it gets the trigger messages.
            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(endX, endY, -depth + 4f);
            trigger.size = new Vector3(14f, 10f, 4f);

            Transform shot = new GameObject("Shot").transform;
            shot.SetParent(root.transform, false);
            shot.localPosition = new Vector3(-6f, 6f, 24f);
            shot.rotation = Quaternion.LookRotation(root.transform.TransformPoint(new Vector3(0f, 4f, 0f)) - shot.position);

            Transform mouthPoint = new GameObject("MouthPoint").transform;
            mouthPoint.SetParent(root.transform, false);
            mouthPoint.localPosition = new Vector3(0f, 4.5f, 7f);   // in front of the arch, clear of its foot
            Transform insidePoint = new GameObject("InsidePoint").transform;
            insidePoint.SetParent(root.transform, false);
            insidePoint.localPosition = new Vector3(endX, endY, -depth + 2f);

            // The way through: down the middle of the passage as it bends, over the sand that rises inside the mouth.
            var routeRoot = new GameObject("Route").transform;
            routeRoot.SetParent(root.transform, false);
            var route = new List<Transform>();
            Physics.SyncTransforms();
            foreach (Vector3 spot in new[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(PassageCentre(root.transform, -10f, -6f), 0f, -8f),
                new Vector3(PassageCentre(root.transform, -18f, -14f), 0f, -16f),
                new Vector3(insidePoint.localPosition.x, 0f, insidePoint.localPosition.z),
            })
            {
                Vector3 local = new Vector3(spot.x, MidHeight(root.transform, spot.x, spot.z), spot.z);
                Transform p = new GameObject("Point" + route.Count).transform;
                p.SetParent(routeRoot, false);
                p.position = root.transform.TransformPoint(local);
                route.Add(p);
            }
            cave.EditorSetup(seal.transform, glow, glowSprite, bubbles, trigger, shot, mouthPoint, insidePoint, AssetDatabase.LoadAssetAtPath<AudioClip>(CaveRumble), route.ToArray());
            if (director != null)
            {
                var so = new SerializedObject(director);
                so.FindProperty("_cave").objectReferenceValue = cave;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            cave.Cleared.AddRange(ClearTunnel(root.transform, depth));
            var path = new List<Vector3> { mouthPoint.position };
            foreach (Transform p in route) path.Add(p.position);
            cave.Cleared.AddRange(OpenPassage(path.ToArray(), root.transform));
            ReachTunnel(root.transform.TransformPoint(new Vector3(0f, 0f, -depth)));
        }

        /// <summary>
        /// Level 2's cave, cut to its first stretch, under <paramref name="root"/>: the entrance at the
        /// root, the way in along -Z. Returns how deep it goes (metres, after scaling).
        /// </summary>
        private static float BuildTunnel(Transform root)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(L2Cave);
            Vector3 inward = new Vector3(L2Inward.x, 0f, L2Inward.z).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, inward);

            var pitch = new GameObject("Slope").transform;   // tilts the whole tunnel up about its mouth
            pitch.SetParent(root, false);
            pitch.localRotation = Quaternion.Euler(TunnelPitch, 0f, 0f);
            var tunnel = new GameObject("Tunnel").transform;
            tunnel.SetParent(pitch, false);
            tunnel.localRotation = Quaternion.FromToRotation(inward, Vector3.back);
            tunnel.localScale = Vector3.one * CaveScale;
            tunnel.localPosition = -(tunnel.localRotation * (L2Entrance * CaveScale)) + TunnelShift;

            int kept = 0;
            foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                Renderer r = mf.GetComponent<Renderer>();
                if (mf.sharedMesh == null || r == null) continue;
                bool shell = mf.name == "Z4_Cave_Shell";
                Mesh mesh = shell ? ShellSlice(mf, inward, side) : mf.sharedMesh;
                if (!shell)
                {
                    Vector3 rel = r.bounds.center - L2Entrance;
                    float along = Vector3.Dot(rel, inward), across = Mathf.Abs(Vector3.Dot(rel, side));
                    bool mouthRock = mf.name.StartsWith("Z4mouth") || mf.name == "Z4_Entrance_Arch";
                    if (along < (mouthRock ? -L2Front : 0f) || along > L2Keep || across > L2HalfWidth) continue;
                }
                var go = new GameObject(mf.name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(tunnel, false);
                go.transform.localPosition = mf.transform.position;
                go.transform.localRotation = mf.transform.rotation;
                go.transform.localScale = mf.transform.lossyScale;
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterials = r.sharedMaterials;
                // Solid: the shell, the arch and the rocks. The plants, coral, crystals and fish stay swim-through.
                if (shell || mf.name.Contains("Rock") || mf.name.Contains("Arch") || mf.name.Contains("Stalag"))
                {
                    var mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = mesh;
                    mc.convex = !shell && IsRounded(mf.name);
                }
                kept++;
            }
            // Level 2's fish are plain meshes: AmbientSwimmers swims each in a slow loop, as in Level 2.
            tunnel.gameObject.AddComponent<AmbientSwimmers>();
            Debug.Log($"[TutorialScene] Cave: {kept} pieces of Level 2's cave.");
            return L2Keep * CaveScale;
        }

        /// <summary>
        /// Halfway between the floor (the reef's ground or the cave's, whichever is higher) and the cave's
        /// ceiling at cave-local (x, z), as a cave-local height.
        /// </summary>
        private static float MidHeight(Transform cave, float x, float z)
        {
            Vector3 w = cave.TransformPoint(new Vector3(x, 0f, z));
            float floor = float.NegativeInfinity;
            foreach (RaycastHit h in Physics.RaycastAll(new Vector3(w.x, 60f, w.z), Vector3.down, 140f, ~0, QueryTriggerInteraction.Ignore))
            {
                string rootName = h.transform.root.name;
                bool ground = rootName == "Ground" || h.collider.name == "Z4_Cave_Shell";
                float y = cave.InverseTransformPoint(h.point).y;
                if (ground && y < 12f && y > floor) floor = y;
            }
            if (float.IsNegativeInfinity(floor)) floor = 0f;
            float ceiling = floor + 6f;
            Vector3 from = cave.TransformPoint(new Vector3(x, floor + 0.3f, z));
            if (Physics.Raycast(from, Vector3.up, out RaycastHit up, 20f, ~0, QueryTriggerInteraction.Ignore))
                ceiling = cave.InverseTransformPoint(up.point).y;
            return Mathf.Max(floor + 1.2f, (floor + ceiling) * 0.5f);
        }

        /// <summary>The middle (cave-local X) of the cave shell between two depths (cave-local Z).</summary>
        private static float PassageCentre(Transform cave, float zFrom, float zTo)
        {
            Transform shell = cave.Find("Slope/Tunnel/Z4_Cave_Shell");
            if (shell == null) return 0f;
            float sum = 0f;
            int n = 0;
            foreach (Vector3 v in shell.GetComponent<MeshFilter>().sharedMesh.vertices)
            {
                Vector3 local = cave.InverseTransformPoint(shell.TransformPoint(v));
                if (local.z < zFrom || local.z > zTo) continue;
                sum += local.x;
                n++;
            }
            return n > 0 ? sum / n : 0f;
        }

        /// <summary>The cave shell's triangles from the entrance to <see cref="L2Keep"/> metres in, as a mesh asset.</summary>
        private static Mesh ShellSlice(MeshFilter shell, Vector3 inward, Vector3 side)
        {
            Mesh src = shell.sharedMesh;
            Vector3[] v = src.vertices;
            Vector3[] n = src.normals;
            Vector2[] uv = src.uv;
            int[] tris = src.triangles;
            Matrix4x4 toModel = shell.transform.localToWorldMatrix;
            var map = new Dictionary<int, int>();
            var nv = new List<Vector3>();
            var nn = new List<Vector3>();
            var nuv = new List<Vector2>();
            var nt = new List<int>();
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 c = (toModel.MultiplyPoint3x4(v[tris[i]]) + toModel.MultiplyPoint3x4(v[tris[i + 1]]) + toModel.MultiplyPoint3x4(v[tris[i + 2]])) / 3f - L2Entrance;
                float along = Vector3.Dot(c, inward), across = Mathf.Abs(Vector3.Dot(c, side));
                if (along < -2f || along > L2Keep || across > L2HalfWidth + 10f) continue;
                for (int k = 0; k < 3; k++)
                {
                    int vi = tris[i + k];
                    if (!map.TryGetValue(vi, out int ni))
                    {
                        ni = nv.Count;
                        map[vi] = ni;
                        nv.Add(v[vi]);
                        if (n.Length > 0) nn.Add(n[vi]);
                        if (uv.Length > 0) nuv.Add(uv[vi]);
                    }
                    nt.Add(ni);
                }
            }
            var mesh = new Mesh { name = "TutorialCaveShell" };
            mesh.indexFormat = nv.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(nv);
            if (nn.Count == nv.Count) mesh.SetNormals(nn);
            if (nuv.Count == nv.Count) mesh.SetUVs(0, nuv);
            mesh.SetTriangles(nt, 0);
            mesh.RecalculateBounds();
            if (nn.Count != nv.Count) mesh.RecalculateNormals();

            string folder = System.IO.Path.GetDirectoryName(CaveShellAsset);
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(folder), System.IO.Path.GetFileName(folder));
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(CaveShellAsset);
            if (existing != null) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); return existing; }
            AssetDatabase.CreateAsset(mesh, CaveShellAsset);
            return mesh;
        }

        /// <summary>The reef's ground (Landscape) under <paramref name="xz"/>, ignoring rocks and everything else.</summary>
        private static float GroundAt(Vector2 xz)
        {
            float best = float.NaN;
            foreach (RaycastHit h in Physics.RaycastAll(new Vector3(xz.x, 40f, xz.y), Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore))
            {
                bool ground = h.transform.root.name == "Ground" || h.collider.name.Contains("Landscape");
                if (ground && (float.IsNaN(best) || h.point.y > best)) best = h.point.y;
            }
            return float.IsNaN(best) ? OnSeabed(xz, 0f).y : best;
        }

        /// <summary>
        /// Keeps a swimmer-sized way open along <paramref name="path"/>: Level 2 rocks standing in it are
        /// removed (not its shell or arch); reef pieces are switched off and returned to be restored later.
        /// </summary>
        private static List<GameObject> OpenPassage(Vector3[] path, Transform cave)
        {
            Physics.SyncTransforms();
            var cleared = new List<GameObject>();
            int removed = 0;
            for (int i = 0; i < path.Length - 1; i++)
            {
                Vector3 d = path[i + 1] - path[i];
                foreach (RaycastHit h in Physics.SphereCastAll(path[i], 1.3f, d.normalized, d.magnitude, ~0, QueryTriggerInteraction.Ignore))
                {
                    GameObject g = h.collider.gameObject;
                    string rootName = h.transform.root.name;
                    if (rootName == "TutorialCave")
                    {
                        if (g.name == "Z4_Cave_Shell" || g.name == "Z4_Entrance_Arch" || g.transform.parent == null || g.transform.parent.name != "Tunnel") continue;
                        Object.DestroyImmediate(g);
                        removed++;
                    }
                    else if (rootName == "Rocks" || rootName == "Plant" || rootName == "EdgeRocks")
                    {
                        g.SetActive(false);
                        cleared.Add(g);
                    }
                }
                Physics.SyncTransforms();
            }
            Debug.Log($"[TutorialScene] Cave passage: {removed} cave rocks removed, {cleared.Count} reef pieces cleared.");
            return cleared;
        }

        /// <summary>Switches off reef rocks and plants standing inside the tunnel (they would block it).</summary>
        private static List<GameObject> ClearTunnel(Transform cave, float depth)
        {
            var cleared = new List<GameObject>();
            Physics.SyncTransforms();
            var halfExtents = new Vector3(7f, 4.5f, depth * 0.5f);
            float rise = depth * 0.5f * Mathf.Tan(TunnelPitch * Mathf.Deg2Rad);   // the tunnel slopes up
            Vector3 centre = cave.TransformPoint(new Vector3(PassageCentre(cave, -depth, 0f), 4f + rise, -depth * 0.5f + 1f));
            int off = 0;
            foreach (Collider c in Physics.OverlapBox(centre, halfExtents, cave.rotation * Quaternion.Euler(TunnelPitch, 0f, 0f), ~0, QueryTriggerInteraction.Ignore))
            {
                string rootName = c.transform.root.name;
                if (rootName != "Rocks" && rootName != "Plant" && rootName != "EdgeRocks") continue;
                c.gameObject.SetActive(false);
                cleared.Add(c.gameObject);
                off++;
            }
            Debug.Log($"[TutorialScene] Cave: {off} reef pieces cleared from the tunnel.");
            return cleared;
        }

        /// <summary>Makes the map's bounds reach the cave's far end (plus a little), so it can be swum.</summary>
        private static void ReachTunnel(Vector3 farEnd)
        {
            GameObject boundsGo = Root("PF_MapBounds");
            if (boundsGo == null) return;
            var so = new SerializedObject(boundsGo.GetComponent<UnderwaterBounds>());
            Vector3 c = so.FindProperty("_boundsCenter").vector3Value, size = so.FindProperty("_boundsSize").vector3Value;
            Vector3 origin = boundsGo.transform.position;
            float minZ = origin.z + c.z - size.z * 0.5f, maxZ = origin.z + c.z + size.z * 0.5f;
            float wantMax = Mathf.Max(maxZ, farEnd.z + 4f);
            so.FindProperty("_boundsCenter").vector3Value = new Vector3(c.x, c.y, (minZ + wantMax) * 0.5f - origin.z);
            so.FindProperty("_boundsSize").vector3Value = new Vector3(size.x, size.y, wantMax - minZ);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Renderer Quad(Transform parent, string name, Vector3 localPosition, Vector2 size, Material material)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = localPosition;
            quad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // faces the reef (+Z)
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = quad.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        /// <summary>
        /// URP Unlit, transparent, with a soft round gradient for its edges: the darkness (near black with a
        /// hint of blue, alpha-blended) or the glow (cyan, additive; the cave fades it in as it opens).
        /// </summary>
        private static Material CaveMaterial(string path, bool additive)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = System.IO.Path.GetFileNameWithoutExtension(path) };
            mat.SetTexture("_BaseMap", Gradient());
            mat.SetColor("_BaseColor", additive ? new Color(0.45f, 0.85f, 1f, 0f) : new Color(0.003f, 0.015f, 0.03f, 1f));
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent + (additive ? 1 : 0);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>White with a soft round alpha: solid in the middle, fading out to the edge.</summary>
        private static Texture2D Gradient()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(CaveGradient);
            if (tex != null) return tex;
            const int size = 128;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, r));
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            System.IO.File.WriteAllBytes(CaveGradient, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(CaveGradient);
            var importer = (TextureImporter)AssetImporter.GetAtPath(CaveGradient);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(CaveGradient);
        }

        /// <summary>A burst of bubbles from the seal's foot as it sinks.</summary>
        private static ParticleSystem CaveBubbles(Transform root)
        {
            var go = new GameObject("Bubbles", typeof(ParticleSystem));
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, 0.5f, 9f);         // the seal's foot
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);   // emits upwards
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 3.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.45f);
            main.gravityModifier = -0.05f;
            main.maxParticles = 400;
            var emission = ps.emission;
            emission.rateOverTime = 60f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 120) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(9f, 3f, 0.5f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.6f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(BubblesMaterial);
            return ps;
        }

        // ── Sea life on the reef: Level 1's fish schools and lone wanderers (no colliders: they never block) ──
        private const string CreaturesFolder = "Assets/Lalim/Prefabs/Creatures/";
        private static readonly (string prefab, float yaw, float distance)[] ReefLife =
        {
            ("PF_School_ReefFish", 20f, 14f),
            ("PF_School_BlueTang", 110f, 22f),
            ("PF_School_ClownFish", 200f, 12f),
            ("PF_School_ReefFish", 290f, 26f),
            ("PF_School_Tuna", 60f, 32f),
            ("PF_School_BlueTang", 250f, 30f),
            ("PF_Wanderer_Turtle", 160f, 18f),
            ("PF_Wanderer_StingRay", 320f, 20f),
        };

        /// <summary>[MarineLife]: fish schools and a turtle and a stingray around the reef, rebuilt the same each time.</summary>
        private static void BuildMarineLife()
        {
            GameObject old = Root("[MarineLife]");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("[MarineLife]");
            int placed = 0;
            foreach (var (prefab, yaw, distance) in ReefLife)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(CreaturesFolder + prefab + ".prefab");
                if (asset == null) { Debug.LogWarning($"[TutorialScene] Missing {prefab}"); continue; }
                Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.scene);
                go.transform.SetParent(root.transform, true);
                go.transform.position = OnSeabed(MapCentre + new Vector2(dir.x, dir.z) * distance, 3f);
                go.transform.rotation = Quaternion.Euler(0f, yaw + 90f, 0f);
                placed++;
            }
            Debug.Log($"[TutorialScene] Marine life: {placed} schools and animals.");
        }

        /// <summary>A MeshCollider on every rock, cliff, arch, pile, whale bone, chest and clam that has none.</summary>
        private static int BuildRockColliders()
        {
            int added = 0;
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = mf.sharedMesh;
                if (mesh == null || mf.GetComponent<Collider>() != null) continue;
                string path = AssetDatabase.GetAssetPath(mesh);
                string file = System.IO.Path.GetFileName(path);
                bool solid = path.StartsWith(PackRocks);
                foreach (string prefix in PackSolids) solid |= path.StartsWith("Assets/Davis3D/") && file.StartsWith(prefix);
                if (!solid) continue;
                var col = mf.gameObject.AddComponent<MeshCollider>();
                col.sharedMesh = mesh;
                added++;
            }
            Debug.Log($"[TutorialScene] Rock colliders added: {added}.");
            return added;
        }

        /// <summary>
        /// Boulders, piles, flat and tall rocks, Level 2's massive rocks and stalactites: rounded shapes whose
        /// open, hollow meshes (many mirrored) let the diver slip inside and then sink through the sand. As
        /// convex colliders they're solid and closed. Cliffs, arches and the cave shell keep their exact
        /// shape, so overhangs and openings stay open.
        /// </summary>
        private static bool IsRounded(string meshName) =>
            meshName.Contains("Large") || meshName.Contains("Pile") || meshName.Contains("Flat") ||
            meshName.Contains("Tall") || meshName.Contains("Massive") || meshName.Contains("Stalag") ||
            meshName.Contains("Chest") || meshName.Contains("Clam");

        private static void SolidRounded(params string[] roots)
        {
            int n = 0;
            foreach (string rootName in roots)
            {
                GameObject root = Root(rootName);
                if (root == null) continue;
                foreach (MeshCollider mc in root.GetComponentsInChildren<MeshCollider>(true))
                {
                    if (mc.sharedMesh == null || mc.isTrigger) continue;
                    bool want = IsRounded(mc.sharedMesh.name);
                    if (mc.convex != want) { mc.convex = want; n++; }
                }
            }
            Debug.Log($"[TutorialScene] Solid (convex) rock colliders set: {n}.");
        }

        private static void BuildEdgeRocks()
        {
            GameObject root = Root("EdgeRocks") ?? new GameObject("EdgeRocks");
            for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            var rng = new System.Random(EdgeSeed);
            var outs = new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            float reach = PlayHalf + EdgeOutside;
            int n = 0;
            foreach (Vector3 outward in outs)
            {
                Vector3 along = new Vector3(outward.z, 0f, outward.x);
                for (float t = -reach; t <= reach + 0.1f; t += EdgeSpacing)
                {
                    Vector3 flat = new Vector3(MapCentre.x, 0f, MapCentre.y) + outward * reach + along * t;
                    Vector3 at = OnSeabed(new Vector2(flat.x, flat.z), -3f);   // sunk 3 m so no gap shows at the base
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EdgeCliffs[rng.Next(EdgeCliffs.Length)]);
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                    go.name = "EdgeCliff_" + (n++).ToString("00");
                    float yaw = (float)(rng.NextDouble() * 24.0 - 12.0) + (rng.Next(2) == 0 ? 0f : 180f);
                    go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(-outward) * Quaternion.Euler(0f, yaw, 0f));
                    go.transform.localScale = EdgeScale;
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
                }
            }

            // Patch what still shows through, a few passes: a patch can change what the next scan sees.
            for (int pass = 0; pass < 4; pass++)
            {
                List<Vector3> gaps = EdgeGaps();
                if (gaps.Count == 0) break;
                // Spaced only within this pass: a gap still open next to an earlier patch needs its own.
                var placed = new List<Vector3>();
                foreach (Vector3 gap in gaps)
                {
                    Vector3 at = OnSeabed(new Vector2(gap.x, gap.z), -3f);
                    bool near = false;
                    foreach (Vector3 q in placed) if (Vector2.Distance(new Vector2(q.x, q.z), new Vector2(at.x, at.z)) < PatchSpacing) { near = true; break; }
                    if (near) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PatchRock), root.transform);
                    go.name = "EdgePatch_" + pass + "_" + placed.Count.ToString("00");
                    go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f));
                    go.transform.localScale = PatchScale;
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
                    placed.Add(at);
                }
            }
        }

        /// <summary>
        /// Rays out from just inside the playable area's edge (every 4 m, 7 heights from the seabed to
        /// the surface, straight and ±30°) that reach open water: where each crosses the ring line.
        /// Most scenery has no colliders, so it gets temporary ones for the scan.
        /// </summary>
        public static List<Vector3> EdgeGaps()
        {
            var temp = new List<MeshCollider>();
            foreach (string name in new[] { "Rocks", "Rock", "Plant", "Funnel", "Ground", "EdgeRocks" })
            {
                GameObject r = Root(name);
                if (r == null) continue;
                foreach (MeshFilter mf in r.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null || mf.GetComponent<Collider>() != null) continue;
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    temp.Add(mc);
                }
            }
            Physics.SyncTransforms();
            var result = new List<Vector3>();
            try
            {
                Vector3 c = new Vector3(MapCentre.x, 0f, MapCentre.y);
                float inner = PlayHalf - 4f, reach = PlayHalf + EdgeOutside;
                foreach (Vector3 side in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                {
                    Vector3 along = new Vector3(side.z, 0f, side.x);
                    for (float t = -PlayHalf + 2f; t <= PlayHalf - 2f; t += 4f)
                    for (float y = -11f; y <= 16f; y += 4.5f)
                    foreach (float ang in new[] { 0f, 30f, -30f })
                    {
                        Vector3 o = c + side * inner + along * t;
                        o.y = y;
                        Vector3 dir = Quaternion.Euler(0f, ang, 0f) * side;
                        bool blocked = false;
                        foreach (RaycastHit h in Physics.RaycastAll(o, dir, 80f, ~0, QueryTriggerInteraction.Ignore))
                            if (!IsOurs(h.collider.transform) || h.collider.transform.root.name == "EdgeRocks") { blocked = true; break; }
                        if (!blocked) result.Add(o + dir * ((reach - inner) / Mathf.Cos(ang * Mathf.Deg2Rad)));
                    }
                }
            }
            finally
            {
                foreach (MeshCollider mc in temp) Object.DestroyImmediate(mc);
            }
            return result;
        }

        private static void BuildWhaleCalls(Transform parent)
        {
            Transform t = parent.Find("WhaleCalls");
            if (t == null) { t = new GameObject("WhaleCalls").transform; t.SetParent(parent, false); }
            var calls = new SerializedObject(Get<AmbientOneShots>(t.gameObject));
            SerializedProperty clips = calls.FindProperty("_clips");
            clips.arraySize = 1;
            clips.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(WhaleCall);
            calls.FindProperty("_area").objectReferenceValue = null;   // the whole reef
            calls.FindProperty("_intervalSeconds").vector2Value = new Vector2(20f, 45f);
            calls.FindProperty("_distance").vector2Value = new Vector2(35f, 70f);
            calls.FindProperty("_volume").floatValue = 0.85f;
            calls.ApplyModifiedPropertiesWithoutUndo();
        }

        // Old names this scene's checkpoints had (the stripped Luzon layout): reused, not duplicated.
        private static readonly Dictionary<string, string> Renamed = new Dictionary<string, string>
        {
            { "cp_spawn", "cp_tut_0" }, { "cp_luzon_zone_b", "cp_tut_2" }, { "cp_luzon_zone_b_2", "cp_tut_4" },
        };

        /// <summary>
        /// One checkpoint per tutorial section (plan §2.7), ids and resume beats from
        /// TutorialScript.CheckpointSections. The director records them, so their triggers are off.
        /// The opening's is where the player starts; the others are in open water a little west,
        /// where the lessons happen, so a resume lands beside the Sirena's usual spot.
        /// </summary>
        private static void BuildCheckpoints(Vector3 centre)
        {
            GameObject parent = Root("Checkpoints") ?? new GameObject("Checkpoints");
            foreach (KeyValuePair<string, string> pair in Renamed)
            {
                Transform old = parent.transform.Find(pair.Key);
                if (old != null && parent.transform.Find(pair.Value) == null) old.name = pair.Value;
            }

            Transform template = parent.transform.childCount > 0 ? parent.transform.GetChild(0) : null;
            Vector3 toSirena = Quaternion.Euler(0f, SirenaYaw, 0f) * Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, toSirena);
            int n = 0;
            foreach (KeyValuePair<string, string> section in TutorialScript.CheckpointSections())
            {
                Transform cp = parent.transform.Find(section.Key);
                if (cp == null)
                {
                    GameObject go = template != null
                        ? (PrefabUtility.GetCorrespondingObjectFromSource(template.gameObject) is GameObject source
                            ? (GameObject)PrefabUtility.InstantiatePrefab(source, parent.transform)
                            : Object.Instantiate(template.gameObject, parent.transform))
                        : new GameObject(section.Key, typeof(BoxCollider), typeof(Checkpoint));
                    go.name = section.Key;
                    cp = go.transform;
                }
                Vector2 xz = n == 0 ? MapCentre
                    : MapCentre + new Vector2(toSirena.x, toSirena.z) * 10f + new Vector2(side.x, side.z) * ((n % 3) - 1) * 3f;
                cp.position = n == 0 ? centre : ClearSpot(OnSeabed(xz, FloatHeight));
                cp.rotation = Quaternion.LookRotation(toSirena);

                var checkpoint = Get<Checkpoint>(cp.gameObject);
                var so = new SerializedObject(checkpoint);
                so.FindProperty("_checkpointId").stringValue = section.Key;
                so.FindProperty("_sectionId").stringValue = section.Value;
                so.ApplyModifiedPropertiesWithoutUndo();
                foreach (Collider c in cp.GetComponents<Collider>()) c.enabled = false;   // recorded by the director
                n++;
            }
        }

        /// <summary>
        /// <paramref name="spot"/>, or the nearest spot around it (rings 1.5 m apart, up to 12 m) where a
        /// player-sized capsule touches no rock — a resume must never start inside one.
        /// </summary>
        private static Vector3 ClearSpot(Vector3 spot)
        {
            Physics.SyncTransforms();
            if (IsClear(spot)) return spot;
            for (float r = 1.5f; r <= 12f; r += 1.5f)
                for (int a = 0; a < 360; a += 30)
                {
                    Vector3 offset = Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                    Vector3 p = OnSeabed(new Vector2(spot.x + offset.x, spot.z + offset.z), FloatHeight);
                    if (IsClear(p)) return p;
                }
            Debug.LogWarning($"[TutorialScene] No clear spot near {spot}; left as is.");
            return spot;
        }

        private static bool IsClear(Vector3 p)
        {
            const float radius = 0.5f, half = 0.6f;
            foreach (Collider c in Physics.OverlapCapsule(p + Vector3.up * (1f + half), p + Vector3.up * (1f - half), radius, ~0, QueryTriggerInteraction.Ignore))
            {
                string root = c.transform.root.name;
                if (root != "Player_final_final" && root != "Sirena_Tutorial" && root != "[Tutorial]" && root != "Checkpoints") return false;
            }
            return true;
        }

        private static List<Object> ReefRenderers()
        {
            var list = new List<Object>();
            foreach (string name in ReefRoots)
            {
                GameObject root = Root(name);
                if (root != null) foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true)) list.Add(r);
            }
            return list;
        }

        private static void Fill(SerializedProperty array, List<Object> items)
        {
            array.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        /// <summary>A point <paramref name="height"/> m above the seabed (cast from just above swim depth, under the rock arches).</summary>
        private static Vector3 OnSeabed(Vector2 xz, float height)
        {
            var from = new Vector3(xz.x, 2f, xz.y);
            RaycastHit[] hits = Physics.RaycastAll(from, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            float y = -14f;
            foreach (RaycastHit hit in hits)
            {
                if (IsOurs(hit.collider.transform)) continue;   // not the player, the Sirena or the map's walls
                y = hit.point.y;
                break;
            }
            return new Vector3(xz.x, y + height, xz.y);
        }

        private static readonly string[] NotSeabed = { "Player_final_final", "Sirena_Tutorial", "[Tutorial]", "Checkpoints", "PF_MapBounds", "EdgeRocks", "WaterSurface", "TutorialCave", "[MarineLife]" };

        private static bool IsOurs(Transform t)
        {
            Transform root = t.root;
            return System.Array.IndexOf(NotSeabed, root.name) >= 0;
        }

        // Not `GetComponent() ?? AddComponent()`: in the editor a missing component is a fake null that ?? keeps.
        private static T Get<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        private static GameObject Root(string name)
        {
            foreach (GameObject r in EditorSceneManager.GetActiveScene().GetRootGameObjects()) if (r.name == name) return r;
            return null;
        }
    }
}
