using System;
using UnityEngine;
using Lalim.Mechanics;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// One of the six ropes hanging from the Oracle's ring (Sunken Gongs, Level 3, Zone 2): where a gong hung
    /// round Tambanokano's hole. Swim up to it carrying a gong and interact ("Place") to hang it. The step decides
    /// what a hang does; this is the hook, the prompt, and the soft radial aura that marks a free hook while she
    /// carries a gong (2026-11-28: it was a solid sphere).
    /// </summary>
    public class GongChain : MonoBehaviour, IInteractable, IInteractionAnchor
    {
        [SerializeField] private Transform _hook;
        [Tooltip("The radial aura shown on a free hook while the diver carries a gong (2026-11-28).")]
        [SerializeField] private GameObject _glow;
        [SerializeField, Min(0f)] private float _pulse = 0.12f;

        public Func<bool> CarryingGong;
        public Action<GongChain> HangRequested;

        public Transform Hook => _hook != null ? _hook : transform;
        public SunkenGong Hung { get; private set; }
        public Vector3 PromptAnchor => Hook.position + Vector3.up * 0.6f;

        public string GetInteractionPrompt()
        {
            if (Hung != null || CarryingGong == null || !CarryingGong()) return null;
            return "Place";
        }

        public void Interact()
        {
            if (Hung == null) HangRequested?.Invoke(this);
        }

        public void Take(SunkenGong gong, float seconds)
        {
            Hung = gong;
            gong.HangOn(Hook, seconds);
            ShowGlow(false);
        }

        public void ShowGlow(bool on)
        {
            if (_glow != null && _glow.activeSelf != (on && Hung == null)) _glow.SetActive(on && Hung == null);
        }

        private Vector3 _glowScale;

        // The aura is a flat disc of soft light: it turns to the camera and breathes.
        private void LateUpdate()
        {
            if (_glow == null || !_glow.activeSelf) return;
            if (_glowScale == Vector3.zero) _glowScale = _glow.transform.localScale;
            Camera cam = Camera.main;
            if (cam != null) _glow.transform.rotation = Quaternion.LookRotation(_glow.transform.position - cam.transform.position, cam.transform.up);
            _glow.transform.localScale = _glowScale * (1f + _pulse * Mathf.Sin(Time.time * 2.6f));
        }

        /// <summary>Empty again (a restart).</summary>
        public void Clear() => Hung = null;

#if UNITY_EDITOR
        public void EditorSetup(Transform hook, GameObject glow) { _hook = hook; _glow = glow; }
#endif
    }
}
