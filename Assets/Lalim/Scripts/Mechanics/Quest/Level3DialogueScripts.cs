using System.Collections.Generic;
using Lalim.UI;

namespace Lalim.Mechanics.Quest
{
    /// <summary>
    /// Level 3 (Mindanao) lines, with Lola's narration (L). Story: Story/plot-outline.md ("Act III's shape")
    /// and "Lalim Level 3 Mindanao Zones, Spirits and Minigames.md" (reworked 2026-11-21).
    ///  - Zone 1, Laguindingan: Bulalakaw (Bukidnon) keeps the river from the Tubod, the spring where it is
    ///    born, to its mouth. Wary and clipped, "surface-child"; a guide once its spring is relit.
    ///    Games: Light the Tubod, River Mouth Run.
    ///  - Zone 2, Hinatuan: Tambanokano (Mandaya), the giant crab who makes the tides, roams the caves after
    ///    the Moon, lost; the player brings back the gongs that called him home, then rings them as he climbs for the
    ///    full Moon. Drowsy, ancient humour, "little crab". Games: Sunken Gongs, The Eclipse (2026-11-27). She first sees
    ///    him from the bowl's edge (TambanokanoArrival, 2026-12-01).
    ///  - Zone 3, City of Mati: Yúmud (Manobo) in the still, silted trench under Pujada Bay. Few words.
    ///    She wakes, white and winged, at the cleanse: the act's last beat. Games: Quiet Dive, Tidegate Steering.
    /// The editor tools write these onto each zone's statue router. {player} is the saved player name.
    /// </summary>
    public static class Level3DialogueScripts
    {
        public const string Bulalakaw = "Bulalakaw";

        public const string BarkReport = Level2DialogueScripts.BarkReport;
        public const string BarkRelicGift = RelicRewardStep.GiftBarkKey;
        /// <summary>Bulalakaw's conversation between Light the Tubod and River Mouth Run (02a2_Wake).</summary>
        public const string BarkTubodWake = "tubod_wake";

        private static DialogueLine N(string speaker, string text) => new DialogueLine { speakerName = speaker, text = text };
        private static DialogueLine P(string text) => new DialogueLine { speakerName = "{player}", text = text, isPlayer = true };
        /// <summary>Lola's narration, in the cutscene's narration look. Third person ("she"), past tense.</summary>
        private static DialogueLine L(string text) => new DialogueLine { text = text, isNarration = true };

        /// <summary>Line of each gift on which the reward rises into view (RelicRewardStep). 0-based:
        /// every Level 3 gift opens with a narration line, then the spirit's thanks, then the reward.</summary>
        public const int RewardLine = 2;

        // ───────────────────────── Bulalakaw (zone 1, Laguindingan) ─────────────────────────
        // Wary, clipped, threatening at first; it can take a swimmer's breath. "surface-child".

        /// <summary>01_Talk, at the Tubod: wary; the spring's stones are lost and its light is gone.</summary>
        public static List<DialogueLine> BulalakawQuest() => new List<DialogueLine>
        {
            L("Laguindingan's rivers came down from the mountains brown and heavy. She followed one up into the dark, toward wherever it began."),
            L("Something in the murk was watching her. She felt it before she saw it: a cold pull at her chest, as if her breath were being drawn out."),
            N(Bulalakaw, "Stop there, surface-child. One more stroke and the water decides whether you go home."),
            N(Bulalakaw, "I am Bulalakaw. The Talawahig and I keep these rivers, from the spring where they are born to the mouth where they meet the sea."),
            N(Bulalakaw, "I have pulled the breath from braver swimmers than you. Breath is easy to take, down here."),
            P("I didn't come to take anything. Manunubo and the Kataw sent me east."),
            N(Bulalakaw, "Manunubo's tide still clings to you, and the Kataw's sea glass hangs at your throat. So. You have friends below."),
            L("Behind the voice stood a ring of tall stones around a dry basin. Sunlight fell on them through holes in the cavern roof, and lit nothing."),
            N(Bulalakaw, "This is the Tubod. My rivers begin here. The first fishers carved their promise to the sea into these stones: <i>Kasumpâ akó</i>."),
            P("\"I am your sworn friend.\" Amansinaya told me about it."),
            N(Bulalakaw, "Then you know what it is worth. Mud came down from hills with no trees left on them. It tore the marks off my stones and buried them."),
            N(Bulalakaw, "And my spring went dark. Find the six marks. Set each one back on the stone that wears its shape."),
            N(Bulalakaw, "Some sank deep, and the mud still grips them. Those are too heavy for one small swimmer."),
            P("Then I won't lift them alone. With Tidebond, my dugong lends me its strength."),
            N(Bulalakaw, "Hm. Then let your dugong find them for you. Watch where it circles."),
            P("And the sunlight from the roof? If the stones caught it, they could pass it around the circle. Like mirrors."),
            N(Bulalakaw, "If you can make it go where it should. The light only answers a stone that wears its own mark."),
        };

