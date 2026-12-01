using System.Collections.Generic;
using Lalim.UI;

namespace Lalim.Mechanics.Quest
{
    /// <summary>
    /// Sirena's lines in the Realm of Maguayan, the drowned city of the Visayan lady of the sea who ferries
    /// the souls of the dead (Story/plot-outline.md), and at the arches outside it (TeleportScene).
    /// After the tutorial the Maguayan scene plays the arrival talk (the city and who still lives there), then
    /// the Sirena leads the diver into Maguayan's temple for the temple talk (the pact, why only someone from
    /// the shore can mend it, the nine guardians). How she then reaches the arches (TeleportScene: a short
    /// greeting, the deep roads, the dugong comes back) is still to be decided. Then her words after each
    /// region is restored.
    /// Lola's narration (L) runs between the lines. The Sirena was once human: hinted, never said.
    /// The setup utility copies these into SirenaGuide; {player} is replaced with the saved player name.
    /// </summary>
    public static class SirenaDialogueScripts
    {
        public const string Sirena = "Sirena";

        /// <summary>Line of <see cref="DugongIntro"/> on which the dugong appears.</summary>
        public const int DugongAppearsOnLine = 6;

        private static DialogueLine N(string text) => new DialogueLine { speakerName = Sirena, text = text };
        private static DialogueLine P(string text) => new DialogueLine { speakerName = "{player}", text = text, isPlayer = true };
        /// <summary>Lola's narration, in the cutscene's narration look. Third person ("she"), past tense.</summary>
        private static DialogueLine L(string text) => new DialogueLine { text = text, isNarration = true };

        /// <summary>
        /// The Maguayan scene, at the edge of the Realm where she arrives with the Sirena from the tutorial reef
        /// (no greeting: they've met): what this place is, who still lives here. Ends as the Sirena leads her
        /// down the avenue to the temple.
        /// </summary>
        public static List<DialogueLine> Arrival() => new List<DialogueLine>
        {
            L("The tunnel opened, and the water changed. It was cold and clean, and so quiet she could hear the Sirena's tail moving."),
            L("Far off through the blue there were lights. Windows, hundreds of them, most of them dark. A few still burned gold and green."),
            P("There's a city down here."),
            N("The Realm of Maguayan. The place where the lost are found."),
            N("Maguayan, the lady of the sea, ferried the souls of the drowned here across the dark water. The living only come if they are invited."),
            P("And I was invited?"),
            N("Amansinaya brought you here herself. That is an invitation nobody refuses."),
            L("She had the strangest feeling she had been here before, the way you know a place from a dream you've forgotten."),
            N("Once every window was lit. Sirena and Kataw lived here together, and the guardians of every sea came to its gates."),
            N("When the shore forgot its promises, the sea clouded and the guardians grew weak. One by one, the windows went dark."),
            L("Not all of them. Here and there a sirena drifted in a lit doorway, and a few stopped what they were doing to watch her."),
            P("There are still people here."),
            N("A few of us stayed. We keep the lights we can."),
            N("Come. The rest is better said inside the temple."),
            L("The Sirena turned toward the great dome at the end of the avenue, and {player} swam after her."),
        };

        /// <summary>
        /// The Maguayan scene, inside the temple once the diver has followed her there: what the temple is
        /// (Maguayan's, where the pact was first sworn), the pact and why only someone from the shore can mend
        /// it, and the quest (the nine guardians of the three seas). The Heart floating behind her is named: Laot
        /// (Tagalog: the deep open sea), the ocean's heart. The Sirena was once human: hinted, never said.
        /// </summary>
        public static List<DialogueLine> TempleTalk() => new List<DialogueLine>
        {
            L("Inside, the temple was so still that the water seemed to hold its breath. Light came down from the top of the dome in long, slow lines."),
            N("This was Maguayan's temple. The souls she ferried rested here before their last crossing."),
            L("Past the Sirena, over a pedestal ringed with crystals, something pale floated and turned: a great heart, glowing faintly, beating once in a long while."),
            P("What is that?"),
            N("Laot. The old fishers' word for the deep open sea. This is its heart. Once it lit the whole Realm."),
            N("Now it barely remembers how. Every promise the shore breaks, it beats a little slower."),
            N("The guardians of every sea came here too. This is where the shore and the sea first swore <i>Kasumpâ akó</i>."),
            P("\"I am your sworn friend.\" Amansinaya said that to me, in the storm."),
            N("Then she has already told you the heart of it."),
            P("Why does the sea need me? I'm one student with a sampling kit."),
            N("There was a pact between the shore and the sea. Take only what you need. Give back the first of what you are given. Ask before you take."),
            N("The shore broke it, so only someone from the shore can mend it. Not the gods. Not me."),
            P("Why not you?"),
            L("The Sirena didn't answer. She looked up at the dome for a while, the way people look at the window of a house they used to live in."),
            N("Each of the three seas has three guardians: Luzon, the Visayas, Mindanao. Nine in all, and every one of them is fading."),
            N("Find them. Help them. Keep your half of the promise, and each of them will give you theirs."),
            P("And when all nine promises are kept?"),
            N("Then the sea can breathe again, and so can everyone who lives in it."),
            P("Where do I even start?"),
            N("Luzon. Its guardians are the oldest, and the closest to the shore."),
            N("Rest here a moment. When you're ready, we'll go."),
        };

