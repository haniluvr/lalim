using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Lalim.Core;
using Lalim.UI;

namespace Lalim.Editor
{
    /// <summary>
    /// Builds the shared 3-slot save modal (SaveSlotsModalUI) as its own prefab, in the same look as
    /// the Settings modal ("Rectangle Modal" panel, "rounded-btn" cards, PlusJakartaSans outlined text,
    /// Spicy Sale title like the main menu buttons, X close button top-right),
    /// then installs it in:
    ///  - 02_MainMenu on its own overlay canvas ("SaveSlotsCanvas"), wired to MainMenuUI's Load button;
    ///  - GameHUD ▸ PauseModal (replacing the old SlotsPanel), wired to PauseModalUI.
    /// Re-running rebuilds the prefab and re-installs it; hand edits to the prefab are replaced.
    ///
    /// Tools/Lalim/Abilities/8. Build Save Slots Modal
    /// </summary>
    public static class SaveSlotsModalBuilder
    {
        public const string PrefabPath = "Assets/Lalim/Prefabs/UI/SaveSlotsModal.prefab";
        private const string HudPrefabPath = "Assets/Lalim/Prefabs/UI/GameHUD.prefab";
        private const string MainMenuScenePath = "Assets/Lalim/Scenes/02_MainMenu/02_MainMenu.unity";

        private const string ModalSpritePath = "Assets/Lalim/Sprites/UI/Buttons/Rectangle Modal.png";
        private const string ConfirmSpritePath = "Assets/Lalim/Sprites/UI/Buttons/Square Modal.png";
        private const string FilledSpritePath = "Assets/Lalim/Sprites/UI/Buttons/rounded-btn.png";
        private const string EmptySpritePath = "Assets/Lalim/Sprites/UI/Buttons/rounded-btn-secondary.png";
        private const string WarningSpritePath = "Assets/Lalim/Sprites/UI/Buttons/rounded-btn-warning.png";
        private const string CircleSpritePath = "Assets/Lalim/Sprites/UI/Buttons/Circle Button.png";
        private const string RenameIconPath = "Assets/Lalim/Sprites/UI/Icons/icon_rename.png";
        private const string DeleteIconPath = "Assets/Lalim/Sprites/UI/Icons/icon_delete.png";
        private const string CloseIconPath = "Assets/Lalim/Sprites/UI/Icons/icon_close.png";
        private const string DisplayFontPath = "Assets/Lalim/Fonts/Spicy Sale SDF.asset"; // main menu buttons' font
        private const string TitleFontPath = "Assets/Lalim/Fonts/PlusJakartaSans-ExtraBold SDF.asset";
        private const string BodyFontPath = "Assets/Lalim/Fonts/PlusJakartaSans-SemiBold SDF.asset";
        private const string TitleMaterialPath = "Assets/Lalim/Fonts/PlusJakartaSans-ExtraBold SDF Outline Title.mat";
        private const string BodyMaterialPath = "Assets/Lalim/Fonts/PlusJakartaSans-SemiBold SDF Outline Body.mat";

        private static readonly Color Foam = new Color(0.86f, 0.97f, 0.98f, 1f);
        private static readonly Color MenuText = new Color(0.976f, 0.992f, 0.996f, 1f); // main menu button labels
        private static readonly Color InputBack = new Color(0.01f, 0.12f, 0.18f, 0.55f);

        // Geometry (1920×1080 reference units) — panel matches the Settings modal.
        private const float PanelW = 1280f, PanelH = 861f;
        private const float CardW = 820f, CardH = 176f, CardStep = 186f, CardsY = -26f;
        // Card text column: 60 px in from the card's left edge, up to the rename button.
        private const float TextLeft = -CardW * 0.5f + 60f, TextRight = 200f;

        private static Sprite _modal, _confirmModal, _filled, _empty, _warning, _circle, _renameIcon, _deleteIcon, _closeIcon;
        private static TMP_FontAsset _titleFont, _bodyFont, _displayFont;
        private static Material _titleMat, _bodyMat;

        [MenuItem("Tools/Lalim/Abilities/8. Build Save Slots Modal", false, 108)]
        public static void BuildAndInstall()
        {
            GameObject prefab = BuildPrefab();
            if (prefab == null) return;
            InstallInHud(prefab);
            InstallInMainMenu(prefab);
        }