        /// <summary>
        /// 02a2_Wake, as the quake starts after Light the Tubod (once the water has run clean): the crystal is lit, the Tubod woke too fast.
        /// Bulalakaw's thanks is its help: it will lead her down the river and pull her to it when she falls
        /// behind (the Pull, River Mouth Run's reward from game 1). Teaches game 2: ride the current, it won't
        /// wait, the vents hurt, the bubble takes one blow, the dams want a hard strike (Surge, mid-dash).
        /// </summary>
        public static List<DialogueLine> BulalakawWake() => new List<DialogueLine>
        {
            L("The crystal drank the light until it shone from the inside. Then the floor of the cavern shook."),
            N(Bulalakaw, "Too fast. It wakes too fast. The old rot under my riverbed is breaking open."),
            N(Bulalakaw, "You lit my spring, surface-child. So I will lead you down my river, through the vents."),
            N(Bulalakaw, "But I will not wait for you. When you fall behind, call me, and I will pull you to my side."),
            P("Pull me? Through all that?"),
            N(Bulalakaw, "Through the water, not the vents. Those you still dodge. They will tear the breath out of you."),
            N(Bulalakaw, "Your bubble takes one blow, then it breaks. And the junk dams at the end want a hard strike: hit them with everything you have."),
            N(Bulalakaw, "Manunubo's tide shows you my current. Get in it. Now."),
        };

        /// <summary>
        /// 05_Closing, at the mouth of Maze A when River Mouth Run ends, the quake still going: go in now, and
        /// how the maze works (the syokoys see ahead and hear fast swimming; a chase; a catch is a bite that costs HP,
        /// and it keeps chasing; weed, the dugong and the bubble hide her, only with the pearl out). No reward.
        /// </summary>
        public static List<DialogueLine> BulalakawClosing() => new List<DialogueLine>
        {
            L("The last dam burst, and the river poured on into the dark mouth of a tunnel. The ground was still shaking."),
            N(Bulalakaw, "The quake is running east through the stone. Go into the maze now, before it closes on you."),
            N(Bulalakaw, "Syokoys keep these tunnels. They see what is in front of them, and they hear what swims too fast."),
            N(Bulalakaw, "If one sees you, it will chase. Get out of its sight. If it catches you, it bites: swim, and don't let it bite twice."),
            N(Bulalakaw, "Hide in the weed, on your dugong's back, or inside your bubble. But put your pearl out first: they see its light wherever you hide."),
            P("And you?"),
            N(Bulalakaw, "My river is awake. That was my work. Go, surface-child."),
            P("It's pitch black in there. I'll light the Pearl of Luminescence, and put it out whenever I hide."),
        };

        public static List<DialogueLine> BulalakawIdle() => new List<DialogueLine>
        {
            N(Bulalakaw, "The Tubod is lit, and my river carries its mud where it should. Go on, surface-child."),
        };

        public static List<StatueDialogueRouter.NamedLines> BulalakawBarks() => new List<StatueDialogueRouter.NamedLines>
        {
            new StatueDialogueRouter.NamedLines { key = BarkTubodWake, lines = BulalakawWake() },
        };

        // ───────────────────────── Tambanokano (zone 2, Hinatuan) ─────────────────────────
        // Sleepy, huge, slow, with an old, dry humour. Child of the Sun and the Moon. Awake, lost, roaming. "little crab".

        public const string Tambanokano = "Tambanokano";

