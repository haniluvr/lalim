namespace Lalim.Mechanics.Branch
{
    /// <summary>The eight endings (Story/plot-outline.md, "Endings").</summary>
    public enum Ending
    {
        None = -1,
        NewBreath = 0,           // guardian, harmony 2
        FadedShrine = 1,         // guardian, harmony 1
        Kasumpa = 2,             // home, harmony 2 (true ending)
        TheShore = 3,            // home, harmony 1
        DaughterOfTheDeep = 4,   // deep, harmony 2
        LostInLalim = 5,         // deep, harmony 1
        SiltAndSilence = 6,      // harmony 0, whatever the last choice
        WhatTheSeaGivesBack = 7, // the secret fourth circle
    }

    /// <summary>27 paths (3 × 3 × 3) → 7 endings, plus the secret one.</summary>
    public static class EndingResolver
    {
        public static Ending Resolve(int firstCatch, int moonEater, int sunRise)
        {
            if (firstCatch == BranchChoices.Unchosen || moonEater == BranchChoices.Unchosen || sunRise == BranchChoices.Unchosen)
                return Ending.None;

            int harmony = BranchChoices.Harmony(firstCatch, moonEater);
            if (harmony == 0) return Ending.SiltAndSilence;

            switch (sunRise)
            {
                case BranchChoices.Secret: return Ending.WhatTheSeaGivesBack;
                case BranchChoices.Guardian: return harmony == 2 ? Ending.NewBreath : Ending.FadedShrine;
                case BranchChoices.Home: return harmony == 2 ? Ending.Kasumpa : Ending.TheShore;
                default: return harmony == 2 ? Ending.DaughterOfTheDeep : Ending.LostInLalim;
            }
        }

        public static Ending Resolve(Lalim.Core.SaveData save) => Resolve(
            BranchChoices.Get(save, BranchId.FirstCatch),
            BranchChoices.Get(save, BranchId.MoonEater),
            BranchChoices.Get(save, BranchId.SunRise));
    }
}
