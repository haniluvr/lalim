using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using UnityEngine.UI;
using Lalim.Core;
using Lalim.Cutscene;
using Lalim.UI;

namespace Lalim.Editor
{
    /// <summary>
    /// Builds the intro cutscene BLOCKOUT in 01_Cutscene (see INTRO_CUTSCENE_SHOT_LIST.md):
    ///  - placeholder sets made of primitives: prologue map, deity stand-ins, bancas, reef,
    ///    the small boat (hull, deckhouse with the cabin inside, wheelhouse, A-frame + dinghy),
    ///    the horizon island, and capsule stand-ins for the player, Kapitan Ariston, Kian and Jazon;
    ///  - one CinemachineCamera per shot (static framing for now) on a Cinemachine track;
    ///  - activation tracks that show each stand-in only during its shots, plus day/night/storm lights;
    ///  - the UI: title card, Name modal, blackout, the gear + Settings modal, and the dialogue system prefab (all lines + its HUD; no Skip);
    ///  - IntroCutsceneDirector, which handles the lines (through the dialogue system), holds, title, fades and loading the Tutorial.
    /// Re-running replaces everything under [IntroCutscene] and the Timeline asset.
    ///
    /// Tools/Lalim/Cutscene/Build Intro Blockout
    /// </summary>
    public static partial class IntroCutsceneBuilder
    {
        private const string ScenePath = "Assets/Lalim/Scenes/Cutscene/01_Cutscene.unity";
        private const string TimelineFolder = "Assets/Lalim/Timelines/Intro";
        private const string TimelinePath = TimelineFolder + "/IntroCutscene_Blockout.playable";
        private const string MaterialFolder = "Assets/Lalim/Materials/Cutscene/Blockout";
        private const string DialoguePrefabPath = "Assets/Lalim/Prefabs/LevelFlow/PF_DialogueSystem.prefab";
        private const string NoisePath = "Packages/com.unity.cinemachine/Presets/Noise/";

        private const string ModalSpritePath = "Assets/Lalim/Sprites/UI/Buttons/Square Modal.png";
        private const string FilledSpritePath = "Assets/Lalim/Sprites/UI/Buttons/rounded-btn.png";
        private const string EmptySpritePath = "Assets/Lalim/Sprites/UI/Buttons/rounded-btn-secondary.png";
        private const string TitleFontPath = "Assets/Lalim/Fonts/PlusJakartaSans-ExtraBold SDF.asset";
        private const string BodyFontPath = "Assets/Lalim/Fonts/PlusJakartaSans-SemiBold SDF.asset";
        private const string ItalicFontPath = "Assets/Lalim/Fonts/PlusJakartaSans-Italic SDF.asset";
        private const string DisplayFontPath = "Assets/Lalim/Fonts/Spicy Sale SDF.asset";
        private const string SettingsIconPath = "Assets/Lalim/Sprites/UI/Icons/icon_settings.png";
        private const string SettingsPrefabPath = "Assets/Lalim/Prefabs/UI/SettingsModal.prefab";
        private const string TitleMaterialPath = "Assets/Lalim/Fonts/PlusJakartaSans-ExtraBold SDF Outline Title.mat";
        private const string BodyMaterialPath = "Assets/Lalim/Fonts/PlusJakartaSans-SemiBold SDF Outline Body.mat";

        private const float TimelineLength = 163f;   // end of shot 20
        // Measured on Vessel.fbx (the old vessel from cutscene.blend, 15.4 m, placed with a 180° yaw so the bow faces
        // +Z; origin on the waterline at the hull's centre). The main deck is flat at 0.63 from the stern (-7.7) to the
        // bow; the deckhouse and wheelhouse stand from z -2.1 to +4.2, the funnel over them at about -1, the windlass
        // on the foredeck at +5.2 … +6.4, the open aft deck from -5.2 to -2.2, side decks at x ±1.6, and the ship's own
        // wooden boat hangs outboard on a starboard davit (hook at 2.61, 3.32, -0.38).
        // The model is built small for the 1.7 m stand-ins (doors 0.99 m, the cabin 1.4 m high), so it is placed 1.8× up:
        // doors 1.78 m, cabin ceiling 2.5 m, the deck 1.13 m over the water, the ship 27.7 m. Every number in this file
        // that describes the ship (positions on and around it) is in the model's own units and goes through XZ / S3.
        private const float BoatScale = 1.8f;
        private const float DeckY = 0.63f * BoatScale;   // main deck
        private const float BowY = 0.65f * BoatScale;    // foredeck where the bow scenes play (model z ≈ 4.6 … 5.0, aft of the windlass)
        /// <summary>A point by the ship, its x and z in the model's units (scaled), its height as given (deck-relative heights, water depths).</summary>
        private static Vector3 XZ(float x, float y, float z) => new Vector3(x * BoatScale, y, z * BoatScale);
        /// <summary>A point on the ship's geometry, all three in the model's units (scaled).</summary>
        private static Vector3 S3(float x, float y, float z) => new Vector3(x, y, z) * BoatScale;
        private const float CabinFloorY = 0.65f;     // inside the deckhouse (floor 0.63)
        private const float CabinCeilY = 2.60f;      // ceiling 2.65
        private const float CabinHalfW = 0.90f;      // walls at +0.94 / -0.97
        private const float CabinBack = -3.88f;      // back wall (slanted) -3.91 … -4.19
        private const float CabinSplit = -0.75f;     // front wall (slanted) -0.47 … -0.68

        private const string BoatModelPath = "Assets/Lalim/Models/Cutscene/Vessel/Vessel.fbx";
        private const string BoatModelName = "Vessel (model)";
        private static readonly Vector3 DavitHook = new Vector3(2.606f, 3.319f, -0.379f) * BoatScale;   // the Lifeboat child's origin
        private const string DinghyModelPath = "Assets/Lalim/Models/Cutscene/Dinghy/Dinghy_LOD.fbx";
        private const string IslandsModelPath = "Assets/Lalim/Models/Cutscene/Islands/Islands.fbx";
        private const string PlayerModelPath = "Assets/Lalim/Models/MC/Player_final_final.fbx";
        private const string PlayerControllerPath = "Assets/Lalim/Animations/PlayerAnimator.controller";
        private const float PlayerModelHeight = 1.08f;   // Player_final_final.fbx at scale 1
        private const string CastleModelPath = "Assets/Lalim/Models/Environment/Castle/Castle.fbx";
        private const string RuinArchModelPath = "Assets/Lalim/Models/Environment/Teleport/stone+arch+ruin+3d+model.fbx";
        private const string StatueFolder = "Assets/Lalim/Models/sea god statues/luzon/";
        private const string GodRayPrefabPath = "Assets/Davis3D/LowpolyOceanPack/Prefabs/Prefab_GodRay.prefab";
        private const string SirenaPrefabPath = "Assets/Lalim/Prefabs/Characters/PF_Sirena.prefab";
        private const string KatawPrefabFolder = "Assets/Lalim/Prefabs/Characters/Kataw/";
        private const string CreaturePrefabFolder = "Assets/Lalim/Prefabs/Creatures/";
        private const string DavisPrefabFolder = "Assets/Davis3D/LowpolyOceanPack/Prefabs/";
        private const string DugongPrefabPath = "Assets/Lalim/Prefabs/Characters/PF_Dugong.prefab";
        private const string TrashPrefabFolder = "Assets/Mess Maker Free/Prefabs/Low Poly";
        private const string SkyTexturePath = "Assets/Lalim/Textures/Cutscene/Sky/sky_water_landscape.jpg";
        private const string SkyMaterialPath = "Assets/Lalim/Materials/Cutscene/M_Sky_Intro.mat";
        private const float SkyRotation = 0f;   // degrees; lines the sky's sun up with the scene's sun

        private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        private static Transform _root;
        private static PlayableDirector _director;   // created first, so moving things can key off its time

        [MenuItem("Tools/Lalim/Cutscene/Build Intro Blockout", false, 300)]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[IntroCutsceneBuilder] Exit play mode first."); return; }
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene open = SceneManager.GetSceneAt(i);
                if (open.isDirty && open.path != ScenePath)
                {
                    Debug.LogError($"[IntroCutsceneBuilder] '{open.name}' has unsaved changes. Save or discard them first.");
                    return;
                }
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == "[IntroCutscene]") Object.DestroyImmediate(go);

            _root = new GameObject("[IntroCutscene]").transform;
            Mats.Clear();
            var directorGo = new GameObject("IntroCutsceneDirector", typeof(PlayableDirector));
            directorGo.transform.SetParent(_root, false);
            _director = directorGo.GetComponent<PlayableDirector>();

            var sets = Group(_root, "Sets");
            var standIns = Group(_root, "StandIns");
            var lights = Group(_root, "Lights");
            var cams = Group(_root, "Cameras");

            Dictionary<string, GameObject> prologueParts = BuildPrologue(sets);
            Dictionary<string, GameObject> oceanParts = BuildOceanAndIsland(sets);
            Transform boat = BuildBoat(sets, out Dictionary<string, GameObject> boatParts);
            boat.gameObject.AddComponent<BoatBob>().EditorSetup(_director, 105f, 6.5f * BoatScale, 1.9f * BoatScale);   // rocks on the swell; rougher in the storm
            Dictionary<string, GameObject> actors = BuildStandIns(standIns, boat);
            BoatCollidersOff();   // only needed to place the stand-ins
            foreach (var kv in boatParts) actors[kv.Key] = kv.Value;
            foreach (var kv in prologueParts) actors[kv.Key] = kv.Value;
            foreach (var kv in oceanParts) actors[kv.Key] = kv.Value;
            Dictionary<string, GameObject> lightSet = BuildLights(lights, scene);
            foreach (var kv in lightSet) actors[kv.Key] = kv.Value;

            Material sky = SetupSkybox();
            var sunLight = lightSet.TryGetValue("Sun_Day", out GameObject sunGo) && sunGo != null ? sunGo.GetComponent<Light>() : null;
            var env = _director.gameObject.AddComponent<CutsceneEnvironment>();
            env.EditorSetup(_director, sunLight, sky);
            if (prologueParts.TryGetValue("Maguayan_Sun", out GameObject hubSun) && hubSun != null) env.EditorSetupDecayLight(hubSun.GetComponent<Light>());   // the Realm's own sun dims as the water dirties

            Camera main = SetupMainCamera(scene, out CinemachineBrain brain);
            // Round 1 of the finish: grades per act, the storm's lightning and jolts, and the effects.
            BuildGrades(_root);
            foreach (var kv in BuildEffects(Group(_root, "Effects"), boat, main, actors)) actors[kv.Key] = kv.Value;
            BuildLightning(lights, boat, lightSet);
            List<ShotCam> shots = BuildCameras(cams, boat, actors);

