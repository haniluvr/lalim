using System.Collections.Generic;
using NUnit.Framework;
using Lalim.Core;
using Lalim.Mechanics.Branch;

namespace Lalim.Tests
{
    public class BranchEndingTests
    {
        private const int Sea = BranchChoices.Sea, Shore = BranchChoices.Shore, Take = BranchChoices.Take;

        [Test]
        public void AllTwentySevenPathsReachTheSevenEndingsInTheOutline()
        {
            var counts = new Dictionary<Ending, int>();
            for (int a = 0; a < 3; a++)
                for (int b = 0; b < 3; b++)
                    for (int c = 0; c < 3; c++)
                    {
                        Ending e = EndingResolver.Resolve(a, b, c);
                        counts[e] = counts.TryGetValue(e, out int n) ? n + 1 : 1;
                    }

            Assert.AreEqual(3, counts[Ending.SiltAndSilence]);
            foreach (Ending e in new[] { Ending.NewBreath, Ending.FadedShrine, Ending.Kasumpa, Ending.TheShore, Ending.DaughterOfTheDeep, Ending.LostInLalim })
                Assert.AreEqual(4, counts[e], e.ToString());
            Assert.IsFalse(counts.ContainsKey(Ending.WhatTheSeaGivesBack));
            Assert.IsFalse(counts.ContainsKey(Ending.None));
        }

        [Test]
        public void TakingTwiceEndsInSiltAndSilenceWhateverTheLastChoice()
        {
            for (int c = 0; c <= BranchChoices.Secret; c++)
                Assert.AreEqual(Ending.SiltAndSilence, EndingResolver.Resolve(Take, Take, c));
        }

        [Test]
        public void TheTrueEndingNeedsThePactKeptTwiceAndGoingHome()
        {
            Assert.AreEqual(Ending.Kasumpa, EndingResolver.Resolve(Sea, Sea, BranchChoices.Home));
            Assert.AreEqual(Ending.TheShore, EndingResolver.Resolve(Sea, Take, BranchChoices.Home));
        }

        [Test]
        public void TheSecretCircleOnlyAppearsForOneSeaAndOneShore()
        {
            var save = new SaveData();
            BranchChoices.Set(save, BranchId.FirstCatch, Sea);
            BranchChoices.Set(save, BranchId.MoonEater, Shore);
            Assert.IsTrue(BranchChoices.SecretAvailable(save));

            BranchChoices.Set(save, BranchId.FirstCatch, Shore);
            BranchChoices.Set(save, BranchId.MoonEater, Sea);
            Assert.IsTrue(BranchChoices.SecretAvailable(save));

            BranchChoices.Set(save, BranchId.MoonEater, Shore);
            Assert.IsFalse(BranchChoices.SecretAvailable(save), "shore twice");
            BranchChoices.Set(save, BranchId.FirstCatch, Sea);
            BranchChoices.Set(save, BranchId.MoonEater, Take);
            Assert.IsFalse(BranchChoices.SecretAvailable(save), "sea then take");
        }

        [Test]
        public void UnfinishedChoicesHaveNoEnding()
        {
            Assert.AreEqual(Ending.None, EndingResolver.Resolve(new SaveData()));
        }

        [Test]
        public void PendingIsTheFirstFinishedIslandGroupWithoutAChoice()
        {
            var save = new SaveData();
            Assert.IsNull(BranchChoices.Pending(save));

            save.luzonStatus = (int)RegionStatus.Completed;
            Assert.AreEqual(BranchId.FirstCatch, BranchChoices.Pending(save));

            BranchChoices.Set(save, BranchId.FirstCatch, Sea);
            Assert.IsNull(BranchChoices.Pending(save));

            save.visayasStatus = (int)RegionStatus.Completed;
            Assert.AreEqual(BranchId.MoonEater, BranchChoices.Pending(save));
        }

        [Test]
        public void OldSavesWithoutBranchChoicesReadAsUnchosen()
        {
            var save = UnityEngine.JsonUtility.FromJson<SaveData>("{\"playerName\":\"Test\"}");
            Assert.AreEqual(BranchChoices.Unchosen, BranchChoices.Get(save, BranchId.SunRise));
            save.branchChoices = null;
            Assert.AreEqual(BranchChoices.Unchosen, BranchChoices.Get(save, BranchId.FirstCatch));
        }
    }
}
