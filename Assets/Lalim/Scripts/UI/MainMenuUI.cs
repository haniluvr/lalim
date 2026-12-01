using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Lalim.Core;
using UnityEngine.InputSystem;

namespace Lalim.UI
{
    /// <summary>
    /// Dynamic Main Menu that changes based on whether save data exists.
    /// Load Game opens the shared 3-slot modal (SaveSlotsModalUI) in Load mode.
    /// Escape / Android back closes the open modal.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Main Panel")]
        [SerializeField] private GameObject _mainPanel;
        [SerializeField] private Button _playButton;
        [SerializeField] private TMP_Text _playButtonText;
        [SerializeField] private float _playButtonYWhenHasSave = 0f;
        [SerializeField] private float _playButtonYWhenNoSave = -50f;
        [SerializeField] private Button _loadGameButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private Button _creditsButton;
        [SerializeField] private Button _exitButton;

        [Header("Load Game")]
        [SerializeField] private SaveSlotsModalUI _saveSlotsModal;

        [Header("Settings")]
        [SerializeField] private SettingsModalUI _settingsModal;

        [Header("Credits Sub-Menu")]
        [SerializeField] private GameObject _creditsPanel;
        [SerializeField] private Button _closeCreditsButton;

        private void Start()
        {
            // Bind main menu buttons
            if (_playButton != null) _playButton.onClick.AddListener(OnPlayClicked);
            if (_loadGameButton != null) _loadGameButton.onClick.AddListener(OnLoadGameMenuOpened);
            if (_exitButton != null) _exitButton.onClick.AddListener(OnExit);
            if (_saveSlotsModal != null)
            {
                _saveSlotsModal.gameObject.SetActive(false);
                _saveSlotsModal.SlotsChanged += OnSlotsChanged; // a deleted slot may leave nothing to load
            }

            if (_settingsButton != null) _settingsButton.onClick.AddListener(OnSettingsMenuOpened);
            if (_settingsModal != null)
            {
                _settingsModal.gameObject.SetActive(false);
                _settingsModal.SaveDataErased += SetupMenuState; // Play / Load buttons change once saves are gone
            }

            if (_creditsButton != null) _creditsButton.onClick.AddListener(OnCreditsMenuOpened);
            if (_closeCreditsButton != null) _closeCreditsButton.onClick.AddListener(OnCreditsMenuClosed);

            // Set game state to Menu
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.Menu);
            }

            SetupMenuState();
        }

        private void OnDestroy()
        {
            if (_settingsModal != null) _settingsModal.SaveDataErased -= SetupMenuState;
            if (_saveSlotsModal != null) _saveSlotsModal.SlotsChanged -= OnSlotsChanged;
        }

        private void Update()
        {
            bool back = Input.GetKeyDown(KeyCode.Escape)
                     || (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame);
            if (!back) return;

            if (_saveSlotsModal != null && _saveSlotsModal.IsOpen) _saveSlotsModal.Back();
            else if (_settingsModal != null && _settingsModal.IsOpen) _settingsModal.Back();
        }

        private void SetupMenuState()
        {
            // Guard: if buttons haven't been assigned in Inspector yet, skip gracefully
            if (_mainPanel == null)
            {
                Debug.LogWarning("[MainMenuUI] _mainPanel is not assigned in the Inspector. Skipping menu setup.");
                return;
            }

            _mainPanel.SetActive(true);
            if (_creditsPanel != null) _creditsPanel.SetActive(false);

            bool hasAnySave = SaveManager.Instance != null && SaveManager.Instance.HasAnySave();

            // Toggle visibility, text, and position based on player state
            if (_playButton != null)
            {
                if (_playButtonText != null)
                {
                    _playButtonText.text = hasAnySave ? "CONTINUE" : "NEW GAME";
                }

                RectTransform playRect = _playButton.GetComponent<RectTransform>();
                if (playRect != null)
                {
                    float targetY = hasAnySave ? _playButtonYWhenHasSave : _playButtonYWhenNoSave;
                    playRect.anchoredPosition = new Vector2(playRect.anchoredPosition.x, targetY);
                }
            }

            if (_loadGameButton != null) _loadGameButton.gameObject.SetActive(hasAnySave);
        }

        // The play button is labelled NEW GAME: it always starts a fresh game (loading → name input →
        // tutorial …). Existing saves are only resumed from Load Game. Nothing is overwritten here —
        // a new game only claims a slot once the player saves from the pause menu (or, at the first
        // checkpoint, the preferred slot below — but only if it's still empty).
        private void OnPlayClicked()
        {
            int preferred = SaveManager.Instance != null ? SaveManager.Instance.FirstEmptySlot() : 0;
            OnNewGame(Mathf.Max(0, preferred));
        }

        private void OnNewGame(int slotIndex)
        {
            Debug.Log($"[MainMenu] New Game on Slot {slotIndex + 1} - Routing to the intro cutscene");

            if (SaveManager.Instance != null)
            {
                // Nothing is written yet: the player picks where to save from the pause menu.
                SaveManager.Instance.BeginNewGame(slotIndex);
            }

            // The intro cutscene asks for the player's name (shot 4) and then loads the Tutorial.
            if (SceneLoader.Instance != null)
            {
                SceneLoader.Instance.LoadScene(GameConstants.Scenes.CUTSCENE);
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(GameConstants.Scenes.CUTSCENE);
            }
        }

        private void OnLoadGameMenuOpened()
        {
            if (_saveSlotsModal == null)
            {
                Debug.LogWarning("[MainMenuUI] No Save Slots Modal assigned — run Tools/Lalim/Abilities/8. Build Save Slots Modal.");
                return;
            }
            _saveSlotsModal.OpenLoad(OnLoadSlot);
        }

        private void OnLoadSlot(int slotIndex)
        {
            Debug.Log($"[MainMenu] Loading Slot {slotIndex + 1}");
            SaveManager save = SaveManager.Instance;
            if (save == null) return;

            save.SetCurrentSlot(slotIndex);
            if (!save.LoadGame())
            {
                _saveSlotsModal.ShowStatus("This save couldn't be loaded.");
                _saveSlotsModal.Refresh();
                return;
            }
            _saveSlotsModal.ForceClose();
            StartGame();
        }

        private void OnSlotsChanged()
        {
            SaveManager save = SaveManager.Instance;
            if (save != null && save.HasAnySave()) return;
            // Last save deleted: the modal stays open (all slots read "Empty") and the menu
            // re-checks the Load button.
            SetupMenuState();
        }

        private void OnSettingsMenuOpened()
        {
            if (_settingsModal != null)
            {
                _settingsModal.Open(SettingsContext.MainMenu, null);
                return;
            }
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowSettings();
            }
        }

        private void OnCreditsMenuOpened()
        {
            // No credits panel in the menu: play the end credits scene (it comes back here when it ends).
            if (_creditsPanel == null)
            {
                SceneLoader.Ensure().LoadScene(GameConstants.Scenes.CREDITS);
                return;
            }
            _mainPanel.SetActive(false);
            _creditsPanel.SetActive(true);
        }

        private void OnCreditsMenuClosed()
        {
            if (_creditsPanel != null) _creditsPanel.SetActive(false);
            _mainPanel.SetActive(true);
        }

        private void StartGame()
        {
            // Transition to Luzon or Region Select
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowRegionSelect();
            }
            else if (GameManager.Instance != null)
            {
                GameManager.Instance.TryEnterRegion(Region.Luzon);
            }
            else
            {
                if (SceneLoader.Instance != null)
                {
                    SceneLoader.Instance.LoadScene(GameConstants.Scenes.LUZON);
                }
                else
                {
                    UnityEngine.SceneManagement.SceneManager.LoadScene(GameConstants.Scenes.LUZON);
                }
            }
        }

        private void OnExit()
        {
            Debug.Log("[MainMenu] Exit pressed");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
