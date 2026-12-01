using System.Collections.Generic;
using Lalim.Cutscene;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Lalim.Editor
{
    /// <summary>
    /// The player in the intro: the Mixamo-rigged model (as the gameplay player prefab) with the clips the user downloaded
    /// for it (stand, walk, run, lie asleep, open a door) plus the game's Float/Swim retargeted onto it. The crew still use
    /// the old player model, tinted, until they have their own.
    /// </summary>
    public static partial class IntroCutsceneBuilder
    {
        private const string RiggedPlayerPath = "Assets/Lalim/Models/MC/PlayerRigged/Player_rigged.fbx";
        private const string RiggedClipsDir = "Assets/Lalim/Models/MC/PlayerRigged/Animations/";
        private const string FloatSwimSourcePath = "Assets/Lalim/Models/MC/PlayerRigged/Source/Player_FloatSwim_Source.fbx";
        private const string PlayerCutsceneControllerPath = "Assets/Lalim/Animations/AC_PlayerCutscene.controller";
        private const float RiggedPlayerHeight = 1.06f;   // Player_rigged.fbx at scale 1 (feet -0.06 … crown 1.00)
        // natural pace of the in-place clips at cutscene scale (1.7 m), for matching them to the keyframed movement
        private const float WalkPace = 0.9f, RunPace = 2.8f;

        private static RuntimeAnimatorController _playerCutsceneController;

        // Kian, the young deckhand (the user's character1): his own model and clips
        private const string JunModelPath = "Assets/Lalim/Models/Cutscene/Crew/Jun/Jun_rigged.fbx";
        private const string JunClipsDir = "Assets/Lalim/Models/Cutscene/Crew/Jun/Animations/";
        private const string JunCutsceneControllerPath = "Assets/Lalim/Animations/AC_JunCutscene.controller";
        private const float JunHeight = 1.06f;   // Jun_rigged.fbx at scale 1 (feet -0.06 … crown 1.00)
        private static RuntimeAnimatorController _junCutsceneController;

        // Jazon, the older deckhand (the user's character2)
        private const string TonyoModelPath = "Assets/Lalim/Models/Cutscene/Crew/Tonyo/Tonyo_rigged.fbx";
        private const string TonyoClipsDir = "Assets/Lalim/Models/Cutscene/Crew/Tonyo/Animations/";
        private const string TonyoCutsceneControllerPath = "Assets/Lalim/Animations/AC_TonyoCutscene.controller";
        private const float TonyoHeight = 1.07f;   // Tonyo_rigged.fbx at scale 1 (feet -0.07 … crown 1.00)
        private static RuntimeAnimatorController _tonyoCutsceneController;

        // Kapitan Ariston: rigged in Blender (assets/rig_captain.py), Generic, his clips are takes in his own FBX
        private const string RamonModelPath = "Assets/Lalim/Models/Cutscene/Crew/Ramon/Captain_rigged.fbx";
        private const string RamonCutsceneControllerPath = "Assets/Lalim/Animations/AC_RamonCutscene.controller";
        private const float RamonHeight = 1.0f;          // Captain_rigged.fbx at scale 1 (sole 0 … hat top 1.0)
        private const float RamonWalkPace = 0.39f;       // his old man's walk at cutscene scale (m/s)
        private static RuntimeAnimatorController _ramonCutsceneController;

        /// <summary>The rigged model, its height at scale 1 and its cutscene controller for someone who has one.</summary>
        private static bool TryRig(string who, out string modelPath, out float height, out RuntimeAnimatorController ctrl)
        {
            switch (who)
            {
                case "Player":
                    modelPath = RiggedPlayerPath; height = RiggedPlayerHeight;
                    if (_playerCutsceneController == null) _playerCutsceneController = BuildPlayerCutsceneController();
                    ctrl = _playerCutsceneController;
                    return true;
                case "Jun" when AssetDatabase.LoadAssetAtPath<GameObject>(JunModelPath) != null:
                    modelPath = JunModelPath; height = JunHeight;
                    if (_junCutsceneController == null)
                        _junCutsceneController = BuildClipController(JunCutsceneControllerPath, JunClipsDir, "J_StandingIdle", "J_Walk", "J_Run");
                    ctrl = _junCutsceneController;
                    return true;
                case "Tonyo" when AssetDatabase.LoadAssetAtPath<GameObject>(TonyoModelPath) != null:
                    modelPath = TonyoModelPath; height = TonyoHeight;
                    if (_tonyoCutsceneController == null)
                        _tonyoCutsceneController = BuildClipController(TonyoCutsceneControllerPath, TonyoClipsDir, "T_StandingIdle", "T_Walk", "T_Run");
                    ctrl = _tonyoCutsceneController;
                    return true;
                case "Captain" when AssetDatabase.LoadAssetAtPath<GameObject>(RamonModelPath) != null:
                    modelPath = RamonModelPath; height = RamonHeight;
                    if (_ramonCutsceneController == null)
                        _ramonCutsceneController = BuildClipControllerFromFile(RamonCutsceneControllerPath, RamonModelPath, "C_Idle", "C_Walk", "C_Run", "C_Steer");
                    ctrl = _ramonCutsceneController;
                    return true;
                default:
                    modelPath = null; height = 1f; ctrl = null;
                    return false;
            }
        }

        /// <summary>A controller with one state per clip, all from one FBX (its takes); the first is the default.</summary>
        private static RuntimeAnimatorController BuildClipControllerFromFile(string path, string fbxPath, params string[] clips)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("SwimBlend", AnimatorControllerParameterType.Float);   // StandInPose sets it on everyone
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState first = null;
            foreach (string n in clips)
            {
                AnimatorState st = sm.AddState(n);
                st.motion = ClipIn(fbxPath, n);
                if (first == null) first = st;
            }
            sm.defaultState = first;
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        /// <summary>A controller with one state per clip (each clip file holds one clip of its own name); the first is the default.</summary>
        private static RuntimeAnimatorController BuildClipController(string path, string clipsDir, params string[] clips)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("SwimBlend", AnimatorControllerParameterType.Float);   // StandInPose sets it on everyone
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState first = null;
            foreach (string n in clips)
            {
                AnimatorState s = sm.AddState(n);
                s.motion = ClipIn(clipsDir + n + ".fbx", n);
                if (first == null) first = s;
            }
            sm.defaultState = first;
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static AnimationClip ClipIn(string path, string name)
        {
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is AnimationClip c && c.name == name) return c;
            Debug.LogWarning($"[IntroCutsceneBuilder] Missing clip {name} in {path}.");
            return null;
        }

        /// <summary>The player's cutscene states: FloatSwim (on SwimBlend, as in the game) and one state per Mixamo clip.</summary>
        private static RuntimeAnimatorController BuildPlayerCutsceneController()
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(PlayerCutsceneControllerPath) != null) AssetDatabase.DeleteAsset(PlayerCutsceneControllerPath);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(PlayerCutsceneControllerPath);
            ctrl.AddParameter("SwimBlend", AnimatorControllerParameterType.Float);
            AnimatorState fs = ctrl.CreateBlendTreeInController("FloatSwim", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "SwimBlend";
            tree.useAutomaticThresholds = false;
            tree.AddChild(ClipIn(FloatSwimSourcePath, "Float"), 0f);
            tree.AddChild(ClipIn(FloatSwimSourcePath, "Swim"), 1f);
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            foreach (string n in new[] { "P_StandingIdle", "P_Walk", "P_Run", "P_LayingSleeping", "P_OpenDoorOutwards",
                                       "P_Waking", "P_SitToStand", "P_StandingUp", "P_FallingIntoPool", "P_TreadingWater",
                                       "P_OpenDoorInwards", "P_StandToSit", "P_NervousLook", "P_LookingAround", "P_BoxIdle" })
                sm.AddState(n).motion = ClipIn(RiggedClipsDir + n + ".fbx", n);
            // Looking Around is a one-shot (shot 12 holds its last frame); the name prompt needs it to keep going
            sm.AddState("P_LookingAroundLoop").motion = LoopedCopy(ClipIn(RiggedClipsDir + "P_LookingAround.fbx", "P_LookingAround"), "P_LookingAroundLoop");
            sm.defaultState = fs;
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        /// <summary>A looping copy of a one-shot clip (its end blended back into its start), saved next to the clips.</summary>
        private static AnimationClip LoopedCopy(AnimationClip source, string name)
        {
            if (source == null) return null;
            string dir = RiggedClipsDir + "Generated/";
            if (!AssetDatabase.IsValidFolder(dir.TrimEnd('/'))) System.IO.Directory.CreateDirectory(dir);
            string path = dir + name + ".anim";
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path) != null) AssetDatabase.DeleteAsset(path);
            var copy = Object.Instantiate(source);
            copy.name = name;
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(copy);
            settings.loopTime = true;
            settings.loopBlend = true;   // no pop at the seam
            AnimationUtility.SetAnimationClipSettings(copy, settings);
            AssetDatabase.CreateAsset(copy, path);
            return copy;
        }

        /// <summary>Animation speed that makes an in-place clip cover the ground its keyframes cover (kept within a believable range).</summary>
        private static float PaceFor(Vector3 from, Vector3 to, float seconds, float natural)
        {
            Vector3 d = to - from; d.y = 0f;
            return Mathf.Clamp(d.magnitude / Mathf.Max(0.01f, seconds) / natural, 0.55f, 1.3f);
        }

        private static CutsceneAnimCues.Cue Cue(float time, string state, float speed = 1f, string hold = "P_StandingIdle", float fade = 0.25f)
            => new CutsceneAnimCues.Cue { time = time, state = state, speed = speed, holdState = hold, fade = fade };

        private static void Cues(GameObject person, params CutsceneAnimCues.Cue[] cues)
            => person.AddComponent<CutsceneAnimCues>().EditorSetup(_director, new List<CutsceneAnimCues.Cue>(cues));

        /// <summary>
        /// Lays a person on a bed in a lying clip: poses her (the clip lies her along -z, face up, head first), then moves her
        /// so the lowest point of her body rests on <paramref name="surfaceY"/> and her feet end at <paramref name="footZ"/>
        /// (both in her parent's space). Her HeadAnchor goes on her actual head, for the cameras that frame her face.
        /// </summary>
        private static void LayOn(GameObject person, string clipName, float x, float surfaceY, float footZ, float ceilingY = float.MaxValue)
        {
            AnimationClip clip = ClipIn(RiggedClipsDir + clipName + ".fbx", clipName);
            var smr = person.GetComponentInChildren<SkinnedMeshRenderer>();
            if (clip == null || smr == null) return;
            bool wasActive = person.activeSelf;
            person.SetActive(true);
            Transform parent = person.transform.parent;
            person.transform.localPosition = new Vector3(x, surfaceY, footZ);
            clip.SampleAnimation(person, 0f);
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            // rest her torso on the bed, not her lowest point: in Laying Sleeping a hand hangs down past the body
            var torso = new bool[smr.bones.Length];
            for (int i = 0; i < torso.Length; i++)
                torso[i] = smr.bones[i] != null && (smr.bones[i].name.Contains("Hips") || smr.bones[i].name.Contains("Spine") || smr.bones[i].name.Contains("UpLeg"));
            BoneWeight[] weights = smr.sharedMesh.boneWeights;
            Vector3[] verts = baked.vertices;
            float minY = float.MaxValue, maxZ = float.MinValue, topY = float.MinValue;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = parent.InverseTransformPoint(smr.transform.TransformPoint(verts[i]));
                maxZ = Mathf.Max(maxZ, p.z);
                topY = Mathf.Max(topY, p.y);
                if (i < weights.Length && torso[weights[i].boneIndex0]) minY = Mathf.Min(minY, p.y);
            }
            if (minY == float.MaxValue) foreach (Vector3 v in verts) minY = Mathf.Min(minY, parent.InverseTransformPoint(smr.transform.TransformPoint(v)).y);
            Object.DestroyImmediate(baked);
            // and a little into the mattress, so she lies flat in it rather than on top of it (some overlap reads as a soft bed)
            float sink = 0.05f;
            // sitting up under a bunk above: sink her further so her head clears its underside (up to 15 cm more)
            float over = topY + (surfaceY - minY - sink) - (ceilingY - 0.03f);
            if (over > 0f) sink += Mathf.Min(over, 0.15f);
            person.transform.localPosition += new Vector3(0f, surfaceY - minY - sink, footZ - maxZ);
            Transform head = null;
            foreach (Transform t in person.GetComponentsInChildren<Transform>(true)) if (t.name == "mixamorig:Head") head = t;
            if (head != null)
            {
                Transform anchor = person.transform.Find("HeadAnchor");
                if (anchor == null) { anchor = new GameObject("HeadAnchor").transform; anchor.SetParent(person.transform, false); }
                anchor.position = head.position;
            }
            person.SetActive(wasActive);
        }
    }
}
