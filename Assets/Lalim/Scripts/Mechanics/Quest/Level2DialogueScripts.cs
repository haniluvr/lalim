using System.Collections.Generic;
using Lalim.UI;

namespace Lalim.Mechanics.Quest
{
    /// <summary>
    /// Level 2 (Visayas) spirit scripts (story in Story/plot-outline.md), with Lola's narration (L).
    ///  - Manunubo (Caluya): guardian spirit of the sea-herds, a wisp of light; gathering minigame.
    ///  - Kataw elder (Ajuy): the merfolk of the root village; teaches selective catching.
    ///  - Bakunawa (Padre Burgos): the moon-eating serpent, angry at being woken; the relocation chase.
    /// Copied into each spirit's StatueDialogueRouter so they stay editable in the scene.
    /// {player} is replaced with the saved player name.
    /// </summary>
    public static class Level2DialogueScripts
    {
        public const string Manunubo = "Manunubo";
        public const string KatawElder = "Tatay Jose";
        public const string Bakunawa = "Bakunawa";

        // The Kataw who teach at the Root Pools (Minigame 2).
        public const string TeacherThrow = "Roderick";        // lesson 1, the throw (a man)
        public const string TeacherSense = "Camila";       // lesson 2, identify (a woman)
        public const string TeacherPatience = "Nanay Emcy"; // lesson 3, patience
        public const string TeacherWatch = "Enriko";      // watches the fourth pool in the test (a young man)

        public const string BarkReport = "report";
        /// <summary>The second talk, after the relic is equipped: the spirit gives the quest itself.</summary>
        public const string BarkQuestGive = "quest_give";
        public const string BarkRelicGift = RelicRewardStep.GiftBarkKey;

        /// <summary>Line of each gift on which the reward rises into view (RelicRewardStep). 0-based:
        /// every Level 2 gift opens with a narration line, then the spirit's thanks, then the reward.</summary>
        public const int RewardLine = 2;

        private static DialogueLine N(string speaker, string text) => new DialogueLine { speakerName = speaker, text = text };
        private static DialogueLine P(string text) => new DialogueLine { speakerName = "{player}", text = text, isPlayer = true };
        /// <summary>Lola's narration, in the cutscene's narration look. Third person ("she"), past tense.</summary>
        private static DialogueLine L(string text) => new DialogueLine { text = text, isNarration = true };

        // ───────────────────────── Manunubo (zone 1, Caluya) ─────────────────────────
        // The good spirit of the sea: formless, a light, few words. "little light".

        /// <summary>Talk 1: who Manunubo is, how the sea fell, the scattered herds, and the Radiant
        /// Conch. Ends by sending the diver to equip it (then talk 2, <see cref="ManunuboQuestGive"/>).
        /// The thing in the deep is not named yet.</summary>
        public static List<DialogueLine> ManunuboQuest() => new List<DialogueLine>
        {
            L("Caluya's water was dark and very still. Out over the sand, something small was glowing, like a lantern someone had left behind."),
            L("It wasn't a fish. It wasn't anything she had a name for. It pulsed faintly, the way a heart does."),
            N(Manunubo, "A diver, and a dugong at your side. Come closer, little light. Mine is weak tonight."),
            N(Manunubo, "I am Manunubo. I keep these waters: the reefs, the seagrass, and every life that swims in them."),
            P("Are you a spirit? You don't have a shape."),
            N(Manunubo, "I am the calm after a storm, and the safe way home. Shapes are for things that can be caught."),
            N(Manunubo, "Once this sea was clear as moonlight. The fish ran in shoals so great they shadowed the sand."),
            N(Manunubo, "Then the surface sent down its waste. Nets that never rot. Poison down the rivers. Blasts that shatter the coral."),
            N(Manunubo, "And something old in the deep, something that loved this sea before any of us, grew angry. When it stirred in its sleep, the sea shook."),
            N(Manunubo, "My shoals broke apart in terror. Now they are scattered over the open sand, where the sharks hunt."),
            P("What's down there?"),
            N(Manunubo, "Not yet. But the oldest songs remember: an anger of the deep is not fought. It is soothed, with a song sung back one face of the moon at a time."),
            N(Manunubo, "You carry Amansinaya's conch. I can hear it from here. Its call means home, and my fish will hear it and follow."),
            N(Manunubo, "Wear it, little light. Take it from your inventory, then come back to me."),
        };

