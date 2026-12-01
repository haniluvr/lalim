using System.Collections.Generic;
using Lalim.UI;

namespace Lalim.Mechanics.Quest
{
    /// <summary>
    /// Level 1 statue scripts (LEVEL1_IMPLEMENTATION_PLAN.md §3.4; story in Story/plot-outline.md),
    /// with Lola's narration (L) between the lines, grounded in the lore research:
    ///  - Amansinaya: Tagalog patron of fishermen, inventor of fishing gear; fishermen whistled and
    ///    prayed "Kasumpâ akó" before casting nets and never ate the first catch (sinaya).
    ///  - Haik: Tagalog sea being (Boxer Codex) invoked for protection at sea and from storms.
    ///  - Neguno: "sagacious ruler of the sea" who turned greedy Kablay into the first shark.
    /// The scene builder copies these into each StatueDialogueRouter so they stay editable.
    /// {player} is replaced with the saved player name.
    /// </summary>
    public static class Level1DialogueScripts
    {
        public const string Amansinaya = "Amansinaya";
        public const string Haik = "Haik";
        public const string Neguno = "Neguno";

        /// <summary>Amansinaya, after the trash: sends the diver to sort.</summary>
        public const string BarkTrashDone = "trash_done";
        public const string BarkReadingsDone = "readings_done";
        public const string BarkRelicGift = "relic_gift";

        // Line of each gift on which the relic rises out of the statue (RelicRewardStep). 0-based.
        public const int AmansinayaRelicLine = 3;
        public const int HaikRelicLine = 3;
        public const int NegunoRelicLine = 2;

        private static DialogueLine N(string speaker, string text) => new DialogueLine { speakerName = speaker, text = text };
        private static DialogueLine P(string text) => new DialogueLine { speakerName = "{player}", text = text, isPlayer = true };
        /// <summary>Lola's narration, in the cutscene's narration look. Third person ("she"), past tense.</summary>
        private static DialogueLine L(string text) => new DialogueLine { text = text, isNarration = true };

        // ───────────────────────── Amansinaya (zone 1, Bani) ─────────────────────────
        // The ocean's breath, who pulled her down in the storm. Old, tired, motherly. "child of the shore".

        public static List<DialogueLine> AmansinayaQuest() => new List<DialogueLine>
        {
            L("Bani's shallows should have been bright. She had seen the photos: seagrass, fish, water clear enough to read in."),
            L("Now plastic hung in the water like dead leaves, and a grey film lay over everything."),
            L("The statue in the middle of it all was half buried in sand. As she came closer, the water around it warmed, and breathed out."),
            N(Amansinaya, "You came. I was afraid you would hate me for it, child of the shore."),
            P("That voice. You're the one who pulled me down."),
            N(Amansinaya, "I am Amansinaya. It was my breath that took you from the storm. Forgive an old woman. I had no one else to ask."),
            P("You could have asked me first. Before you dragged me to the bottom of the sea."),
            N(Amansinaya, "Would you have come?"),
            L("She didn't answer. She honestly didn't know."),
            N(Amansinaya, "Long ago the fisherfolk whistled to me before they cast their nets. \"<i>Kasumpâ akó</i>,\" they said. \"I am your sworn friend.\""),
            N(Amansinaya, "They never ate the first catch. They gave it back, so the sea would give again, and I answered them with silver."),
            N(Amansinaya, "Now the shore sends down what it no longer wants. Plastic, glass, metal. My shallows are choking on it."),
            N(Amansinaya, "Gather every piece. If your eyes miss one, wake your spirit sight, and what is hidden will glow and lead you to it."),
            N(Amansinaya, "Come back to me when the shallows are clear. Quickly, child. The poison doesn't wait."),
        };

        public static List<StatueDialogueRouter.NamedLines> AmansinayaBarks() => new List<StatueDialogueRouter.NamedLines>
        {
            new StatueDialogueRouter.NamedLines { key = BarkTrashDone, lines = AmansinayaTrashDone() },
            new StatueDialogueRouter.NamedLines { key = BarkRelicGift, lines = AmansinayaRelicGift() },
        };

