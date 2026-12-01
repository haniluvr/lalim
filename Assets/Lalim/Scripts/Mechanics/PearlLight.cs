using UnityEngine;
using Lalim.Core;
using Lalim.Inventory;

namespace Lalim.Mechanics
{
    /// <summary>
    /// The Pearl of Luminescence (Bakunawa's gift, Level 2) as a light for Mindanao's dark mazes:
    /// equip it, then tap its relic button to light it or put it out. Lit, it shows the tunnels
    /// around the diver; it also shows the diver to every syokoy, from twice as far and from any
    /// side up close (see Syokoy). The choice of when to shine is the maze's stealth.
    /// Sits once in a level scene and follows the player.
    /// </summary>
    public class PearlLight : MonoBehaviour
    {
        [SerializeField] private Color _colour = new Color(0.78f, 0.93f, 1f);
        [SerializeField, Min(1f)] private float _range = 18f;
        [SerializeField, Min(0f)] private float _intensity = 2.4f;
        [SerializeField, Min(0.05f)] private float _fadeSeconds = 0.35f;
        [SerializeField] private Vector3 _offset = new Vector3(0f, 0.9f, 0.6f);

        private const string PearlId = GameConstants.Relics.PEARL_OF_LUMINESCENCE;
        private static PearlLight _instance;
        private Light _light;
        private bool _on;
        private float _level;

        /// <summary>The Pearl is lit (equipped and switched on).</summary>
        public static bool IsLit => _instance != null && _instance._on && _instance._level > 0.2f;

        private void Awake()
        {
            _instance = this;
            var go = new GameObject("PearlGlow");
            go.transform.SetParent(transform, false);
            _light = go.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = _colour;
            _light.range = _range;
            _light.intensity = 0f;
            _light.shadows = LightShadows.None;
            _light.renderMode = LightRenderMode.ForcePixel;   // the one extra per-object light it gets on mobile
            _light.enabled = false;
        }

        private void OnDestroy() { if (_instance == this) _instance = null; }

        private void OnEnable()
        {
            EventBus.Subscribe<RelicUsedEvent>(OnUsed);
            EventBus.Subscribe<RelicEquipChangedEvent>(OnEquipChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RelicUsedEvent>(OnUsed);
            EventBus.Unsubscribe<RelicEquipChangedEvent>(OnEquipChanged);
        }

        private void OnUsed(RelicUsedEvent e)
        {
            if (e.ItemId != PearlId) return;
            _on = !_on;
            RelicLoadout.StartCooldown(PearlId, 0.4f);   // no flicker from a double tap
        }

        private void OnEquipChanged(RelicEquipChangedEvent e)
        {
            if (e.ItemId == PearlId && !e.Equipped) _on = false;
        }

        /// <summary>Put it out (e.g. the diver was sent back to a checkpoint).</summary>
        public static void PutOut() { if (_instance != null) _instance._on = false; }

        private void LateUpdate()
        {
            bool want = _on && RelicLoadout.IsEquipped(PearlId);
            _level = Mathf.MoveTowards(_level, want ? 1f : 0f, Time.deltaTime / _fadeSeconds);
            _light.enabled = _level > 0.001f;
            _light.intensity = _intensity * _level;
            PlayerController p = PlayerController.Instance;
            if (p != null) _light.transform.position = p.transform.TransformPoint(_offset);
        }
    }
}
