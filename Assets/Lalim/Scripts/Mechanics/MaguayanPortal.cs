using System.Collections;
using Lalim.Core;
using Lalim.Mechanics.Branch;
using Lalim.Mechanics.Mutya;
using UnityEngine;

namespace Lalim.Mechanics
{
    /// <summary>
    /// The way out of the Realm of Maguayan to the arches (TeleportScene): the vortex in the temple's
    /// central bowl, under the Heart of the Sea. It opens once the temple talk is done and no <i>mutya</i>
    /// is waiting to be offered, and stays shut after Branch 3 (the ending plays from the temple instead).
    /// While it is open the bowl's floor gives way to the swirling funnel (<see cref="_showWhenOpen"/> /
    /// <see cref="_hideWhenOpen"/>).
    ///
    /// Floating in the vortex for <see cref="_lingerSeconds"/> (the swirl quickens meanwhile; swimming out
    /// calms it again) starts the teleport effect where the player floats: the beam shoots up around
    /// her, she fades into its sparkles, and when the effect has played out TeleportScene loads.
    /// Put it on an object at the funnel's mouth, with a trigger collider over the bowl.
    /// </summary>
    public class MaguayanPortal : MonoBehaviour
    {
        [Tooltip("Shown only while the portal is open (the vortex).")]
        [SerializeField] private GameObject[] _showWhenOpen = new GameObject[0];
        [Tooltip("Hidden while the portal is open (the bowl's floor and its centrepiece).")]
        [SerializeField] private GameObject[] _hideWhenOpen = new GameObject[0];
        [SerializeField] private MaguayanVortex _vortex;
        [SerializeField] private TeleportBeamVfx _beam;
        [SerializeField] private string _nextScene = GameConstants.Scenes.TELEPORT;
        [Header("Teleport")]
        [Tooltip("Seconds of floating in the vortex before the teleport starts.")]
        [SerializeField, Min(0.1f)] private float _lingerSeconds = 2f;
        [Tooltip("Seconds into the teleport effect that the player fades into its sparkles.")]
        [SerializeField, Min(0f)] private float _vanishAt = 2.4f;

        private bool _leaving, _inside;
        private bool? _shownOpen;
        private float _linger;

        private static SaveData Save => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

        /// <summary>The temple talk is done, nothing is waiting in a bowl, and the last branch isn't chosen.</summary>
        public static bool IsOpen(SaveData save) =>
            save != null &&
            save.tutorialFlags.Contains(MaguayanArrival.ArrivalFlag) &&
            !MutyaOfferings.Waiting(save).HasValue &&
            !BranchChoices.IsChosen(save, BranchId.SunRise);

        private void Update()
        {
            bool open = _leaving || IsOpen(Save);
            if (_shownOpen != open)
            {
                _shownOpen = open;
                foreach (GameObject g in _showWhenOpen) if (g != null) g.SetActive(open);
                foreach (GameObject g in _hideWhenOpen) if (g != null) g.SetActive(!open);
            }
            if (_leaving) return;

            // Floating in it winds the swirl up; leaving lets it settle back.
            bool lingering = open && _inside && PlayerController.Instance != null && PlayerController.Instance.IsMovementEnabled;
            _linger = lingering ? _linger + Time.deltaTime : Mathf.Max(0f, _linger - Time.deltaTime * 2f);
            if (_vortex != null) _vortex.Boost = 1f + 2f * Mathf.Clamp01(_linger / _lingerSeconds);
            if (lingering && _linger >= _lingerSeconds)
            {
                _leaving = true;
                StartCoroutine(Teleport(PlayerController.Instance));
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag(GameConstants.Tags.PLAYER)) _inside = true;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag(GameConstants.Tags.PLAYER)) _inside = false;
        }

        private IEnumerator Teleport(PlayerController player)
        {
            player.SetMovementEnabled(false);
            Transform body = player.transform;
            Vector3 foot = new Vector3(body.position.x, transform.position.y, body.position.z);
            if (_beam != null)
            {
                _beam.transform.position = foot;
                _beam.Play();
            }
            Sfx.PlayAt(SfxCue.Teleport, body.position);

            float duration = _beam != null ? _beam.Duration : 4f;
            float t = 0f;
            bool hidden = false;
            Vector3 scale0 = body.localScale;
            while (t < duration)
            {
                t += Time.deltaTime;
                // She fades into the sparkles as the beam narrows away.
                float fade = Mathf.Clamp01((t - (_vanishAt - 0.6f)) / 0.6f);
                body.localScale = scale0 * Mathf.Lerp(1f, 0.6f, fade);
                if (!hidden && t >= _vanishAt)
                {
                    foreach (Renderer r in body.GetComponentsInChildren<Renderer>()) r.enabled = false;
                    hidden = true;
                }
                if (_vortex != null) _vortex.Boost = 3f;
                yield return null;
            }

            SaveData save = Save;
            if (save != null)
            {
                save.lastSceneName = _nextScene;
                save.lastCheckpointId = null;
            }
            SaveManager.Instance?.AutoSave();
            SceneLoader.Ensure().LoadScene(_nextScene, true, true);
        }

#if UNITY_EDITOR
        public void EditorSetup(GameObject[] showWhenOpen, GameObject[] hideWhenOpen, MaguayanVortex vortex, TeleportBeamVfx beam)
        {
            _showWhenOpen = showWhenOpen;
            _hideWhenOpen = hideWhenOpen;
            _vortex = vortex;
            _beam = beam;
        }
#endif
    }
}