        // The bowl's edge (2026-12-01). Coming out of Maze A she reaches the rim of the bowl before she meets him: from up
        // there she watches him at rest, an aftershock rings a gong lying on the floor and he gets up and goes to look,
        // and she sees the scattered gongs and the empty chains on the Oracle. Then she swims down to ask him.

        /// <summary>The line on which the aftershock rings the gong and he gets up to look (0-based).</summary>
        public const int ArrivalQuakeLine = 5;
        /// <summary>The line on which he gives up looking and goes back to his rest.</summary>
        public const int ArrivalSettleLine = 11;

        /// <summary>
        /// At the bowl's edge, before the first talk (<c>HinatuanArrival</c>): Lola opens Hinatuan, then what she sees.
        /// Each line's shot is <see cref="ArrivalShot"/>.
        /// </summary>
        public static List<DialogueLine> TambanokanoArrival() => new List<DialogueLine>
        {
            L("Hinatuan's river was so blue it looked lit from below. She had read about it: fish nobody can catch, unless they ask the spirits first."),
            L("Past the maze, the cave floor ended at a rim. Below it the caves opened into a bowl as wide as a town, with a ring of broken columns at the bottom."),
            P("That's no reef. Somebody built those columns."),
            L("Something lay near them that she took for a hill, until the hill breathed. Coral crusted its shell. Its legs were folded under it like a sleeping dog's."),
            L("A crab the size of a church. One eye was half open, and lightning flickered in it, very softly."),
            L("Then the ground shivered, the last of the quake from Laguindingan, and somewhere out on the cave floor bronze rang out, low and long."),
            P("It heard that. Look at it turn… Something that big, and it answers a sound like a reef fish."),
            L("It got up and walked toward the sound, slow and careful, like a man going to a door he thinks someone knocked on."),
            P("There, on the floor. That's a gong. An old bronze <i>agung</i>, like the ones they play at fiestas back home."),
            L("Once she knew the shape, she saw it again further off: a green bronze rim among the whale bones, another half sunk in the silt."),
            P("And the columns have chains hanging from them. Six hooks, and nothing on any of them."),
            L("When the ringing died away, the crab stood looking at nothing for a while. Then it went back and lay down again, slowly, like an old man."),
            P("Gongs on the floor, empty hooks on the columns, and something huge that comes when one rings. Someone hung them there for a reason."),
            P("I'm going down to ask it."),
        };

        /// <summary>
        /// The arrival's shot on each line: "bowl" (over her shoulder, the rim falling away into the murk), "columns" (the
        /// Oracle's ring, from just outside it: the water is too murky to see it from the rim), "him" (at rest), "turn" (getting up
        /// and walking to the sound), "gong" (the one that rang, close), "chains" (looking up at the Oracle's empty hooks),
        /// "her" (at the rim, the bowl beyond).
        /// </summary>
        public static string ArrivalShot(int line)
        {
            switch (line)
            {
                case 0: return "bowl";
                case 1: case 2: return "columns";
                case 3: case 4: return "him";
                case 5: case 6: case 7: return "turn";
                case 8: case 9: return "gong";
                case 10: return "chains";
                case 11: return "him";
                case 12: case 13: return "her";
                default: return null;
            }
        }

