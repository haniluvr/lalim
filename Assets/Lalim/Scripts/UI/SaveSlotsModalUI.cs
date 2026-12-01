using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Lalim.Core;

namespace Lalim.UI
{
    /// <summary>
    /// The 3-slot save modal, shared by the main menu (Load) and the pause menu (Save).
    ///
    /// Each card shows the slot's player name with rename (✎) and delete (🗑) buttons, and a line
    /// with slot · region · zones · last saved.
    ///  - Load mode: tapping a saved slot loads it; empty slots show "Empty" and can't be tapped.
    ///  - Save mode: tapping a slot saves there; a slot holding another save asks before overwriting.
    ///    The slot the running game saves to is marked "(current)" and can't be deleted from here.
    ///  - Rename edits only the name (SaveManager.RenameSlot), never the slot's progress.
    ///
    /// The owner (MainMenuUI / PauseModalUI) does the actual load or save in the callback and
    /// forwards Escape / Android back to Back(). Built by Tools/Lalim/Abilities/8. Build Save Slots Modal.
    /// </summary>
    public class SaveSlotsModalUI : MonoBehaviour
    {
        public enum Mode { Load, Save }

        [Serializable]
        public class SlotCard
        {
            public Button button;
            public Image background;
            public TMP_Text nameText;
            public TMP_Text detailText;
            public TMP_InputField nameInput;
            public Button renameButton;
            public Button deleteButton;
        }

        [Header("Panel")]
        [SerializeField] private TMP_Text _title;
        [SerializeField] private SlotCard[] _cards = new SlotCard[SaveManager.MAX_SLOTS];
        [SerializeField] private Button _closeButton;   // X, top-right
        [SerializeField] private TMP_Text _statusText;

        [Header("Sprites")]
        [SerializeField] private Sprite _filledSprite;   // rounded-btn
        [SerializeField] private Sprite _emptySprite;    // rounded-btn-secondary
        [SerializeField] private Sprite _primarySprite;  // confirm: main action
        [SerializeField] private Sprite _dangerSprite;   // confirm: delete / overwrite
        [SerializeField] private Sprite _cancelSprite;   // confirm: cancel

        [Header("Confirm dialog")]
        [SerializeField] private GameObject _confirmPanel;
        [SerializeField] private TMP_Text _confirmTitle;
        [SerializeField] private TMP_Text _confirmMessage;
        [SerializeField] private Button[] _confirmButtons = new Button[2];
        [SerializeField] private TMP_Text[] _confirmLabels = new TMP_Text[2];

        [Header("Toast")]
        [SerializeField] private float _statusSeconds = 2.2f;

        /// <summary>A slot was renamed or deleted (the main menu re-checks its Load button).</summary>
        public event Action SlotsChanged;

        public bool IsOpen => gameObject.activeSelf;
        public Mode CurrentMode { get; private set; }

        private enum Choice { Primary, Danger, Cancel }

        // A tap that ends a rename (focus moves to the card or the pencil) must not also load,
        // save or restart the rename, so clicks this soon after an edit ends are ignored.
        private const float EditSettleSeconds = 0.35f;

        private Action<int> _onSlotChosen;
        private Action _onClosed;
        private readonly Action[] _confirmActions = new Action[2];
        private int _editingSlot = -1;
        private string _nameBeforeEdit;
        private float _editEndedAt = -10f;
        private float _statusTimer;
        private bool _bound;

        // ─────────────────────────────────────────────
        // Open / close
        // ─────────────────────────────────────────────

        /// <summary>Main menu: pick a saved slot to load. 'onLoad' gets the slot index.</summary>
        public void OpenLoad(Action<int> onLoad, Action onClosed = null) => Open(Mode.Load, onLoad, onClosed);

        /// <summary>Pause menu: pick a slot to save into (overwrite already confirmed). 'onSave' gets the slot index.</summary>
        public void OpenSave(Action<int> onSave, Action onClosed = null) => Open(Mode.Save, onSave, onClosed);

