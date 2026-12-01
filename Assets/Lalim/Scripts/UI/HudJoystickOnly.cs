using UnityEngine;

namespace Lalim.UI
{
    /// <summary>
    /// For quiet scenes (the Waterline): of the game HUD only the movement joystick shows (and the
    /// invisible area that turns the camera). Everything else (pause, abilities, health, stamina, the
    /// action button, and the health / stamina vitals on their own canvas) is kept hidden, even if the HUD
    /// tries to show it again.
    /// Put it on the HUD root (GameHUD).
    /// </summary>
    public class HudJoystickOnly : MonoBehaviour
    {
        [Tooltip("Children of the HUD that stay visible.")]
        [SerializeField] private string[] _keep = { "Joystick_Movement", "TouchLookArea" };

        private Canvas _vitals;

        private void LateUpdate()
        {
            // The health bar, stamina bar and stamina orbs live on their own canvas ([HUDVitals], made by the
            // HUD at runtime and switched on and off with it): keep that canvas from drawing.
            if (_vitals == null)
            {
                GameObject v = GameObject.Find("[HUDVitals]");
                if (v != null) _vitals = v.GetComponent<Canvas>();
            }
            if (_vitals != null && _vitals.enabled) _vitals.enabled = false;

            foreach (Transform child in transform)
            {
                if (!child.gameObject.activeSelf) continue;
                bool keep = false;
                foreach (string k in _keep) if (child.name == k) { keep = true; break; }
                if (!keep) child.gameObject.SetActive(false);
            }
        }
    }
}