        /// <summary>Called by the pause modal builder after it rebuilds PauseModal.</summary>
        public static void InstallInHudOnly()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) prefab = BuildPrefab();
            if (prefab != null) InstallInHud(prefab);
        }

        // ─────────────────────────────────────────────
        // Prefab
        // ─────────────────────────────────────────────

        public static GameObject BuildPrefab()
        {
            if (!LoadAssets()) return null;

            var root = new GameObject("SaveSlotsModal", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            try
            {
                Stretch(root.transform);
                var canvas = root.GetComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = 115; // above the pause panel (100), under Settings (120)

                Image dim = NewImage(root.transform, "Dim", null, new Color(0f, 0.03f, 0.08f, 0.45f));
                Stretch(dim.transform);
                dim.raycastTarget = true;

                var ui = root.AddComponent<SaveSlotsModalUI>();
                var so = new SerializedObject(ui);

                Image panelImg = NewImage(root.transform, "Panel", _modal, Color.white);
                RectTransform panel = panelImg.rectTransform;
                Center(panel, Vector2.zero, new Vector2(PanelW, PanelH));
                panelImg.raycastTarget = true;
                panel.gameObject.AddComponent<FitInsideParent>();

                // Same look as the main menu's NEW GAME / LOAD GAME labels (Spicy Sale, its own material).
                TMP_Text title = Text(panel, "Title", "LOAD GAME", _displayFont, null, 64f, new Vector2(0f, 330f), new Vector2(760f, 90f));
                title.characterSpacing = 6f;
                title.color = MenuText;
                so.FindProperty("_title").objectReferenceValue = title;

                var cards = so.FindProperty("_cards");
                cards.arraySize = SaveManager.MAX_SLOTS;
                for (int i = 0; i < SaveManager.MAX_SLOTS; i++)
                    BuildCard(panel, i, new Vector2(0f, CardsY + CardStep - i * CardStep), cards.GetArrayElementAtIndex(i));

                TMP_Text status = Text(panel, "Status", "", _bodyFont, _bodyMat, 26f, new Vector2(0f, -345f), new Vector2(860f, 40f));
                status.color = Foam;
                so.FindProperty("_statusText").objectReferenceValue = status;

                // Close (X) in the panel's top-right corner, replacing the old Back pill.
                Button close = IconButton(panel, "Btn_Close", _closeIcon, Vector2.zero);
                var closeRt = (RectTransform)close.transform;
                closeRt.anchorMin = closeRt.anchorMax = new Vector2(1f, 1f);
                closeRt.anchoredPosition = new Vector2(-150f, -100f); // left of the art's highlight dot
                so.FindProperty("_closeButton").objectReferenceValue = close;

                so.FindProperty("_filledSprite").objectReferenceValue = _filled;
                so.FindProperty("_emptySprite").objectReferenceValue = _empty;
                so.FindProperty("_primarySprite").objectReferenceValue = _filled;
                so.FindProperty("_dangerSprite").objectReferenceValue = _warning;
                so.FindProperty("_cancelSprite").objectReferenceValue = _empty;

                BuildConfirm(root.transform, so);
                so.ApplyModifiedPropertiesWithoutUndo();

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Debug.Log($"[SaveSlotsModalBuilder] Built {PrefabPath}");
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildCard(RectTransform panel, int index, Vector2 pos, SerializedProperty card)
        {
            Button button = Pill(panel, $"Slot{index + 1}", null, pos, new Vector2(CardW, CardH), 0f, out _);
            var colors = button.colors;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.7f);
            button.colors = colors;
            var rt = (RectTransform)button.transform;

            // Name and details stacked tight against a shared baseline gap (name sits on it, details
            // hang from it), in a column padded in from the card's left edge; icons sit on the right.
            const float textW = TextRight - TextLeft, textX = (TextLeft + TextRight) * 0.5f;
            // Boxes are a full line tall (Ellipsis hides a line that doesn't fit); the stack is set by
            // where the boxes meet: name's bottom at y = -2, details' top at y = -6.
            TMP_Text name = Text(rt, "Name", "Empty", _titleFont, _titleMat, 42f, new Vector2(textX, 30f), new Vector2(textW, 64f));
            name.alignment = TextAlignmentOptions.BottomLeft;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            TMP_Text detail = Text(rt, "Details", $"Slot {index + 1}", _bodyFont, _bodyMat, 26f, new Vector2(textX, -26f), new Vector2(textW, 40f));
            detail.alignment = TextAlignmentOptions.TopLeft;
            detail.textWrappingMode = TextWrappingModes.NoWrap;
            detail.overflowMode = TextOverflowModes.Ellipsis;

            // The edit box lines up with the name (its text is inset 18 px, so start it 18 px left).
            TMP_InputField input = NameInput(rt, new Vector2(textX - 18f, 24f), new Vector2(textW, 60f));

            Button rename = IconButton(rt, "Btn_Rename", _renameIcon, new Vector2(255f, 0f));
            Button delete = IconButton(rt, "Btn_Delete", _deleteIcon, new Vector2(345f, 0f));

            card.FindPropertyRelative("button").objectReferenceValue = button;
            card.FindPropertyRelative("background").objectReferenceValue = button.targetGraphic;
            card.FindPropertyRelative("nameText").objectReferenceValue = name;
            card.FindPropertyRelative("detailText").objectReferenceValue = detail;
            card.FindPropertyRelative("nameInput").objectReferenceValue = input;
            card.FindPropertyRelative("renameButton").objectReferenceValue = rename;
            card.FindPropertyRelative("deleteButton").objectReferenceValue = delete;
        }

        private static TMP_InputField NameInput(RectTransform parent, Vector2 pos, Vector2 size)
        {
            Image back = NewImage(parent, "NameInput", null, InputBack);
            RectTransform rt = back.rectTransform;
            Center(rt, pos, size);
            back.raycastTarget = true;

            var area = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
            area.transform.SetParent(rt, false);
            var areaRt = (RectTransform)area.transform;
            areaRt.anchorMin = Vector2.zero;
            areaRt.anchorMax = Vector2.one;
            areaRt.offsetMin = new Vector2(18f, 4f);
            areaRt.offsetMax = new Vector2(-18f, -4f);

            TMP_Text placeholder = Text(areaRt, "Placeholder", SaveManager.DEFAULT_PLAYER_NAME, _titleFont, _titleMat, 40f, Vector2.zero, Vector2.zero);
            StretchText(placeholder);
            placeholder.color = new Color(1f, 1f, 1f, 0.45f);
            TMP_Text text = Text(areaRt, "Text", "", _titleFont, _titleMat, 40f, Vector2.zero, Vector2.zero);
            StretchText(text);

            var input = back.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = back;
            input.textViewport = areaRt;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.fontAsset = _titleFont;
            input.pointSize = 40f;
            input.characterLimit = SaveManager.MAX_NAME_LENGTH;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.richText = false;
            input.onFocusSelectAll = true;
            input.customCaretColor = true;
            input.caretColor = Color.white;
            input.caretWidth = 3;
            input.selectionColor = new Color(0.66f, 0.92f, 0.92f, 0.5f);
            back.gameObject.SetActive(false);
            return input;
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

        private static void BuildConfirm(Transform root, SerializedObject so)
        {
            var layer = new GameObject("ConfirmLayer", typeof(RectTransform));
            layer.transform.SetParent(root, false);
            Stretch(layer.transform);
            Image dim = NewImage(layer.transform, "Dim", null, new Color(0f, 0.03f, 0.08f, 0.5f));
            Stretch(dim.transform);
            dim.raycastTarget = true;

            Image img = NewImage(layer.transform, "Panel", _confirmModal, Color.white);
            RectTransform panel = img.rectTransform;
            Center(panel, Vector2.zero, new Vector2(680f, 680f));
            img.preserveAspect = true;
            img.raycastTarget = true;
            panel.gameObject.AddComponent<FitInsideParent>();

            TMP_Text title = Text(panel, "Title", "Title", _titleFont, _titleMat, 46f, new Vector2(0f, 205f), new Vector2(560f, 70f));
            TMP_Text message = Text(panel, "Message", "Message", _bodyFont, _bodyMat, 28f, new Vector2(0f, 70f), new Vector2(560f, 170f));
            var buttons = so.FindProperty("_confirmButtons");
            var labels = so.FindProperty("_confirmLabels");
            buttons.arraySize = labels.arraySize = 2;
            for (int i = 0; i < 2; i++)
            {
                Button b = Pill(panel, $"Btn_Choice{i + 1}", "Choice", new Vector2(0f, -85f - i * 100f), new Vector2(420f, 84f), 32f, out TMP_Text label);
                buttons.GetArrayElementAtIndex(i).objectReferenceValue = b;
                labels.GetArrayElementAtIndex(i).objectReferenceValue = label;
            }

            so.FindProperty("_confirmPanel").objectReferenceValue = layer;
            so.FindProperty("_confirmTitle").objectReferenceValue = title;
            so.FindProperty("_confirmMessage").objectReferenceValue = message;
            layer.SetActive(false);
        }

        // ─────────────────────────────────────────────
        // Install
        // ─────────────────────────────────────────────

        private static void InstallInHud(GameObject prefab)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(HudPrefabPath);
            try
            {
                Transform pauseModal = root.transform.Find("PauseModal");
                if (pauseModal == null) { Debug.LogWarning("[SaveSlotsModalBuilder] GameHUD has no PauseModal — run '6. Build Pause Modal' first."); return; }

                foreach (string oldName in new[] { "SlotsPanel", "SaveSlotsModal" })
                {
                    Transform old = pauseModal.Find(oldName);
                    if (old != null) Object.DestroyImmediate(old.gameObject);
                }

                SaveSlotsModalUI modal = Place(prefab, pauseModal);
                var pause = pauseModal.GetComponent<PauseModalUI>();
                if (pause != null)
                {
                    var so = new SerializedObject(pause);
                    so.FindProperty("_saveSlots").objectReferenceValue = modal;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, HudPrefabPath);
                Debug.Log("[SaveSlotsModalBuilder] Installed in GameHUD ▸ PauseModal.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void InstallInMainMenu(GameObject prefab)
        {
            Scene scene = SceneManager.GetSceneByPath(MainMenuScenePath);
            bool openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Additive);

            try
            {
                MainMenuUI menu = null;
                foreach (GameObject go in scene.GetRootGameObjects())
                {
                    menu = go.GetComponentInChildren<MainMenuUI>(true);
                    if (menu != null) break;
                }
                if (menu == null) { Debug.LogWarning("[SaveSlotsModalBuilder] No MainMenuUI in 02_MainMenu."); return; }

                // Own overlay canvas (the menu canvas is Screen Space - Camera, so 3D props would draw over it).
                foreach (GameObject go in scene.GetRootGameObjects())
                    if (go.name == "SaveSlotsCanvas") { Object.DestroyImmediate(go); break; }

                var overlay = new GameObject("SaveSlotsCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                SceneManager.MoveGameObjectToScene(overlay, scene);
                var overlayCanvas = overlay.GetComponent<Canvas>();
                overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                overlayCanvas.sortingOrder = 190; // under the Settings overlay (200)
                var scaler = overlay.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;

                SaveSlotsModalUI modal = Place(prefab, overlay.transform);

                var so = new SerializedObject(menu);
                so.FindProperty("_saveSlotsModal").objectReferenceValue = modal;
                SerializedProperty loadButton = so.FindProperty("_loadGameButton");
                if (loadButton.objectReferenceValue == null)
                {
                    Button found = FindButton(scene, "LoadButton");
                    if (found != null) loadButton.objectReferenceValue = found;
                    else Debug.LogWarning("[SaveSlotsModalBuilder] Couldn't find a 'LoadButton' in 02_MainMenu — assign MainMenuUI ▸ Load Game Button by hand.");
                }
                so.ApplyModifiedPropertiesWithoutUndo();

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[SaveSlotsModalBuilder] Installed in 02_MainMenu.");
            }
            finally
            {
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static SaveSlotsModalUI Place(GameObject prefab, Transform parent)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = "SaveSlotsModal";
            Stretch(instance.transform);
            instance.transform.SetAsLastSibling();
            instance.SetActive(false);
            return instance.GetComponent<SaveSlotsModalUI>();
        }

        private static Button FindButton(Scene scene, string name)
        {
            foreach (GameObject go in scene.GetRootGameObjects())
                foreach (Button b in go.GetComponentsInChildren<Button>(true))
                    if (b.name == name) return b;
            return null;
        }

        // ─────────────────────────────────────────────
        // Assets
        // ─────────────────────────────────────────────

        private static bool LoadAssets()
        {
            EnsureSpriteImport(RenameIconPath);
            EnsureSpriteImport(DeleteIconPath);
            EnsureSpriteImport(CloseIconPath);

            _modal = AssetDatabase.LoadAssetAtPath<Sprite>(ModalSpritePath);
            _confirmModal = AssetDatabase.LoadAssetAtPath<Sprite>(ConfirmSpritePath);
            _filled = AssetDatabase.LoadAssetAtPath<Sprite>(FilledSpritePath);
            _empty = AssetDatabase.LoadAssetAtPath<Sprite>(EmptySpritePath);
            _warning = AssetDatabase.LoadAssetAtPath<Sprite>(WarningSpritePath);
            _circle = AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);
            _renameIcon = AssetDatabase.LoadAssetAtPath<Sprite>(RenameIconPath);
            _deleteIcon = AssetDatabase.LoadAssetAtPath<Sprite>(DeleteIconPath);
            _closeIcon = AssetDatabase.LoadAssetAtPath<Sprite>(CloseIconPath);
            _displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DisplayFontPath);
            _titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontPath);
            _bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyFontPath);
            _titleMat = AssetDatabase.LoadAssetAtPath<Material>(TitleMaterialPath);
            _bodyMat = AssetDatabase.LoadAssetAtPath<Material>(BodyMaterialPath);

            if (_modal == null || _confirmModal == null || _filled == null || _empty == null || _warning == null)
            {
                Debug.LogError("[SaveSlotsModalBuilder] Missing modal / button sprites under Sprites/UI/Buttons.");
                return false;
            }
            if (_renameIcon == null || _deleteIcon == null || _closeIcon == null)
            {
                Debug.LogError("[SaveSlotsModalBuilder] Missing icon_rename / icon_delete / icon_close .png under Sprites/UI/Icons.");
                return false;
            }
            if (_titleFont == null || _bodyFont == null || _displayFont == null)
            {
                Debug.LogError("[SaveSlotsModalBuilder] Missing PlusJakartaSans / Spicy Sale SDF fonts.");
                return false;
            }
            return true;
        }

        private static void EnsureSpriteImport(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return;
            if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        // ─────────────────────────────────────────────
        // Pieces
        // ─────────────────────────────────────────────

        private static Button Pill(Transform parent, string name, string label, Vector2 pos, Vector2 size, float fontSize, out TMP_Text text)
        {
            Image img = NewImage(parent, name, _filled, Color.white);
            Center(img.rectTransform, pos, size);
            img.raycastTarget = true;

            var button = img.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(0.92f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.75f, 0.9f, 0.95f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            button.targetGraphic = img;

            text = null;
            if (label != null)
            {
                text = Text(img.rectTransform, "Label", label, _titleFont, _titleMat, fontSize, Vector2.zero, size - new Vector2(40f, 10f));
                text.textWrappingMode = TextWrappingModes.NoWrap;
            }
            return button;
        }

        private static Button IconButton(RectTransform parent, string name, Sprite icon, Vector2 pos)
        {
            Image circle = NewImage(parent, name, _circle, Color.white);
            Center(circle.rectTransform, pos, new Vector2(84f, 84f));
            circle.preserveAspect = true;
            circle.raycastTarget = true;
            var button = circle.gameObject.AddComponent<Button>();
            button.targetGraphic = circle;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.92f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.75f, 0.9f, 0.95f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;

            Image glyph = NewImage(circle.rectTransform, "Icon", icon, Color.white);
            Center(glyph.rectTransform, Vector2.zero, new Vector2(42f, 42f));
            glyph.preserveAspect = true;
            return button;
        }

        private static TMP_Text Text(Transform parent, string name, string value, TMP_FontAsset font, Material material, float size, Vector2 pos, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            Center(rt, pos, box);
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

        private static Image NewImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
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
