#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lalim.Abilities;
using Lalim.Mechanics;
using Lalim.Mechanics.Quest;
using Lalim.UI;

namespace Lalim.Editor
{
    /// <summary>
    /// Sirena in the teleport scene: builds her animator controller and PF_Sirena (from the
    /// Sirena.fbx model), then adds her, the dugong (inactive until she introduces it), the
    /// dialogue system and her places around the arches to the open TeleportScene.
    /// Run again safely: existing objects (and hand-moved places) are kept.
    /// </summary>
    public static class SirenaSetupUtility
    {
        private const string ModelPath = "Assets/Lalim/Models/Sirena/Sirena.fbx";
        private const string ControllerPath = "Assets/Lalim/Models/Sirena/Animation/AC_Sirena.controller";
        private const string PrefabPath = "Assets/Lalim/Prefabs/Characters/PF_Sirena.prefab";
        private const string DugongPrefabPath = "Assets/Lalim/Prefabs/Characters/PF_Dugong.prefab";
        private const string Container = "--- SIRENA ---";

        [MenuItem("Tools/Lalim/Teleport Scene/Add Sirena And Dugong")]
        public static void Setup()
        {
            var report = new System.Text.StringBuilder();
            AnimatorController controller = BuildController(report);
            GameObject prefab = BuildPrefab(controller, report);
            if (prefab != null) BuildScene(prefab, report);
            Debug.Log("[SirenaSetup] " + report);
        }

        // ───────────────────────── Animator ─────────────────────────

        private static AnimatorController BuildController(System.Text.StringBuilder report)
        {
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (existing != null) return existing;

            AnimationClip floatClip = null, swimClip = null;
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(ModelPath))
            {
                if (!(o is AnimationClip clip) || clip.name.StartsWith("__preview__")) continue;
                if (clip.name == "Float") floatClip = clip;
                else if (clip.name == "Swim") swimClip = clip;
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Swimming", AnimatorControllerParameterType.Bool);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState floatState = sm.AddState("Float");
            floatState.motion = floatClip;
            AnimatorState swimState = sm.AddState("Swim");
            swimState.motion = swimClip;
            sm.defaultState = floatState;

            AnimatorStateTransition toSwim = floatState.AddTransition(swimState);
            toSwim.hasExitTime = false;
            toSwim.duration = 0.4f;
            toSwim.AddCondition(AnimatorConditionMode.If, 0f, "Swimming");
            AnimatorStateTransition toFloat = swimState.AddTransition(floatState);
            toFloat.hasExitTime = false;
            toFloat.duration = 0.5f;
            toFloat.AddCondition(AnimatorConditionMode.IfNot, 0f, "Swimming");

            AssetDatabase.SaveAssets();
            report.AppendLine("Created AC_Sirena.");
            return controller;
        }

        // ───────────────────────── Prefab ─────────────────────────