        /// <summary>01_Talk, where he rests at the foot of the columns: lost, chasing the Moon; the gongs that called him home
        /// are lost, and she asks if she may bring them back (Sunken Gongs, 2026-11-27). Since 2026-12-01 she has seen him from
        /// the bowl's edge first (<see cref="TambanokanoArrival"/>), so the talk opens up close, and it ends on the lure.</summary>
        public static List<DialogueLine> TambanokanoQuest() => new List<DialogueLine>
        {
            L("Up close, his shell was a reef of its own, crusted and busy with tiny fish. The eye with the lightning in it rolled down to look at her."),
            N(Tambanokano, "Mmm… a little crab. Have you seen the Moon? I was following her. She was right here, on the water…"),
            P("That was her reflection. The Moon is up there, past the surface."),
            N(Tambanokano, "Ahh. Up there. She always is."),
            N(Tambanokano, "I am Tambanokano, child of the Sun and the Moon. When I walk, the tides walk with me. When I sleep in my hole, the sea breathes."),
            P("But you're not in your hole. And the water down here isn't moving at all."),
            N(Tambanokano, "No… I left it to follow her, and now I cannot stop. Every bright thing on the water looks like her."),
            N(Tambanokano, "Once, your people hung gongs around my hole. When I reached for her, they rang them, and I let go and went home."),
            N(Tambanokano, "The floods took the gongs into the caves, with the waste of the towns. Nothing calls me down any more."),
            P("I saw you get up when that gong rang. So those hooks on the columns were theirs. I'll find the gongs and hang them back, if you'll let me."),
            N(Tambanokano, "You ask? Mmm. They frightened me, little crab. But I am so tired of walking. There were six."),
            // Where they are and how to get them (2026-11-28: the how-to lives in the talk; the quest box only gives the goal).
            N(Tambanokano, "Two the whales are keeping, in their bones. Two went into the side caves, west and east."),
            N(Tambanokano, "And two the giant clams swallowed. They shut their shells over them and slept, and the silt covered them."),
            P("Then I'll wake the clams. A Surge dash beside one should blow its silt away."),
            N(Tambanokano, "Mmm. Then leave it be a moment. A clam opens when it is ready, not before."),
            N(Tambanokano, "Bring them to the Oracle and place them on its chains, where they hung before."),
            N(Tambanokano, "Carry them gently. When a gong sings, I cannot help turning to look. And I do not always look down."),
            P("So no rushing, no dashing, and no knocking it against rock."),
            // The lure (2026-12-01): ring a hung gong and he walks to the Oracle to look, out of her way.
            P("But if you come to any gong that rings… then one already back on its chain could call you to the Oracle. Away from me."),
            N(Tambanokano, "Mmm. Clever little crab. Ring one and I will come and look, every time. Only let it go quiet before you ring it again."),
        };

        /// <summary>03_Report: he settles into his hole, and the tide runs again (the turning of the tide).</summary>
        public static List<DialogueLine> TambanokanoReport() => new List<DialogueLine>
        {
            L("He lowered himself into the hole like an old man into a bath. The gongs hummed on their chains, and the water began, very slowly, to move."),
            N(Tambanokano, "Ahh. In… and out. That pull at your legs is the tide, carrying the poison away."),
            N(Tambanokano, "You rang them the way they used to. Mmm. I had forgotten they were calling me home."),
            L("Far above her, for the first time in a very long time, the sea breathed in."),
        };

        /// <summary>04_RelicGift: the Agung of the Eclipse. The gong rises on line <see cref="RewardLine"/>.</summary>
        public static List<DialogueLine> TambanokanoGift() => new List<DialogueLine>
        {
            L("He reached under his shell and drew out something round and dark, green with age."),
            N(Tambanokano, "Long ago your people beat their gongs when I reached for my mother the Moon, and the noise drove me back."),
            N(Tambanokano, "I carried this one off the night I first ran: the Agung of the Eclipse. Strike it, and hungry things flee the sound, as I once did."),
            P("You're giving me the thing that scared you?"),
            N(Tambanokano, "Who better to know what it is worth? There are hungry things in the tunnels to Mati."),
        };

        /// <summary>05_Closing: his tide ends in Yúmud's deep off Mati; the syokoys in Maze B.</summary>
        public static List<DialogueLine> TambanokanoClosing() => new List<DialogueLine>
        {
            N(Tambanokano, "My tide runs south now, all the way to the trench off Mati. That is where it ends, in Yúmud's deep."),
            N(Tambanokano, "She has sat in still water a long time, little crab. Still water goes bad, and so do tempers."),
            N(Tambanokano, "The tunnels on the way are full of syokoys. Strike the <i>agung</i> when they come close."),
            P("Will you be all right down here?"),
            N(Tambanokano, "I am home. I will sleep, and the sea will breathe. In, and out."),
        };

        /// <summary>From Sunken Gongs into The Eclipse (2026-11-27): the sixth gong is hung, the full Moon fills the skylight over
        /// the Oracle, and he climbs for her, the eclipse of his legend happening again. Ends on Branch 2's call-back
        /// (<see cref="EclipseCallback"/>) when that choice is known.</summary>
        public static List<DialogueLine> TambanokanoEclipse() => TambanokanoEclipse(Lalim.Mechanics.Branch.BranchChoices.Unchosen);

