using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Lalim.Core;

namespace Lalim.Cutscene
{
    /// <summary>
    /// The Player Name modal shown over shot 4 of the intro cutscene (replaces the old 03_NameInput
    /// scene). Confirm stays disabled until something is typed; Enter also confirms.
    /// The name is cleaned with <see cref="SaveManager.SanitizeName"/> before it's handed back.
    /// </summary>
    public class CutsceneNameModal : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_InputField _input;
        [SerializeField] private Button _confirmButton;

        private Action<string> _onConfirm;

        public bool IsOpen => _root != null && _root.activeSelf;

        private bool _wired;

        // The modal starts hidden (the builder saves it inactive), so listeners are wired on first
        // Open rather than in Awake — Awake would only run once the root is switched on.
        private void Wire()
        {
            if (_wired) return;
            _wired = true;
            if (_confirmButton != null) _confirmButton.onClick.AddListener(Confirm);
            if (_input != null)
            {
                _input.onValueChanged.AddListener(_ => RefreshConfirm());
                _input.onSubmit.AddListener(_ => Confirm());
            }
        }

        public void Open(Action<string> onConfirm)
        {
            Wire();
            _onConfirm = onConfirm;
            if (_input != null) _input.text = string.Empty;
            if (_root != null) _root.SetActive(true);
            RefreshConfirm();
        }

        private void RefreshConfirm()
        {
            if (_confirmButton == null) return;
            _confirmButton.interactable = _input != null && !string.IsNullOrWhiteSpace(_input.text);
        }

        private void Confirm()
        {
            if (!IsOpen || _input == null || string.IsNullOrWhiteSpace(_input.text)) return;

            string name = SaveManager.SanitizeName(_input.text);
            if (_root != null) _root.SetActive(false);

            Action<string> callback = _onConfirm;
            _onConfirm = null;
            callback?.Invoke(name);
        }

#if UNITY_EDITOR
        public void EditorSetup(GameObject root, TMP_InputField input, Button confirm)
        {
            _root = root;
            _input = input;
            _confirmButton = confirm;
        }
#endif
    }
}
