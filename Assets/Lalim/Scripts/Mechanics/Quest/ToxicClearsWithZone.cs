using System.Collections;
using UnityEngine;
using Lalim.Abilities;
using Lalim.Core;

namespace Lalim.Mechanics.Quest
{
    /// <summary>
    /// Polluted water that belongs to no zone of its own (Mindanao's maze tunnels): it drains HP like
    /// the zones' water and clears when the zone it leads into is cleansed. A save made after that
    /// loads it clear.
    /// </summary>
    [RequireComponent(typeof(ToxicWaterVolume))]
    public class ToxicClearsWithZone : MonoBehaviour
    {
        [SerializeField] private ZoneQuest _zone;

        private void OnEnable() => EventBus.Subscribe<ZoneCompletedEvent>(OnZoneCompleted);
        private void OnDisable() => EventBus.Unsubscribe<ZoneCompletedEvent>(OnZoneCompleted);

        private IEnumerator Start()
        {
            yield return null;   // the save loads and the level flow restores first
            if (_zone != null && _zone.IsCleansed) gameObject.SetActive(false);
        }

        private void OnZoneCompleted(ZoneCompletedEvent e)
        {
            if (_zone != null && e.ZoneId == _zone.ZoneId) gameObject.SetActive(false);
        }

#if UNITY_EDITOR
        public void EditorSetup(ZoneQuest zone) => _zone = zone;
#endif
    }
}