        /// <summary>
        /// Back at the statue after the trash (the player swims over and taps Talk): on to the
        /// sorting. (The Water Sampling Kit comes from the Sirena in the tutorial.)
        /// </summary>
        public static List<DialogueLine> AmansinayaTrashDone() => new List<DialogueLine>
        {
            L("{player} pushed the last bottle into her bag. Her arms ached, and the water already looked a little less grey."),
            N(Amansinaya, "Every piece, and not one shard left behind. My shallows breathe easier already."),
            N(Amansinaya, "Now finish what you started. Plastic, glass, metal: lay each one in its own bowl at my altar."),
            P("Sorted waste can be recycled. That's the point, isn't it?"),
            N(Amansinaya, "What is sorted can be made new. What is mixed is only buried. Yes. That is the point."),
        };

        /// <summary>After the sorting: thanks, and the Radiant Conch rises from the statue (line <see cref="AmansinayaRelicLine"/>).</summary>
        public static List<DialogueLine> AmansinayaRelicGift() => new List<DialogueLine>
        {
            L("The last shard settled into its bowl. Somewhere beneath her, the seabed sighed."),
            N(Amansinaya, "The water is sweet again. I can taste the river in it, the way it was when Bani's fishers first sang to me."),
            N(Amansinaya, "You have a fisher's heart, {player}, even if you came with a notebook instead of a net."),
            N(Amansinaya, "This is the Radiant Conch. The fisherfolk blew it across the water to call one another home."),
            P("There's light inside it."),
            N(Amansinaya, "Keep it near. One day, waters far from here will need its call."),
        };

        public static List<DialogueLine> AmansinayaClosing() => new List<DialogueLine>
        {
            N(Amansinaya, "Past the next gate the sea runs fast between the islands. Haik guided sailors through it for a thousand years."),
            N(Amansinaya, "His waters are sick in a way no eye can see. Your kit can see it for you."),
            P("Water chemistry. I can do that."),
            N(Amansinaya, "Remember the old way, {player}. Take only what you need, and give back the first of what you are given."),
            L("When she looked back from the gate, the statue had turned its face to watch her go."),
        };

        public static List<DialogueLine> AmansinayaIdle() => new List<DialogueLine>
        {
            N(Amansinaya, "Go on, child. Haik is waiting, and he was never a patient man."),
        };

        // ───────────────────────── Haik (zone 2, Lobo) ─────────────────────────
        // The navigator. Stars, bearings, true and false courses. "traveller".

        public static List<DialogueLine> HaikQuest() => new List<DialogueLine>
        {
            L("Past the gate the water ran fast and clear between the islands, like a river. There were more kinds of fish than she could name, and she could name a lot."),
            L("It looked healthy. That was what frightened her. Half the coral had gone white as bone."),
            N(Haik, "A traveller. Few find their way to me now. Sailors once called my name before every crossing, and I steered them past the storms."),
            N(Haik, "But this storm has no wind and no thunder. It hides inside the water, and I cannot steer around it."),
            P("Amansinaya said your waters are sick in a way no one can see. I have the Sirena's kit."),
            N(Haik, "Then read the water the way a navigator reads the stars. Three places in my waters speak loudest. Test each one."),
            N(Haik, "Healthy reef water is only a little bitter: a pH between 7.9 and 8.4. Its salt sits between 33 and 37 parts per thousand."),
            N(Haik, "It is warm, but never hot: 24 to 29 degrees. Any warmer and the coral sickens and turns white."),
            P("Bleaching. The algae leave the coral when the water gets too hot."),
            N(Haik, "So you know the stars of this sky already. Stop each needle in the green. A false reading is a false course."),
        };

        public static List<StatueDialogueRouter.NamedLines> HaikBarks() => new List<StatueDialogueRouter.NamedLines>
        {
            new StatueDialogueRouter.NamedLines
            {
                key = BarkReadingsDone,
                lines = new List<DialogueLine>
                {
                    L("The last needle settled in the green. The old statue seemed to stand a little straighter."),
                    N(Haik, "Sourness, salt and warmth, all true again. The storm has lost its hiding place."),
                    N(Haik, "Now the reef can heal. Here are seeds. Clear the dead ground where you tested, then plant them where the rock is clean."),
                }
            },
            new StatueDialogueRouter.NamedLines { key = BarkRelicGift, lines = HaikRelicGift() },
        };