        /// <summary>The Maguayan scene, after the temple talk (Talk button).</summary>
        public static List<DialogueLine> TempleIdle() => new List<DialogueLine>
        {
            N("Take your time, {player}. Luzon's seas will wait a little longer."),
        };

        /// <summary>
        /// TeleportScene's first visit, just after the current sets them down outside the city. Then she leads
        /// the way to the arches.
        /// </summary>
        public static List<DialogueLine> Greeting() => new List<DialogueLine>
        {
            L("When the current let go of them, the city was gone. There was only dark sand, stones glowing a faint green, and something tall standing up out of the dark."),
            N("Stay close. It's just over there."),
        };

        /// <summary>First visit, at the arches: the deep roads and the nine guardians; the dugong comes back to stay.</summary>
        public static List<DialogueLine> DugongIntro() => new List<DialogueLine>
        {
            L("Past the last wall of the city stood three stone arches, taller than any boat she had ever sailed on. Four more had sunk into the sand long ago."),
            N("These are the deep roads: one for Luzon, one for the Visayas, one for Mindanao. The others have been sealed longer than I've been here."),
            N("Each island's seas have three guardians, nine in all. Help them, and each will give back their half of the promise."),
            P("And when all nine promises are kept?"),
            N("Then the sea can breathe again. Only Luzon's arch is awake. The others will sleep until their way is earned."),
            P("All of that… on my own?"),
            N("Not on your own. Dugong! Come, gentle one. You remember it, don't you?"),
            P("You came back!"),
            N("It will stay at your side now. When you're tired, it will carry you. When you're hurt, its seagrass will mend you."),
            P("Do you live here alone?"),
            N("Now, yes. There were others, once. And before that… before that I lived somewhere with a lot more sun."),
            L("She said it lightly, the way people mention the things that still hurt."),
            N("Go on. Swim through Luzon's arch, and the deep road will carry you there. I'll be waiting."),
        };

        /// <summary>Second visit, after Luzon: the Visayas arch has woken.</summary>
        public static List<DialogueLine> LuzonCleared() => new List<DialogueLine>
        {
            L("The Realm of Maguayan looked different when she came back. A few more of its windows were lit."),
            N("{player}, you're back! The waters of Luzon are singing again. I could hear them from here."),
            N("Amansinaya, Haik and Neguno send their thanks. Their seas can breathe."),
            P("It wasn't easy. But we did it, the dugong and me."),
            N("Look. The Visayas arch is waking. The fog is already lifting."),
            N("The seas between the islands are hurting too. The Kataw there have been waiting for someone like you. Some of them were my neighbours here, once."),
            N("Swim through when you're ready. I'll be here."),
        };

        /// <summary>Third visit, after the Visayas: the Mindanao arch has woken.</summary>
        public static List<DialogueLine> VisayasCleared() => new List<DialogueLine>
        {
            L("More windows were lit now. Somewhere in the city, something like singing drifted through the water."),
            N("Welcome back, {player}. The Visayas run clear again, and the Kataw are singing. Can you hear them?"),
            P("Tatay Jose told me his grandmothers lived here. In the Realm of Maguayan."),
            N("They did. I knew some of them."),
            L("The Sirena looked up at the dark windows for a long moment before she went on."),
            N("The last arch is awake. Mindanao. Its waters are the deepest and the darkest of all."),
            N("Keep your dugong close, and trust the light you've earned. I'll be here when you come back."),
        };

        /// <summary>Talking to her again once there's nothing new to say.</summary>
        public static List<DialogueLine> Idle() => new List<DialogueLine>
        {
            N("The deep roads are open to you, {player}. Swim through whichever arch is awake."),
        };
    }
}
