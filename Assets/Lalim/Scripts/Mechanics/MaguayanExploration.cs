using System.Collections;
using Lalim.Core;
using Lalim.Mechanics.Branch;
using UnityEngine;

namespace Lalim.Mechanics
{
    /// <summary>
    /// The Realm of Maguayan opens up after the first island group: on the first visit (straight after
    /// the tutorial) she may only roam the avenue and the temple; coming back after Luzon, the Visayas or
    /// Mindanao, the avenue walls drop and the bounds widen to the whole city.
    /// Put it anywhere in the Maguayan scene.
    /// </summary>
    public class MaguayanExploration : MonoBehaviour
    {
        [Tooltip("The walls that keep the first visit to the avenue.")]
        [SerializeField] private GameObject _avenueWalls;
        [SerializeField] private UnderwaterBounds _bounds;
        [Header("Whole city (later visits)")]
        [SerializeField] private Vector3 _openCenter = new Vector3(0f, 10f, 17.5f);
        [SerializeField] private Vector3 _openSize = new Vector3(140f, 34f, 175f);

        /// <summary>True once any island group has a branch choice (she has been away and come back).</summary>
        public static bool IsOpen(SaveData save)
        {
            for (int i = 0; i < BranchChoices.Count; i++) if (BranchChoices.IsChosen(save, (BranchId)i)) return true;
            return false;
        }

        private IEnumerator Start()
        {
            yield return null;   // the save is restored during the first frame
            if (!IsOpen(SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null)) yield break;
            if (_avenueWalls != null) _avenueWalls.SetActive(false);
            if (_bounds != null) _bounds.Resize(_openCenter, _openSize);
        }

#if UNITY_EDITOR
        public void EditorSetup(GameObject avenueWalls, UnderwaterBounds bounds)
        {
            _avenueWalls = avenueWalls;
            _bounds = bounds;
        }
#endif
    }
}