        /// <summary>Talk 2, once the conch is equipped: the herding quest.</summary>
        public static List<DialogueLine> ManunuboQuestGive() => new List<DialogueLine>
        {
            N(Manunubo, "There. I can hear it humming in your hands."),
            N(Manunubo, "Find my shoals on the sand, blow the conch, and lead them back to my light."),
            N(Manunubo, "When the sharks come, slip into the seaweed or the narrow rocks, wherever you see the closed eye, and keep still."),
            N(Manunubo, "Or swim beside your dugong. The hunters will take you both for one of my shoal."),
            P("Hide where I see the closed eye, or stay by the dugong. Got it."),
            N(Manunubo, "Go gently. And keep the conch near. Its song will be needed again, deeper than you think."),
        };

        public static List<DialogueLine> ManunuboReport() => new List<DialogueLine>
        {
            L("The last school slipped into the glow and settled, and the light grew until she could see the sand all around it."),
            N(Manunubo, "They are home. Look how bright I am now. I had forgotten."),
        };

        public static List<DialogueLine> ManunuboGift() => new List<DialogueLine>
        {
            L("The light gathered itself, and for a moment it almost had a face."),
            N(Manunubo, "You swam where the hunters swim, and you never once left a fish behind."),
            N(Manunubo, "Take this: Moontide. The tides that carried my shoals will show themselves to you, and carry you as they carried them."),
            P("I can see the currents. The water's moving with me."),
        };

        public static List<DialogueLine> ManunuboClosing() => new List<DialogueLine>
        {
            N(Manunubo, "East, through the channel, the Kataw keep their village in the mangrove roots. They will teach you what my shoals cannot."),
            N(Manunubo, "Look: the tide is already moving east, silver in the dark. Swim into it, and it will carry you."),
            L("She looked back once. Where the light had been so weak, it now lit half the bay."),
        };

        public static List<DialogueLine> ManunuboIdle() => new List<DialogueLine>
        {
            N(Manunubo, "My shoals rest easy now. Go safely, little light."),
        };

        public static List<StatueDialogueRouter.NamedLines> ManunuboBarks() => new List<StatueDialogueRouter.NamedLines>
        {
            new StatueDialogueRouter.NamedLines { key = BarkQuestGive, lines = ManunuboQuestGive() },
            new StatueDialogueRouter.NamedLines { key = BarkReport, lines = ManunuboReport() },
            new StatueDialogueRouter.NamedLines { key = BarkRelicGift, lines = ManunuboGift() },
        };

        // ───────────────────────── Kataw elder (zone 2, Ajuy) ─────────────────────────
        // A village grandfather (the portrait is an old bearded Kataw): practical, proud of his people,
        // whose grandmothers lived in the Realm of Maguayan. "apo".

        /// <summary>Talk 1: the village, careless fishing, and the Woven Net Fragment. Ends by sending
        /// the diver to equip it (then talk 2, <see cref="KatawQuestGive"/>).</summary>
        public static List<DialogueLine> KatawQuest() => new List<DialogueLine>
        {
            L("Ajuy's mangroves grew right down into the sea. Under the water their roots made a forest, and in the forest there was a village."),
            L("Kataw, dozens of them, fishing, mending nets, chasing children between the roots. One by one they stopped to stare at her."),
            N(KatawElder, "Welcome to our roots, <i>apo</i>. Few from the dry world swim this far in."),
            N(KatawElder, "Manunubo's light told us you were coming. You brought the scattered shoals home. That is not a small thing."),
            P("Have your people always lived here?"),
            N(KatawElder, "No. Our grandmothers lived in the Realm of Maguayan, when its windows were still lit. When the sea clouded, we came here. The mangroves took us in."),
            N(KatawElder, "Now the fishers above take everything their nets touch: the young, the rare, the ones the sea cannot spare."),
            P("Then how should anyone fish?"),
            N(KatawElder, "With care. Take only what is needed, and let the rest swim free."),
            N(KatawElder, "You carry Neguno's gift, the Woven Net Fragment. Thrown well, it opens only where you aim and closes around nothing else."),
            N(KatawElder, "Wear it, <i>apo</i>. Take it from your inventory, then come back to me."),
        };

