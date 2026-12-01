using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Lalim.UI;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Builds PF_SirenaCoachBox, the tutorial's small Sirena box (TUTORIAL_IMPLEMENTATION_PLAN §3.3):
    /// the short dialogue box art top-left in the quest box's slot, the Sirena portrait spilling out
    /// of its top-left corner, and the quest box's text styles. Rebuilding overwrites the prefab.
    /// </summary>
    public static class SirenaCoachBoxBuilder
    {
        private const string PrefabPath = "Assets/Lalim/Prefabs/LevelFlow/PF_SirenaCoachBox.prefab";
        private const string FramePath = "Assets/Lalim/Sprites/UI/Dialogue Boxes/Short Dialogue Box.png";
        private const string PortraitPath = "Assets/Lalim/Sprites/Characters/sirena.png";
        private const string NameFontPath = "Assets/Lalim/Fonts/PlusJakartaSans-ExtraBold SDF Padded.asset";
        private const string LineFontPath = "Assets/Lalim/Fonts/PlusJakartaSans-Medium SDF Padded.asset";

        // Sorting (plan §3.1): above the spotlight (74–76), below the act toast (78).
        private const int Sorting = 77;

        // The quest box's slot; the quest box's width, and the art's 2.62 : 1 (1115 × 425).
        private static readonly Vector2 BoxPosition = new Vector2(40f, -35f);
        private static readonly Vector2 BoxSize = new Vector2(640f, 244f);
        // The whole box drawn at 80% (2026-10-31: full size read too big on a phone); its layout stays as tuned.
        private const float BoxScale = 0.8f;

        // The quest box's Title and Objective colours (PF_QuestObjectiveUI).
        private static readonly Color NameColor = new Color(0.204f, 0.275f, 0.431f, 1f);
        private static readonly Color LineColor = new Color(0.086f, 0.11f, 0.165f, 1f);

        // The text starts clear of the portrait and stops before the right curve (hand-tuned 2026-10-31).
        private const float TextLeft = 216.5f, NameRight = 34.4f, LineRight = 23.5f;

        [MenuItem("Tools/Lalim/Tutorial/Build Sirena Box Prefab")]
        public static void Build()
        {
            var root = new GameObject("PF_SirenaCoachBox", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            try
            {
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = Sorting;
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                // Shrink = the smaller of the width and height scales: on 16:9 and wider phones (the game's
                // only target) that is the height scale, the size tuned in the tutorial. The levels' quest
                // box scales the same way (LevelUIPrefabs).
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Shrink;

                var box = Child(root.transform, "Box", typeof(CanvasGroup));
                box.anchorMin = box.anchorMax = new Vector2(0f, 1f);
                box.pivot = new Vector2(0f, 1f);
                box.anchoredPosition = BoxPosition;
                box.sizeDelta = BoxSize;
                box.localScale = new Vector3(BoxScale, BoxScale, 1f);

                var frame = Child(box, "Frame", typeof(Image));
                Stretch(frame);
                var frameImage = frame.GetComponent<Image>();
                frameImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(FramePath);
                frameImage.preserveAspect = true;
                frameImage.raycastTarget = true;   // the box's tap area

                // Taller than the frame and anchored to its bottom-left, so it spills out of the top.
                var portrait = Child(box, "Portrait", typeof(Image));
                portrait.anchorMin = portrait.anchorMax = Vector2.zero;
                portrait.pivot = Vector2.zero;
                portrait.anchoredPosition = new Vector2(-6.5f, -6.6f);
                portrait.sizeDelta = new Vector2(200f, 241f);   // sirena.png's 660 × 795
                portrait.localScale = Vector3.one * 1.0725f;
                var portraitImage = portrait.GetComponent<Image>();
                portraitImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PortraitPath);
                portraitImage.preserveAspect = true;
                portraitImage.raycastTarget = false;

                var name = Text(box, "Name", NameFontPath, NameColor);
                name.rectTransform.anchorMin = new Vector2(0f, 1f);
                name.rectTransform.anchorMax = new Vector2(1f, 1f);
                name.rectTransform.pivot = new Vector2(0f, 1f);
                name.rectTransform.offsetMin = new Vector2(TextLeft, -76f);
                name.rectTransform.offsetMax = new Vector2(-NameRight, -34f);
                name.text = "SIRENA";
                name.fontSize = 30f;
                name.alignment = TextAlignmentOptions.BottomLeft;
                name.textWrappingMode = TextWrappingModes.NoWrap;

                var line = Text(box, "Line", LineFontPath, LineColor);
                line.rectTransform.anchorMin = Vector2.zero;
                line.rectTransform.anchorMax = Vector2.one;
                line.rectTransform.offsetMin = new Vector2(TextLeft, 35.5f);
                line.rectTransform.offsetMax = new Vector2(-LineRight, -86.5f);
                line.text = "The first breath returns. Now... we test the water's memory.";
                // A fixed size: at most three lines show, and a longer line scrolls (SirenaCoachUI).
                line.enableAutoSizing = false;
                line.fontSize = 32f;
                line.lineSpacing = -6f;
                line.alignment = TextAlignmentOptions.TopLeft;
                line.textWrappingMode = TextWrappingModes.Normal;
                line.overflowMode = TextOverflowModes.Overflow;

                // The dialogue box's ▼ spot (DialogueManager: anchor 0.95, 0.13; 26 × 19.5).
                var next = Child(box, "NextArrow", typeof(Image));
                next.anchorMin = next.anchorMax = new Vector2(0.92f, 0.16f);
                next.sizeDelta = new Vector2(26f, 19.5f);
                next.GetComponent<Image>().raycastTarget = false;
                next.gameObject.SetActive(false);

                var ui = root.AddComponent<SirenaCoachUI>();
                var so = new SerializedObject(ui);
                so.FindProperty("_group").objectReferenceValue = box.GetComponent<CanvasGroup>();
                so.FindProperty("_box").objectReferenceValue = box;
                so.FindProperty("_line").objectReferenceValue = line;
                so.FindProperty("_nextArrow").objectReferenceValue = next.GetComponent<Image>();
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool ok);
                Debug.Log(ok ? $"[SirenaCoachBox] Saved {PrefabPath}" : "[SirenaCoachBox] Could not save the prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static RectTransform Child(Transform parent, string name, params System.Type[] components)
        {
            var go = new GameObject(name, typeof(RectTransform));
            foreach (System.Type t in components) go.AddComponent(t);
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, string fontPath, Color color)
        {
            var t = Child(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            t.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath);
            t.color = color;
            t.raycastTarget = false;
            return t;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