            PlayableDirector director = BuildTimeline(brain, shots, actors);
            BuildUI(director);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[IntroCutsceneBuilder] Built the intro blockout in {ScenePath} ({shots.Count} cameras). Timeline: {TimelinePath}");
        }

        // ─────────────────────────────────────────────
        // Sets
        // ─────────────────────────────────────────────

        private static Dictionary<string, GameObject> BuildPrologue(Transform parent)
        {
            var parts = new Dictionary<string, GameObject>();
            var p = Group(parent, "Prologue");

            // The whole prologue plays in the Realm of Maguayan (IntroCutsceneBuilder.Prologue.cs): the city on the seabed
            // behind the boat, the fishermen's bancas on the surface over it (0C-2), a net dragged down its avenue (0C-3).
            foreach (var kv in BuildMaguayanPrologue(p)) parts[kv.Key] = kv.Value;
            return parts;
        }

        private static GameObject Swimmer(string prefabPath, Transform parent, string name, Vector3 center, float rx, float rz, float degPerSec, float phase)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) { Debug.LogWarning($"[IntroCutsceneBuilder] Missing {prefabPath}."); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.position = center;
            StripGameplay(go);
            go.AddComponent<PathSwimmer>().EditorSetup(rx, rz, degPerSec, phase, 0.6f);
            go.AddComponent<StandInPose>().EditorSetup("Swim", null, 0f, false, Color.white, 1f, "Swimming");
            return go;
        }

        private static GameObject Creature(string prefabName, Transform parent, Vector3 at)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CreaturePrefabFolder + prefabName + ".prefab");
            if (prefab == null) { Debug.LogWarning($"[IntroCutsceneBuilder] Missing creature {prefabName}."); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, true);
            go.transform.position = at;
            return go;
        }

        /// <summary>Removes gameplay behaviour (talk, quests, triggers, extra cameras/audio) from a character used as set dressing.</summary>
        private static void StripGameplay(GameObject go)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) if (mb != null) Object.DestroyImmediate(mb);
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                foreach (var c in go.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c.gameObject);
                foreach (var a in go.GetComponentsInChildren<AudioListener>(true)) Object.DestroyImmediate(a);
                foreach (var a in go.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(a);
            }
        }

        /// <summary>Places a model scaled to a height, standing at <paramref name="foot"/> (bottom at its Y, centered in X/Z).</summary>
        private static GameObject PlaceModelHeight(string path, Transform parent, string name, float height, Vector3 foot, float yaw)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogWarning($"[IntroCutsceneBuilder] Missing {path}."); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.rotation;
            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return go;
            Bounds b = rends[0].bounds; foreach (Renderer r in rends) b.Encapsulate(r.bounds);
            if (b.size.y > 0.0001f) go.transform.localScale *= height / b.size.y;
            b = rends[0].bounds; foreach (Renderer r in rends) b.Encapsulate(r.bounds);
            go.transform.position += new Vector3(foot.x - b.center.x, foot.y - b.min.y, foot.z - b.center.z);
            return go;
        }

        private static Dictionary<string, GameObject> BuildOceanAndIsland(Transform parent)
        {
            var parts = new Dictionary<string, GameObject>();
            var o = Group(parent, "Ocean");
            // Far, flat ocean out to the horizon; sits just under the wave troughs so the animated
            // sea around the boat covers it.
            var far = Box(o, "Ocean_Surface (far)", PrimitiveType.Plane, new Vector3(0f, -1.4f, 0f), new Vector3(300f, 1f, 300f), "Ocean");
            far.GetComponent<Renderer>().sharedMaterial = WaterMaterial("M_StylizedWater_Far", storm: false, queue: 2990);   // drawn before the wave patches above it

            // The provided water-wave animation (baked from its Maya cache) around the boat.
            // Calm for acts 1–2 (about ±0.4 m), rougher and faster for the storm (about ±1.2 m).
            parts["Sea_Calm"] = WaveSea(o, "Sea_Calm (WaterWave)", new Vector3(3f * BoatScale, 0.025f, 3f * BoatScale), 1f, 0f);   // wide enough for the scaled hull
            parts["Sea_Storm"] = WaveSea(o, "Sea_Storm (WaterWave)", new Vector3(2f * BoatScale, 0.075f, 2f * BoatScale), 1.8f, 7f, StormSeaMaterial(), active: false);
            // Underside so underwater shots look up at a surface instead of the sky.
            var underside = Box(o, "Ocean_Underside", PrimitiveType.Plane, new Vector3(0f, -0.05f, 0f), new Vector3(300f, 1f, 300f), "Ocean_Under");
            underside.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            parts["Ocean_Underside"] = underside;   // off during the prologue: the Realm brings its own water surface

            // Horizon island ahead of the boat: the provided island set, seen from far away.
            PlaceIsland(o, "Island_Horizon (Booty Bay)", new Vector3(-40f, 0f, 620f), 0.55f, new Vector3(0f, 0f, -30f));
            return parts;
        }

        private const string WaveFramesPath = "Assets/Lalim/Models/Cutscene/WaterWave/WaterWave_frames.bytes";
        private const string WaveMaterialPath = "Assets/Lalim/Models/Cutscene/WaterWave/M_WaterWave.mat";

        private const string StylizedWaterFolder = "Assets/Lalim/Materials/Cutscene/Water";

        /// <summary>
        /// The sea's material on Lalim/Stylized Water: clear turquoise shallows against the hull going to deep
        /// teal-blue, drifting caustic lines, ripples, contact and crest foam, sun glints. The storm's is dark,
        /// rough and foamy, with hardly any caustics.
        /// </summary>
        private static Material WaterMaterial(string name, bool storm, int queue)
        {
            Shader shader = Shader.Find("Lalim/Stylized Water");
            if (shader == null) { Debug.LogWarning("[IntroCutsceneBuilder] No Lalim/Stylized Water shader."); return AssetDatabase.LoadAssetAtPath<Material>(WaveMaterialPath); }
            if (!AssetDatabase.IsValidFolder(StylizedWaterFolder)) Directory.CreateDirectory(StylizedWaterFolder);
            string path = $"{StylizedWaterFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Davis3D/LowpolyOceanPack/Textures/T_Water_N.png"));
            mat.SetFloat("_UseDepth", 1f);
            if (!storm)
            {
                mat.SetColor("_ShallowColor", new Color(0.25f, 0.92f, 0.85f));
                mat.SetColor("_DeepColor", new Color(0.02f, 0.34f, 0.50f));
                mat.SetColor("_HorizonColor", new Color(0.40f, 0.80f, 0.86f));
                mat.SetFloat("_DepthRange", 3f); mat.SetFloat("_ShallowAlpha", 0.55f);
                mat.SetFloat("_Tiling", 0.12f); mat.SetFloat("_WaveSpeed", 0.04f); mat.SetFloat("_RippleStrength", 0.55f);
                mat.SetFloat("_DetailFade", 120f); mat.SetFloat("_Variation", 0.15f);
                mat.SetFloat("_CausticStrength", 0.4f); mat.SetFloat("_CausticScale", 0.1f); mat.SetFloat("_CausticSharpness", 8f); mat.SetFloat("_CausticDeepFade", 0.5f);
                mat.SetFloat("_FoamWidth", 0.3f); mat.SetFloat("_FoamBreakup", 0.55f);
                mat.SetFloat("_CrestHeight", 0.25f); mat.SetFloat("_CrestSoftness", 0.35f); mat.SetFloat("_CrestStrength", 0.45f);
                mat.SetFloat("_GlintStrength", 3f); mat.SetFloat("_GlintSharpness", 900f); mat.SetFloat("_Sheen", 0.6f); mat.SetFloat("_ReflectionStrength", 0.45f); mat.SetFloat("_Lit", 0.45f);
            }
            else
            {
                mat.SetColor("_ShallowColor", new Color(0.12f, 0.28f, 0.30f));
                mat.SetColor("_DeepColor", new Color(0.03f, 0.08f, 0.11f));
                mat.SetColor("_HorizonColor", new Color(0.32f, 0.40f, 0.46f));
                mat.SetFloat("_DepthRange", 2.5f); mat.SetFloat("_ShallowAlpha", 0.8f);
                mat.SetFloat("_Tiling", 0.18f); mat.SetFloat("_WaveSpeed", 0.12f); mat.SetFloat("_RippleStrength", 1.2f);
                mat.SetFloat("_DetailFade", 120f); mat.SetFloat("_Variation", 0.3f);
                mat.SetFloat("_CausticStrength", 0.12f); mat.SetFloat("_CausticScale", 0.2f); mat.SetFloat("_CausticSharpness", 6f); mat.SetFloat("_CausticDeepFade", 0.2f);
                mat.SetFloat("_FoamWidth", 0.4f); mat.SetFloat("_FoamBreakup", 0.45f);
                mat.SetFloat("_CrestHeight", 0.6f); mat.SetFloat("_CrestSoftness", 0.4f); mat.SetFloat("_CrestStrength", 0.7f);
                mat.SetFloat("_GlintStrength", 1.2f); mat.SetFloat("_GlintSharpness", 600f); mat.SetFloat("_Sheen", 0f); mat.SetFloat("_ReflectionStrength", 0.4f); mat.SetFloat("_Lit", 0.5f);
            }
            mat.renderQueue = queue;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>The provided water-wave animation (frames extracted from its Maya cache), played by WaveCachePlayer.</summary>
        private static GameObject WaveSea(Transform parent, string name, Vector3 scale, float speed, float timeOffset, Material overrideMaterial = null, bool? active = null)
        {
            var frames = AssetDatabase.LoadAssetAtPath<TextAsset>(WaveFramesPath);
            if (frames == null) { Debug.LogWarning($"[IntroCutsceneBuilder] Missing {WaveFramesPath}; no animated sea."); return null; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(WaveMaterialPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, WaveMaterialPath);
            }
            // Look of the reference ("water waves" on Sketchfab): deep teal, smooth and glossy, so the
            // sun puts bright specular glints on the wave crests.
            var waterColor = new Color(0.09f, 0.27f, 0.33f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", waterColor);
            mat.color = waterColor;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.93f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 1f);
            if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 1f);
            EditorUtility.SetDirty(mat);
            if (overrideMaterial != null) mat = overrideMaterial;
            else mat = WaterMaterial("M_StylizedWater_Calm", storm: false, queue: 3000);   // the stylized sea (Lalim/Stylized Water)
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(active ?? overrideMaterial != null);   // the boat seas are switched by activation tracks; the 0A surface is always on
            go.AddComponent<WaveCachePlayer>().EditorSetup(frames, speed, timeOffset);
            return go;
        }

        /// <summary>
        /// The provided low-poly red tug (bow toward +Z). The cabin is built inside its deckhouse (the
        /// model is a closed shell, so from inside only our cabin walls show and the doorway looks
        /// straight out onto the aft deck). The dinghy hangs off the stern from a placeholder davit.
        /// </summary>
        private static Transform BuildBoat(Transform parent, out Dictionary<string, GameObject> parts)
        {
            parts = new Dictionary<string, GameObject>();
            var boat = Group(parent, "Boat");
            GameObject vessel = PlaceModel(BoatModelPath, boat, BoatModelName, Quaternion.Euler(0f, 180f, 0f), BoatScale, null);
            if (vessel == null) Debug.LogWarning("[IntroCutsceneBuilder] Vessel.fbx missing; the boat will be missing from the shots.");
            else
            {
                // the export's effect sheets (Plane.079–081, M_Vessel_Effect) read as pale slabs on the hull's edges,
                // seen from under the water in 17: removed (the cutscene has its own wake, spray and foam)
                var effects = new List<GameObject>();
                foreach (Renderer r in vessel.GetComponentsInChildren<Renderer>(true))
                    foreach (Material m in r.sharedMaterials)
                        if (m != null && m.name.StartsWith("M_Vessel_Effect")) { effects.Add(r.gameObject); break; }
                // unpacked, so its lifeboat can move onto the davit pivot
                PrefabUtility.UnpackPrefabInstance(vessel, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                foreach (GameObject fx in effects) Object.DestroyImmediate(fx);
                foreach (Renderer r in vessel.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }

            // The cabin is the vessel's own deckhouse room, furnished in cutscene.blend; its port aft door swings.
            SetUpVesselCabin(boat, vessel, parts);
            RaiseUpperBunk(vessel, boat, (BunkMattress + 0.065f) * BoatScale);
            SetUpWheel(vessel, boat, parts);
            // a lantern hangs from the cabin ceiling and swings (gently at night, hard in the storm): the room's warm light
            var lanternHook = Group(boat, "Lantern_Hook (swings)");
            lanternHook.localPosition = Cabin(-0.2f, CabinCeiling - 0.02f, 0.6f);   // mid-room, clear of the cameras' lines to the door
            lanternHook.localRotation = Quaternion.identity;
            lanternHook.gameObject.AddComponent<PendulumSwing>().EditorSetup(_director, 105f, 4f, 24f);
            var lantern = Box(lanternHook, "Lantern", PrimitiveType.Cube, new Vector3(0f, -0.3f, 0f), new Vector3(0.15f, 0.22f, 0.15f), "Lantern_Glow");
            Object.DestroyImmediate(lantern.GetComponent<Collider>());
            var lanternLight = new GameObject("Lantern_Light", typeof(Light));
            lanternLight.transform.SetParent(lantern.transform, false);
            var ll = lanternLight.GetComponent<Light>();
            ll.type = LightType.Point; ll.range = 5f; ll.intensity = 2.4f; ll.color = new Color(1f, 0.72f, 0.4f); ll.shadows = LightShadows.Soft;
            // The lifeboat is the ship's own wooden boat on its starboard davit (the model's "Lifeboat" child, its origin
            // on the davit's hook): it hangs and swings there, out of step with the ship; its ropes snap at 139.5 s.
            var davit = Group(boat, "Davit_Pivot (lifeboat swings)");
            davit.localPosition = DavitHook;
            davit.gameObject.AddComponent<PendulumSwing>().EditorSetup(_director, 105f, 2f, 13f);
            parts["Davit_Pivot"] = davit.gameObject;
            Transform lifeboat = vessel != null ? vessel.transform.Find("Lifeboat") : null;
            if (lifeboat != null)
            {
                lifeboat.SetParent(davit, true);
                lifeboat.name = "Lifeboat (the ship's wooden boat)";
                parts["Dinghy_Hanging"] = lifeboat.gameObject;
                foreach (Transform c in lifeboat)
                {
                    var r = c.GetComponent<Renderer>();
                    if (r != null && r.sharedMaterial != null && r.sharedMaterial.name.Contains("Rope")) parts["Rope_Intact"] = c.gameObject;
                }
                // after the snap: the boat tipped in the water beside the hull (a copy, without its ropes)
                var dropped = Object.Instantiate(lifeboat.gameObject, boat);
                dropped.name = "Lifeboat_Dropped (tipped)";
                var kids = new List<Transform>(); foreach (Transform c in dropped.transform) kids.Add(c);
                foreach (Transform c in kids)
                {
                    var r = c.GetComponent<Renderer>();
                    if (r == null || r.sharedMaterial == null || !r.sharedMaterial.name.Contains("Wooden")) Object.DestroyImmediate(c.gameObject);
                }
                dropped.transform.localPosition = XZ(4.4f, 0.05f, -3.4f);   // well aft of where she falls in (they never meet)
                dropped.transform.localRotation = Quaternion.Euler(10f, -10f, 55f) * lifeboat.localRotation;
                parts["Dinghy_Dropped"] = dropped;
                // the snap: the dinghy's own rope parts just under the davit's hook; the top end stays swinging from
                // the davit, the bottom end goes down with the dinghy, which drops away below the shot (15)
                if (parts.TryGetValue("Rope_Intact", out GameObject ropeGo) && ropeGo.GetComponent<MeshFilter>() != null)
                {
                    var (upper, lower) = SplitAtHeight(ropeGo.GetComponent<MeshFilter>(), boat, DavitHook.y - 0.22f, "Dinghy_Rope");
                    upper.transform.SetParent(davit, true);
                    parts["Rope_Snapped"] = upper;
                    parts["Rope_Lower"] = lower;
                }
                Vector3 lp = lifeboat.localPosition; Vector3 le = lifeboat.localEulerAngles;
                lifeboat.gameObject.AddComponent<CutsceneKeyframes>().EditorSetup(_director, true, new List<CutsceneKeyframes.Key>
                {
                    new CutsceneKeyframes.Key { time = 139.5f, position = lp, euler = le },
                    new CutsceneKeyframes.Key { time = 140.1f, position = lp + Vector3.down * 0.5f, euler = le + new Vector3(0f, 0f, 8f) },
                    new CutsceneKeyframes.Key { time = 141f, position = lp + Vector3.down * 3.4f, euler = le + new Vector3(0f, 0f, 30f) },
                });
            }
            else Debug.LogWarning("[IntroCutsceneBuilder] Vessel.fbx has no Lifeboat child; no lifeboat.");
            if (vessel != null) BoatCollidersOn(vessel);
            return boat;
        }

        /// <summary>
        /// The wheelhouse's ship's wheel (the vessel's "Cylinder.718", its face toward the bow) onto a pivot at its hub,
        /// heaved back and forth by <see cref="CutsceneSpin"/> through the storm with the same curve and period as
        /// Kapitan Ariston's Captain_Steer clip (cued at <see cref="SteerStart"/>), so his hands stay on its spokes.
        /// </summary>
        private static void SetUpWheel(GameObject vessel, Transform boat, Dictionary<string, GameObject> parts)
        {
            Transform wheel = vessel != null ? FindDeep(vessel.transform, "Cylinder.718") : null;
            var r = wheel != null ? wheel.GetComponent<Renderer>() : null;
            if (r == null) { Debug.LogWarning("[IntroCutsceneBuilder] No ship's wheel (Cylinder.718)."); return; }
            Transform pivot = Group(boat, "Wheel_Pivot (turns in the storm)");
            pivot.localPosition = boat.InverseTransformPoint(r.bounds.center);
            wheel.SetParent(pivot, true);
            // + about the bow axis turns its top toward his left, as his grips go when the clip's angle rises
            pivot.gameObject.AddComponent<CutsceneSpin>().EditorSetup(_director, Vector3.forward, 105f, SteerStart, 2.4f, 30f, 10f);
            parts["Wheel_Pivot"] = pivot.gameObject;
        }

        private static readonly Vector3 EdgeByPost = new Vector3(3.12f, 1.63f, -1.32f);   // on the gunwale, the post at her right hand
        private const float SteerStart = 119.6f;                                         // 11B: Kapitan Ariston fighting the wheel
        private static readonly Vector3 SteerFeet = new Vector3(0.015f, 3.866f, 5.73f);   // on the wheelhouse floor, 0.37 m behind the hub

        private static Dictionary<string, GameObject> BuildStandIns(Transform parent, Transform boat)
        {
            // The player is her Mixamo-rigged model with her own clips (IntroCutsceneBuilder.Rigged.cs), Kian and Jazon too. The rest use the old
            // player model, tinted, until their own models exist. People on the boat are parented to it, so they rock with it.
            _playerCutsceneController = null;   // rebuilt from the current clips
            _junCutsceneController = null;
            _tonyoCutsceneController = null;
            _ramonCutsceneController = null;
            var a = new Dictionary<string, GameObject>();
            var onBoat = Group(boat, "StandIns_OnBoat");
            float cf = CabinFloorY;
            CutsceneKeyframes.Key K(float t, Vector3 pos, float yaw) => new CutsceneKeyframes.Key { time = t, position = ClearOfBoat(pos), euler = new Vector3(0f, yaw, 0f) };   // deck positions are nudged out of the ship's parts
            CutsceneKeyframes.Key KE(float t, Vector3 pos, Vector3 euler) => new CutsceneKeyframes.Key { time = t, position = pos, euler = euler };
            void Move(GameObject go, bool local, params CutsceneKeyframes.Key[] keys) => go.AddComponent<CutsceneKeyframes>().EditorSetup(_director, local, new List<CutsceneKeyframes.Key>(keys));

            a["P_Bow"] = Person(onBoat, "Player @ bow (1–5)", "Player", XZ(0.5f, BowY, 4.85f), 0f, state: "P_StandingIdle");
            Move(a["P_Bow"], true, K(36f, XZ(0.5f, BowY, 4.85f), 0f), K(61f, XZ(0.5f, BowY, 4.85f), 0f), K(62.5f, XZ(0.5f, BowY, 4.85f), -70f));   // turns to the captain as he speaks
            // idle at the bow, except in the name shot (CM_04_NameHold, 56.9–58 s; the name prompt waits at 57.5 s):
            // she keeps looking around (a looping Looking Around) while the prompt is up, then back to idle
            Cues(a["P_Bow"], Cue(36f, "P_StandingIdle", hold: null),
                             Cue(56.9f, "P_LookingAroundLoop", 0.55f, hold: null, fade: 0.3f),   // keeps looking about her the whole time the prompt is up
                             Cue(58f, "P_StandingIdle", hold: null, fade: 0.5f));
            a["C_Wheel"] = Person(onBoat, "Kapitan Ariston by the wheelhouse (1–4)", "Captain", XZ(-1.55f, DeckY, 1.4f), 10f, state: "C_Idle");
            a["C_Bow"] = Person(onBoat, "Kapitan Ariston @ bow (5, walks in)", "Captain", XZ(-0.45f, BowY, 4.85f), 70f);
            // 5 opens on a cut (CM_05_TwoShot), so he starts a few steps off: about 1.6 m in 3 s, a brisk version of his own
            // walk (a longer walk-in would have his feet slide), to beside her, turned to her
            Move(a["C_Bow"], true, K(58f, XZ(-0.95f, DeckY, 4.15f), 30f), K(60.2f, XZ(-0.7f, BowY, 4.6f), 45f), K(61f, XZ(-0.45f, BowY, 4.85f), 70f));
            Cues(a["C_Bow"], Cue(58f, "C_Walk", PaceFor(XZ(-0.95f, DeckY, 4.15f), XZ(-0.45f, BowY, 4.85f), 3f, RamonWalkPace), hold: "C_Idle"),
                             Cue(61f, "C_Idle", hold: null, fade: 0.35f));
            a["J_Work"] = Person(onBoat, "Kian stowing gear (1–5)", "Jun", XZ(-0.9f, DeckY, -3.6f), 90f, state: "J_StandingIdle");
            a["T_Work"] = Person(onBoat, "Jazon coiling rope (1–5)", "Tonyo", XZ(0.9f, DeckY, -4.6f), -90f, state: "T_StandingIdle");

            // The cabin (the vessel's deckhouse room, boat-local): in through the port aft door, over to the lower bunk
            // (aft starboard, head toward the aft wall), back out in 10.
            a["P_Cabin"] = Person(onBoat, "Player in cabin (6A walks in, 10 rushes out)", "Player", CabinDoorOut, Heading(CabinDoorOut, CabinDoorIn));
            Move(a["P_Cabin"], true,
                // 6A: she pushes the door open (Opening Door Inwards), walks through, turns and shuts it behind her
                K(88f, CabinDoorOut, Heading(CabinDoorOut, CabinDoorIn)), K(89.15f, Vector3.Lerp(CabinDoorOut, CabinDoorIn, 0.08f), Heading(CabinDoorOut, CabinDoorIn)),
                K(90.7f, CabinDoorIn, Heading(CabinDoorOut, CabinDoorIn)), K(92.45f, CabinDoorIn, Heading(CabinDoorOut, CabinDoorIn)),
                // over to the bunk, turns round and sits down on its edge (6A2: Stand To Sit; her hips settle 0.3 m back
                // onto the mattress, which is higher than the clip's seat, so she lifts a little as she sits)
                K(94.1f, CabinBunkStandSpot, Heading(CabinDoorIn, CabinBunkStandSpot)),
                KE(94.55f, CabinBunkStandSpot, new Vector3(0f, Heading(CabinBunkStandSpot, CabinDoorIn), 0f)),
                KE(95.2f, CabinBunkStandSpot, new Vector3(0f, Heading(CabinBunkStandSpot, CabinDoorIn), 0f)),
                KE(96.0f, CabinBunkStandSpot + Vector3.up * 0.21f, new Vector3(0f, Heading(CabinBunkStandSpot, CabinDoorIn), 0f)),
                KE(97.5f, CabinBunkStandSpot + Vector3.up * 0.21f, new Vector3(0f, Heading(CabinBunkStandSpot, CabinDoorIn), 0f)),
                // 10: sitting on the bunk's edge (the mattress is higher than Sit To Stand's seat: she perches, feet just off
                // the floor, and settles onto it as she rises; the bunk is behind her, so no nudging out of the ship here)
                KE(112f, CabinBunkSit, new Vector3(0f, Heading(CabinBunkSit, CabinDoorIn), 0f)),
                KE(113.1f, CabinBunkStand, new Vector3(0f, Heading(CabinBunkSit, CabinDoorIn), 0f)),
                K(113.3f, CabinBunkStand, Heading(CabinBunkStand, CabinDoorIn)),
                K(114.9f, CabinDoorIn, Heading(CabinBunkStand, CabinDoorIn)), K(115.5f, CabinDoorIn, Heading(CabinDoorIn, CabinDoorOut)),   // over to the door; she wrenches it open
                K(117.0f, CabinDoorOut, Heading(CabinDoorIn, CabinDoorOut)), K(118f, CabinDoorOut, Heading(CabinDoorIn, CabinDoorOut)));   // out onto the deck, looking about
            // her clips over those moves: walks paced to the keyframes; in 10 she gets up off the bunk (Sit To Stand), walks
            // to the door, pulls it open as she reaches it (Open Door Outwards, a little quick) and walks out
            Cues(a["P_Cabin"],
                Cue(88f, "P_OpenDoorInwards", 1f, hold: null),
                Cue(92.45f, "P_Walk", PaceFor(CabinDoorIn, CabinBunkStandSpot, 1.65f, WalkPace), fade: 0.3f),
                Cue(94.25f, "P_StandingIdle", hold: null, fade: 0.25f),
                Cue(94.55f, "P_StandToSit", hold: null, fade: 0.2f),
                Cue(112f, "P_SitToStand", hold: null),
                Cue(113.2f, "P_Walk", PaceFor(CabinBunkStand, CabinDoorIn, 1.6f, WalkPace), fade: 0.3f),
                Cue(114.7f, "P_OpenDoorOutwards", 1.5f, hold: null, fade: 0.2f),
                Cue(115.5f, "P_Walk", PaceFor(CabinDoorIn, CabinDoorOut, 1.5f, WalkPace), fade: 0.3f),
                Cue(117.0f, "P_NervousLook", hold: null, fade: 0.35f));   // out on deck: looking about her, scared
            // asleep on the lower bunk (Laying Sleeping lies her along -z, face up: head toward the aft wall), fitted onto the
            // mattress; then in 9 she wakes, sitting up in the bunk (Waking: sat up, legs along it, toward the foot end)
            a["P_Bed"] = Person(onBoat, "Player lying on the lower bunk (6B–8)", "Player", Cabin(BunkX, BunkMattress, BunkFootZ), 0f, 0f, Vector3.zero, "P_LayingSleeping");
            LayOn(a["P_Bed"], "P_LayingSleeping", BunkX * BoatScale, BunkMattress * BoatScale, BunkFootZ * BoatScale);
            a["P_SitUp"] = Person(onBoat, "Player waking on the bunk (9)", "Player", Cabin(BunkX, BunkMattress, BunkFootZ), 0f, 0f, Vector3.zero);
            LayOn(a["P_SitUp"], "P_Waking", BunkX * BoatScale, BunkMattress * BoatScale, BunkFootZ * BoatScale, BunkUpperUnderside * BoatScale + BunkRaise);
            Cues(a["P_SitUp"], Cue(108f, "P_Waking", 0.45f, hold: null));   // drawn out over the shot

            a["P_Rail"] = Person(onBoat, "Player at gunwale (11–12)", "Player", XZ(1.25f, DeckY, -3.8f), 90f, state: "P_StandingIdle");
            // 11: still looking about her, nervous (carried on from the cabin door); 12: as Kian runs up she looks round
            // once (Looking Around) and holds there
            Cues(a["P_Rail"], Cue(117f, "P_NervousLook", hold: null), Cue(124f, "P_LookingAround", 0.8f, hold: null, fade: 0.3f));
            // 11B / 11C (cutaways in the storm): Kapitan Ariston fighting the wheel; Kian and Jazon running aft
            a["C_Steer"] = Person(onBoat, "Kapitan Ariston at the wheel (11B)", "Captain", SteerFeet, 0f, 0f, Vector3.zero, "C_Steer");
            Cues(a["C_Steer"], Cue(SteerStart, "C_Steer", 1f, hold: null, fade: 0f));
            a["J_Run2"] = Person(onBoat, "Kian running aft (11C)", "Jun", XZ(-1.5f, DeckY, 1.0f), 180f, state: "J_Run");
            Move(a["J_Run2"], true, K(120.6f, XZ(-1.5f, DeckY, 1.0f), 180f), K(122.6f, XZ(-1.5f, DeckY, -1.6f), 180f));
            Cues(a["J_Run2"], Cue(120.6f, "J_Run", PaceFor(XZ(-1.5f, DeckY, 1.0f), XZ(-1.5f, DeckY, -1.6f), 2f, RunPace), hold: null));
            a["T_Run2"] = Person(onBoat, "Jazon running aft (11C)", "Tonyo", XZ(-1.4f, DeckY, 1.7f), 180f, state: "T_Run");
            Move(a["T_Run2"], true, K(120.6f, XZ(-1.4f, DeckY, 1.7f), 180f), K(122.6f, XZ(-1.4f, DeckY, -0.9f), 180f));
            Cues(a["T_Run2"], Cue(120.6f, "T_Run", PaceFor(XZ(-1.4f, DeckY, 1.7f), XZ(-1.4f, DeckY, -0.9f), 2f, RunPace), hold: null));

            a["J_Storm"] = Person(onBoat, "Kian runs in to warn player (12)", "Jun", XZ(0.7f, DeckY, -4.5f), 60f);
            Move(a["J_Storm"], true, K(124f, XZ(0.9f, DeckY, -5.1f), 20f), K(126f, XZ(0.7f, DeckY, -4.5f), 60f));
            // he runs in (paced to the keyframes; it's a short dash, so the run plays slow), then stands shouting
            Cues(a["J_Storm"], Cue(124f, "J_Run", PaceFor(XZ(0.9f, DeckY, -5.1f), XZ(0.7f, DeckY, -4.5f), 2f, RunPace), hold: "J_StandingIdle"),
                               Cue(126f, "J_StandingIdle", hold: null, fade: 0.3f));
            a["P_Run"] = Person(onBoat, "Player running forward to the lifeboat (13)", "Player", XZ(1.55f, DeckY, -0.9f), 0f, 1f);
            Move(a["P_Run"], true, K(129f, XZ(1.25f, DeckY, -3.8f), 20f), K(131f, XZ(1.55f, DeckY, -2.4f), 5f), K(134f, XZ(1.55f, DeckY, -0.9f), 0f));
            Cues(a["P_Run"], Cue(129f, "P_Run", PaceFor(XZ(1.25f, DeckY, -3.8f), XZ(1.55f, DeckY, -2.4f), 2f, RunPace)),
                             Cue(131f, "P_Run", PaceFor(XZ(1.55f, DeckY, -2.4f), XZ(1.55f, DeckY, -0.9f), 3f, RunPace)));
            a["T_AFrame"] = Person(onBoat, "Jazon at the lifeboat davit (13–15)", "Tonyo", XZ(1.45f, DeckY, 0.5f), -160f, state: "T_StandingIdle");
            // up onto the edge just forward of the davit's post (the vessel's wooden post at boat-local x 3.21, z -1.70),
            // facing outboard (toward 14's camera), the post on her right: on "Hold on!" Box Idle brings her right hand
            // onto it (≈0.17 m ahead, 0.35 m to her right, 1.0 m up), the post on the left of the frame
            a["P_Climb"] = Person(onBoat, "Player climbing into the lifeboat (14–15)", "Player", EdgeByPost, 0f, 0f, new Vector3(0f, 90f, 0f));
            // up onto the boat's edge: crouched on it, she stands (Standing Up), then holds there
            Cues(a["P_Climb"], Cue(134f, "P_StandingUp", 1.8f, hold: null), Cue(135.8f, "P_BoxIdle", hold: null, fade: 0.4f));   // "Hold on!" at 135.8: she grips

            a["P_Fall"] = Person(onBoat, "Player falling (16)", "Player", XZ(3.11f, -1.0f, -0.61f), 0f, 0f, new Vector3(0f, 90f, 0f));
            // Falling Into Pool topples her in (starting with her 0.78 m × 1.6 ≈ 1.25 m over its root): the root carries her
            // out and down from where she stood, facing outboard; no tumbling of the whole body any more
            Vector3 edge = a["P_Climb"].transform.localPosition;   // where she stood on the edge
            // Falling Into Pool carries its own drop: her hips go from ~1.9 m over the root to ~0.5 m by 1.5 s in, when
            // she hits the water. So the root reaches the surface then (142.5 s, with the splash, its sound and the jolt);
            // before that she is well clear of the waves, after it under them (the sea's tint over her is right then)
            Vector3 fallFrom = edge - Vector3.up * 1.25f, fallTo = new Vector3(5.6f, -1.0f, edge.z - 0.35f);
            Vector3 FallAt(float f, float y) { Vector3 v = Vector3.Lerp(fallFrom, fallTo, f); v.y = y; return v; }
            Move(a["P_Fall"], true, KE(141f, fallFrom, new Vector3(0f, 90f, 0f)),
                                    KE(142.5f, FallAt(0.85f, -0.45f), new Vector3(0f, 90f, 0f)),
                                    KE(144f, fallTo, new Vector3(0f, 90f, 0f)));
            Cues(a["P_Fall"], Cue(141f, "P_FallingIntoPool", hold: null));
            a["P_Under"] = Person(parent, "Player underwater: swims up, dragged down, sinks (17–20)", "Player", XZ(4f, -6f, -1f), 0f, 0f);
            // treading water, upright, fighting for the surface while the current drags her down; then limp, drifting down
            Move(a["P_Under"], false,
                KE(144f, XZ(4f, -6f, -1f), new Vector3(0f, 0f, 0f)),
                KE(149f, XZ(4f, -4.2f, -1f), new Vector3(-8f, 0f, 0f)),
                KE(151f, XZ(4f, -4.6f, -1f), new Vector3(12f, 0f, 10f)),
                KE(154f, XZ(4.4f, -9f, -1.4f), new Vector3(30f, 140f, 40f)),
                KE(163f, XZ(4.6f, -11.5f, -1.6f), new Vector3(60f, 200f, 30f)));
            Cues(a["P_Under"], Cue(144f, "P_TreadingWater", hold: null), Cue(154f, "FloatSwim", 0.5f, hold: null, fade: 1.2f));
            return a;
        }

        private static Dictionary<string, GameObject> BuildLights(Transform parent, Scene scene)
        {
            var l = new Dictionary<string, GameObject>();
            GameObject sun = null;
            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == "Directional Light") sun = go;
            if (sun == null)
            {
                sun = new GameObject("Directional Light", typeof(Light));
                sun.GetComponent<Light>().type = LightType.Directional;
            }
            sun.transform.rotation = Quaternion.Euler(18f, -20f, 0f);   // low golden-hour sun
            var sl = sun.GetComponent<Light>();
            sl.color = new Color(1f, 0.82f, 0.6f);
            sl.intensity = 1.2f;
            l["Sun_Day"] = sun;

            l["Moon_Night"] = DirLight(parent, "Moon_Night", Quaternion.Euler(40f, 150f, 0f), new Color(0.55f, 0.65f, 1f), 0.35f);
            l["Storm"] = DirLight(parent, "Storm_Ambient", Quaternion.Euler(60f, 120f, 0f), new Color(0.45f, 0.55f, 0.7f), 0.5f);
            l["Underwater"] = DirLight(parent, "Underwater", Quaternion.Euler(80f, 0f, 0f), new Color(0.3f, 0.55f, 0.75f), 0.6f);
            return l;
        }

        private static GameObject DirLight(Transform parent, string name, Quaternion rot, Color color, float intensity)
        {
            var go = new GameObject(name, typeof(Light));
            go.transform.SetParent(parent, false);
            go.transform.rotation = rot;
            var li = go.GetComponent<Light>();
            li.type = LightType.Directional;
            li.color = color;
            li.intensity = intensity;
            li.shadows = LightShadows.Soft;
            go.SetActive(false);
            return go;
        }

        // ─────────────────────────────────────────────
        // Cameras
        // ─────────────────────────────────────────────

        private struct ShotCam
        {
            public string Shot;
            public float Start, Duration;
            public CinemachineCamera Cam;
        }

        private static List<ShotCam> BuildCameras(Transform parent, Transform boat, Dictionary<string, GameObject> actors)
        {
            var list = new List<ShotCam>();

            // endPos / endLook: the camera eases from (pos, look) to them over the shot (dolly, push-in, tilt).
            // track: keep that stand-in framed as it moves. onBoat: ride with the rocking boat.
            // keys: a move through several points (curve: one smooth move; otherwise eased key to key, used for the Dutch roll).
            // rideOn: the camera hangs from that object (the swinging dinghy), positions given in world space at build time.
            void Add(string shot, string name, float start, float dur, Vector3 pos, Vector3 look, float fov, string noise = null,
                     Vector3? endPos = null, Vector3? endLook = null, string track = null, bool onBoat = false,
                     List<CutsceneKeyframes.Key> keys = null, bool curve = false, Transform rideOn = null,
                     string[] group = null, float[] weights = null, float framing = 0.5f, float screenX = 0f, float trackOffset = 1.3f, float screenY = -0.19f)
            {
                var go = new GameObject(name);
                go.transform.SetParent(rideOn != null ? rideOn : onBoat ? boat : parent, false);
                go.transform.position = pos;
                go.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
                var cam = go.AddComponent<CinemachineCamera>();
                cam.Lens.FieldOfView = fov;
                cam.Lens.NearClipPlane = 0.05f;
                cam.Lens.FarClipPlane = 3000f;
                if (!string.IsNullOrEmpty(noise))
                {
                    var profile = AssetDatabase.LoadAssetAtPath<NoiseSettings>(NoisePath + noise + ".asset");
                    if (profile != null)
                    {
                        var perlin = go.AddComponent<CinemachineBasicMultiChannelPerlin>();
                        perlin.NoiseProfile = profile;
                        perlin.AmplitudeGain = 0.6f;
                        perlin.FrequencyGain = 1f;
                    }
                }
                // every shot camera feels the jolts (CutsceneLightning's impulses)
                var listener = go.AddComponent<CinemachineImpulseListener>();
                listener.Gain = 1f;
                listener.UseCameraSpace = true;
                if (keys != null)
                {
                    go.AddComponent<CutsceneKeyframes>().EditorSetup(_director, onBoat, keys, curve);
                }
                else if (endPos.HasValue || endLook.HasValue)
                {
                    var ends = new List<CutsceneKeyframes.Key>
                    {
                        new CutsceneKeyframes.Key { time = start, position = pos, aim = true, lookAt = look },
                        new CutsceneKeyframes.Key { time = start + dur, position = endPos ?? pos, aim = true, lookAt = endLook ?? look },
                    };
                    go.AddComponent<CutsceneKeyframes>().EditorSetup(_director, onBoat, ends);
                }
                if (group != null)
                {
                    // dialogue: follow the people in the exchange (their heads) as a group, zoomed to fit, framed high so
                    // faces stay clear of the dialogue box at the bottom of the screen; the speaker weighs most
                    var tg = new GameObject("TG_" + name).AddComponent<CinemachineTargetGroup>();
                    tg.transform.SetParent(go.transform.parent, false);
                    for (int i = 0; i < group.Length; i++)
                        if (actors.TryGetValue(group[i], out GameObject member) && member != null)
                            tg.AddMember(HeadAnchor(member), weights != null && i < weights.Length ? weights[i] : 1f, 0.35f);
                    cam.Target.TrackingTarget = tg.transform;
                    var composer = go.AddComponent<CinemachineRotationComposer>();
                    composer.Damping = new Vector2(0.3f, 0.3f);
                    // Cinemachine's screen y runs DOWN from the centre: negative puts the faces in the upper part of the frame,
                    // over the dialogue box (which covers the bottom third and a name tag above it)
                    var comp = composer.Composition; comp.ScreenPosition = new Vector2(screenX, screenY); composer.Composition = comp;
                    if (group.Length > 1)
                    {
                    var gf = go.AddComponent<CinemachineGroupFraming>();
                    gf.FramingMode = CinemachineGroupFraming.FramingModes.HorizontalAndVertical;
                    gf.FramingSize = framing;
                    gf.SizeAdjustment = CinemachineGroupFraming.SizeAdjustmentModes.ZoomOnly;
                    gf.LateralAdjustment = CinemachineGroupFraming.LateralAdjustmentModes.ChangeRotation;
                    gf.CenterOffset = new Vector2(screenX, screenY);
                    gf.FovRange = new Vector2(18f, 65f);
                    gf.Damping = 0.5f;
                    }   // one face (an over-the-shoulder): the lens stays as set, only the aim follows the head
                }
                else if (track != null && actors.TryGetValue(track, out GameObject target) && target != null)
                {
                    cam.Target.TrackingTarget = target.transform;
                    var composer = go.AddComponent<CinemachineRotationComposer>();
                    composer.Damping = new Vector2(0.4f, 0.4f);
                    composer.TargetOffset = new Vector3(0f, trackOffset, 0f);   // people: frame the head and shoulders, not the feet (objects pass 0)
                    var comp = composer.Composition; comp.ScreenPosition = new Vector2(0f, trackOffset > 0.5f ? -0.14f : 0f); composer.Composition = comp;   // people sit high in the frame: the dialogue box covers the bottom third
                }
                list.Add(new ShotCam { Shot = shot, Start = start, Duration = dur, Cam = cam });
            }

            const string mild = "Handheld_normal_mild", strong = "Handheld_normal_strong";

            // Prologue
            // Just under the surface, like the storyboard: the sky through the water at the top, the
            // waterline across the frame, the sunken kingdom below.
            // Each narration line gets the image that carries it, and the close-ups do the emphasis.
            // 0A "the ocean breathed as a single living entity": high over the Realm down the avenue to the temple...
            Add("0A", "CM_00A_Underwater", 0f, 5.5f, M(0f, 27f, 112f), M(0f, -2f, 0f), 55f,
                endPos: M(0f, 24f, 97f), endLook: M(0f, -2f, -2f));
            // ...then in close on what is alive at its heart: the Heart of the Sea, glowing among its crystals (held for the line).
            Add("0A", "CM_00A2_HeartCU", 5.5f, 2.5f, M(0f, 3.4f, -10.2f), M(0f, 3.0f, -15f), 32f,
                endPos: M(0f, 3.3f, -11.4f));
            // 0B-1 "Amansinaya's exhalations shaped the tides": close on a guardian's trident, the currents and light moving past it.
            Add("0B-1", "CM_00B1_Tides", 8f, 4.5f, M(-10.5f, 10.5f, 26.5f), M(-14.3f, 12.3f, 20.4f), 30f,
                endPos: M(-11.3f, 11.2f, 25.8f), endLook: M(-14.4f, 12.9f, 20.2f));   // on the trident beside the guardian, not its faceless head
            // 0B-2 "Bathala's gaze stitched the sky to the waterline": inside the temple, tilting up into the rose-window dome and the light.
            Add("0B-2", "CM_00B2_SkyWaterline", 12.5f, 4.5f, M(0f, 2.5f, -7f), M(0f, 6f, -13f), 55f,
                endPos: M(0f, 2.3f, -7.5f), endLook: M(0f, 17f, -10f));
            // 0C-1 "the ancient pacts of gratitude frayed": the Heart again, locked, as the water turns murky round it and its glow goes out.
            Add("0C-1", "CM_00C1_Decay", 17f, 4f, M(0f, 3.5f, -10.8f), M(0f, 3.0f, -15f), 34f);
            // 0C-2 "fishermen forgot to whisper thanks": close on a baited hook sinking into the Realm, the bancas dark overhead.
            Add("0C-2", "CM_00C2_Fishers", 21f, 3.5f, new Vector3(_hookAt.x + 0.9f, MaguayanOrigin.y + 12.5f, _hookAt.z - 2.6f), _hookAt + Vector3.up * -12f, 35f, track: "Hook_0C2", trackOffset: 0.2f);
            // 0C-3 "nets dragged across ancestral beds": from the lane east of the west village, looking up at the net as it
            // scrapes over the houses' roofs (clear of House_07, whose walls run x -82 … -62)
            Add("0C-3", "CM_00C3_EmptyNet", 24.5f, 4.5f, M(-58f, 9f, 20f), M(-71f, 13f, 30f), 42f, track: "Net_Dragging", trackOffset: 0f);
            // 0D → 1 in two parts joined inside the silt (the Realm lies 95 m behind the boat, too far for one move):
            // (a) over the silted avenue end, rising until the frame is nothing but murk; (b) cut, unseen in that murk, to
            // open water under the ship: up toward its hull (held there for the line at 36 s), then through the surface to
            // low behind the boat (the fog clears as the camera breaks the surface: CutsceneEnvironment follows its height).
            CutsceneKeyframes.Key RK(float t, Vector3 at, Vector3 look) => new CutsceneKeyframes.Key { time = t, position = at, aim = true, lookAt = look };
            Add("0D", "CM_00D_Silt", 29f, 4.6f, M(0f, 9f, 66f), M(0f, 1f, 84f), 50f,
                keys: new List<CutsceneKeyframes.Key>
                {
                    RK(29f, M(0f, 9f, 66f), M(0f, 1f, 84f)),          // down at the silted avenue end
                    RK(33.6f, M(0f, 25f, 76f), M(0f, 17f, 100f)),     // up into the brown, away from the city
                }, curve: true);
            // (b) ends on the hull, dark against the lit surface; the myth gives way to the present with a slow
            // cross-dissolve (IntroCutsceneDirector, at 36.45 s) onto shot 1 above the water: no camera crossing the
            // surface, whose underside reads badly
            Add("0D", "CM_00D_Rise", 33.6f, 2.85f, new Vector3(2.2f, -12f, -30f), new Vector3(0f, -2f, -10f), 50f,
                keys: new List<CutsceneKeyframes.Key>
                {
                    RK(33.6f, new Vector3(2.2f, -12f, -30f), new Vector3(0f, -2f, -10f)),
                    RK(36.0f, new Vector3(1.7f, -5.5f, -24f), new Vector3(0f, -0.8f, -7f)),     // held: the hull dark against the lit surface, 12 m off its stern
                    RK(36.45f, new Vector3(1.65f, -5.1f, -23.6f), new Vector3(0f, -0.6f, -7f)), // drifting up a little as it dissolves
                }, curve: true);

            // Act 1 (bow)
            float headBow = BowY + 1.5f, headDeck = DeckY + 1.6f;   // her eye line on the foredeck
            Add("1", "CM_01_Establish", 36.45f, 9.55f, new Vector3(1.5f, 2.2f, -38f), new Vector3(0f, 2.5f, 0f), 50f, mild, endPos: new Vector3(1.2f, 2.4f, -26f));
            // 2: a slow ~15° orbit round the boat's front quarter, from high up
            var orbit = new List<CutsceneKeyframes.Key>();
            for (int i = 0; i <= 4; i++)
            {
                float a = Mathf.Lerp(52f, 37f, i / 4f) * Mathf.Deg2Rad;
                orbit.Add(new CutsceneKeyframes.Key { time = 46f + i * 1.5f, position = S3(Mathf.Cos(a) * 22.8f, Mathf.Lerp(11f, 10.2f, i / 4f), Mathf.Sin(a) * 22.8f), aim = true, lookAt = S3(0f, 2f, 0f) });
            }
            Add("2", "CM_02_HighQuarter", 46f, 6f, orbit[0].position, S3(0f, 2f, 0f), 40f, keys: orbit, curve: true);
            Add("3-4", "CM_03_PlayerCU", 52f, 4.9f, XZ(0.95f, headBow + 0.15f, 6.2f), XZ(0.5f, headBow - 0.05f, 4.9f), 30f, mild,
                endPos: XZ(0.85f, headBow + 0.1f, 5.95f), onBoat: true);   // inboard of the bow bulwark, over the windlass
            // 4 (the name modal, held at 57.5 s): from lower, her on the left third of the frame; the modal sits on the right, no overlay
            Add("3-4", "CM_04_NameHold", 56.9f, 1.1f, XZ(0.9f, BowY + 1.05f, 6.15f), XZ(0.5f, headBow, 4.85f), 32f, mild, onBoat: true,
                group: new[] { "P_Bow" }, screenX: -0.21f, screenY: -0.02f);
            Add("5", "CM_05_TwoShot", 58f, 3f, XZ(4.0f, headBow + 2.6f, 6.5f), XZ(0.2f, headBow - 0.5f, 4.75f), 40f, mild, track: "C_Bow", onBoat: true);   // high off the starboard bow, over the foredeck skylight
            Add("5", "CM_05_OTS_Captain", 61f, 8f, XZ(1.25f, headBow - 0.15f, 5.35f), XZ(-0.45f, headBow, 4.85f), 35f, mild, onBoat: true,
                group: new[] { "C_Bow" }, framing: 0.3f, screenX: 0.12f);   // past her shoulder (frame left) onto his face (parked at 65 s)
            Add("5", "CM_05_OTS_Player", 69f, 8f, XZ(-1.2f, headBow - 0.15f, 5.35f), XZ(0.5f, headBow, 4.85f), 35f, mild, onBoat: true,
                group: new[] { "P_Bow" }, framing: 0.3f, screenX: -0.12f);   // past his shoulder (frame right) onto her face (parked at 73 s)
            Add("5", "CM_05_Wide_Island", 77f, 8f, XZ(0.02f, headBow + 0.25f, 4.3f), XZ(0f, headBow - 1.1f, 6.5f), 58f, mild, onBoat: true);   // from behind them (nothing in front to hide either), out over the bow to the sea he thanks (parked at 81 s)
            Add("5", "CM_05_Outro", 85f, 3f, XZ(4.0f, headBow + 2.6f, 6.5f), XZ(0.2f, headBow - 0.5f, 4.75f), 40f, mild, onBoat: true,
                group: new[] { "C_Bow", "P_Bow" }, framing: 0.35f, screenY: -0.08f);

            // Act 2 (the cabin set, cabin-2.blend; points in its own space: the doorway at x -0.2 on the y -2 wall, the bed
            // against the +x wall with its pillow at +y, the windows at the far +y end; cameras ride with the boat)
            // 6A: from the corner by the bed, looking across the room to the doorway as she comes in
            Add("6A", "CM_06A_Cabin", 88f, 6.5f, Cabin(-0.35f, 1.5f, 2.3f), Cabin(-1.0f, 1.15f, -0.3f), 62f, track: "P_Cabin", onBoat: true);   // from forward, over the crates, to the door
            // 6A2: a 50mm (27°) front view of her sitting down on the bunk's edge, from the doorway side she faces
            {
                // her face stays about here as she sits (Stand To Sit lowers her as the root lifts onto the mattress)
                Vector3 face = CabinBunkStandSpot + new Vector3(0.21f, 1.25f, -0.10f);
                Vector3 toDoor = CabinDoorIn - CabinBunkStandSpot; toDoor.y = 0f; toDoor.Normalize();
                Vector3 eye = face + toDoor * 1.6f - Vector3.up * 0.03f;
                Add("6A2", "CM_06A2_SitDown", 94.5f, 3f, eye, face - Vector3.up * 0.12f, 27f, mild, onBoat: true);
            }
            // 6B: high over the bed, pushing in as she settles
            Add("6B", "CM_06B_Bed", 97.5f, 7.5f, Cabin(-0.25f, 1.18f, 0.2f), Cabin(0.72f, 1.0f, -0.55f), 50f,
                endPos: Cabin(0.0f, 1.12f, -0.15f), onBoat: true);   // low, in under the upper bunk, pushing in

            // Act 3
            Add("8", "CM_08_Panic", 105f, 3f, Cabin(0.16f, 1.2f, -0.42f), Cabin(0.69f, 1.08f, -0.78f), 38f, strong, onBoat: true,
                group: new[] { "P_Bed" }, screenY: -0.03f);   // from beside the bunk, her whole face held in frame (the aim follows her head)   // low, close on her face on the pillow
            // 9: an extreme close-up of her face, from the front, as she wakes sitting up in the bunk (she faces the bunk's
            // foot end, +z); aimed at the base of her head so her face sits high, over the dialogue box; a slight roll
            // with the ship. Placed from her head in the Waking pose (LayOn put her HeadAnchor on it).
            {
                Vector3 head = Cabin(BunkX, BunkMattress + 0.35f, -0.6f);
                if (actors.TryGetValue("P_SitUp", out GameObject waking) && waking != null && waking.transform.Find("HeadAnchor") != null)
                    head = boat.InverseTransformPoint(waking.transform.Find("HeadAnchor").position);
                // the anchor is the head bone's base; her (big, chibi) face is centred ~0.2 m above it
                Vector3 eye = head + new Vector3(0f, 0.2f, 0.55f), aim = head + new Vector3(0f, 0.16f, 0f);
                var ecu = new List<CutsceneKeyframes.Key>();
                float[] rolls = { 0f, 2f, -2f, 2f, -1.5f };
                for (int i = 0; i < rolls.Length; i++)
                    ecu.Add(new CutsceneKeyframes.Key { time = 108f + i, position = eye, aim = true, lookAt = aim, roll = rolls[i] });
                Add("9", "CM_09_FaceECU", 108f, 4f, eye, aim, 34f, null, onBoat: true, keys: ecu);   // no handheld shake this tight: the roll carries it
            }
            // 10: behind her across the room, following her to the door and out onto the deck
            // from beside the bunk's open side (clear of its end frame), on her getting up off the edge, then after her to the door
            Add("10", "CM_10_CabinDoor", 112f, 6f, Cabin(0.0f, 1.4f, 0.55f), Cabin(0.44f, 1.0f, -0.5f), 60f, strong,
                endPos: Cabin(-0.1f, 1.45f, 0.3f), track: "P_Cabin", onBoat: true);
            Add("11", "CM_11_Storm", 118f, 6f, XZ(0.45f, headDeck + 0.45f, -3.45f), XZ(8f, 0.4f, -4.5f), 50f, strong,
                endPos: XZ(0.58f, headDeck + 0.4f, -3.4f), endLook: XZ(8f, 0.1f, -4.4f), onBoat: true, track: "P_Rail");   // behind her, over her shoulder, out to the storm (rides the roll with her)
            // 11B / 11C: cutaways inside 11 (BuildTimeline splits 11 around them): Kapitan Ariston fighting the wheel, from
            // front-left of him in the wheelhouse; then Kian and Jazon running aft down the port deck toward the camera
            Add("11B", "CM_11B_Wheel", SteerStart, 1.4f, SteerFeet + new Vector3(-0.8f, 1.3f, 0.95f), SteerFeet + new Vector3(0f, 1.18f, 0.08f), 45f, strong,
                onBoat: true);   // through the wheel's rim onto his face (his head ~1.2 m up)
            Add("11C", "CM_11C_CrewRun", 121.0f, 1.4f, XZ(-1.0f, headDeck + 0.05f, -2.5f), XZ(-1.45f, headDeck - 0.25f, 0f), 45f, strong,
                onBoat: true, group: new[] { "J_Run2", "T_Run2" }, framing: 0.6f, screenY: 0f);
            // 12: over Kian's shoulder, then a short dolly back to a two-shot of them
            Add("12", "CM_12_OTS_Crew", 124f, 5f, XZ(0.25f, headDeck + 0.1f, -4.9f), XZ(1.25f, headDeck - 0.1f, -3.8f), 40f, strong,
                endPos: XZ(2.4f, headDeck + 0.25f, -5.9f), endLook: XZ(0.95f, headDeck - 0.3f, -4.15f), onBoat: true,
                group: new[] { "J_Storm", "P_Rail" }, weights: new[] { 1f, 0.6f }, framing: 0.5f);   // Kian shouting at her
            // 13: a close-up on a 50mm lens (27° vertical) from in front of her, travelling backward ahead of her as she runs
            // for the lifeboat, her face held high in frame; it keeps ~1.6 m ahead along her path (rail → lifeboat)
            {
                const float ahead = 0.9f;   // model units (×1.8 ≈ 1.6 m)
                float camY = headDeck - 0.05f, aimY = headDeck - 0.12f;
                CutsceneKeyframes.Key RunCam(float t, float x, float z, float dx, float dz)
                    => new CutsceneKeyframes.Key { time = t, position = XZ(x + dx * ahead, camY, z + dz * ahead), aim = true, lookAt = XZ(x, aimY, z) };
                var runKeys = new List<CutsceneKeyframes.Key>
                {
                    RunCam(129f, 1.25f, -3.8f, 0.21f, 0.98f),   // her heading 20° → 5° → 0°: the camera stays on her line, ahead
                    RunCam(131f, 1.55f, -2.4f, 0.09f, 1f),
                    RunCam(134f, 1.55f, -0.9f, 0f, 1f),
                };
                Add("13", "CM_13_RunCloseUp", 129f, 5f, runKeys[0].position, runKeys[0].lookAt, 27f, strong,
                    onBoat: true, keys: runKeys, curve: true, track: "P_Run");
            }
            // 14: the camera hangs with the swinging dinghy, looking up at her at the rail
            actors.TryGetValue("Davit_Pivot", out GameObject davitGo);
            Add("14", "CM_14_FromDinghy", 134f, 4f, S3(2.85f, 1.25f, -1.0f), XZ(1.75f, DeckY + 1.75f, -0.35f), 55f, strong, onBoat: true,
                rideOn: davitGo != null ? davitGo.transform : null, group: new[] { "P_Climb", "T_AFrame" }, weights: new[] { 1f, 0.7f }, framing: 0.5f);   // her at the rail, Jazon shouting behind her
            Add("15", "CM_15_RopeECU", 138f, 3f, DavitHook + S3(0.45f, -0.4f, 0.6f), DavitHook + S3(0f, -0.35f, 0f), 38f, onBoat: true);
            Add("16", "CM_16_HighDown", 141f, 3f, XZ(3.3f, DeckY + 3.6f, 1.7f), XZ(3.11f, 0f, -0.92f), 50f, track: "P_Fall");   // outboard, clear of the davit
            Add("17", "CM_17_UnderUp", 144f, 5f, XZ(4f, -11f, -5f), XZ(4f, -2f, 0f), 55f,
                endPos: XZ(4f, -10f, -6f), track: "P_Under");
            Add("18", "CM_18_Legs", 149f, 2f, XZ(5.2f, -5f, -1f), XZ(4f, -5f, -1f), 45f, track: "P_Under");
            Add("18", "CM_18_Below", 151f, 3f, XZ(4f, -17f, -1.5f), XZ(4f, -5f, -1f), 55f, track: "P_Under");
            // Third person (no point-of-view shots): beside and below her as she sinks, the light shrinking above.
            Add("19-20", "CM_19_Sinking", 154f, 9f, XZ(5.6f, -12f, -3.8f), XZ(4.3f, -3f, -0.6f), 60f,
                endPos: XZ(6.2f, -14f, -4.6f), track: "P_Under");
            return list;
        }

        /// <summary>The provided panoramic sky ("free-skybox-basic-sky") as the scene's skybox.</summary>
        private static Material SetupSkybox()
        {
            var importer = AssetImporter.GetAtPath(SkyTexturePath) as TextureImporter;
            if (importer != null && (importer.maxTextureSize != 4096 || importer.mipmapEnabled || importer.wrapModeV != TextureWrapMode.Clamp))
            {
                importer.maxTextureSize = 4096;          // 6144 source; 4K is plenty and kinder to phones
                importer.mipmapEnabled = false;
                importer.wrapModeU = TextureWrapMode.Repeat;
                importer.wrapModeV = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SkyTexturePath);
            if (tex == null) { Debug.LogWarning($"[IntroCutsceneBuilder] Missing {SkyTexturePath}; keeping the default sky."); return RenderSettings.skybox; }
            Directory.CreateDirectory(Path.GetDirectoryName(SkyMaterialPath));
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SkyMaterialPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Skybox/Panoramic"));
                AssetDatabase.CreateAsset(mat, SkyMaterialPath);
            }
            mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Mapping")) mat.SetFloat("_Mapping", 1f);       // latitude-longitude layout
            if (mat.HasProperty("_ImageType")) mat.SetFloat("_ImageType", 0f);   // 360°
            if (mat.HasProperty("_Exposure")) mat.SetFloat("_Exposure", 1f);
            if (mat.HasProperty("_Rotation")) mat.SetFloat("_Rotation", SkyRotation);
            EditorUtility.SetDirty(mat);
            RenderSettings.skybox = mat;
            DynamicGI.UpdateEnvironment();
            return mat;
        }

        private static Camera SetupMainCamera(Scene scene, out CinemachineBrain brain)
        {
            Camera main = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                main = go.GetComponentInChildren<Camera>(true);
                if (main != null && main.CompareTag("MainCamera")) break;
            }
            if (main == null)
            {
                var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                go.tag = "MainCamera";
                main = go.GetComponent<Camera>();
            }
            main.farClipPlane = 3000f;
            main.nearClipPlane = 0.05f;
            // the stylized sea reads the depth texture (turquoise shallows and foam against the hull)
            var camData = main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>()
                          ?? main.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            camData.requiresDepthOption = UnityEngine.Rendering.Universal.CameraOverrideOption.On;
            brain = main.GetComponent<CinemachineBrain>();
            if (brain == null) brain = main.gameObject.AddComponent<CinemachineBrain>();
            return main;
        }

        // ─────────────────────────────────────────────
        // Timeline
        // ─────────────────────────────────────────────

        private static PlayableDirector BuildTimeline(CinemachineBrain brain, List<ShotCam> shots, Dictionary<string, GameObject> actors)
        {
            Directory.CreateDirectory(TimelineFolder);
            if (AssetDatabase.LoadAssetAtPath<TimelineAsset>(TimelinePath) != null) AssetDatabase.DeleteAsset(TimelinePath);
            var timeline = ScriptableObject.CreateInstance<TimelineAsset>();
            AssetDatabase.CreateAsset(timeline, TimelinePath);
            timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
            timeline.fixedDuration = TimelineLength;

            var director = _director;
            director.playableAsset = timeline;
            director.playOnAwake = true;
            director.extrapolationMode = DirectorWrapMode.Hold;
            director.timeUpdateMode = DirectorUpdateMode.GameTime;

            // Cameras
            var camTrack = timeline.CreateTrack<CinemachineTrack>(null, "Cameras");
            var pieces = new List<(ShotCam s, float start, float end)>();
            foreach (ShotCam s in shots)
            {
                float a0 = s.Start, end = s.Start + s.Duration;
                var inside = new List<ShotCam>();
                foreach (ShotCam o in shots)
                    if (o.Cam != s.Cam && o.Start > s.Start + 0.01f && o.Start + o.Duration < end - 0.01f) inside.Add(o);
                inside.Sort((x, y) => x.Start.CompareTo(y.Start));
                foreach (ShotCam o in inside) { if (o.Start > a0) pieces.Add((s, a0, o.Start)); a0 = Mathf.Max(a0, o.Start + o.Duration); }
                if (inside.Count > 0) Debug.Log($"[IntroCutsceneBuilder] {s.Cam.name} split around {string.Join(", ", inside.ConvertAll(o => o.Cam.name))}.");
                if (end > a0) pieces.Add((s, a0, end));
            }
            foreach (var (s, pStart, pEnd) in pieces)
            {
                TimelineClip clip = camTrack.CreateClip<CinemachineShot>();
                clip.start = pStart;
                clip.duration = pEnd - pStart;
                clip.displayName = $"{s.Shot}  {s.Cam.name}";
                var shot = (CinemachineShot)clip.asset;
                shot.DisplayName = s.Cam.name;
                shot.VirtualCamera.exposedName = GUID.Generate().ToString();
                director.SetReferenceValue(shot.VirtualCamera.exposedName, s.Cam);
            }
            director.SetGenericBinding(camTrack, brain);

            // Who/what is visible when (seconds). Matches the shot list's timecodes.
            var ranges = new (string key, float start, float end)[]
            {
                ("Sun_Day", 36.45f, 88f), ("Maguayan_Set", 0f, 36.5f), ("Ocean_Underside", 36.45f, 163f), ("Fishers_0C", 21f, 29f), ("Hook_0C2", 21f, 24.5f), ("Net_Dragging", 24.5f, 29f), ("Underwater", 33.6f, 36.45f), ("Heart_Glow", 0f, 29f), ("Life_Fish", 0f, 20f), ("Life_Wanderers", 0f, 22f), ("Life_Merfolk", 0f, 24.5f), ("GodRays_0A", 0f, 26f), ("Sea_Calm", 29f, 105f), ("Sea_Storm", 105f, 163f), ("Moon_Night", 88f, 105f), ("Storm", 105f, 144f), ("Underwater", 144f, 163f),
                ("P_Bow", 36f, 88f), ("C_Wheel", 36f, 58f), ("C_Bow", 58f, 88f), ("J_Work", 36f, 88f), ("T_Work", 36f, 88f),
                ("P_Cabin", 88f, 97.5f), ("P_Cabin", 112f, 118f),
                ("P_Bed", 97.5f, 108f), ("P_SitUp", 108f, 112f),
                ("P_Rail", 118f, 129f), ("C_Steer", 119.6f, 121f), ("J_Run2", 120.6f, 122.6f), ("T_Run2", 120.6f, 122.6f), ("J_Storm", 124f, 129f),
                ("P_Run", 129f, 134f), ("T_AFrame", 129f, 144f), ("P_Climb", 134f, 141f),
                ("P_Fall", 141f, 144f), ("P_Under", 144f, 163f),
                ("Dinghy_Hanging", 0f, 141f), ("Dinghy_Dropped", 141f, 163f),
                ("Rope_Intact", 0f, 139.5f), ("Rope_Snapped", 139.5f, 163f), ("Rope_Lower", 139.5f, 141f),
            };
            var tracks = new Dictionary<string, ActivationTrack>();
            var all = new List<(string key, float start, float end)>(ranges);
            all.AddRange(EffectRanges);
            foreach (var r in all)
            {
                if (!actors.TryGetValue(r.key, out GameObject target) || target == null)
                {
                    Debug.LogWarning($"[IntroCutsceneBuilder] No object for '{r.key}'.");
                    continue;
                }
                if (!tracks.TryGetValue(r.key, out ActivationTrack track))
                {
                    track = timeline.CreateTrack<ActivationTrack>(null, r.key);
                    track.postPlaybackState = ActivationTrack.PostPlaybackState.LeaveAsIs;
                    director.SetGenericBinding(track, target);
                    tracks[r.key] = track;
                }
                TimelineClip c = track.CreateDefaultClip();
                c.start = r.start;
                c.duration = r.end - r.start;
                c.displayName = "Active";
            }

            EditorUtility.SetDirty(timeline);
            AssetDatabase.SaveAssets();
            return director;
        }

        // ─────────────────────────────────────────────
        // UI
        // ─────────────────────────────────────────────

        private static void BuildUI(PlayableDirector director)
        {
            var titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath);
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath);
            var italicFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ItalicFontPath);
            var displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DisplayFontPath);
            var titleMat = AssetDatabase.LoadAssetAtPath<Material>(TitleMaterialPath);
            var bodyMat = AssetDatabase.LoadAssetAtPath<Material>(BodyMaterialPath);
            var modalSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ModalSpritePath);
            var filled = AssetDatabase.LoadAssetAtPath<Sprite>(FilledSpritePath);
            var empty = AssetDatabase.LoadAssetAtPath<Sprite>(EmptySpritePath);

            // Canvas
            var canvasGo = new GameObject("CutsceneUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(_root, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;   // under the dialogue system (10), so lines read on black
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform ui = canvasGo.transform;

            // Captions — free text (narration / whisper / title)
            var free = new GameObject("Captions_Free", typeof(RectTransform), typeof(CanvasGroup));
            free.transform.SetParent(ui, false);
            Stretch(free.transform);
            TMP_Text freeText = Text(free.transform, "Text", "", italicFont != null ? italicFont : bodyFont, null, 40f, new Vector2(0f, -330f), new Vector2(1500f, 240f));
            freeText.textWrappingMode = TextWrappingModes.Normal;
            freeText.color = new Color(0.98f, 0.96f, 0.9f, 1f);

            // Captions — boxed (dialogue / shout / loudhailer)
            var boxed = new GameObject("Captions_Box", typeof(RectTransform), typeof(CanvasGroup));
            boxed.transform.SetParent(ui, false);
            Stretch(boxed.transform);
            Image box = NewImage(boxed.transform, "Box", empty, new Color(0.01f, 0.08f, 0.13f, 0.82f));
            box.type = Image.Type.Sliced;
            Center(box.rectTransform, new Vector2(0f, -390f), new Vector2(1400f, 190f));
            TMP_Text speaker = Text(box.transform, "Speaker", "", titleFont, titleMat, 32f, new Vector2(-480f, 58f), new Vector2(400f, 50f));
            speaker.alignment = TextAlignmentOptions.Left;
            TMP_Text boxText = Text(box.transform, "Text", "", bodyFont, bodyMat, 34f, new Vector2(0f, -18f), new Vector2(1300f, 110f));
            boxText.alignment = TextAlignmentOptions.TopLeft;
            boxText.textWrappingMode = TextWrappingModes.Normal;

            var captions = canvasGo.AddComponent<CutsceneCaptionUI>();
            captions.EditorSetup(free.GetComponent<CanvasGroup>(), freeText, boxed.GetComponent<CanvasGroup>(), box, speaker, boxText);

            // Blackout (above captions, under the modal)
            Image black = NewImage(ui, "Blackout", null, Color.black);
            Stretch(black.transform);
            black.raycastTarget = false;
            var blackGroup = black.gameObject.AddComponent<CanvasGroup>();
            blackGroup.alpha = 1f;
            blackGroup.blocksRaycasts = false;
            // The title card draws over the blackout. (Lines use the dialogue box, whose canvas sits above this one.)
            free.transform.SetAsLastSibling();
            boxed.transform.SetAsLastSibling();

            // Name modal
            var modalRoot = new GameObject("NameModal", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            modalRoot.transform.SetParent(ui, false);
            Stretch(modalRoot.transform);
            var modalCanvas = modalRoot.GetComponent<Canvas>();
            modalCanvas.overrideSorting = true;
            modalCanvas.sortingOrder = 60;   // above the dialogue system (10)
            Image dim = NewImage(modalRoot.transform, "Dim", null, new Color(0f, 0f, 0f, 0f));   // no overlay: only there to catch taps outside the modal
            Stretch(dim.transform);
            dim.raycastTarget = true;
            Image panel = NewImage(modalRoot.transform, "Panel", modalSprite, Color.white);
            Center(panel.rectTransform, new Vector2(0f, 40f), new Vector2(620f, 620f));
            // on the right of the frame; she is on the left third (CM_04_NameHold)
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(0.72f, 0.5f);
            panel.rectTransform.anchoredPosition = new Vector2(0f, 10f);
            panel.preserveAspect = true;
            panel.raycastTarget = true;
            panel.gameObject.AddComponent<FitInsideParent>();
            TMP_Text title = Text(panel.transform, "Title", "WHAT IS YOUR NAME?", displayFont != null ? displayFont : titleFont, null, 50f, new Vector2(0f, 170f), new Vector2(520f, 80f));
            title.characterSpacing = 4f;
            TMP_InputField input = NameInput(panel.transform, titleFont, titleMat, new Vector2(0f, 30f), new Vector2(460f, 84f));
            Button confirm = Pill(panel.transform, "Btn_Confirm", "CONFIRM", filled, titleFont, titleMat, new Vector2(0f, -130f), new Vector2(360f, 84f), 32f);
            var modal = modalRoot.AddComponent<CutsceneNameModal>();
            modal.EditorSetup(modalRoot, input, confirm);
            modalRoot.transform.SetAsLastSibling();
            modalRoot.SetActive(false);

            // Gear (top-right, same size and row as the dialogue HUD buttons) on its own canvas above the
            // dialogue system (10), so it stays tappable over the full-screen dialogue panel.
            var gearCanvasGo = new GameObject("GearCanvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            gearCanvasGo.transform.SetParent(ui, false);
            Stretch(gearCanvasGo.transform);
            var gearCanvas = gearCanvasGo.GetComponent<Canvas>();
            gearCanvas.overrideSorting = true;
            gearCanvas.sortingOrder = 20;
            Image gearImg = NewImage(gearCanvasGo.transform, "Btn_Settings", AssetDatabase.LoadAssetAtPath<Sprite>(SettingsIconPath), Color.white);
            var gearRt = gearImg.rectTransform;
            gearRt.anchorMin = gearRt.anchorMax = new Vector2(1f, 1f);
            gearRt.pivot = new Vector2(0.5f, 0.5f);
            gearRt.anchoredPosition = new Vector2(-111f, -69f);   // mirrors the Review button (111, -69) on the left
            gearRt.sizeDelta = new Vector2(78f, 78f);
            gearImg.preserveAspect = true;
            gearImg.raycastTarget = true;
            var gear = gearImg.gameObject.AddComponent<Button>();
            gear.targetGraphic = gearImg;
            if (gearImg.sprite == null) Debug.LogWarning("[IntroCutsceneBuilder] icon_settings.png not found / not a sprite; the gear has no icon.");

            // The game's Settings modal on its own overlay canvas, like the main menu does.
            SettingsModalUI settings = null;
            var settingsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPrefabPath);
            if (settingsPrefab != null)
            {
                var sc = new GameObject("SettingsCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                sc.transform.SetParent(_root, false);
                var scCanvas = sc.GetComponent<Canvas>();
                scCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                scCanvas.sortingOrder = 200;
                var scScaler = sc.GetComponent<CanvasScaler>();
                scScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scScaler.referenceResolution = new Vector2(1920f, 1080f);
                scScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scScaler.matchWidthOrHeight = 0.5f;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, sc.transform);
                inst.name = "SettingsModal";
                Stretch(inst.transform);
                inst.SetActive(false);
                settings = inst.GetComponent<SettingsModalUI>();
            }
            else Debug.LogWarning("[IntroCutsceneBuilder] SettingsModal.prefab not found; the gear won't open anything.");

            // Director logic
            var logic = director.gameObject.AddComponent<IntroCutsceneDirector>();
            logic.EditorSetup(director, captions, modal, blackGroup, gear, settings);
            logic.EditorSetupTitleLogo(BuildTitleLogo(ui));   // the title card: the LALIM water-drop logo

            // Dev: P skips the cutscene (same as the old name scene) unless typing.
            var skipKey = new GameObject("[SceneSkipKey]").AddComponent<SceneSkipKey>();
            skipKey.transform.SetParent(_root, false);
            skipKey.EditorSetup(GameConstants.Scenes.TUTORIAL, true);

            // Dialogue system for shot 5 (same prefab the levels use)
            var dlgPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DialoguePrefabPath);
            if (dlgPrefab != null)
            {
                var dlg = (GameObject)PrefabUtility.InstantiatePrefab(dlgPrefab);
                dlg.transform.SetParent(_root, false);
            }
            else Debug.LogWarning("[IntroCutsceneBuilder] PF_DialogueSystem not found; shot 5 dialogue will be skipped.");

            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.transform.SetParent(_root, false);
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }
        }

        private static TMP_InputField NameInput(Transform parent, TMP_FontAsset font, Material mat, Vector2 pos, Vector2 size)
        {
            Image back = NewImage(parent, "NameInput", null, new Color(0.01f, 0.12f, 0.18f, 0.55f));
            Center(back.rectTransform, pos, size);
            back.raycastTarget = true;

            var area = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
            area.transform.SetParent(back.transform, false);
            var areaRt = (RectTransform)area.transform;
            areaRt.anchorMin = Vector2.zero;
            areaRt.anchorMax = Vector2.one;
            areaRt.offsetMin = new Vector2(18f, 4f);
            areaRt.offsetMax = new Vector2(-18f, -4f);

            TMP_Text placeholder = Text(areaRt, "Placeholder", "Type your name", font, mat, 38f, Vector2.zero, Vector2.zero);
            StretchText(placeholder);
            placeholder.color = new Color(1f, 1f, 1f, 0.45f);
            TMP_Text text = Text(areaRt, "Text", "", font, mat, 38f, Vector2.zero, Vector2.zero);
            StretchText(text);

            var input = back.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = back;
            input.textViewport = areaRt;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.fontAsset = font;
            input.pointSize = 38f;
            input.characterLimit = SaveManager.MAX_NAME_LENGTH;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.richText = false;
            input.customCaretColor = true;
            input.caretColor = Color.white;
            input.caretWidth = 3;
            return input;
        }

        // ─────────────────────────────────────────────
        // Helpers
        // ─────────────────────────────────────────────

        /// <summary>
        /// Instantiates a model prefab under <paramref name="parent"/>. Extra rotation and scale go on top
        /// of the import's own; if <paramref name="centerAt"/> is given, the model is moved so its bounds
        /// are centered there (or, with groundToZero, centered in X/Z with its lowest point at that Y).
        /// </summary>
        private static GameObject PlaceModel(string path, Transform parent, string name, Quaternion rotation, float scale, Vector3? centerAt, bool groundToZero = false, bool centerXZOnly = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogWarning($"[IntroCutsceneBuilder] Missing model {path}."); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localRotation = rotation * go.transform.localRotation;
            go.transform.localScale = go.transform.localScale * scale;
            if (centerAt.HasValue)
            {
                var rends = go.GetComponentsInChildren<Renderer>();
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    foreach (Renderer r in rends) b.Encapsulate(r.bounds);
                    Vector3 delta = centerAt.Value - b.center;
                    if (groundToZero) delta.y = centerAt.Value.y - b.min.y;
                    if (centerXZOnly) delta.y = 0f;   // keep the model's own height (its origin is the waterline)
                    go.transform.position += delta;
                }
            }
            return go;
        }

        private static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static GameObject Box(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 scale, string material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.GetComponent<Renderer>().sharedMaterial = Mat(material);
            return go;
        }

        /// <summary>
        /// A placeholder person: the player model (scaled to 1.7 m, feet at <paramref name="feet"/>)
        /// with the player's animator: swim 0 = Float, 1 = Swim. Crew are tinted to read apart.
        /// Falls back to a capsule if the model is missing.
        /// </summary>
        // ── Characters must not stand inside the ship's parts (bollards, bitts, casings, rails). While the stand-ins are
        // placed, the vessel wears mesh colliders, and every upright deck position is pushed sideways out of whatever a
        // body-sized capsule overlaps there. The colliders are removed again: the cutscene has no physics at run time.
        private static readonly List<MeshCollider> BoatColliders = new List<MeshCollider>();
        private static CapsuleCollider _bodyProbe;

        private static void BoatCollidersOn(GameObject vessel)
        {
            BoatCollidersOff();
            foreach (MeshFilter mf in vessel.GetComponentsInChildren<MeshFilter>())
            {
                var r = mf.GetComponent<Renderer>();
                if (mf.sharedMesh == null || r == null || r.sharedMaterial == null) continue;
                string m = r.sharedMaterial.name;
                if (m.Contains("Effect") || m.Contains("Glass") || m.Contains("Cloth") || m.Contains("Rope")) continue;   // smoke cards, panes, hanging cloth, lines
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                BoatColliders.Add(mc);
            }
            var probe = new GameObject("BodyProbe (temp)") { hideFlags = HideFlags.HideAndDontSave };
            _bodyProbe = probe.AddComponent<CapsuleCollider>();
            _bodyProbe.direction = 1; _bodyProbe.radius = 0.3f; _bodyProbe.height = 1.1f; _bodyProbe.center = new Vector3(0f, 0.95f, 0f);   // knees to shoulders: clear of the deck and low sills
            Physics.SyncTransforms();
        }

        private static void BoatCollidersOff()
        {
            foreach (MeshCollider mc in BoatColliders) if (mc != null) Object.DestroyImmediate(mc);
            BoatColliders.Clear();
            if (_bodyProbe != null) Object.DestroyImmediate(_bodyProbe.gameObject);
            _bodyProbe = null;
        }

        /// <summary>A deck position (boat-local feet) moved sideways until a standing body there overlaps nothing on the ship.</summary>
        private static Vector3 ClearOfBoat(Vector3 localFeet)
        {
            if (_boat == null || _bodyProbe == null || BoatColliders.Count == 0) return localFeet;
            Vector3 world = _boat.TransformPoint(localFeet), start = world;
            for (int iter = 0; iter < 12; iter++)
            {
                bool moved = false;
                var probeBounds = new Bounds(world + Vector3.up * 0.95f, new Vector3(0.7f, 1.2f, 0.7f));
                foreach (MeshCollider mc in BoatColliders)
                {
                    if (mc == null || !mc.bounds.Intersects(probeBounds)) continue;
                    if (!Physics.ComputePenetration(_bodyProbe, world, Quaternion.identity, mc, mc.transform.position, mc.transform.rotation, out Vector3 dir, out float dist) || dist < 0.005f) continue;
                    dir.y = 0f;
                    if (dir.sqrMagnitude < 1e-5f) continue;
                    world += dir.normalized * (dist + 0.03f);
                    moved = true;
                }
                if (!moved) break;
            }
            if ((world - start).magnitude > 1.2f) return localFeet;   // would be a different spot altogether: leave it as staged
            return _boat.InverseTransformPoint(world);
        }

        /// <summary>
        /// The title card: the game's LALIM logo (water-drop letters, Sprites/Logos/T_LalimLogo_Water.png), centred,
        /// faded and slowly grown in by the director.
        /// </summary>
        private const string TitleLogoPath = "Assets/Lalim/Sprites/Logos/T_LalimLogo_Water.png";

        private static CanvasGroup BuildTitleLogo(Transform ui)
        {
            // full quality: the logo at 4096 px (high-quality compression, mipmaps with a sharp filter so it stays crisp
            // shrunk to phone size)
            var importer = AssetImporter.GetAtPath(TitleLogoPath) as TextureImporter;
            if (importer != null && (importer.textureType != TextureImporterType.Sprite || !importer.mipmapEnabled || importer.maxTextureSize != 4096
                                     || importer.textureCompression != TextureImporterCompression.CompressedHQ))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = true;
                importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 2;
                importer.maxTextureSize = 4096;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(TitleLogoPath);

            var holder = new GameObject("TitleLogo (LALIM logo)", typeof(RectTransform), typeof(CanvasGroup));
            holder.transform.SetParent(ui, false);
            var rt = (RectTransform)holder.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 40f);
            float aspect = sprite != null ? sprite.rect.width / sprite.rect.height : 2.7f;
            rt.sizeDelta = new Vector2(1150f, 1150f / aspect);   // ~60% of the screen's width (the letters ~1050 of it)
            var group = holder.GetComponent<CanvasGroup>();
            group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false;

            if (sprite == null) Debug.LogWarning($"[IntroCutsceneBuilder] Missing {TitleLogoPath}; the title card is empty.");
            var img = new GameObject("LALIM", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(holder.transform, false);
            Stretch(img.transform);
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;

            // water on it: a splash thrown up from the letters' bases as it fades in, then drops forming and dripping off
            // (TitleSplashes). The points are the letters' undersides in the logo (fractions of its rect, from the bottom).
            Sprite drop = TitleDropSprite();
            var emitters = new List<Vector2>
            {
                new Vector2(0.10f, 0.14f), new Vector2(0.19f, 0.14f),                           // L: its stem and the end of its foot
                new Vector2(0.27f, 0.12f), new Vector2(0.39f, 0.12f),                           // A: its feet
                new Vector2(0.50f, 0.14f), new Vector2(0.59f, 0.15f),                           // L
                new Vector2(0.675f, 0.17f),                                                     // I
                new Vector2(0.755f, 0.20f), new Vector2(0.93f, 0.21f),                          // M: its legs
            };
            const int splashCount = 26, dripCount = 10;
            var drops = new List<Image>();
            for (int i = 0; i < splashCount + dripCount; i++)
            {
                var d = new GameObject($"Drop_{i:00}", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                d.transform.SetParent(holder.transform, false);
                d.sprite = drop;
                d.raycastTarget = false;
                d.color = new Color(1f, 1f, 1f, 0f);
                d.enabled = false;
                drops.Add(d);
            }
            holder.AddComponent<TitleSplashes>().EditorSetup(_director, 41f, 46f, emitters, drops, splashCount);
            holder.transform.SetSiblingIndex(0);   // under the dialogue, the modal and the blackout
            return group;
        }

        private const string TitleDropPath = "Assets/Lalim/Sprites/Logos/T_TitleDrop.png";

        /// <summary>
        /// A glassy water drop in the logo's look (pale see-through blue, a darker rim, a bright highlight), round at
        /// the bottom and drawn out to a tail at the top; generated once.
        /// </summary>
        private static Sprite TitleDropSprite()
        {
            if (!File.Exists(TitleDropPath))
            {
                const int w = 96, h = 128;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var body = new Color(0.80f, 0.90f, 0.98f);
                var rim = new Color(0.45f, 0.58f, 0.78f);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float u = (x + 0.5f) / w * 2f - 1f;          // -1..1 across
                        float v = (y + 0.5f) / h;                    // 0 bottom .. 1 top
                        // a teardrop: a circle at the bottom (centre v 0.36, radius 0.34 of height) blending to a point at v 0.98
                        float half = v < 0.36f ? Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((0.36f - v) / 0.34f, 2f)))
                                               : Mathf.Pow(Mathf.Clamp01((0.98f - v) / 0.62f), 1.35f);
                        half *= 0.92f;
                        float edge = half - Mathf.Abs(u);            // >0 inside
                        float a = Mathf.Clamp01(edge * 18f);
                        if (a <= 0f) { tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0f)); continue; }
                        float rimK = 1f - Mathf.Clamp01(edge * 7f);  // darker toward the outline
                        Color c = Color.Lerp(body, rim, rimK * 0.85f);
                        float alpha = Mathf.Lerp(0.55f, 0.95f, rimK) * a;   // see-through inside, solid rim
                        // highlight: a bright crescent up and to the left, and a small glint low right
                        float hl = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), new Vector2(-0.32f, 0.42f)) / 0.16f);
                        float gl = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), new Vector2(0.3f, 0.18f)) / 0.07f);
                        c = Color.Lerp(c, Color.white, Mathf.Max(hl, gl));
                        alpha = Mathf.Max(alpha, Mathf.Max(hl, gl) * a);
                        tex.SetPixel(x, y, new Color(c.r, c.g, c.b, alpha));
                    }
                File.WriteAllBytes(TitleDropPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(TitleDropPath);
                var ti = (TextureImporter)AssetImporter.GetAtPath(TitleDropPath);
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;   // the project's default is Multiple
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = true;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(TitleDropPath);
        }

        /// <summary>A child of a stand-in at head height (1.45 m over its feet), for dialogue cameras to frame.</summary>
        private static Transform HeadAnchor(GameObject person)
        {
            Transform t = person.transform.Find("HeadAnchor");
            if (t != null) return t;   // already placed (e.g. on the head of someone lying down, by LayOn)
            t = new GameObject("HeadAnchor").transform;
            t.SetParent(person.transform, false);
            t.position = person.transform.position + person.transform.up * 1.45f;
            return t;
        }

        /// <param name="state">For a rigged character: a state of its cutscene controller to play (e.g. "P_StandingIdle"); null = its default (the player's Float/Swim by <paramref name="swim"/>).</param>
        private static GameObject Person(Transform parent, string name, string who, Vector3 feet, float yaw, float swim = 0f, Vector3? euler = null, string state = null)
        {
            // the player, Kian, Jazon and Kapitan Ariston are their own rigged models with their own clips
            // (IntroCutsceneBuilder.Rigged.cs); anyone else falls back to the old player model, tinted
            bool rigged = TryRig(who, out string riggedPath, out float riggedHeight, out RuntimeAnimatorController riggedCtrl);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rigged ? riggedPath : PlayerModelPath);
            GameObject go;
            if (prefab != null)
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.name = name;
                go.transform.SetParent(parent, false);
                go.transform.localScale = Vector3.one * (1.7f / (rigged ? riggedHeight : PlayerModelHeight));
                var anim = go.GetComponentInChildren<Animator>();
                if (anim == null) anim = go.AddComponent<Animator>();
                if (rigged)
                {
                    anim.avatar = AssetDatabase.LoadAssetAtPath<Avatar>(riggedPath);
                    anim.runtimeAnimatorController = riggedCtrl;
                }
                else anim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(PlayerControllerPath);
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                Color tint = who switch
                {
                    "Captain" => new Color(0.82f, 0.86f, 1f),
                    "Jun" => new Color(0.62f, 1f, 0.66f),
                    "Tonyo" => new Color(0.86f, 0.66f, 1f),
                    _ => Color.white
                };
                go.AddComponent<StandInPose>().EditorSetup(rigged ? state : null, "SwimBlend", swim, !rigged, tint);
            }
            else
            {
                go = Box(parent, name, PrimitiveType.Capsule, Vector3.zero, new Vector3(0.45f, 0.85f, 0.45f), "Player");
            }
            go.transform.localPosition = !euler.HasValue && parent != null && parent.name == "StandIns_OnBoat" ? ClearOfBoat(feet) : feet;
            go.transform.localRotation = euler.HasValue ? Quaternion.Euler(euler.Value) : Quaternion.Euler(0f, yaw, 0f);
            go.SetActive(false);   // activation tracks turn stand-ins on during their shots
            return go;
        }

        private static Material Mat(string key)
        {
            if (Mats.TryGetValue(key, out Material cached)) return cached;
            Directory.CreateDirectory(MaterialFolder);
            string path = $"{MaterialFolder}/M_Blockout_{key}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            Color c = key switch
            {
                "Ocean" => new Color(0.08f, 0.32f, 0.5f),
                "Ocean_Under" => new Color(0.12f, 0.38f, 0.52f),
                "Myth_Sea" => new Color(0.55f, 0.48f, 0.36f),
                "Myth_Land" => new Color(0.42f, 0.33f, 0.22f),
                "Myth_Water" => new Color(0.5f, 0.8f, 0.95f),
                "Myth_Gold" => new Color(1f, 0.8f, 0.3f),
                "TimeLapse_Sea" => new Color(0.1f, 0.45f, 0.6f),
                "Debris" => new Color(0.55f, 0.5f, 0.42f),
                "Land" => new Color(0.35f, 0.42f, 0.25f),
                "Trees" => new Color(0.16f, 0.36f, 0.18f),
                "Sand" => new Color(0.75f, 0.68f, 0.5f),
                "Coral" => new Color(0.92f, 0.45f, 0.42f),
                "Coral_Dead" => new Color(0.6f, 0.58f, 0.55f),
                "Net" => new Color(0.2f, 0.25f, 0.22f),
                "Hull_Blue" => new Color(0.12f, 0.2f, 0.42f),
                "Hull_Yellow" => new Color(0.86f, 0.7f, 0.15f),
                "House_Blue" => new Color(0.16f, 0.26f, 0.5f),
                "House_Roof" => new Color(0.75f, 0.75f, 0.7f),
                "Glass" => new Color(0.55f, 0.75f, 0.85f),
                "Rail" => new Color(0.82f, 0.82f, 0.82f),
                "Wood" => new Color(0.5f, 0.33f, 0.2f),
                "Wood_Wall" => new Color(0.58f, 0.4f, 0.26f),
                "Wood_Floor" => new Color(0.32f, 0.2f, 0.13f),
                "Door" => new Color(0.4f, 0.26f, 0.16f),
                "Rope" => new Color(0.75f, 0.62f, 0.42f),
                "Fabric_Plum" => new Color(0.45f, 0.2f, 0.3f),
                "Globe" => new Color(0.3f, 0.5f, 0.6f),
                "Paper" => new Color(0.9f, 0.86f, 0.75f),
                "Lantern_Glow" => new Color(1f, 0.75f, 0.4f),
                "Dinghy" => new Color(0.9f, 0.45f, 0.15f),
                "Silhouette" => new Color(0.1f, 0.1f, 0.12f),
                "Player" => new Color(0.95f, 0.55f, 0.2f),
                "Captain" => new Color(0.95f, 0.95f, 0.95f),
                "Jun" => new Color(0.25f, 0.65f, 0.35f),
                "Tonyo" => new Color(0.55f, 0.35f, 0.65f),
                "Facing" => new Color(0.1f, 0.1f, 0.1f),
                _ => Color.magenta
            };
            if (key == "Myth_WaterSurface")
            {
                // Seen from below: see-through so the sunset sky shows above the waterline.
                c = new Color(0.35f, 0.75f, 0.85f, 0.6f);
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 1f);   // back faces only: seen from below
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            if (key == "Myth_WaterBackdrop")
            {
                c = new Color(0.05f, 0.3f, 0.42f);
                if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);   // visible from inside
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            mat.color = c;
            if (key == "Lantern_Glow" || key == "Myth_Gold" || key == "Ocean_Under")
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", key == "Ocean_Under" ? c : c * 2f);
            }
            EditorUtility.SetDirty(mat);
            Mats[key] = mat;
            return mat;
        }

        private static Button Pill(Transform parent, string name, string label, Sprite sprite, TMP_FontAsset font, Material mat, Vector2 pos, Vector2 size, float fontSize)
        {
            Image img = NewImage(parent, name, sprite, Color.white);
            Center(img.rectTransform, pos, size);
            img.raycastTarget = true;
            var button = img.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(0.92f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.75f, 0.9f, 0.95f, 1f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            button.colors = colors;
            button.targetGraphic = img;
            TMP_Text t = Text(img.rectTransform, "Label", label, font, mat, fontSize, Vector2.zero, size - new Vector2(30f, 10f));
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return button;
        }

        private static TMP_Text Text(Transform parent, string name, string value, TMP_FontAsset font, Material material, float size, Vector2 pos, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            Center((RectTransform)go.transform, pos, box);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            if (material != null) t.fontSharedMaterial = material;
            t.text = value;
            t.fontSize = size;
            t.color = Color.white;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        private static void StretchText(TMP_Text t)
        {
            var rt = t.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            t.alignment = TextAlignmentOptions.Left;
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static Image NewImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static void Center(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Stretch(Transform t)
        {
            var rt = (RectTransform)t;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