        /// <summary>Talk 2, once the net is equipped: the eight schools and the lessons.</summary>
        public static List<DialogueLine> KatawQuestGive() => new List<DialogueLine>
        {
            N(KatawElder, "Good. Now listen carefully."),
            N(KatawElder, "Eight schools in our pools are not safe here anymore. They must go to safer waters. Only those eight, and only with care."),
            N(KatawElder, "Our fishers will teach you first. Roderick the throw, Camila the seeing, Nanay Emcy the waiting."),
            N(KatawElder, "Find Roderick at the western Root Pool. The tide will carry you there."),
            P("I'm ready to learn."),
        };

        public static List<DialogueLine> KatawReport() => new List<DialogueLine>
        {
            N(KatawElder, "Every school taken with care, and not one protected life harmed. Our fishers are proud of you, <i>apo</i>. So am I."),
        };

        /// <summary>The village's gift. The item is still a placeholder (Kataw Gift); the lines describe
        /// the necklace Bulalakaw later notices ("the Kataw's sea-glass hangs at your throat").</summary>
        public static List<DialogueLine> KatawGift() => new List<DialogueLine>
        {
            L("The whole village had gathered among the roots. Even the children were quiet."),
            N(KatawElder, "When someone learns our ways, the village gives them something. It has been a long time since we had anyone to give to."),
            N(KatawElder, "Coral, shell and sea glass, strung by many hands. Every Kataw in Ajuy tied one knot of it."),
            P("It's beautiful. Thank you. All of you."),
        };

        /// <summary>The end of Ajuy: equip the Compass for the relocation, and a warning about the serpent.</summary>
        public static List<DialogueLine> KatawClosing() => new List<DialogueLine>
        {
            N(KatawElder, "The schools in your net-bag cannot stay in Ajuy. Each belongs in a home of its own, somewhere in these waters."),
            N(KatawElder, "Wear Haik's <i>Paraluman</i>. It will lead you to the sanctuaries, so you can bring each school to where it belongs."),
            N(KatawElder, "But hear me. Beyond the trench the sea drops into the deep, and a great serpent sleeps there."),
            N(KatawElder, "It is the anger Manunubo spoke of. Swim softly, <i>apo</i>, and do not wake it."),
        };

        public static List<DialogueLine> KatawIdle() => new List<DialogueLine>
        {
            N(KatawElder, "The roots are quiet. That is how it should be."),
        };

        public static List<StatueDialogueRouter.NamedLines> KatawBarks() => new List<StatueDialogueRouter.NamedLines>
        {
            new StatueDialogueRouter.NamedLines { key = BarkQuestGive, lines = KatawQuestGive() },
            new StatueDialogueRouter.NamedLines { key = BarkReport, lines = KatawReport() },
            new StatueDialogueRouter.NamedLines { key = BarkRelicGift, lines = KatawGift() },
        };

        // ───────────────────────── Kataw lessons (Minigame 2) ─────────────────────────

        public static List<DialogueLine> LessonThrow() => new List<DialogueLine>
        {
            N(TeacherThrow, "So the Elder sent you to me. Good. Show me that net."),
            N(TeacherThrow, "Hold to aim. The light shows where it will fly, and the ring is where it opens."),
            N(TeacherThrow, "Let go, and it closes around whatever is inside that ring. Nothing more, nothing less."),
            N(TeacherThrow, "There, one fish alone by the roots. Take it."),
        };

