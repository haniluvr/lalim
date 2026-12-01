using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Puts the new Mixamo-rigged player model (Models/MC/PlayerRigged/Player_rigged.fbx) into the player prefab.
    ///  - The model and its Mixamo clips import as Humanoid, sharing the model's avatar.
    ///  - Float and Swim, made for the old Blender rig (Player_final_final.fbx), are retargeted through Humanoid: a copy of
    ///    the old FBX (PlayerRigged/Source/Player_FloatSwim_Source.fbx) imports as Humanoid, so its two takes play on the new
    ///    skeleton. The old FBX itself is untouched (the main menu and the cutscene still use it).
    ///  - AC_PlayerRigged has the same FloatSwim blend on "SwimBlend" as PlayerAnimator (which the menu and cutscene keep).
    ///  - The player prefab gets the new model as its "Model" child (the old body and animator removed in the variant),
    ///    keeping all its gameplay components and every scene's placement of it.
    /// Safe to run again.
    /// </summary>
    public static class PlayerRiggedSetup
    {
        private const string Dir = "Assets/Lalim/Models/MC/PlayerRigged/";
        private const string ModelPath = Dir + "Player_rigged.fbx";
        private const string TexturePath = Dir + "Player_rigged_BaseColor.jpg";
        private const string MaterialPath = "Assets/Lalim/Materials/M_PlayerRigged.mat";
        private const string OldModelPath = "Assets/Lalim/Models/MC/Player_final_final.fbx";
        private const string FloatSwimPath = Dir + "Source/Player_FloatSwim_Source.fbx";
        private const string ControllerPath = "Assets/Lalim/Animations/AC_PlayerRigged.controller";
        private const string PrefabPath = "Assets/Lalim/Prefabs/Player_final_final.prefab";

        // file name → loops, and whether its forward travel stays in the pose (Walking is in place; Running and Open Door
        // Outwards travel 1.9 m / 0.9 m, so that is taken out: whoever plays them moves the character instead)
        private static readonly (string file, bool loop, bool keepTravel)[] Clips =
        {
            ("P_StandingIdle", true, true), ("P_Walk", true, true), ("P_Run", true, false), ("P_LayingSleeping", true, true),
            ("P_OpenDoorOutwards", false, false),
            // the intro's later moments (user's uploads, 2026-11-17): waking on the bunk, getting up, climbing onto the
            // boat's edge, the fall into the sea, treading water as she sinks
            ("P_Waking", false, true), ("P_SitToStand", false, false), ("P_StandingUp", false, true),
            ("P_FallingIntoPool", false, true), ("P_TreadingWater", true, true),
            // round 8 (2026-11-18): the door from outside, sitting down on the bunk, nervous and searching looks, gripping
            ("P_OpenDoorInwards", false, false), ("P_StandToSit", false, true), ("P_NervousLook", true, true),
            ("P_LookingAround", false, true), ("P_BoxIdle", true, true),
        };

        [MenuItem("Tools/Lalim/Player/Setup Rigged Player")]
        public static void RunMenu() => Run(true);

        /// <param name="rebase">False imports and builds everything but leaves the prefab alone (to check the retarget first).</param>
        public static void Run(bool rebase)
        {
            SetupTexture(TexturePath);
            Material mat = SetupMaterial(MaterialPath, TexturePath);
            Avatar avatar = SetupModel(ModelPath, mat);
            if (avatar == null || !avatar.isHuman) { Debug.LogError("[PlayerRiggedSetup] The new model's avatar isn't a valid Humanoid."); return; }
            foreach (var c in Clips) SetupClip(Dir + "Animations/" + c.file + ".fbx", c.file, c.loop, c.keepTravel, avatar);
            (AnimationClip floatClip, AnimationClip swimClip) = SetupFloatSwim();
            if (floatClip == null || swimClip == null) { Debug.LogError("[PlayerRiggedSetup] Float/Swim didn't retarget."); return; }
            AnimatorController ctrl = SetupController(floatClip, swimClip);
            if (rebase) RebasePrefab(avatar, ctrl);
            AssetDatabase.SaveAssets();
            Debug.Log("[PlayerRiggedSetup] The player prefab now uses Player_rigged with Float/Swim retargeted.");
        }

        // shared with CrewRiggedSetup: a Mixamo-rigged character, its base colour, its clips
        internal static void SetupTexture(string texturePath)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.mipmapEnabled = true;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.Compressed;
            foreach (string platform in new[] { "Android", "iPhone" })   // as MainPlayer_Albedo
                ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = platform, overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.ASTC_6x6,
                });
            ti.SaveAndReimport();
        }

        internal static Material SetupMaterial(string materialPath, string texturePath)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (mat == null)
            {
                // the old player's material (URP Lit, smoothness 0.25), with the new model's texture
                mat = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Lalim/Materials/M_MainPlayer.mat"));
                AssetDatabase.CreateAsset(mat, materialPath);
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            mat.SetTexture("_BaseMap", tex);
            mat.SetTexture("_MainTex", tex);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static Avatar SetupModel(string modelPath, Material mat)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = false;                 // the model's own take is a one-frame bind pose
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            imp.importBlendShapes = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.SaveAndReimport();
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(modelPath))
                if (o is Material m) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), mat);
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Avatar>(modelPath);
        }

        internal static ModelImporterClipAnimation Clip(ModelImporter imp, string take, string name, bool loop, bool keepTravel = true)
        {
            ModelImporterClipAnimation src = null;
            foreach (ModelImporterClipAnimation d in imp.defaultClipAnimations) if (take == null || d.takeName == take) { src = d; break; }
            if (src == null) return null;
            src.name = name;
            src.loopTime = loop;
            src.loopPose = loop;
            // the player's animator doesn't apply root motion: keep the body's motion in the pose
            src.lockRootRotation = true;  src.keepOriginalOrientation = true;
            src.lockRootHeightY = true;   src.keepOriginalPositionY = true;
            src.lockRootPositionXZ = keepTravel; src.keepOriginalPositionXZ = true;
            return src;
        }

        internal static void SetupClip(string path, string name, bool loop, bool keepTravel, Avatar avatar)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            if (imp == null) { Debug.LogWarning("[PlayerRiggedSetup] Missing clip " + path); return; }
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            imp.sourceAvatar = avatar;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.importBlendShapes = false;
            imp.importAnimation = true;
            imp.SaveAndReimport();
            ModelImporterClipAnimation c = Clip(imp, null, name, loop, keepTravel);
            if (c != null) imp.clipAnimations = new[] { c };
            imp.SaveAndReimport();
        }

        private static (AnimationClip, AnimationClip) SetupFloatSwim()
        {
            Directory.CreateDirectory(Dir + "Source");
            if (AssetDatabase.LoadMainAssetAtPath(FloatSwimPath) == null) AssetDatabase.CopyAsset(OldModelPath, FloatSwimPath);
            var imp = (ModelImporter)AssetImporter.GetAtPath(FloatSwimPath);
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            imp.importAnimation = true;
            imp.SaveAndReimport();
            // the auto-mapper leaves the old rig's Chest out (Spine → Neck), dropping the chest's motion: map it
            HumanDescription hd = imp.humanDescription;
            var bones = new System.Collections.Generic.List<HumanBone>(hd.human);
            if (!bones.Exists(b => b.humanName == "Chest"))
            {
                var chest = new HumanBone { humanName = "Chest", boneName = "Chest" };
                chest.limit.useDefaultValues = true;
                bones.Add(chest);
                hd.human = bones.ToArray();
                imp.humanDescription = hd;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.SaveAndReimport();
            }
            imp.clipAnimations = new[]
            {
                Clip(imp, "Armature|Float", "Float", true),
                Clip(imp, "Armature|Swim", "Swim", true),
            };
            imp.SaveAndReimport();
            var avatar = AssetDatabase.LoadAssetAtPath<Avatar>(FloatSwimPath);
            if (avatar == null || !avatar.isHuman) Debug.LogError("[PlayerRiggedSetup] The old rig didn't map to Humanoid: check its avatar in " + FloatSwimPath);
            AnimationClip f = null, s = null;
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(FloatSwimPath))
                if (o is AnimationClip c && !c.name.StartsWith("__preview__"))
                {
                    if (c.name == "Float") f = c;
                    else if (c.name == "Swim") s = c;
                }
            return (f, s);
        }

        private static AnimatorController SetupController(AnimationClip floatClip, AnimationClip swimClip)
        {
            // updated in place on a re-run (the player prefab references it; a new asset would break that)
            AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (ctrl != null && ctrl.layers.Length > 0 && ctrl.layers[0].stateMachine.defaultState != null
                && ctrl.layers[0].stateMachine.defaultState.motion is BlendTree existing && existing.children.Length == 2)
            {
                ChildMotion[] kids = existing.children;
                kids[0].motion = floatClip;
                kids[1].motion = swimClip;
                existing.children = kids;
                EditorUtility.SetDirty(existing);
                EditorUtility.SetDirty(ctrl);
                return ctrl;
            }
            if (ctrl != null) AssetDatabase.DeleteAsset(ControllerPath);
            ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ctrl.AddParameter("SwimBlend", AnimatorControllerParameterType.Float);
            AnimatorState state = ctrl.CreateBlendTreeInController("FloatSwim", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "SwimBlend";
            tree.useAutomaticThresholds = false;
            tree.AddChild(floatClip, 0f);
            tree.AddChild(swimClip, 1f);
            state.writeDefaultValues = true;
            ctrl.layers[0].stateMachine.defaultState = state;
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        /// <summary>
        /// Unity can't change a variant's base model without breaking every scene's placement of the player, so the
        /// prefab keeps Player_final_final.fbx as its (now empty) base: the old body, armature and animator are removed
        /// in the variant, and the new model sits under it as "Model" with its own humanoid Animator. DiverIdleFloat
        /// bobs that child like it did the old body.
        /// </summary>
        private static void RebasePrefab(Avatar avatar, AnimatorController ctrl)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var oldAnim = root.GetComponent<Animator>();
                AnimatorCullingMode culling = oldAnim != null ? oldAnim.cullingMode : AnimatorCullingMode.AlwaysAnimate;
                AnimatorUpdateMode update = oldAnim != null ? oldAnim.updateMode : AnimatorUpdateMode.Normal;

                Transform body = root.transform.Find("Model");
                if (body == null)
                {
                    body = ((GameObject)PrefabUtility.InstantiatePrefab(model, root.transform)).transform;
                    body.name = "Model";
                }
                body.localPosition = Vector3.zero;
                body.localRotation = Quaternion.identity;
                body.localScale = Vector3.one;
                var anim = body.GetComponent<Animator>();
                if (anim == null) anim = body.gameObject.AddComponent<Animator>();
                anim.avatar = avatar;
                anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
                anim.cullingMode = culling;
                anim.updateMode = update;

                // the old model: gone from the variant (its base stays, for the scenes' overrides)
                if (oldAnim != null) Object.DestroyImmediate(oldAnim);
                foreach (string n in new[] { "Armature", "Body" })
                {
                    Transform t = root.transform.Find(n);
                    if (t != null) Object.DestroyImmediate(t.gameObject);
                }
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
