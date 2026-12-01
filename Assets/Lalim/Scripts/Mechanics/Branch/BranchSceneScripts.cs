using System.Collections.Generic;
using Lalim.UI;
using Lalim.Mechanics.Quest;

namespace Lalim.Mechanics.Branch
{
    /// <summary>
    /// Lines of the three branch scenes at the Waterline (Story/plot-outline.md).
    ///  - Only three are there: {player}, her dugong (who never speaks: the narration shows what it does) and the
    ///    Sirena. No guardian, spirit or person appears or speaks; the shore is only lights and far-off sounds,
    ///    and the old powers are things the Sirena tells of.
    ///  - L(): Lola's narration, in the cutscene's narration look (isNarration). Third person, "she".
    ///  - Nothing here names a choice's meaning or says whether it was right: the narration only
    ///    says what she did, and the world answers. The Sirena does say that the choice will matter later.
    ///  - Philippine-language words are in &lt;i&gt; (TextMeshPro italics).
    /// {player} is replaced with the saved player name.
    /// </summary>
    public static class BranchSceneScripts
    {
        public const string Sirena = "Sirena";

        private static DialogueLine L(string text) => new DialogueLine { text = text, isNarration = true };
        private static DialogueLine N(string text) => new DialogueLine { speakerName = Sirena, text = text };
        private static DialogueLine P(string text) => new DialogueLine { speakerName = "{player}", text = text, isPlayer = true };

        /// <summary>
        /// The card shown while she chooses (until she does), with no title: a line of what's at stake, out of the
        /// act she has just finished, then the question she can't swim away from on its own line.
        /// </summary>
        public static string ActQuestion(BranchId branch)
        {
            switch (branch)
            {
                case BranchId.FirstCatch: return "Amansinaya's oldest law says the first catch goes back to the sea. You haven't eaten since the storm.\nWhat will you do?";
                case BranchId.MoonEater: return "The serpent you calmed in Padre Burgos is swallowing the last moon.\nWill you save it, and how?";
                default: return "Tambanokano's tides breathe again, and someone must carry the sea's breath.\nWhere do you belong?";
            }
        }

        /// <summary>
        /// The words hovering over a circle when she swims near it: what she would do, in a few words.
        /// They say the choice, never its leaning (sea / shore / take stay hidden).
        /// </summary>
        public static string ChoiceLabel(BranchId branch, int circle)
        {
            switch (branch)
            {
                case BranchId.FirstCatch:
                    if (circle == BranchChoices.Sea) return "Give the first catch back to the sea";
                    if (circle == BranchChoices.Shore) return "Let the fishers have the sea's gift";
                    return "Keep the first catch";
                case BranchId.MoonEater:
                    if (circle == BranchChoices.Sea) return "Sing to the Bakunawa";
                    if (circle == BranchChoices.Shore) return "Wake the town to save the moon";
                    return "Let it take the moon";
                default:
                    if (circle == BranchChoices.Guardian) return "Become the sea's breath";
                    if (circle == BranchChoices.Home) return "Go home";
                    if (circle == BranchChoices.Secret) return "Ask the sea to let her go home too";
                    return "Stay with the Sirena";
            }
        }

        public static List<DialogueLine> Opening(BranchId branch, bool secretAvailable)
        {
            switch (branch)
            {
                case BranchId.FirstCatch: return FirstCatchOpening();
                case BranchId.MoonEater: return MoonEaterOpening();
                default: return SunRiseOpening(secretAvailable);
            }
        }

        public static List<DialogueLine> After(BranchId branch, int circle)
        {
            switch (branch)
            {
                case BranchId.FirstCatch: return FirstCatchAfter(circle);
                case BranchId.MoonEater: return MoonEaterAfter(circle);
                default: return SunRiseAfter(circle);
            }
        }

        // ───────────────────────── Branch 1: The First Catch (after Luzon, dusk) ─────────────────────────

