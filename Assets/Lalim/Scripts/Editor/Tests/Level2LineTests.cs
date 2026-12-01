using System.Collections.Generic;
using NUnit.Framework;
using Lalim.Mechanics.Quest;
using Lalim.UI;

namespace Lalim.Tests
{
    public class Level2LineTests
    {
        private static IEnumerable<List<DialogueLine>> AllLines()
        {
            yield return Level2DialogueScripts.ManunuboQuest();
            yield return Level2DialogueScripts.ManunuboQuestGive();
            yield return Level2DialogueScripts.ManunuboReport();
            yield return Level2DialogueScripts.ManunuboGift();
            yield return Level2DialogueScripts.ManunuboClosing();
            yield return Level2DialogueScripts.KatawQuest();
            yield return Level2DialogueScripts.KatawQuestGive();
            yield return Level2DialogueScripts.KatawReport();
            yield return Level2DialogueScripts.KatawGift();
            yield return Level2DialogueScripts.KatawClosing();
            yield return Level2DialogueScripts.LessonThrow();
            yield return Level2DialogueScripts.LessonSense();
            yield return Level2DialogueScripts.LessonPatience();
            yield return Level2DialogueScripts.CatchingTest();
            for (int i = 0; i < 3; i++) yield return Level2DialogueScripts.LessonDebrief(i, "Roderick", i < 2 ? "Camila" : null, i < 2 ? "the northern Root Pool" : null);
            yield return Level2DialogueScripts.BakunawaQuest();
            yield return Level2DialogueScripts.BakunawaReport();
            yield return Level2DialogueScripts.BakunawaGift();
            yield return Level2DialogueScripts.BakunawaClosing();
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
                (Level2DialogueScripts.Manunubo, Level2DialogueScripts.ManunuboGift(), "Moontide"),
                (Level2DialogueScripts.KatawElder, Level2DialogueScripts.KatawGift(), "sea glass"),
                (Level2DialogueScripts.Bakunawa, Level2DialogueScripts.BakunawaGift(), "Pearl of Luminescence"),
            };
            foreach (var (spirit, lines, reward) in gifts)
            {
                Assert.Less(Level2DialogueScripts.RewardLine, lines.Count, spirit);
                DialogueLine line = lines[Level2DialogueScripts.RewardLine];
                Assert.AreEqual(spirit, line.speakerName, $"{spirit}: the spirit gives the reward");
                Assert.IsFalse(line.isNarration || line.isPlayer, $"{spirit}: reward line is the spirit's");
                StringAssert.Contains(reward, line.text, $"{spirit}: the reward line names the reward");
            }
        }

        [Test]
        public void TheElderSendsThePlayerToTheThrowTeacherFirst()
        {
            string all = string.Join(" ", Level2DialogueScripts.KatawQuestGive().ConvertAll(l => l.text));
            StringAssert.Contains($"Find {Level2DialogueScripts.TeacherThrow} at the western Root Pool", all);
        }
    }
}