        private static GameObject BuildPrefab(AnimatorController controller, System.Text.StringBuilder report)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing != null) return existing;

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null) { report.AppendLine($"Missing {ModelPath}."); return null; }

            var root = new GameObject("Sirena");
            var body = (GameObject)PrefabUtility.InstantiatePrefab(model);
            body.name = "Sirena_Model";
            body.transform.SetParent(root.transform, false);
            Animator animator = body.GetComponent<Animator>();
            if (animator == null) animator = body.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            // A trigger round her body so the diver can find her and tap Talk.
            var talk = root.AddComponent<SphereCollider>();
            talk.isTrigger = true;
            talk.center = new Vector3(0f, 1.2f, 0f);
            talk.radius = 0.9f;

            var guide = root.AddComponent<SirenaGuide>();
            guide.EditorSetup(animator, null, null, null, null, null, null, null, null);
            guide.EditorFillIfEmpty(SirenaDialogueScripts.Greeting(), SirenaDialogueScripts.DugongIntro(),
                SirenaDialogueScripts.DugongAppearsOnLine, SirenaDialogueScripts.LuzonCleared(),
                SirenaDialogueScripts.VisayasCleared(), SirenaDialogueScripts.Idle());

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            report.AppendLine("Created PF_Sirena.");
            return prefab;
        }

        // ───────────────────────── Scene ─────────────────────────

        private static void BuildScene(GameObject sirenaPrefab, System.Text.StringBuilder report)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "TeleportScene") { report.AppendLine("Open TeleportScene first."); return; }

            Lalim.EditorTools.LevelUIPrefabs.EnsureInstance(Lalim.EditorTools.LevelUIPrefabs.DialoguePrefab,
                typeof(DialogueManager), new[] { "DialogueCanvas", "[DialogueManager]" }, report);

            GameObject player = GameObject.FindWithTag("Player");
            GameObject luzon = null, mindanao = null;
            foreach (TeleportArchGate gate in Object.FindObjectsByType<TeleportArchGate>(FindObjectsInactive.Include))
            {
                if (gate.Region == Lalim.Core.Region.Luzon) luzon = gate.gameObject;
                else if (gate.Region == Lalim.Core.Region.Mindanao) mindanao = gate.gameObject;
            }
            if (player == null || luzon == null || mindanao == null) { report.AppendLine("Player or arches not found."); return; }

            GameObject container = GameObject.Find(Container);
            if (container == null)
            {
                container = new GameObject(Container);
                Undo.RegisterCreatedObjectUndo(container, "Add Sirena");
            }

            // The talks at the arches, seen from behind the diver: Sirena in front of the Luzon arch on
            // the left, the diver in the middle facing the Visayas arch, the dugong on the right.
            Vector3 start = player.transform.position;
            Vector3 visayas = (luzon.transform.position + mindanao.transform.position) * 0.5f;
            foreach (TeleportArchGate gate in Object.FindObjectsByType<TeleportArchGate>(FindObjectsInactive.Include))
                if (gate.Region == Lalim.Core.Region.Visayas) visayas = gate.transform.position;
            Vector3 talkPos = luzon.transform.position + new Vector3(4.87f, 0.2f, 1.63f);
            Vector3 talkForward = Vector3.ProjectOnPlane(visayas - talkPos, Vector3.up).normalized;
            Vector3 talkRight = Vector3.Cross(Vector3.up, talkForward);

            // The dugong's pivot height above its body's middle (so spots are body heights).
            var dugongPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DugongPrefabPath);
            float dugongLift = 0f;
            if (dugongPrefab != null)
            {
                Renderer r = dugongPrefab.GetComponentInChildren<SkinnedMeshRenderer>();
                if (r == null) r = dugongPrefab.GetComponentInChildren<Renderer>();
                if (r != null) dugongLift = r.bounds.center.y - dugongPrefab.transform.position.y;
            }

            Transform greet = Spot(container, "Sirena_GreetSpot", start + new Vector3(0f, -1.5f, 4.2f), start);
            Transform arch = Spot(container, "Sirena_ArchSpot", luzon.transform.position + new Vector3(2.25f, -0.5f, -1.06f), talkPos);
            Transform talkPoint = Spot(container, "Diver_TalkPoint", talkPos, talkPos + talkForward);
            Transform dugongIntro = Spot(container, "Dugong_IntroSpot", mindanao.transform.position + new Vector3(1.57f, 0.85f, 0.34f), talkPos);
            Transform dugongTalk = Spot(container, "Dugong_TalkSpot", talkPos + talkRight * 1.7f + talkForward * 0.7f + Vector3.up * -0.15f, talkPos + talkRight * 1.7f + talkForward * 2f);
            Transform dugongStart = Spot(container, "Dugong_StartSpot", start + new Vector3(2.4f, -0.2f - dugongLift, 0f), start + new Vector3(2.4f, 0f, 5f));
            Transform shot = Spot(container, "Sirena_TalkCamera", talkPos + new Vector3(4.83f, 1.8f, -1.94f), visayas + new Vector3(0.18f, 1.13f, -0.21f), pitch: true);

            // Nothing to fight or spend here: the ability, health and stamina HUD stays hidden.
            GameObject hud = GameObject.Find("GameHUD");
            if (hud != null)
            {
                foreach (string name in new[] { "BottomRight_Cluster", "Btn_SeagrassMend", "HealthBar", "RiptideTimer", "StaminaOrbs" })
                {
                    Transform t = hud.transform.Find(name);
                    if (t == null || !t.gameObject.activeSelf) continue;
                    Undo.RecordObject(t.gameObject, "Hide " + name);
                    t.gameObject.SetActive(false);
                }
            }

            // The dugong: inactive in the scene; Sirena brings it in.
            DugongCompanion dugong = Object.FindAnyObjectByType<DugongCompanion>(FindObjectsInactive.Include);
            if (dugong == null && dugongPrefab != null)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(dugongPrefab);
                Undo.RegisterCreatedObjectUndo(go, "Add Dugong");
                go.transform.SetPositionAndRotation(dugongStart.position, dugongStart.rotation);
                dugong = go.GetComponent<DugongCompanion>();
                report.AppendLine("Added PF_Dugong (inactive until Sirena brings it).");
            }
            if (dugong != null) dugong.gameObject.SetActive(false);

            SirenaGuide guide = Object.FindAnyObjectByType<SirenaGuide>(FindObjectsInactive.Include);
            if (guide == null)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(sirenaPrefab);
                Undo.RegisterCreatedObjectUndo(go, "Add Sirena");
                go.transform.SetPositionAndRotation(greet.position, greet.rotation);
                guide = go.GetComponent<SirenaGuide>();
                report.AppendLine("Added PF_Sirena.");
            }
            Undo.RecordObject(guide, "Wire Sirena");
            guide.EditorSetup(guide.GetComponentInChildren<Animator>(), greet, arch, dugongIntro, dugongTalk, dugongStart, talkPoint, shot, dugong);
            EditorUtility.SetDirty(guide);

            EditorSceneManager.MarkSceneDirty(scene);
            report.AppendLine("Sirena placed; save the scene.");
        }

        /// <summary>Finds or creates a place (kept where it is if it already exists), facing <paramref name="lookAt"/>.</summary>
        private static Transform Spot(GameObject container, string name, Vector3 position, Vector3 lookAt, bool pitch = false)
        {
            Transform t = container.transform.Find(name);
            if (t != null) return t;
            t = new GameObject(name).transform;
            Undo.RegisterCreatedObjectUndo(t.gameObject, "Add " + name);
            t.SetParent(container.transform, false);
            Vector3 dir = lookAt - position;
            if (!pitch) dir.y = 0f;
            t.SetPositionAndRotation(position, Quaternion.LookRotation(dir.normalized));
            return t;
        }
    }
}
#endif