        private static List<DialogueLine> FirstCatchOpening() => new List<DialogueLine>
        {
            L("The way out of Coron opened onto shallow water, gold with the last of the sun."),
            L("{player} rose until her hand broke the surface. Air. Real air, cold on her wet fingers."),
            L("A searchlight swept the waves above her. Back and forth. Back and forth."),
            P("That's a boat from the town. They're still out here."),
            N("Every night since the storm. They'll keep looking longer than you think."),
            L("Something silver brushed her ankle. Then another, and another, until the water around her was a turning ring of fish."),
            L("The dugong drifted in among them, slow and delighted, and the shoal parted round it and closed again."),
            N("The first shoal to come home to these shallows in years. They came back because of you, and the ghost nets you cut loose in Coron."),
            N("Amansinaya's fishers had a law. The first catch of a healed sea is never eaten. It goes back. <i>Sinaya</i>."),
            P("And Neguno told me about Kablay. He took more than he needed."),
            N("You wouldn't be taking more than you need. You haven't eaten since the storm. That's what makes it hard."),
            N("That law was written for fishers, and you aren't one. The sea says this catch is yours. Do what you think is right."),
            L("Her stomach turned over. She had not eaten since the night of the storm. The dugong pressed against her side, as if it could hear it."),
            N("One more thing, {player}. What you choose here won't stay here. The sea keeps a record of it, and it will shape what comes after. For you, for the shore, for all of us."),
            L("On the sand below lay three old stones, half buried, as if they had been waiting for her."),
            N("When you know, go and rest on one of them. I can't choose for you."),
        };

        private static List<DialogueLine> FirstCatchAfter(int circle)
        {
            switch (circle)
            {
                case BranchChoices.Sea: return new List<DialogueLine>
                {
                    L("She swam to the stone at the edge of the reef, where the sand fell away into blue."),
                    L("The shoal followed her. At the edge it hung for a moment, then poured down into the deep like a handful of coins."),
                    N("Listen. The reef is breathing easier already."),
                    L("The searchlight swung away toward the shore. The dugong turned a slow, happy circle round her."),
                };
                case BranchChoices.Shore: return new List<DialogueLine>
                {
                    L("She swam into the circle of light the boat threw down on the water, and the shoal came with her."),
                    L("Somewhere above, a net splashed. Faint voices rose in surprise, and then in laughter."),
                    N("Hungry hands, and a full net for once. We'll see what they do with it."),
                    L("The searchlight swung away toward the shore. The dugong watched it go."),
                };
                default: return new List<DialogueLine>
                {
                    L("She stayed on the warm sand and opened her hands, and the smallest fish swam into them."),
                    L("She was so hungry. Afterwards, she could not remember deciding."),
                    N("Eat, then. The sea has fed you. Remember that it did."),
                    L("The rest of the shoal scattered into the dark. The dugong stayed close, and said nothing at all."),
                };
            }
        }

        // ───────────────────────── Branch 2: The Moon-Eater (after the Visayas, full moon) ─────────────────────────

        private static List<DialogueLine> MoonEaterOpening() => new List<DialogueLine>
        {
            L("Past Padre Burgos the sea grew deep and very still. She came up under a moon so full it looked close enough to touch."),
            L("Across the bay a town slept. A few lights along a pier. A dog barking at nothing."),
            L("Then the water shivered, and a shadow began to creep across the edge of the moon, as if something had taken a bite."),
            N("The Bakunawa. You calmed it in its own dark, and it gave you a moon it swallowed long ago."),
            P("The Pearl of Luminescence."),
            N("Bathala hung seven moons in the sky, and it swallowed six. That pearl is one of them. This is the last."),
            P("But it was at peace when I left it."),
            N("With you. Not with them. That town still pours its filth into its sea and sleeps without dreaming. You've spent two seas cleaning up after them. So has it."),
            N("If it swallows the moon, the night goes black from here to Mindanao."),
            P("The moon's song calmed it once. The Radiant Conch can sing it again."),
            N("It can. Or you can wake the town. In the old days people came out with pots and gongs and made such a noise the serpent let the moon go. Or you can do nothing, and let it take what it thinks it's owed."),
            N("Whatever happens to that moon tonight, the shore will live under it for a long time. Choose like it matters. It does."),
            L("The dugong pushed its nose against her hand, and the shadow on the moon grew."),
            L("Three stones lay on the floor of the bay. One under the moon's reflection. One in the shallows below the pier. One in the dark, where neither light could reach."),
            N("I used to sit on a pier like that and watch the boats come in. Go on. I'll be here."),
        };

