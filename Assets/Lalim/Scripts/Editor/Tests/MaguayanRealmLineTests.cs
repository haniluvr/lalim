using System.Collections.Generic;
using NUnit.Framework;
using Lalim.Mechanics.Quest;
using Lalim.UI;

namespace Lalim.Tests
{
    /// <summary>The Realm of Maguayan and arches lines: SirenaDialogueScripts.</summary>
    public class MaguayanRealmLineTests
    {
        [Test]
        public void TheDugongAppearsOnTheLineWhereTheSirenaCallsIt()
        {
            List<DialogueLine> intro = SirenaDialogueScripts.DugongIntro();
            Assert.Less(SirenaDialogueScripts.DugongAppearsOnLine, intro.Count);
            DialogueLine call = intro[SirenaDialogueScripts.DugongAppearsOnLine];
            Assert.AreEqual(SirenaDialogueScripts.Sirena, call.speakerName);
            StringAssert.Contains("Dugong!", call.text);
        }

        [Test]
        public void LinesFitTheLongDialogueBox()
        {
            foreach (var lines in new[]
            {
                SirenaDialogueScripts.Arrival(), SirenaDialogueScripts.TempleTalk(), SirenaDialogueScripts.TempleIdle(), SirenaDialogueScripts.Greeting(), SirenaDialogueScripts.DugongIntro(), SirenaDialogueScripts.LuzonCleared(),
                SirenaDialogueScripts.VisayasCleared(), SirenaDialogueScripts.Idle(),
            })
                foreach (DialogueLine line in lines)
                    Assert.LessOrEqual(line.text.Length, 170, $"Too long for the dialogue box: {line.text}");
        }

        [Test]
        public void TheArrivalNamesTheRealmOfMaguayan()
        {
            string all = string.Join(" ", SirenaDialogueScripts.Arrival().ConvertAll(l => l.text));
            StringAssert.Contains("Realm of Maguayan", all);
        }

        [Test]
        public void TheArrivalEndsHeadingForTheTempleWhereThePactAndQuestAreTold()
        {
            List<DialogueLine> arrival = SirenaDialogueScripts.Arrival();
            DialogueLine last = arrival[arrival.Count - 1];
            Assert.IsTrue(last.isNarration);
            StringAssert.Contains("dome", last.text);
            string temple = string.Join(" ", SirenaDialogueScripts.TempleTalk().ConvertAll(l => l.text));
            StringAssert.Contains("<i>Kasumpâ akó</i>", temple);
            StringAssert.Contains("Nine in all", temple);
            StringAssert.DoesNotContain("pact between the shore", string.Join(" ", arrival.ConvertAll(l => l.text)));
            StringAssert.DoesNotContain("oldest square", SirenaDialogueScripts.DugongIntro()[0].text);
        }
    }
}