        public static List<DialogueLine> LessonSense() => new List<DialogueLine>
        {
            N(TeacherSense, "Not every fish is ours to take. Some the sea cannot spare."),
            N(TeacherSense, "Open your Spirit Sense. What glows green may be taken. What glows red must be left in peace."),
            P("And if I net one by mistake?"),
            N(TeacherSense, "Then you let it go, gently, and try again. Now find the green school."),
        };

        public static List<DialogueLine> LessonPatience() => new List<DialogueLine>
        {
            N(TeacherPatience, "Slowly, child. Slowly. The <i>pawikan</i> feeds in these roots, and it hurries for no one."),
            N(TeacherPatience, "It will drift between you and your school. When it does, you wait."),
            N(TeacherPatience, "Throw only when the water between you is clear. I waited forty years for the fish to come back. You can wait a breath."),
        };

        public static List<DialogueLine> CatchingTest() => new List<DialogueLine>
        {
            N(KatawElder, "The throw, the seeing and the waiting. You have all three now."),
            N(KatawElder, "Eight schools must leave Ajuy: the tuna, clownfish, rabbitfish, blue tang, squid, mud crabs, lobsters and eels. They wait in our pools."),
            N(KatawElder, "Bring them all into your net-bag, and harm none of the protected ones."),
            N(KatawElder, "Net three protected lives and we start again. Enriko will be watching. Go."),
        };

        // ── After each lesson: what it meant, and where to go next (talk to the teacher again) ──

        /// <summary>
        /// The teacher's word once the lesson's catch is done. <paramref name="nextWho"/> /
        /// <paramref name="nextWhere"/> name the next teacher and pool; empty after the last lesson
        /// (then the diver goes back to the Elder).
        /// </summary>
        public static List<DialogueLine> LessonDebrief(int lesson, string teacher, string nextWho, string nextWhere)
        {
            var lines = new List<DialogueLine>();
            switch (lesson)
            {
                case 0:
                    lines.Add(N(teacher, "You see? The net closed only around the fish inside its ring. Nothing else was touched."));
                    lines.Add(N(teacher, "A careful throw takes only what you mean to take. A careless one takes everything near it."));
                    break;
                case 1:
                    lines.Add(N(teacher, "Green, and only green. The <i>pagi</i>, the <i>taklobo</i> and the <i>pawikan</i> are few, and the sea needs every one of them."));
                    lines.Add(N(teacher, "Before you throw, look. Your Spirit Sense will always tell you what may be taken."));
                    break;
                default:
                    lines.Add(N(teacher, "You waited for the water to clear. That is how a protected life stays safe beside your catch."));
                    lines.Add(N(teacher, "No catch is worth a life the sea cannot spare. Patience is the last thing a fisher learns, and the most important."));
                    break;
            }
            if (!string.IsNullOrEmpty(nextWho))
                lines.Add(N(teacher, $"Now go to {nextWho} at {nextWhere}. The tide will carry you there."));
            else
                lines.Add(N(teacher, "You have learned all three. Return to the Elder in the village square."));
            lines.Add(P(lesson == 0 ? "Only what I mean to take. Got it." : lesson == 1 ? "Look before I throw." : "I'll remember. Thank you, <i>Inang</i>."));
            return lines;
        }

        public static List<DialogueLine> TeacherIdle(string teacher) => new List<DialogueLine>
        {
            N(teacher, "Take only what is needed. The rest of the sea will thank you."),
        };