        private static List<DialogueLine> MoonEaterAfter(int circle)
        {
            switch (circle)
            {
                case BranchChoices.Sea: return new List<DialogueLine>
                {
                    L("She swam into the silver light and lifted the Radiant Conch to her lips."),
                    L("The moon's song came out thin and shaking. Far above, the shadow on the moon stopped growing."),
                    N("It knows that song. It knows you."),
                    L("Slowly, the shadow slid away. The moon was whole. The dugong drifted up into the silver light beside her."),
                };
                case BranchChoices.Shore: return new List<DialogueLine>
                {
                    L("She swam for the pier and blew the conch with all the breath she had."),
                    L("A window lit, then ten. Across the water came the din of pots and pans and an old gong, anything that would make a noise."),
                    L("The shadow shuddered on the moon's face, and let it go."),
                    N("So they still remember that much. Let's hope they remember the rest."),
                };
                default: return new List<DialogueLine>
                {
                    L("She swam into the dark and stayed there, and did nothing at all."),
                    L("The shadow closed over the moon. For a long moment there was no light anywhere on the water."),
                    L("When it slid free at last, the moon was thinner, as if something had been bitten from its edge."),
                    N("It's done."),
                    L("The dugong pressed close against her in the dark, and stayed."),
                };
            }
        }

        // ───────────────────────── Branch 3: Where the Sun First Rises (after Mindanao, dawn) ─────────────────────────

        private static List<DialogueLine> SunRiseOpening(bool secretAvailable)
        {
            var lines = new List<DialogueLine>
            {
                L("The tunnel from Yúmud's deep opened onto the edge of the Pacific, and for the first time in weeks the water was warm."),
                L("The sky went grey, then pink. On the beach at Dahican, baby <i>pawikan</i> dug themselves out of the sand and ran for the sea."),
                L("The tide came in, and went out. In, and out. Far behind her, Tambanokano slept in his hole, and the sea was breathing again."),
                N("Do you hear it? Nine guardians awake, nine promises kept. The breath has come home."),
                P("Then why do you sound so sad?"),
                N("Because Amansinaya is old, and a breath needs someone to carry it. She can't anymore. The sea needs a new one."),
                N("It means you, {player}."),
                P("Me? I'm a student. I was supposed to be counting coral for my thesis."),
                N("So was I, once."),
                L("{player} stared at her. The dugong went very still."),
                N("The kit you found on the reef was mine. Forty years ago the sea called me, the way it called you. I chose to stay, and it made me this."),
                N("Once you belong to the sea, you can't speak for the shore anymore. So the pact stayed broken, and I waited for someone like you."),
                P("Do you regret it?"),
                N("Some mornings. Not this one."),
                L("Three stones lay in the sand. One in the deep, where the old light rested. One under the road the sunrise laid across the water. One beside the Sirena."),
            };
            if (secretAvailable)
                lines.Add(L("And a fourth, so faint she nearly missed it, halfway between the Sirena and the shore."));
            lines.Add(N("This is the last choice, {player}, and it decides how your story ends. Choose where you belong. Every one of them is a kind of home."));
            return lines;
        }

        private static List<DialogueLine> SunRiseAfter(int circle)
        {
            switch (circle)
            {
                case BranchChoices.Guardian: return new List<DialogueLine>
                {
                    L("She swam down into the old light, and it closed around her like warm water."),
                    L("She felt the whole sea breathe in through her, from Bani to Mati, every reef and river mouth at once. Somewhere very old and very tired let go, and rested."),
                    N("Breathe for them, {player}. And listen for their thanks."),
                };
                case BranchChoices.Home: return new List<DialogueLine>
                {
                    L("She swam toward the sunrise, and the stone beneath her began to glow."),
                    N("Go home, {player}. Finish your thesis. And tell them what you saw down here. All of it."),
                    L("The light grew until she could not see the water anymore, only gold. The dugong's shape was the last thing she saw."),
                };
                case BranchChoices.Deep: return new List<DialogueLine>
                {
                    L("She swam to the stone beside the Sirena and stayed there."),
                    N("Are you sure? No, don't answer. I wasn't sure either."),
                    L("The Sirena took her hand. Above them the sun came up, and neither of them looked at it."),
                };
                default: return new List<DialogueLine>
                {
                    L("She swam to the faint stone, halfway between the Sirena and the shore."),
                    P("I don't want the breath. Give it back to the sea. Only let her go home too."),
                    N("{player}... you'd give back the sea's own breath? For me?"),
                    P("You're what I would have become. Somebody should bring you home."),
                    L("The sea was quiet for a long time. Then it breathed out, and the Sirena gasped like someone breaking the surface."),
                };
            }
        }
    }
}
