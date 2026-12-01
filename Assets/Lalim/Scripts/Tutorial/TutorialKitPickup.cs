using UnityEngine;
using Lalim.Core;
using Lalim.Mechanics;

namespace Lalim.Tutorial
{
    /// <summary>
    /// The Sirena's lost Water Sampling Kit on the tutorial reef: Spirit Sense's hidden target, then
    /// the inventory lesson's pickup. It only offers "Tap to pickup" (the floating interact prompt,
    /// WorldInteractPrompt) while the lesson asks for it; the lesson adds the kit to the inventory
    /// once it has been picked up (TutorialDirector.GrantKit).
    ///
    /// Needs a collider for the player's interact search (the scene builder adds a trigger box);
    /// HiddenObject keeps it switched off until Spirit Sense reveals the kit.
    /// </summary>
    public class TutorialKitPickup : MonoBehaviour, IInteractable, IInteractionIcon
    {
        public const string Prompt = "Tap to pickup";

        /// <summary>True while the inventory lesson is asking the player to pick it up.</summary>
        public bool Offering { get; set; }

        /// <summary>True once the player has picked it up (it has vanished from the reef).</summary>
        public bool PickedUp { get; private set; }

        public InteractionIcon Icon => InteractionIcon.Interact;

        public string GetInteractionPrompt() => Offering && !PickedUp ? Prompt : "";

        public void Interact()
        {
            if (!Offering || PickedUp) return;
            PickedUp = true;
            Offering = false;
            Sfx.PlayAt(SfxCue.ItemPickup, transform.position);
            foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        }

        /// <summary>Back on the reef, waiting to be found (the Spirit Sense lesson places it, hidden).</summary>
        public void ResetForLesson()
        {
            PickedUp = false;
            Offering = false;
        }
    }
}
