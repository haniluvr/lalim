using System.Collections.Generic;
using UnityEngine;

namespace Lalim.UI
{
    /// <summary>
    /// One part of the game HUD that can be hidden on its own (HUDController.SetPartVisible) —
    /// used by the tutorial to bring the HUD in one piece at a time. Every part is visible unless
    /// something hides it, so the levels never see this.
    ///
    /// A GameObject has only one CanvasGroup, and some HUD scripts already drive theirs
    /// (AbilityButtonUI, InteractActionButton, RiptideTimerUI, the vitals): those multiply their
    /// own alpha by <see cref="Factor"/> and stop taking taps while <see cref="Hidden"/>. For a
    /// part nobody else fades (joystick, look area, pause, inventory) this drives the group itself.
    /// </summary>
    [DisallowMultipleComponent]
    public class HudPartVisibility : MonoBehaviour
    {
        private const float FadeSeconds = 0.3f;

        private static readonly Dictionary<GameObject, HudPartVisibility> s_ByObject = new Dictionary<GameObject, HudPartVisibility>();

        private CanvasGroup _group;   // only when this drives the group itself

        /// <summary>True from the moment the part is hidden until it is shown again.</summary>
        public bool Hidden { get; private set; }

        /// <summary>0 hidden … 1 shown; fades over 0.3s.</summary>
        public float Factor { get; private set; } = 1f;

        /// <summary>The fade factor of this object's part, or 1 when it has none (always on screen).</summary>
        public static float FactorOf(GameObject go) =>
            go != null && s_ByObject.TryGetValue(go, out HudPartVisibility part) ? part.Factor : 1f;

        /// <summary>False while this object's part is hidden: it shouldn't take taps.</summary>
        public static bool IsShown(GameObject go) =>
            go == null || !s_ByObject.TryGetValue(go, out HudPartVisibility part) || !part.Hidden;

        /// <summary>Makes <paramref name="go"/> a part. <paramref name="drivesGroup"/>: no other script fades it.</summary>
        public static HudPartVisibility Attach(GameObject go, bool drivesGroup)
        {
            HudPartVisibility part = go.GetComponent<HudPartVisibility>();
            if (part == null) part = go.AddComponent<HudPartVisibility>();
            if (drivesGroup && part._group == null)
            {
                part._group = go.GetComponent<CanvasGroup>();
                if (part._group == null) part._group = go.AddComponent<CanvasGroup>();
            }
            return part;
        }

        public void SetHidden(bool hidden, bool instant)
        {
            Hidden = hidden;
            if (instant) Factor = hidden ? 0f : 1f;
            Apply();
        }

        private void Awake() => s_ByObject[gameObject] = this;

        private void OnDestroy()
        {
            if (s_ByObject.TryGetValue(gameObject, out HudPartVisibility part) && part == this) s_ByObject.Remove(gameObject);
        }

        private void Update()
        {
            float target = Hidden ? 0f : 1f;
            if (Mathf.Approximately(Factor, target)) return;
            // Unscaled: the tutorial reveals parts while the world may be paused.
            Factor = Mathf.MoveTowards(Factor, target, Time.unscaledDeltaTime / FadeSeconds);
            Apply();
        }

        private void Apply()
        {
            if (_group == null) return;
            _group.alpha = Factor;
            _group.interactable = !Hidden;
            _group.blocksRaycasts = !Hidden;
        }
    }
}
