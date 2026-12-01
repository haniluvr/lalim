using UnityEditor;
using UnityEngine;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Imports the intro's crew members that have their own rigged models (Kian, the young deckhand, and Jazon, the
    /// older one, from Mixamo; Kapitan Ariston, rigged in Blender): model and clips as Humanoid sharing the model's avatar, and a URP Lit material on the base colour.
    /// Uses PlayerRiggedSetup's importers. Re-run after replacing a file. IntroCutsceneBuilder picks the models up.
    /// </summary>
    public static class CrewRiggedSetup
    {
        public const string CrewDir = "Assets/Lalim/Models/Cutscene/Crew/";
        public const string JunDir = CrewDir + "Jun/";
        public const string TonyoDir = CrewDir + "Tonyo/";

        private struct Member
        {
            public string Dir, Model, Material, Texture;
            public (string file, bool loop, bool keepTravel)[] Clips;
        }

        // Walking and running play in place (their travel, if any, taken out): the cutscene's keyframes move them
        private static readonly Member[] Crew =
        {
            // each texture is the one generated with that model (its UVs): Kian is the "8bbabf0d" model, Jazon the "stylized character"
            new Member { Dir = JunDir, Model = "Jun_rigged.fbx", Material = "Assets/Lalim/Materials/Cutscene/M_Jun.mat", Texture = JunDir + "Jun_BaseColor.jpg",
                Clips = new[] { ("J_StandingIdle", true, true), ("J_Walk", true, false), ("J_Run", true, false) } },
            new Member { Dir = TonyoDir, Model = "Tonyo_rigged.fbx", Material = "Assets/Lalim/Materials/Cutscene/M_Tonyo.mat", Texture = TonyoDir + "Tonyo_BaseColor.jpg",
                Clips = new[] { ("T_StandingIdle", true, true), ("T_Walk", true, false), ("T_Run", true, false) } },
        };

        // Kapitan Ariston: rigged in Blender (~/Documents/assets/rig_captain.py, anim_captain.py; exported by
        // export_captain_unity.py), his clips are takes inside his own FBX
        public const string RamonDir = CrewDir + "Ramon/";
        public const string RamonModelPath = RamonDir + "Captain_rigged.fbx";
        private static readonly (string take, string name)[] RamonClips =
        {
            ("Captain_Idle", "C_Idle"), ("Captain_Walk", "C_Walk"), ("Captain_Run", "C_Run"), ("Captain_Steer", "C_Steer"),
        };

        /// <summary>
        /// Generic, not Humanoid: he only plays his own clips (no retargeting needed), and a Generic clip keeps every
        /// bone, so the wind in his cape chains plays with the body. His clips are in place; no root motion.
        /// </summary>
        private static void SetupRamon()
        {
            if (AssetDatabase.LoadMainAssetAtPath(RamonModelPath) == null) { Debug.LogWarning("[CrewRiggedSetup] Missing " + RamonModelPath); return; }
            PlayerRiggedSetup.SetupTexture(RamonDir + "Captain_BaseColor.jpg");
            Material mat = PlayerRiggedSetup.SetupMaterial("Assets/Lalim/Materials/Cutscene/M_Ramon.mat", RamonDir + "Captain_BaseColor.jpg");
            var imp = (ModelImporter)AssetImporter.GetAtPath(RamonModelPath);
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.motionNodeName = "";
            imp.importAnimation = true;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            imp.importBlendShapes = false; imp.importCameras = false; imp.importLights = false;
            imp.SaveAndReimport();
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(RamonModelPath))
                if (o is Material m) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), mat);
            var clips = new System.Collections.Generic.List<ModelImporterClipAnimation>();
            foreach (var (take, name) in RamonClips)
            {
                ModelImporterClipAnimation src = null;
                foreach (ModelImporterClipAnimation d in imp.defaultClipAnimations)
                    if (d.takeName == take || d.takeName.EndsWith("|" + take)) { src = d; break; }
                if (src == null) { Debug.LogWarning("[CrewRiggedSetup] The captain's FBX has no take " + take); continue; }
                src.name = name; src.loopTime = true; src.loopPose = true;
                clips.Add(src);
            }
            imp.clipAnimations = clips.ToArray();
            imp.SaveAndReimport();
        }

        [MenuItem("Tools/Lalim/Cutscene/Setup Rigged Crew")]
        public static void Run()
        {
            foreach (Member m in Crew)
            {
                if (AssetDatabase.LoadMainAssetAtPath(m.Dir + m.Model) == null) { Debug.LogWarning("[CrewRiggedSetup] Missing " + m.Dir + m.Model); continue; }
                PlayerRiggedSetup.SetupTexture(m.Texture);
                Material mat = PlayerRiggedSetup.SetupMaterial(m.Material, m.Texture);
                Avatar avatar = PlayerRiggedSetup.SetupModel(m.Dir + m.Model, mat);
                if (avatar == null || !avatar.isHuman) { Debug.LogError("[CrewRiggedSetup] " + m.Model + "'s avatar isn't a valid Humanoid."); continue; }
                foreach (var c in m.Clips) PlayerRiggedSetup.SetupClip(m.Dir + "Animations/" + c.file + ".fbx", c.file, c.loop, c.keepTravel, avatar);
            }
            SetupRamon();
            AssetDatabase.SaveAssets();
            Debug.Log("[CrewRiggedSetup] The rigged crew's models and clips are set up.");
        }
    }
}
