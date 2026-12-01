using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Lalim.Core;

namespace Lalim.Tutorial
{
    /// <summary>
    /// What the tutorial has taught so far: while it runs, swimming, an ability or the inventory works
    /// only once its lesson unlocks it. Abilities still locked report NotAllowedHere (the HUD's lock
    /// icon), the same as anywhere else a skill isn't allowed.
    ///
    /// Inactive everywhere except the tutorial, and it switches itself off when the scene that
    /// started it unloads, so no later scene can stay locked.
    /// </summary>
    public static class TutorialGate
    {
        private static readonly HashSet<AbilityId> s_Unlocked = new HashSet<AbilityId>();
        private static Scene s_Owner;

        /// <summary>True while a tutorial is running and gating abilities and the inventory.</summary>
        public static bool Active { get; private set; }

        public static bool InventoryUnlocked { get; private set; }

        public static bool MovementUnlocked { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            Clear();
        }

        /// <summary>Starts gating with nothing unlocked. Ends by itself when <paramref name="owner"/> unloads.</summary>
        public static void Begin(Scene owner)
        {
            Clear();
            Active = true;
            s_Owner = owner;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        /// <summary>Stops gating: every ability and the inventory work again.</summary>
        public static void End()
        {
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            Clear();
        }

        public static void Unlock(AbilityId ability) => s_Unlocked.Add(ability);

        public static void UnlockInventory() => InventoryUnlocked = true;

        public static void UnlockMovement() => MovementUnlocked = true;

        /// <summary>False only while the tutorial runs and hasn't taught this ability yet.</summary>
        public static bool IsAllowed(AbilityId ability) => !Active || s_Unlocked.Contains(ability);

        /// <summary>False only while the tutorial runs and hasn't taught the inventory yet.</summary>
        public static bool IsInventoryAllowed => !Active || InventoryUnlocked;

        /// <summary>False only while the tutorial runs and hasn't taught swimming yet.</summary>
        public static bool IsMovementAllowed => !Active || MovementUnlocked;

        private static void OnSceneUnloaded(Scene scene)
        {
            if (scene == s_Owner) End();
        }

        private static void Clear()
        {
            Active = false;
            InventoryUnlocked = false;
            MovementUnlocked = false;
            s_Unlocked.Clear();
            s_Owner = default;
        }
    }
}
