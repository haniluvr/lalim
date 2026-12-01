using System.Collections.Generic;
using NUnit.Framework;
using Lalim.Core;
using Lalim.Mechanics;
using Lalim.Mechanics.Branch;
using Lalim.Mechanics.Mutya;
using Lalim.UI;

namespace Lalim.Tests
{
    /// <summary>The mutya offerings in Maguayan's temple, the portal and the revisit exploration.</summary>
    public class MutyaOfferingTests
    {
        private static SaveData NewSave()
        {
            var save = new SaveData { tutorialFlags = new List<string>(), branchChoices = new[] { -1, -1, -1 } };
            return save;
        }

        [Test]
        public void TheWaitingMutyaIsTheFirstChosenBranchNotYetOffered()
        {
            SaveData save = NewSave();
            Assert.IsNull(MutyaOfferings.Waiting(save));
            BranchChoices.Set(save, BranchId.FirstCatch, BranchChoices.Sea);
            Assert.AreEqual(BranchId.FirstCatch, MutyaOfferings.Waiting(save));
            MutyaOfferings.MarkOffered(save, BranchId.FirstCatch);
            Assert.IsNull(MutyaOfferings.Waiting(save));
            BranchChoices.Set(save, BranchId.MoonEater, BranchChoices.Take);
            Assert.AreEqual(BranchId.MoonEater, MutyaOfferings.Waiting(save));
            Assert.AreEqual(1, MutyaOfferings.OfferedCount(save));
        }

        [Test]
        public void EveryOfferingBrightensTheHeartAndAQuietOneLess()
        {
            SaveData save = NewSave();
            Assert.AreEqual(0f, MutyaOfferings.HeartLevel(save, out UnityEngine.Color _));
            BranchChoices.Set(save, BranchId.FirstCatch, BranchChoices.Take);
            MutyaOfferings.MarkOffered(save, BranchId.FirstCatch);
            float quiet = MutyaOfferings.HeartLevel(save, out UnityEngine.Color _);
            Assert.Greater(quiet, 0f);
            BranchChoices.Set(save, BranchId.MoonEater, BranchChoices.Sea);
            MutyaOfferings.MarkOffered(save, BranchId.MoonEater);
            float after = MutyaOfferings.HeartLevel(save, out UnityEngine.Color _);
            Assert.Greater(after - quiet, quiet, "a kept promise brightens it more than a broken one");
        }

        [Test]
        public void EachCircleLeavesADifferentMutya()
        {
            for (int b = 0; b < BranchChoices.Count; b++)
            {
                var names = new HashSet<string>();
                int circles = b == (int)BranchId.SunRise ? 4 : 3;
                for (int c = 0; c < circles; c++) Assert.IsTrue(names.Add(MutyaOfferings.Of((BranchId)b, c).name), $"branch {b} circle {c}");
            }
        }

        [Test]
        public void EachBowlAndEachMutyaHasItsOwnColour()
        {
            UnityEngine.Color a = MutyaOfferings.BowlColour(BranchId.FirstCatch), b = MutyaOfferings.BowlColour(BranchId.MoonEater), c = MutyaOfferings.BowlColour(BranchId.SunRise);
            Assert.AreNotEqual(a, b); Assert.AreNotEqual(b, c); Assert.AreNotEqual(a, c);
            // every mutya, across all branches, looks different (they float over the circles side by side)
            var seen = new List<UnityEngine.Color>();
            for (int br = 0; br < BranchChoices.Count; br++)
                for (int circle = 0; circle < (br == (int)BranchId.SunRise ? 4 : 3); circle++)
                {
                    UnityEngine.Color m = MutyaOfferings.Of((BranchId)br, circle).colour;
                    foreach (UnityEngine.Color o in seen)
                        Assert.Greater(UnityEngine.Mathf.Abs(m.r - o.r) + UnityEngine.Mathf.Abs(m.g - o.g) + UnityEngine.Mathf.Abs(m.b - o.b), 0.2f, $"branch {br} circle {circle}");
                    seen.Add(m);
                }
            // a taken mutya is paler than the same colour kept would be
            Assert.Less(MutyaOfferings.Of(BranchId.FirstCatch, BranchChoices.Take).strength, MutyaOfferings.Of(BranchId.FirstCatch, BranchChoices.Sea).strength);
        }

        [Test]
        public void ThePortalOpensAfterTheTempleTalkAndClosesWhileAMutyaWaits()
        {
            SaveData save = NewSave();
            Assert.IsFalse(MaguayanPortal.IsOpen(save), "before the temple talk");
            save.tutorialFlags.Add(MaguayanArrival.ArrivalFlag);
            Assert.IsTrue(MaguayanPortal.IsOpen(save));
            BranchChoices.Set(save, BranchId.FirstCatch, BranchChoices.Shore);
            Assert.IsFalse(MaguayanPortal.IsOpen(save), "a mutya is waiting");
            MutyaOfferings.MarkOffered(save, BranchId.FirstCatch);
            Assert.IsTrue(MaguayanPortal.IsOpen(save));
            BranchChoices.Set(save, BranchId.MoonEater, BranchChoices.Sea);
            MutyaOfferings.MarkOffered(save, BranchId.MoonEater);
            BranchChoices.Set(save, BranchId.SunRise, BranchChoices.Home);
            MutyaOfferings.MarkOffered(save, BranchId.SunRise);
            Assert.IsFalse(MaguayanPortal.IsOpen(save), "after the last branch the ending plays instead");
        }

        [Test]
        public void TheCityOpensUpOnlyAfterTheFirstIslandGroup()
        {
            SaveData save = NewSave();
            Assert.IsFalse(MaguayanExploration.IsOpen(save));
            BranchChoices.Set(save, BranchId.FirstCatch, BranchChoices.Sea);
            Assert.IsTrue(MaguayanExploration.IsOpen(save));
        }

        [Test]
        public void MutyaLinesFitTheDialogueBoxAndNameTheMutya()
        {
            for (int b = 0; b < BranchChoices.Count; b++)
            {
                var branch = (BranchId)b;
                int circles = branch == BranchId.SunRise ? 4 : 3;
                var all = new List<List<DialogueLine>> { MutyaDialogueScripts.Waiting(branch) };
                for (int c = 0; c < circles; c++)
                {
                    all.Add(MutyaDialogueScripts.Formed(branch, c));
                    for (int before = 0; before < 3; before++) all.Add(MutyaDialogueScripts.Offering(branch, c, before));
                }
                foreach (var lines in all)
                    foreach (DialogueLine line in lines)
                        Assert.LessOrEqual(line.text.Length, 170, $"Too long for the dialogue box: {line.text}");
            }
            StringAssert.Contains("<i>mutya</i>", string.Join(" ", MutyaDialogueScripts.Formed(BranchId.FirstCatch, 0).ConvertAll(l => l.text)));
        }
    }
}