        private void Open(Mode mode, Action<int> onChosen, Action onClosed)
        {
            BindOnce();
            CurrentMode = mode;
            _onSlotChosen = onChosen;
            _onClosed = onClosed;
            if (_title != null) _title.text = mode == Mode.Load ? "LOAD GAME" : "SAVE GAME";
            if (_statusText != null) _statusText.text = "";
            _statusTimer = 0f;
            HideConfirm();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Refresh();
        }

        /// <summary>Closes and tells the owner (X button / Escape).</summary>
        public void Close()
        {
            Action closed = _onClosed;
            ForceClose();
            closed?.Invoke();
        }

        /// <summary>Closes without calling back (owner is closing everything itself).</summary>
        public void ForceClose()
        {
            EndRename(commit: false);
            HideConfirm();
            _onSlotChosen = null;
            _onClosed = null;
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        /// <summary>Escape / Android back: leave the rename or dialog first, then close.</summary>
        public void Back()
        {
            if (_editingSlot >= 0) { EndRename(commit: false); return; }
            if (JustFinishedEditing) return; // the text box already used this Escape to cancel
            if (_confirmPanel != null && _confirmPanel.activeSelf) { HideConfirm(); return; }
            Close();
        }

        // ─────────────────────────────────────────────
        // Lifecycle
        // ─────────────────────────────────────────────

        private void Awake() => BindOnce();

        private void Update()
        {
            if (_statusTimer <= 0f || _statusText == null) return;
            _statusTimer -= Time.unscaledDeltaTime; // the pause menu runs at timeScale 0
            if (_statusTimer <= 0f) _statusText.text = "";
        }

        private void BindOnce()
        {
            if (_bound) return;
            _bound = true;

            if (_closeButton != null) _closeButton.onClick.AddListener(Back);
            for (int i = 0; i < _cards.Length; i++)
            {
                int slot = i;
                SlotCard card = _cards[i];
                if (card == null) continue;
                if (card.button != null) card.button.onClick.AddListener(() => OnCardClicked(slot));
                if (card.renameButton != null) card.renameButton.onClick.AddListener(() => OnRenameClicked(slot));
                if (card.deleteButton != null) card.deleteButton.onClick.AddListener(() => OnDeleteClicked(slot));
                if (card.nameInput != null)
                {
                    card.nameInput.characterLimit = SaveManager.MAX_NAME_LENGTH;
                    card.nameInput.richText = false;
                    card.nameInput.lineType = TMP_InputField.LineType.SingleLine;
                    card.nameInput.onEndEdit.AddListener(_ => OnNameEditEnded(slot));
                    card.nameInput.gameObject.SetActive(false);
                }
            }
            for (int i = 0; i < _confirmButtons.Length; i++)
            {
                int index = i;
                if (_confirmButtons[i] != null) _confirmButtons[i].onClick.AddListener(() => OnConfirmChosen(index));
            }
        }

        // ─────────────────────────────────────────────
        // Cards
        // ─────────────────────────────────────────────

        public void Refresh()
        {
            SaveManager save = SaveManager.Instance;
            for (int i = 0; i < _cards.Length; i++)
            {
                SlotCard card = _cards[i];
                if (card == null) continue;

                bool hasFile = save != null && save.HasSave(i);
                SaveData data = hasFile ? save.PeekSlot(i) : null;
                bool isCurrent = CurrentMode == Mode.Save && save != null && save.IsSlotBound && save.CurrentSlot == i;
                string slotTag = $"Slot {i + 1}{(isCurrent ? " (current)" : "")}";

                string name, detail;
                if (data != null)
                {
                    name = string.IsNullOrEmpty(data.playerName) ? SaveManager.DEFAULT_PLAYER_NAME : data.playerName;
                    detail = $"{slotTag} · {DescribeProgress(data)}";
                }
                else if (hasFile)
                {
                    name = "Damaged save";                       // LoadGame still tries the backup
                    detail = $"{slotTag} · can't be read";
                }
                else
                {
                    name = "Empty";
                    detail = CurrentMode == Mode.Save ? $"{slotTag} · tap to save here" : slotTag;
                }

                if (card.nameText != null) { card.nameText.text = name; card.nameText.gameObject.SetActive(_editingSlot != i); }
                if (card.detailText != null) card.detailText.text = detail;
                if (card.background != null)
                {
                    Sprite sprite = hasFile ? _filledSprite : _emptySprite;
                    if (sprite != null) card.background.sprite = sprite;
                }
                if (card.button != null) card.button.interactable = hasFile || CurrentMode == Mode.Save;
                SetActive(card.renameButton, data != null);
                SetActive(card.deleteButton, hasFile && !isCurrent);
            }
        }

        /// <summary>"Luzon · 2 zones · Oct 28, 14:02" — shared with the pause menu's overwrite prompt.</summary>
        public static string DescribeProgress(SaveData data)
        {
            if (data == null) return "Empty";
            string region = data.lastRegion >= 0 && Enum.IsDefined(typeof(Region), data.lastRegion)
                ? ((Region)data.lastRegion).ToString()
                : "Start";
            int zones = data.completedZoneIds != null ? data.completedZoneIds.Count : 0;
            string when = "";
            if (DateTime.TryParse(data.lastSaveTimestamp, null, DateTimeStyles.RoundtripKind, out DateTime utc))
                when = " · " + utc.ToLocalTime().ToString("MMM d, HH:mm", CultureInfo.InvariantCulture);
            return $"{region} · {zones} zone{(zones == 1 ? "" : "s")}{when}";
        }

        private bool JustFinishedEditing => Time.unscaledTime - _editEndedAt < EditSettleSeconds;

        private void OnCardClicked(int slot)
        {
            if (_editingSlot >= 0 || JustFinishedEditing) return;
            SaveManager save = SaveManager.Instance;
            if (save == null) return;

            if (CurrentMode == Mode.Load)
            {
                if (!save.HasSave(slot)) return;
                Choose(slot);
                return;
            }

            bool isOwnSlot = save.IsSlotBound && save.CurrentSlot == slot;
            if (save.HasSave(slot) && !isOwnSlot)
            {
                SaveData existing = save.PeekSlot(slot);
                string who = existing != null ? existing.playerName : "a damaged save";
                Confirm($"Overwrite Slot {slot + 1}?",
                        $"This replaces {who}'s save:\n<size=85%>{DescribeProgress(existing)}</size>",
                        ("Overwrite", Choice.Danger, () => Choose(slot)),
                        ("Cancel", Choice.Cancel, null));
                return;
            }
            Choose(slot);
        }

        private void Choose(int slot)
        {
            Action<int> chosen = _onSlotChosen;
            chosen?.Invoke(slot);
        }

        // ─────────────────────────────────────────────
        // Rename
        // ─────────────────────────────────────────────

        private void OnRenameClicked(int slot)
        {
            if (JustFinishedEditing) return;          // this tap is what ended the edit (pencil works as a toggle)
            if (_editingSlot == slot) { EndRename(commit: true); return; }
            if (_editingSlot >= 0) EndRename(commit: true);

            SaveData data = SaveManager.Instance != null ? SaveManager.Instance.PeekSlot(slot) : null;
            SlotCard card = _cards[slot];
            if (data == null || card == null || card.nameInput == null) return;

            _editingSlot = slot;
            _nameBeforeEdit = string.IsNullOrEmpty(data.playerName) ? SaveManager.DEFAULT_PLAYER_NAME : data.playerName;
            if (card.nameText != null) card.nameText.gameObject.SetActive(false);
            card.nameInput.gameObject.SetActive(true);
            card.nameInput.SetTextWithoutNotify(_nameBeforeEdit);
            card.nameInput.onFocusSelectAll = true;
            card.nameInput.Select();
            card.nameInput.ActivateInputField();   // opens the on-screen keyboard on mobile
        }

        /// <summary>Enter / Done / tapping elsewhere commits; Escape (TMP's wasCanceled) keeps the old name.</summary>
        private void OnNameEditEnded(int slot)
        {
            if (_editingSlot != slot) return;
            TMP_InputField input = _cards[slot].nameInput;
            FinishRename(slot, commit: input != null && !input.wasCanceled);
        }

        private void EndRename(bool commit)
        {
            if (_editingSlot < 0) return;
            int slot = _editingSlot;
            TMP_InputField input = _cards[slot].nameInput;
            if (!commit && input != null) input.SetTextWithoutNotify(_nameBeforeEdit);
            FinishRename(slot, commit);
            if (input != null && input.isFocused) input.DeactivateInputField();
        }

        private void FinishRename(int slot, bool commit)
        {
            if (_editingSlot != slot) return;
            _editingSlot = -1;
            _editEndedAt = Time.unscaledTime;

            SlotCard card = _cards[slot];
            string typed = card.nameInput != null ? card.nameInput.text : _nameBeforeEdit;
            if (card.nameInput != null) card.nameInput.gameObject.SetActive(false);
            if (card.nameText != null) card.nameText.gameObject.SetActive(true);

            string newName = SaveManager.SanitizeName(typed);
            if (commit && newName != _nameBeforeEdit && SaveManager.Instance != null)
            {
                if (SaveManager.Instance.RenameSlot(slot, newName))
                {
                    ShowStatus($"Renamed to {newName}");
                    SlotsChanged?.Invoke();
                }
                else ShowStatus("Couldn't rename. Please try again.");
            }
            Refresh();
        }

        // ─────────────────────────────────────────────
        // Delete
        // ─────────────────────────────────────────────

        private void OnDeleteClicked(int slot)
        {
            if (_editingSlot >= 0) EndRename(commit: true);
            SaveManager save = SaveManager.Instance;
            if (save == null || !save.HasSave(slot)) return;

            SaveData data = save.PeekSlot(slot);
            string who = data != null ? data.playerName : "this damaged save";
            Confirm($"Delete Slot {slot + 1}?",
                    $"{who}'s progress will be lost for good.\n<size=85%>{DescribeProgress(data)}</size>",
                    ("Delete", Choice.Danger, () =>
                    {
                        save.DeleteSave(slot);
                        ShowStatus($"Slot {slot + 1} deleted");
                        Refresh();
                        SlotsChanged?.Invoke();
                    }),
                    ("Cancel", Choice.Cancel, null));
        }

        // ─────────────────────────────────────────────
        // Confirm dialog (2 choices; a null action just closes it)
        // ─────────────────────────────────────────────

        private void Confirm(string title, string message, params (string label, Choice kind, Action action)[] choices)
        {
            if (_confirmPanel == null)
            {
                if (choices.Length > 0) choices[0].action?.Invoke();
                return;
            }
            if (_confirmTitle != null) _confirmTitle.text = title;
            if (_confirmMessage != null) _confirmMessage.text = message;
            for (int i = 0; i < _confirmButtons.Length; i++)
            {
                bool used = i < choices.Length;
                _confirmActions[i] = used ? choices[i].action : null;
                if (_confirmButtons[i] == null) continue;
                _confirmButtons[i].gameObject.SetActive(used);
                if (!used) continue;
                if (i < _confirmLabels.Length && _confirmLabels[i] != null) _confirmLabels[i].text = choices[i].label;
                if (_confirmButtons[i].targetGraphic is Image img)
                {
                    Sprite sprite = choices[i].kind == Choice.Danger ? _dangerSprite
                                  : choices[i].kind == Choice.Cancel ? _cancelSprite : _primarySprite;
                    if (sprite != null) img.sprite = sprite;
                }
            }
            _confirmPanel.SetActive(true);
            _confirmPanel.transform.SetAsLastSibling();
        }

        private void OnConfirmChosen(int index)
        {
            Action action = index < _confirmActions.Length ? _confirmActions[index] : null;
            HideConfirm();
            action?.Invoke();
        }

        private void HideConfirm()
        {
            if (_confirmPanel != null && _confirmPanel.activeSelf) _confirmPanel.SetActive(false);
            for (int i = 0; i < _confirmActions.Length; i++) _confirmActions[i] = null;
        }

        // ─────────────────────────────────────────────
        // Helpers
        // ─────────────────────────────────────────────

        public void ShowStatus(string message)
        {
            if (_statusText == null) return;
            _statusText.text = message;
            _statusTimer = _statusSeconds;
        }

        private static void SetActive(Component c, bool active)
        {
            if (c != null && c.gameObject.activeSelf != active) c.gameObject.SetActive(active);
        }
    }
}