        /// <param name="moonEaterCircle">Her Branch 2 circle (<c>BranchChoices.Get(save, BranchId.MoonEater)</c>).</param>
        public static List<DialogueLine> TambanokanoEclipse(int moonEaterCircle)
        {
            var lines = new List<DialogueLine>
            {
                L("As the sixth gong settled on its chain, the light in the skylight changed. Up above, night had come, and the full Moon filled the gap in the cave roof."),
                L("Tambanokano's eye opened wide. Lightning ran through it, and he began to climb the moonlight."),
                N(Tambanokano, "There she is. Mother… I only want to hold her."),
                P("He's going to cover the skylight. From down here, that's an eclipse. The gongs!"),
                P("He only hears the gong in front of him. Ring that one, and keep clear of his claws when his eye flashes."),
            };
            DialogueLine? callback = EclipseCallback(moonEaterCircle);
            if (callback.HasValue) lines.Add(callback.Value);
            return lines;
        }

        /// <summary>
        /// Branch 2's call-back (the outline's rule: every branch choice gets one short call-back later). The Moon-Eater ended
        /// with gongs or without them, and this is the next moon-eater she meets, so Lola remembers what she did there.
        /// Null when the choice isn't known (a test run that skipped the Waterline).
        /// </summary>
        public static DialogueLine? EclipseCallback(int moonEaterCircle)
        {
            switch (moonEaterCircle)
            {
                case Lalim.Mechanics.Branch.BranchChoices.Shore:
                    return L("She had heard this once before, off a pier in Padre Burgos: a whole town banging pots and an old gong at the sky. Now the noise was hers to make.");
                case Lalim.Mechanics.Branch.BranchChoices.Sea:
                    return L("In Padre Burgos she had sung a moon free. This time she had six old gongs, and her two hands.");
                case Lalim.Mechanics.Branch.BranchChoices.Take:
                    return L("In Padre Burgos she had stayed in the dark and let the serpent take its bite. She thought of that thin moon now, and swam for the first gong.");
                default:
                    return null;
            }
        }

        public static List<DialogueLine> TambanokanoIdle() => new List<DialogueLine>
        {
            N(Tambanokano, "In, and out. In, and out. Go on, little crab. I am not going anywhere this time."),
        };

        public static List<StatueDialogueRouter.NamedLines> TambanokanoBarks() => new List<StatueDialogueRouter.NamedLines>
        {
            new StatueDialogueRouter.NamedLines { key = BarkReport, lines = TambanokanoReport() },
            new StatueDialogueRouter.NamedLines { key = BarkRelicGift, lines = TambanokanoGift() },
        };

        // ───────────────────────── Yúmud (zone 3, City of Mati) ─────────────────────────
        // Still, watchful, very few words. Starts dark and wingless; wakes white and winged at the cleanse.

        public const string Yumud = "Yúmud";

        /// <summary>01_Talk: dark and wingless in the still, silted trench; sets the first test (enter quietly).</summary>
        public static List<DialogueLine> YumudQuest() => new List<DialogueLine>
        {
            L("The trench under Pujada Bay went down and down, and the water in it did not move at all. Silt hung in it like smoke that had forgotten to rise."),
            L("Far above, she could hear the new tide arriving, and stopping at the trench's edge, as if something kept it out."),
            N(Yumud, "Stay where you are. Every stroke you take stirs my deep, and it is murky enough."),
            L("Something dark uncurled on the trench floor. No wings, no light. Only two pale eyes."),
            N(Yumud, "I am Yúmud. This still water is mine. Nothing from outside has ever come into it and left it cleaner."),
            P("Tambanokano sent me. His tide is running again. It's trying to get in."),
            N(Yumud, "The crab walks where he likes. He left, and my deep went still. I watch what comes back."),
            N(Yumud, "Look at the floor. That cracked brown crust is my deep's skin. Under it, a thousand years of silt is sleeping. Wake it, and I am blind again."),
            N(Yumud, "So, a test. Plant your survey stakes in the glowing sockets across my floor, and do it gently."),
            N(Yumud, "Swim slowly. Don't dash, and don't touch the crust. If the silt rises, be still until it settles."),
            N(Yumud, "The tide trickles in at the edges. Let it nudge you. Don't fight it."),
        };

