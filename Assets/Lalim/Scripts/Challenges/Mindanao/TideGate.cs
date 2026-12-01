using System;
using UnityEngine;
using Lalim.Mechanics;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// An ancient stone tide-gate on a pivot (Tidegate Steering, Level 3): a slab marked with an
    /// arrow that turns in notches (45° by default). The stream leaving the gate runs the way its
    /// arrow points. Swim into its ring and press interact to turn it one notch (or Surge into it).
    /// Drifting kelp and junk can jam it: a jammed gate won't turn until a Surge dash knocks it clear.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class TideGate : MonoBehaviour, IInteractable, IInteractionIcon, IInteractionAnchor
    {
        [SerializeField] private Transform _slab;
        [SerializeField] private GameObject _jamVisual;
        [SerializeField] private Renderer _arrow;
        [SerializeField, Range(2, 16)] private int _notches = 8;
        [SerializeField, Min(0.05f)] private float _turnSeconds = 0.6f;

        public event Action<TideGate> Turned;

        private int _notch;
        private int _correct;
        private float _shownYaw, _fromYaw, _toYaw, _turnT = 1f;
        private bool _active = true;
        private MaterialPropertyBlock _block;

        public int Notch => _notch;
        public int CorrectNotch => _correct;
        public bool Aligned => _notch == _correct;
        public bool Jammed { get; private set; }
        public bool Turning => _turnT < 1f;
        public int Notches => _notches;

        /// <summary>World direction the stream leaves by (flat).</summary>
        public Vector3 Direction => Quaternion.Euler(0f, _notch * 360f / _notches, 0f) * Vector3.forward;

        private void Awake()
        {
            GetComponent<SphereCollider>().isTrigger = true;
            _block = new MaterialPropertyBlock();
            if (_jamVisual != null) _jamVisual.SetActive(false);
        }

        /// <summary>The notch whose arrow points nearest to <paramref name="toward"/>.</summary>
        public int NotchToward(Vector3 toward)
        {
            toward.y = 0f;
            float yaw = Mathf.Repeat(Mathf.Atan2(toward.x, toward.z) * Mathf.Rad2Deg, 360f);
            return Mathf.RoundToInt(yaw / (360f / _notches)) % _notches;
        }

        public void Configure(int correctNotch, int startNotch)
        {
            _correct = ((correctNotch % _notches) + _notches) % _notches;
            SetNotch(startNotch, animate: false);
            SetJammed(false);
        }

        public void SetActiveGate(bool on) { _active = on; gameObject.SetActive(on); }

        public void SetNotch(int notch, bool animate)
        {
            _notch = ((notch % _notches) + _notches) % _notches;
            float yaw = _notch * 360f / _notches;
            if (!animate) { _shownYaw = _fromYaw = _toYaw = yaw; _turnT = 1f; ApplyYaw(yaw); }
            else { _fromYaw = _shownYaw; _toYaw = _fromYaw + Mathf.DeltaAngle(_fromYaw, yaw); _turnT = 0f; }
        }

        /// <summary>One notch clockwise. False if it's jammed or still turning.</summary>
        public bool Turn()
        {
            if (Jammed || Turning || !_active) return false;
            SetNotch(_notch + 1, animate: true);
            Turned?.Invoke(this);
            return true;
        }

        public void SetJammed(bool jammed)
        {
            Jammed = jammed;
            if (_jamVisual != null) _jamVisual.SetActive(jammed);
        }

        /// <summary>Glow the arrow (the hint after repeated fizzles, or Spirit Sense).</summary>
        public void Glow(Color colour)
        {
            if (_arrow == null) return;
            _arrow.GetPropertyBlock(_block);
            _block.SetColor("_BaseColor", colour);
            _block.SetColor("_EmissionColor", colour * 2f);
            _arrow.SetPropertyBlock(_block);
        }

        public void ClearGlow() { if (_arrow != null) _arrow.SetPropertyBlock(null); }

        private void Update()
        {
            if (_turnT >= 1f) return;
            _turnT = Mathf.Min(1f, _turnT + Time.deltaTime / _turnSeconds);
            _shownYaw = Mathf.Lerp(_fromYaw, _toYaw, Mathf.SmoothStep(0f, 1f, _turnT));
            ApplyYaw(_shownYaw);
        }

        private void ApplyYaw(float yaw)
        {
            if (_slab != null) _slab.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        // ───────────────────────── Interaction ─────────────────────────

        public void Interact() => Turn();

        public string GetInteractionPrompt()
        {
            if (!_active) return null;
            if (Jammed) return "Jammed! Surge into it to knock it clear";
            return Turning ? null : "Turn the tide-gate";
        }

        public InteractionIcon Icon => InteractionIcon.Interact;
        public Vector3 PromptAnchor => transform.position + Vector3.up * 3.5f;

#if UNITY_EDITOR
        public void EditorSetup(Transform slab, Renderer arrow, GameObject jam)
        {
            _slab = slab;
            _arrow = arrow;
            _jamVisual = jam;
        }
#endif
    }
}
