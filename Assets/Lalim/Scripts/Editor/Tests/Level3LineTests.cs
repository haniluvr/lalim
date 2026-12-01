using System.Collections.Generic;
using NUnit.Framework;
using Lalim.Mechanics.Quest;
using Lalim.UI;

namespace Lalim.Tests
{
    public class Level3LineTests
    {
        private static IEnumerable<List<DialogueLine>> AllLines()
        {
            yield return Level3DialogueScripts.BulalakawQuest();
            yield return Level3DialogueScripts.BulalakawWake();
            yield return Level3DialogueScripts.BulalakawClosing();
            yield return Level3DialogueScripts.YumudQuest();
            yield return Level3DialogueScripts.YumudReport();
            yield return Level3DialogueScripts.YumudGift();
            yield return Level3DialogueScripts.YumudClosing();
            yield return Level3DialogueScripts.YumudKeepsake();
            yield return Level3DialogueScripts.YumudWaking();
            yield return Level3DialogueScripts.TambanokanoArrival();
            yield return Level3DialogueScripts.TambanokanoQuest();
            yield return Level3DialogueScripts.TambanokanoReport();
            yield return Level3DialogueScripts.TambanokanoGift();
            yield return Level3DialogueScripts.TambanokanoClosing();
            yield return Level3DialogueScripts.TambanokanoEclipse();
        }

        [Test]
        public void TheEclipseCallsBackEachMoonEaterChoice()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (int circle in new[] { Lalim.Mechanics.Branch.BranchChoices.Sea, Lalim.Mechanics.Branch.BranchChoices.Shore, Lalim.Mechanics.Branch.BranchChoices.Take })
            {
                List<DialogueLine> lines = Level3DialogueScripts.TambanokanoEclipse(circle);
                DialogueLine last = lines[lines.Count - 1];
                Assert.IsTrue(last.isNarration, $"Choice {circle}: the call-back is Lola's");
                Assert.LessOrEqual(last.text.Length, 170, last.text);
                Assert.IsTrue(seen.Add(last.text), $"Choice {circle} repeats another choice's call-back");
            }
            Assert.IsFalse(Level3DialogueScripts.EclipseCallback(Lalim.Mechanics.Branch.BranchChoices.Unchosen).HasValue);
            Assert.AreEqual(Level3DialogueScripts.TambanokanoEclipse().Count + 1, Level3DialogueScripts.TambanokanoEclipse(Lalim.Mechanics.Branch.BranchChoices.Sea).Count);
        }

        [Test]
        public void LinesFitTheLongDialogueBox()
        {
            foreach (List<DialogueLine> lines in AllLines())
                foreach (DialogueLine line in lines)
                    Assert.LessOrEqual(line.text.Length, 170, $"Too long for the dialogue box: {line.text}");
        }

        [Test]
        public void EachSpiritHandsOverItsRewardOnTheRewardLine()
        {
            var gifts = new[]
            {
                (Level3DialogueScripts.Yumud, Level3DialogueScripts.YumudGift(), "stillness"),
                (Level3DialogueScripts.Tambanokano, Level3DialogueScripts.TambanokanoGift(), "Agung of the Eclipse"),
            };
            foreach (var (spirit, lines, reward) in gifts)
            {
                Assert.Less(Level3DialogueScripts.RewardLine, lines.Count, spirit);
                DialogueLine line = lines[Level3DialogueScripts.RewardLine];
                Assert.AreEqual(spirit, line.speakerName, $"{spirit}: the spirit gives the reward");
                Assert.IsFalse(line.isNarration || line.isPlayer, $"{spirit}: reward line is the spirit's");
                StringAssert.Contains(reward, line.text, $"{spirit}: the reward line names the reward");
            }
        }

        [Test]
        public void TheBowlsEdgeHasAShotOnEveryLineAndItsBeatsLandOnTheirLines()
        {
            // HinatuanArrival (2026-12-01): one shot per line; the aftershock and the gong on the quake line, him lying down again on the settle line.
            List<DialogueLine> lines = Level3DialogueScripts.TambanokanoArrival();
            for (int i = 0; i < lines.Count; i++) Assert.IsNotNull(Level3DialogueScripts.ArrivalShot(i), $"line {i} has no shot");
            Assert.IsNull(Level3DialogueScripts.ArrivalShot(lines.Count));
            StringAssert.Contains("bronze rang", lines[Level3DialogueScripts.ArrivalQuakeLine].text);
            StringAssert.Contains("lay down again", lines[Level3DialogueScripts.ArrivalSettleLine].text);
            Assert.AreEqual("turn", Level3DialogueScripts.ArrivalShot(Level3DialogueScripts.ArrivalQuakeLine));
            // Narration rule: never more than three of Lola's lines in a row outside cutscenes.
            int run = 0;
            foreach (DialogueLine l in lines) { run = l.isNarration ? run + 1 : 0; Assert.LessOrEqual(run, 3, l.text); }
            // She hasn't met him yet: nobody but Lola and her speaks, and nobody names him.
            foreach (DialogueLine l in lines)
            {
                Assert.IsTrue(l.isNarration || l.isPlayer, l.text);
                StringAssert.DoesNotContain("Tambanokano", l.text);
            }
        }

        [Test]
        public void TambanokanosTalkTeachesTheLure()
        {
            // The how-to lives in the talk (the quest box only gives the goal): ring a gong already on its chain, and let it go quiet between.
            string all = string.Join(" ", Level3DialogueScripts.TambanokanoQuest().ConvertAll(l => l.text));
            StringAssert.Contains("back on its chain", all);
            StringAssert.Contains("go quiet before you ring it again", all);
            // He no longer walks in as a stranger: she saw him from the bowl's edge.
            StringAssert.DoesNotContain("walked out of the dark", all);
        }

        [Test]
        public void BulalakawsWakeTalkGivesThePullAndNoRelic()
        {
            // Zone 1's reward is Bulalakaw's help in River Mouth Run (the Pull); the Talawahig Stone was removed (2026-11-25).
            string all = string.Join(" ", Level3DialogueScripts.BulalakawWake().ConvertAll(l => l.text));
            StringAssert.Contains("pull you", all);
            foreach (var l in Level3DialogueScripts.BulalakawClosing()) StringAssert.DoesNotContain("Talawahig", l.text);
        }
    }
}
