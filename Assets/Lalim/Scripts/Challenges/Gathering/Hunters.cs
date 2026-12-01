using System.Collections.Generic;
using UnityEngine;

namespace Lalim.Challenges.Gathering
{
    /// <summary>
    /// Anything that hunts the diver: Caluya's sharks (Level 2) and the syokoys of the Mindanao
    /// mazes (Level 3). PredatorAlertUI reads every hunter through this, so both get the red screen
    /// edge, the arrows and the "Hidden" tag.
    /// </summary>
    public interface IHunter
    {
        Vector3 Position { get; }
        /// <summary>Chasing the diver right now.</summary>
        bool IsHunting { get; }
        /// <summary>Lunging or grabbing right now (the arrow grows).</summary>
        bool IsAttacking { get; }
        /// <summary>0..1, how close it is while hunting.</summary>
        float Threat { get; }
    }

    public static class Hunters
    {
        private static readonly List<IHunter> _all = new List<IHunter>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _all.Clear();

        public static IReadOnlyList<IHunter> All => _all;

        public static void Register(IHunter h) { if (h != null && !_all.Contains(h)) _all.Add(h); }
        public static void Unregister(IHunter h) => _all.Remove(h);

        /// <summary>The strongest threat of any hunter (drives the red screen edge).</summary>
        public static float Threat
        {
            get
            {
                float best = 0f;
                foreach (IHunter h in _all) if (h != null && h.IsHunting) best = Mathf.Max(best, h.Threat);
                return best;
            }
        }
    }
}
