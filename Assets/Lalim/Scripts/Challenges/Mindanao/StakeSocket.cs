using System;
using UnityEngine;
using Lalim.Core;
using Lalim.Mechanics;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// A glowing survey-stake socket on the floor of Yúmud's pool (Quiet Dive, Level 3). While armed,
    /// hold the interact button beside it for about 1.5 s to plant a stake. The step can block
    /// planting (while the silt is up); letting go or drifting away starts the hold again.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class StakeSocket : MonoBehaviour, IInteractable, IInteractionIcon, IInteractionAnchor
    {
        [SerializeField] private Renderer _ring;
        [SerializeField] private Transform _stake;
        [Tooltip("A faint beam above the socket, so it can be found across the pool; off once planted.")]
        [SerializeField] private GameObject _beacon;
        [SerializeField, Min(1f)] private float _reach = 4f;

        public event Action<StakeSocket> PlantedNow;

        /// <summary>Set by the step: while it returns true the stake can't go in (the pool is clouded).</summary>
        public Func<bool> Blocked;

        private bool _armed, _planted, _planting;
        private float _seconds = 1.5f, _progress;
        private Vector3 _stakeScale = Vector3.one;
        private MaterialPropertyBlock _block;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color Glow = new Color(0.35f, 0.9f, 1f) * 2.2f;

        public bool Armed => _armed;
        public bool Planted => _planted;
        public float PlantProgress => _seconds > 0f ? Mathf.Clamp01(_progress / _seconds) : 0f;

        private void Awake()
        {
            GetComponent<SphereCollider>().isTrigger = true;
            if (_stake != null) { _stakeScale = _stake.localScale; _stake.gameObject.SetActive(_planted); }
            _block = new MaterialPropertyBlock();
        }

        public void Arm(float plantSeconds)
        {
            _seconds = plantSeconds;
            _armed = true;
            _planted = false;
            Cancel();
            if (_stake != null) _stake.gameObject.SetActive(false);
            if (_beacon != null) _beacon.SetActive(true);
            SetRing(Glow);
        }

        public void SetPlanted()
        {
            _armed = false;
            _planted = true;
            _planting = false;
            if (_stake != null) { _stake.gameObject.SetActive(true); _stake.localScale = _stakeScale; }
            if (_beacon != null) _beacon.SetActive(false);
            SetRing(new Color(0.4f, 1f, 0.55f) * 0.8f);
        }

        public void Disarm()
        {
            _armed = false;
            Cancel();
            if (!_planted) SetRing(Color.black);
            if (_beacon != null && !_planted) _beacon.SetActive(false);
        }

        private void SetRing(Color emission)
        {
            if (_ring == null) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            _ring.GetPropertyBlock(_block);
            _block.SetColor(EmissionId, emission);
            _ring.SetPropertyBlock(_block);
        }

        private void Update()
        {
            if (_armed && !_planted && !_planting) SetRing(Glow * (0.75f + 0.25f * Mathf.Sin(Time.time * 3f)));
            if (!_planting) return;
            PlayerController pc = PlayerController.Instance;
            bool near = pc != null && Vector3.Distance(pc.transform.position, transform.position) <= _reach;
            if (!near || !InteractHeld() || (Blocked != null && Blocked())) { Cancel(); return; }
            _progress += Time.deltaTime;
            if (_stake != null) _stake.localScale = new Vector3(_stakeScale.x, _stakeScale.y * Mathf.Lerp(0.1f, 1f, PlantProgress), _stakeScale.z);
            if (_progress >= _seconds) FinishPlanting();
        }

        private static bool InteractHeld()
        {
            if (InputManager.Instance != null && InputManager.Instance.InteractHeld) return true;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            return kb != null && kb.eKey.isPressed;
        }

        private void Cancel()
        {
            _planting = false;
            _progress = 0f;
            if (!_planted && _stake != null) _stake.gameObject.SetActive(false);
        }

        private void FinishPlanting()
        {
            SetPlanted();
            Sfx.PlayAt(SfxCue.Correct, transform.position);
            PlantedNow?.Invoke(this);
        }

        public void Interact()
        {
            if (!_armed || _planted || _planting) return;
            if (Blocked != null && Blocked()) return;
            _planting = true;
            _progress = 0f;
            if (_stake != null) { _stake.gameObject.SetActive(true); _stake.localScale = new Vector3(_stakeScale.x, _stakeScale.y * 0.1f, _stakeScale.z); }
        }

        public string GetInteractionPrompt()
        {
            if (!_armed || _planted) return null;
            if (Blocked != null && Blocked()) return "Be still until the silt settles";
            if (_planting) return $"Planting… {Mathf.RoundToInt(PlantProgress * 100f)}%";
            return "Hold to plant a survey stake";
        }

        public InteractionIcon Icon => InteractionIcon.Interact;
        public Vector3 PromptAnchor => transform.position + Vector3.up * 1.5f;

#if UNITY_EDITOR
        public void EditorSetup(Renderer ring, Transform stake, GameObject beacon)
        {
            _ring = ring;
            _stake = stake;
            _beacon = beacon;
        }
#endif
    }
}