        /// <summary>03_Report, after Tidegate Steering: the tide pours in; she softens, still dark and wingless.</summary>
        public static List<DialogueLine> YumudReport() => new List<DialogueLine>
        {
            L("The tide poured over the trench's edge and down into the deep, and the silt began, at last, to lift and drift away."),
            N(Yumud, "Moving water. I had forgotten the sound."),
            N(Yumud, "You set every stake and never once woke the floor. You didn't have to be that careful. Nobody would have seen."),
            N(Yumud, "I saw."),
            L("For a moment something seemed to unfold along Yúmud's back. Then it was gone again."),
        };

        /// <summary>
        /// Optional (the Mindanao keepsake, secret ending): Spirit Sense finds the echo of a name in her deep, and
        /// she gives it back. Not wired yet: needs the keepsake flag and pickup (see the continuity check).
        /// </summary>
        public static List<DialogueLine> YumudKeepsake() => new List<DialogueLine>
        {
            L("Under her spirit sight, something glimmered on the trench wall. It wasn't a thing. It was the shape a word leaves in very still water."),
            P("Yúmud, what is that? It looks like… someone's name."),
            N(Yumud, "Someone came here once, long ago. Still warm. Still breathing air. She said her name to the dark, and the dark kept it."),
            N(Yumud, "She had a tail by the time she left. She never came back for the name."),
            P("The Sirena."),
            N(Yumud, "Lucresia. That was the word. Give it back to her. It was never mine to keep."),
            L("{player} said it once under her breath, to remember it. The water around her went very still, as if it were listening."),
        };

        /// <summary>04_RelicGift: Yúmud's Stillness. It rises on line <see cref="RewardLine"/>.</summary>
        public static List<DialogueLine> YumudGift() => new List<DialogueLine>
        {
            L("Yúmud rose from the trench floor for the first time, slow as smoke."),
            N(Yumud, "You learned what my deep knows best: when you are still, nothing finds you."),
            N(Yumud, "Take my stillness. Call on it, and for a few breaths you are a stone, a shadow, the deep itself. Hunters will look straight through you."),
            P("Like hiding in plain sight."),
            N(Yumud, "Like belonging. Use it where the dark has eyes."),
        };

        /// <summary>05_Closing: the way out, and the breath that someone must carry (into Branch 3).</summary>
        public static List<DialogueLine> YumudClosing() => new List<DialogueLine>
        {
            N(Yumud, "The way out is the tunnel above my deep. It opens on the edge of the open sea, where the sun comes up first."),
            N(Yumud, "The waste drew hunters into it. Be still when they look your way."),
            N(Yumud, "The sea is breathing again. Someone will have to carry that breath. The one who always did is very tired."),
            N(Yumud, "And… thank you. My water remembers being clear."),
        };

        /// <summary>06_Cleanse: Yúmud wakes, white and winged. The act's last beat, leading into Branch 3's dawn.</summary>
        public static List<DialogueLine> YumudWaking() => new List<DialogueLine>
        {
            L("Then the last of the silt lifted, and Yúmud turned white, from the eyes outward, like dawn coming up through water."),
            L("Wings opened from her shoulders, wide and pale. She had not had wings for a very long time."),
            N(Yumud, "Look. I can see my own wings."),
            L("All over Mindanao the water was moving again: river, tide and deep. Somewhere to the east, the sky was getting light."),
        };

        public static List<DialogueLine> YumudIdle() => new List<DialogueLine>
        {
            N(Yumud, "My deep is clear to the bottom now. I can see my wings in it. Go on, {player}. Be still when it matters."),
        };

        public static List<StatueDialogueRouter.NamedLines> YumudBarks() => new List<StatueDialogueRouter.NamedLines>
        {
            new StatueDialogueRouter.NamedLines { key = BarkReport, lines = YumudReport() },
            new StatueDialogueRouter.NamedLines { key = BarkRelicGift, lines = YumudGift() },
        };

        // ───────────────────────── Zone 1 games (Bulalakaw) ─────────────────────────

