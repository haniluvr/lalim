using Lalim.Core;

namespace Lalim.Mechanics.Branch
{
    /// <summary>
    /// The three branch scenes at the Waterline (Story/plot-outline.md), one after each island group.
    /// The choices live in the save as plain circle indices; what they mean (the "leaning") is only
    /// known here and in the story bible, never on screen.
    /// </summary>
    public enum BranchId
    {
        FirstCatch = 0,   // after Luzon
        MoonEater = 1,    // after the Visayas
        SunRise = 2,      // after Mindanao
    }

    public static class BranchChoices
    {
        public const int Count = 3;
        public const int Unchosen = -1;

        // Branches 1 and 2: circle index → leaning.
        public const int Sea = 0;     // keeps the pact toward the sea
        public const int Shore = 1;   // keeps the pact toward the shore
        public const int Take = 2;    // breaks it

        // Branch 3: circle index → destination.
        public const int Guardian = 0;
        public const int Home = 1;
        public const int Deep = 2;
        public const int Secret = 3;  // only offered when SecretAvailable

        /// <summary>Set by the level exit as it loads the Waterline; the Waterline plays this branch
        /// first (a resumed save falls back to <see cref="Pending"/>).</summary>
        public static BranchId? Requested;

        public static BranchId ForRegion(Region region) => (BranchId)(int)region;
        public static Region RegionOf(BranchId branch) => (Region)(int)branch;

        public static int Get(SaveData save, BranchId branch)
        {
            if (save == null) return Unchosen;
            Ensure(save);
            return save.branchChoices[(int)branch];
        }

        public static void Set(SaveData save, BranchId branch, int circle)
        {
            if (save == null) return;
            Ensure(save);
            save.branchChoices[(int)branch] = circle;
        }

        public static bool IsChosen(SaveData save, BranchId branch) => Get(save, branch) != Unchosen;

        /// <summary>
        /// The branch the Waterline should play: the first one whose island group is finished but
        /// which has no choice yet. Survives quitting on the Waterline (the save resumes there).
        /// Null when there is nothing to choose.
        /// </summary>
        public static BranchId? Pending(SaveData save)
        {
            if (save == null) return null;
            for (int i = 0; i < Count; i++)
            {
                var branch = (BranchId)i;
                if (!IsChosen(save, branch) && RegionCompleted(save, RegionOf(branch))) return branch;
            }
            return null;
        }

        public static bool RegionCompleted(SaveData save, Region region)
        {
            switch (region)
            {
                case Region.Luzon: return save.luzonStatus == (int)RegionStatus.Completed;
                case Region.Visayas: return save.visayasStatus == (int)RegionStatus.Completed;
                default: return save.mindanaoStatus == (int)RegionStatus.Completed;
            }
        }

        /// <summary>
        /// The secret fourth circle in Branch 3: she kept the pact once toward the sea and once toward
        /// the shore, in either order (a friendship with both sides).
        /// </summary>
        public static bool SecretAvailable(SaveData save)
        {
            int a = Get(save, BranchId.FirstCatch), b = Get(save, BranchId.MoonEater);
            return (a == Sea && b == Shore) || (a == Shore && b == Sea);
        }

        /// <summary>How many of Branches 1 and 2 kept the pact (sea or shore): 0, 1 or 2.</summary>
        public static int Harmony(int first, int second) => (Keeps(first) ? 1 : 0) + (Keeps(second) ? 1 : 0);

        private static bool Keeps(int circle) => circle == Sea || circle == Shore;

        private static void Ensure(SaveData save)
        {
            if (save.branchChoices != null && save.branchChoices.Length == Count) return;
            int[] old = save.branchChoices;
            save.branchChoices = new int[Count];
            for (int i = 0; i < Count; i++) save.branchChoices[i] = old != null && i < old.Length ? old[i] : Unchosen;
        }
    }
}