        /// <summary>After the coral replanting: thanks, and the Compass rises from the statue (line <see cref="HaikRelicLine"/>).</summary>
        public static List<DialogueLine> HaikRelicGift() => new List<DialogueLine>
        {
            L("The young coral held. A single damselfish was already circling it, as if it had claimed it."),
            N(Haik, "One day a whole school will shelter here, and sailors will follow the fish home."),
            N(Haik, "You read my waters truly, traveller, and then you healed what you read."),
            N(Haik, "Take my <i>Paraluman</i>, my compass. Every sailor who called my name steered by it, and it never once lied about the way home."),
            P("Which way does it point?"),
            N(Haik, "Toward wherever you are needed. That is not always the same place as home."),
        };

        public static List<DialogueLine> HaikClosing() => new List<DialogueLine>
        {
            N(Haik, "Past the last gate, the water belongs to Neguno. He is not as gentle as I am."),
            N(Haik, "When you meet him, traveller, ask before you take. He judges the asking."),
        };

        public static List<DialogueLine> HaikIdle() => new List<DialogueLine>
        {
            N(Haik, "True readings, true course. Neguno is waiting below."),
        };

        // ───────────────────────── Neguno (zone 3, Coron) ─────────────────────────
        // The stern judge of the sea. He tests whether she asks first. "child of the land".

        public static List<DialogueLine> NegunoQuest() => new List<DialogueLine>
        {
            L("Coron's water was the clearest she had ever seen. Through it she could make out an old warship on the bottom, furred with coral."),
            L("And nets. Nets everywhere: torn, abandoned, hanging in the water, still fishing."),
            L("She remembered Haik's warning. Before she went any closer, she stopped and bowed her head."),
            P("<i>Tabi po</i>. May I come in?"),
            N(Neguno, "…You asked. The last child of the land who swam here did not ask. He only took."),
            N(Neguno, "His name was Kablay. He owned many boats, and rented them to poor fishers for more than they could ever pay."),
            N(Neguno, "When famine came, an old beggar knocked on his door. Kablay told him to go and jump into the sea."),
            N(Neguno, "The beggar was me. That night my storm took his house, and the sea took Kablay. He became the first shark."),
            P("That seems like a lot, for being rude to a beggar."),
            N(Neguno, "It was not for rudeness. It was for taking more than he needed, from people who had nothing."),
            N(Neguno, "Kablay is gone, but his greed is not. Look: nets cast and left behind, still fishing with no one to haul them in."),
            N(Neguno, "My creatures are tangled in them. Free every one, and pull those nets out of my sea. Then I will open the deep path."),
        };

        public static List<StatueDialogueRouter.NamedLines> NegunoBarks() => new List<StatueDialogueRouter.NamedLines>
        {
            new StatueDialogueRouter.NamedLines { key = BarkRelicGift, lines = NegunoRelicGift() },
        };

        /// <summary>After the ghost nets: thanks, and the Woven Net Fragment rises from the statue (line <see cref="NegunoRelicLine"/>).</summary>
        public static List<DialogueLine> NegunoRelicGift() => new List<DialogueLine>
        {
            L("The last net came loose and drifted up toward the light. A turtle that had been caught in it circled her once, and was gone."),
            N(Neguno, "Every one of them free. You came to give, not to take. In my waters that is rarer than pearls."),
            N(Neguno, "Here: a piece of a net woven by honest hands, made to take only what is needed and let the rest swim free."),
            N(Neguno, "Kablay never understood the difference. Carry it, and remember."),
            P("I will. I'll remember all of it."),
        };

        public static List<DialogueLine> NegunoClosing() => new List<DialogueLine>
        {
            N(Neguno, "The deep path is open. Swim down, child of the land."),
            N(Neguno, "The seas of the Visayas are waiting, and they are angrier than mine."),
            L("Far below, the water turned from blue to black. She took one last look at the light above, and dove."),
        };

        public static List<DialogueLine> NegunoIdle() => new List<DialogueLine>
        {
            N(Neguno, "Do not keep the deep path waiting, child of the land."),
        };
    }
}