        // Light the Tubod (to build)
        public const string CalloutTubodIntro = "Six marks, lost somewhere in my cavern. Use your spirit sight. They still remember the light.";
        public const string CalloutTubodWrongStone = "That is not its stone. Look at the shape it wears.";
        public const string CalloutTubodHeavy = "Too heavy for you alone. Call your dugong and let it pull.";   // unused: the dugong circles a heavy tile instead
        public const string CalloutTubodRestart = "You have put my stones where they do not belong. Begin again.";
        public const string CalloutTubodLightIntro = "All six home. Now turn them, a notch at a time, until the light runs the whole circle.";
        public const string CalloutTubodChainBroken = "A cloud. The light slipped. Turn it back.";
        /// <summary>The eruption: the spring wakes too fast, and River Mouth Run begins.</summary>
        public const string CalloutTubodWakes = "Too fast. The old rot is coming up with it. Into the current, surface-child. Stay with me.";

        public static string CalloutTubodSet(int left) => left == 1
            ? "It holds. One more mark."
            : $"It holds. {left} more marks.";

        // River Mouth Run (to build): Bulalakaw swims ahead in the current.
        public const string CalloutRiverIntro = "The tides are dead, but my rivers still run. Ride this one to the sea, and break what dams it.";
        public const string CalloutRiverGeyserLeft = "Left! It's waking!";
        public const string CalloutRiverGeyserRight = "Right! Move!";
        public const string CalloutRiverGeyserAhead = "Ahead! It's waking!";
        public const string CalloutRiverHit = "It threw you clear. Get back in the current.";
        public const string CalloutRiverDamAhead = "A dam ahead. Hit it hard as the river carries you past.";
        public const string CalloutRiverEddy = "Rest here. The water is calm for a breath.";
        public const string CalloutRiverRestart = "Too many times out of the water. Back to the eddy. Again.";

        public static string CalloutRiverDamBroken(int left) => left == 0
            ? "The last one. Listen to the river go."
            : left == 1 ? "It gives! One more." : $"It gives! {left} more.";

        // Retired with the Zone 1 rework (Outfall Tracker, Silt Wake); still used by their steps until the scene is rebuilt.
        public const string CalloutOutfallWrongBranch = "That is only cloudy water from the hills. Go back to the fork and follow the bitter one.";
        public const string CalloutOutfallRestart = "You are swimming in circles in my murk. Begin this trail again.";
        public const string CalloutOutfallBurst = "Not while it spits! Wait for the pipe to fall quiet, then plant.";

        public static string CalloutOutfallPlanted(int left) => left == 1
            ? "It drinks. One more source left; the trail goes on from here."
            : $"It drinks. {left} more sources left; the trail goes on from here.";

        public const string CalloutSiltIntro = "Now move what is already here. Drive the old silt into the hollows, and do not let it bury my coral.";
        public const string CalloutSiltSmothered = "You buried living coral! Move the silt, do not drown my reef with it.";
        public const string CalloutSiltRestart = "Enough. The silt has settled where it should not. Again, and gently this time.";

        public static string CalloutSiltSettled(int left) => left == 1
            ? "It settles. One cloud left."
            : $"It settles. {left} clouds left.";

        // ───────────────────────── The mazes (the diver's own thoughts) ─────────────────────────

        public const string CalloutMazeEnter = "So dark… Bulalakaw said the syokoys hunt what moves too fast and shines too bright.";
        public const string CalloutMazeEquipPearl = "The Pearl of Luminescence could light the way. I can equip it from my inventory.";
        public const string CalloutMazeSpotted = "It's seen me! Lose it in a crevice, or outswim it.";
        public const string CalloutMazeSpring = "Clean water… a spring, rising through the rock. The poison can't reach me here.";
        public const string CalloutMazeCaught = "It dragged me back… Slower this time, and keep the light low.";
        /// <summary>Maze B, once the Agung of the Eclipse is hers (to wire).</summary>
        public const string CalloutMazeAgung = "If they get close, I can strike the <i>agung</i>. Tambanokano said hungry things flee the sound.";

        // ───────────────────────── Zone 2 games (Tambanokano) ─────────────────────────