        // Short comments during the throws (CalloutUI; play does not stop).
        public const string CalloutLessonThrowDone = "Clean. The net closes only around what it touches.";
        public const string CalloutLessonSenseDone = "Green, and only green. You see it now.";
        public const string CalloutLessonPatienceDone = "You waited. That is the whole lesson.";
        public const string CalloutMiss = "Nothing. Watch where the ring falls.";
        public const string CalloutUseSense = "Use your Spirit Sense first. Green may be taken, red may not.";
        public const string CalloutSpoiled = "A protected one was in there too. The whole net goes free.";
        public const string CalloutTestRestart = "Three protected lives in your net. Let them all go. We start again.";
        public const string CalloutSchoolTaken = "Into the bag. {0} to go.";
        public const string CalloutLastSchool = "That's all eight. Come back to the Elder.";

        /// <summary>What the teachers say when a protected animal is netted (and released).</summary>
        public static string CalloutProtected(string species)
        {
            switch (species)
            {
                case "turtle": return "That's a <i>pawikan</i>! Let it go, gently.";
                case "stingray": return "A <i>pagi</i>. Release it, it is not ours to take.";
                case "clam": return "The <i>taklobo</i> stays where it lives. Let it be.";
                default: return "That one is protected. Let it go.";
            }
        }

        // ───────────────────────── Bakunawa (zone 3, Padre Burgos) ─────────────────────────
        // The moon-eater: grand, bitter, wounded rather than evil. "little one" (contempt, then softer).

        /// <summary>BakunawaEncounterStep's talk: woken, angry; it ends in the chase.</summary>
        public static List<DialogueLine> BakunawaQuest() => new List<DialogueLine>
        {
            L("Past the trench, the sea off Padre Burgos dropped away into blue so deep it was nearly black."),
            L("She swam as softly as she could. It didn't matter. The seabed below her moved, and kept moving, and she understood it wasn't the seabed."),
            N(Bakunawa, "Who dares swim into my sleep?"),
            L("An eye opened beneath her, wider than a <i>banca</i> is long."),
            N(Bakunawa, "For centuries your kind has poured its filth into my sea. You blast the reefs, you strip the shores, you take and take."),
            P("We're trying to put it right. These fish need a safe home."),
            N(Bakunawa, "A safe home? There is no safe home in a sea your kind still fills."),
            N(Bakunawa, "You woke me, little one. So swim. Swim as fast as you can."),
            N(Bakunawa, "Before I catch you."),
            L("She swam."),
        };

        /// <summary>After the moon ritual: the song has calmed it.</summary>
        public static List<DialogueLine> BakunawaReport() => new List<DialogueLine>
        {
            L("The last note of the moon's song faded into the deep. The great body above her went still."),
            N(Bakunawa, "You came back. Into my dark, with your little conch, after I chased you out of it."),
            N(Bakunawa, "And the shoals are home. I watched you carry every one."),
        };

        public static List<DialogueLine> BakunawaGift() => new List<DialogueLine>
        {
            L("The serpent lowered its head until its eye was level with her. For the first time it didn't look angry. It looked tired."),
            N(Bakunawa, "That song. It is the sound of a sea at rest. I have not heard it since before your grandmothers were born."),
            N(Bakunawa, "Take this. A moon I swallowed long ago, the Pearl of Luminescence. Let it light the dark places for you."),
            P("It's glowing. Like moonlight underwater."),
        };

        public static List<DialogueLine> BakunawaClosing() => new List<DialogueLine>
        {
            N(Bakunawa, "Go, before I change my mind. The way east is open."),
            N(Bakunawa, "I will remember your song, little one. Do not make me regret it."),
            L("She didn't look back until she was far away. When she did, the dark water behind her was full of slow silver light."),
        };

        public static List<DialogueLine> BakunawaIdle() => new List<DialogueLine>
        {
            N(Bakunawa, "Let me sleep, little one."),
        };

        public static List<StatueDialogueRouter.NamedLines> BakunawaBarks() => new List<StatueDialogueRouter.NamedLines>
        {
            new StatueDialogueRouter.NamedLines { key = BarkReport, lines = BakunawaReport() },
            new StatueDialogueRouter.NamedLines { key = BarkRelicGift, lines = BakunawaGift() },
        };
    }
}
