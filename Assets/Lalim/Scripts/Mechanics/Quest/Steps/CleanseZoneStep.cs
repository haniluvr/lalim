using System.Collections.Generic;
using UnityEngine;
using Lalim.Core;
using Lalim.UI;

namespace Lalim.Mechanics.Quest
{
    /// <summary>
    /// The zone is clean: HP drain stops, the restoration plays, the level-wide pollution recedes
    /// (PollutionDirector), and the "QUEST COMPLETE" toast shows with the zone's rewards ("You
    /// received a Radiant Conch"). Publishes ZoneCompletedEvent once.
    /// It is filmed: a few seconds of a wide shot rising over the zone as its colour comes back (the toast
    /// shows over it), then the camera goes back to her and the step completes.
    /// </summary>
    public class CleanseZoneStep : QuestStep
    {
        [SerializeField] private string _toastTitle = "Quest Complete";
        [Tooltip("Shown only if the zone gives no reward.")]
        [SerializeField, TextArea(1, 2)] private string _toastBody = "Amansinaya's shallows are clean again";
        [Tooltip("Seconds of the wide shot of the zone as it clears (0 = none).")]
        [SerializeField, Min(0f)] private float _shotSeconds = 6.5f;
        [SerializeField, Range(14f, 135f)] private float _shotLens = 22f;

        protected override void OnBegin()
        {
            if (Zone == null) { Complete(); return; }

            ApplyCleanState();
            Sfx.Play(SfxCue.ZoneCleansed);   // the zone's one big moment; the toast after it stays silent
            EventBus.Publish(new ZoneCompletedEvent { ZoneId = Zone.ZoneId, Region = Zone.Region, ChallengeType = ChallengeType.WasteSegregation });
            List<string> rewards = ZoneRewards();
            ActToastUI.Post(_toastTitle.ToUpperInvariant(), rewards.Count > 0 ? ReceivedLine(rewards) : _toastBody, ToastKind.QuestComplete);
            if (_shotSeconds > 0f && PlayerController.Instance != null && CameraController.Instance != null) StartCoroutine(Restoration());
            else Complete();
        }

        /// <summary>The camera rises behind and above her and looks out over the zone as the pollution recedes.</summary>
        private System.Collections.IEnumerator Restoration()
        {
            PlayerController player = PlayerController.Instance;
            player.SetMovementEnabled(false);
            // the closing talk's shot lets go first (its fade out and back in)
            for (float t = 0f; t < 3f && (CameraController.Instance.HasShot || DialogueManager.Instance != null && DialogueManager.Instance.IsOpen); t += Time.unscaledDeltaTime)
                yield return null;
            yield return new WaitForSecondsRealtime(0.45f);
            Collider area = Zone.ToxicVolume != null ? Zone.ToxicVolume.GetComponent<Collider>() : null;
            Bounds b = area != null ? area.bounds : new Bounds(Zone.transform.position, Vector3.one * 40f);
            float reach = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z), 10f, 45f);
            Vector3 p = player.transform.position;
            Vector3 toward = b.center - p; toward.y = 0f;
            Vector3 dir = toward.magnitude > 5f ? toward.normalized : CinemaShots.Flat(player.transform.forward);
            Vector3 look = new Vector3(b.center.x, p.y, b.center.z) + dir * reach * 0.3f;
            // not too high or far: the water is still thick as it starts to clear
            Vector3 from = CinemaShots.Clear(p + Vector3.up * 1f, p - dir * reach * 0.15f + Vector3.up * reach * 0.2f);
            Vector3 to = CinemaShots.Clear(p + Vector3.up * 1f, from + Vector3.up * reach * 0.1f + dir * reach * 0.1f);
            var shots = new CinemaShots(null);
            yield return shots.Move(from, to, look, look, _shotLens, _shotSeconds);
            shots.End();
            player.SetMovementEnabled(true);
            Complete();
        }

        /// <summary>The relic and end-of-quest tools this zone gives, in step order.</summary>
        private List<string> ZoneRewards()
        {
            var names = new List<string>();
            foreach (QuestStep step in Zone.GetComponentsInChildren<QuestStep>(true))
            {
                var relic = step as RelicRewardStep;
                if (relic != null && !string.IsNullOrEmpty(relic.RewardName)) names.Add(relic.RewardName.Trim());
                var tool = step as GrantItemStep;
                if (tool != null && tool.AnnounceWithQuestComplete && !string.IsNullOrEmpty(tool.RewardName)) names.Add(tool.RewardName.Trim());
            }
            return names;
        }

        /// <summary>"You received a Radiant Conch", "... a Compass and an Oar", "... the Moontide skill", "... a, b and c".</summary>
        public static string ReceivedLine(IList<string> names)
        {
            var parts = new List<string>();
            foreach (string n in names)
            {
                // A name that brings its own article ("the Moontide skill") keeps it.
                string lower = n.ToLowerInvariant();
                bool hasArticle = lower.StartsWith("the ") || lower.StartsWith("a ") || lower.StartsWith("an ");
                parts.Add(hasArticle ? n : ("AEIOUaeiou".IndexOf(n[0]) >= 0 ? "an " : "a ") + n);
            }
            string list = parts.Count == 1 ? parts[0]
                : string.Join(", ", parts.GetRange(0, parts.Count - 1).ToArray()) + " and " + parts[parts.Count - 1];
            return "You received " + list;
        }

        public override void RestoreCompleted() => ApplyCleanState();

        private void ApplyCleanState()
        {
            if (Zone == null) return;
            if (Zone.ToxicVolume != null) Zone.ToxicVolume.gameObject.SetActive(false);
            Zone.Statue?.AllowIdleTalk(true);
        }

#if UNITY_EDITOR
        public void EditorSetupToast(string title, string body)
        {
            _toastTitle = title;
            _toastBody = body;
        }
#endif
    }
}