        // Spring Unblocker (retired 2026-11-27 for Sunken Gongs; still used by SpringUnblockerStep until Zone 2 is rebuilt)
        public const string CalloutSpringIntro = "Three springs, under fallen stone. Shove the loose rocks clear. The heavy ones, let your dugong tow away.";
        public const string CalloutSpringKeystone = "Mmm, not that one. It holds up the others. The stones above it first.";
        public const string CalloutSpringSheltered = "Careful. Something small lives under that stone. Go around it.";
        public const string CalloutSpringHeavy = "Too heavy to shove, but it is loose now. Call your dugong and tow it to the hollow.";
        public const string CalloutSpringSnagged = "It caught on the rock and slid back. Find a cleaner line.";
        public const string CalloutSpringTired = "Your dugong is tired, and the stone slid back. Let it rest a moment.";
        public const string CalloutSpringCurrent = "A river stone that remembers springs. Ride its lane while it lasts, little crab.";
        /// <summary>His footfall shook a block back onto a pile (Spring Unblocker, retired 2026-11-27; kept while its code runs).</summary>
        public const string CalloutSpringStomp = "Ah. Was that your rubble? I walked through it. Sorry, little crab.";
        /// <summary>The Pearl was unwrapped near him (to wire).</summary>
        public const string CalloutSpringPearl = "Is that the Moon? Where… where did she go?";

        public static string CalloutSpringVent(int left) => left == 0
            ? "All three… I can hear my hole filling."
            : left == 1 ? "Cold water! One spring left." : $"Cold water! {left} springs left.";

        // Sunken Gongs (to build, 2026-11-27)
        public const string CalloutGongIntro = "Six gongs, little crab. The floods left them in the old bones and the clams, and two went into the caves. They hang in the ring.";
        public const string CalloutGongFound = "Bronze… I can smell it from here. Gently now.";
        public const string CalloutGongRang = "Ah! That sound… where is it coming from?";
        public const string CalloutGongStomp = "Was that you under my foot? Sorry, little crab.";
        public const string CalloutGongClam = "The clam is holding it. Clear its shell, and let it open by itself.";

        public static string CalloutGongHung(int left) => left == 0
            ? "All six… the ring is whole again."
            : left == 1 ? "One more gong." : $"{left} gongs left.";

        // The Eclipse (to build, 2026-11-27)
        public const string CalloutEclipseStrike = "Ah! Too loud… too loud.";
        public const string CalloutEclipseBehind = "Mmm? Behind me? I am not looking there.";
        public const string CalloutEclipseClaw = "Out of my way, little crab. She is right THERE.";
        public const string CalloutEclipseNear = "So close… so close…";
        public const string CalloutEclipseDark = "She went dark. Where… where did she go?";
        public const string CalloutEclipseHome = "Down… down. My hole. My own cold hole. Ahh.";

        // Retired with the rework (Blink Run; its pieces go into The Eclipse); still used by BlinkRunStep until the scene is rebuilt.
        public const string CalloutBlinkIntro = "I wake… and when I open my eyes, the trench will light. Keep the Moon wrapped, little crab, or I will want it.";
        public const string CalloutBlinkShadow = "I SEE THE MOON. Hide!";
        public const string CalloutBlinkCaught = "Mmm… only a diver. Wrap the light, and try again from the last marker.";

        public static string CalloutBlinkMarker(int left) => left == 1
            ? "A marker sings. One more."
            : $"A marker sings. {left} more.";

        // ───────────────────────── Zone 3 games (Yúmud) ─────────────────────────

        // Quiet Dive
        public const string CalloutQuietIntro = "Gently, now. Slow strokes. Watch the silt.";
        public const string CalloutQuietRising = "Slower. The silt is waking.";
        public const string CalloutQuietCrust = "Off my crust! That is my deep's skin.";
        public const string CalloutQuietBillow = "Now you have done it. Be still… be still until it settles.";
        public const string CalloutQuietRestart = "My deep is a cloud. Let it settle, and begin again, more gently.";
        public const string CalloutQuietSettled = "There. It settles. Go on.";

        public static string CalloutQuietStake(int left) => left == 1
            ? "Good. One more stake."
            : $"Good. {left} more stakes.";

        // Tidegate Steering
        /// <summary>The game begins (to wire).</summary>
        public const string CalloutTideIntro = "The old gates keep the tide out. Turn them, and let it in.";
        public const string CalloutTideTurning = "The tide turns. Out of the streams.";
        public const string CalloutTideFizzles = "Your streams run into nothing. That gate wants to point another way.";
        public const string CalloutTideFlushed = "There. It comes in… cold, and moving.";
    }
}
