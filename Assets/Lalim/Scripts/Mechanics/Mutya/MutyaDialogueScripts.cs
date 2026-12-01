using System.Collections.Generic;
using Lalim.Mechanics.Branch;
using Lalim.UI;

namespace Lalim.Mechanics.Mutya
{
    /// <summary>
    /// Lines for the <i>mutya</i> (Story/plot-outline.md, "The mutya"):
    ///  - <see cref="Formed"/>: at the end of each branch scene, the choice hardens into a mutya in her hand.
    ///  - <see cref="Waiting"/>: the Sirena in the temple, when she is carrying one that isn't offered yet.
    ///  - <see cref="Offering"/>: laying it in its bowl; the Heart of the Sea answers.
    /// Lola's narration (L) is third person, past tense. Nothing names a leaning or says right or wrong.
    /// </summary>
    public static class MutyaDialogueScripts
    {
        public const string Sirena = "Sirena";

        private static DialogueLine L(string text) => new DialogueLine { text = text, isNarration = true };
        private static DialogueLine N(string text) => new DialogueLine { speakerName = Sirena, text = text };

        /// <summary>Appended to a branch scene's last lines, after her choice.</summary>
        public static List<DialogueLine> Formed(BranchId branch, int circle)
        {
            MutyaOfferings.Info m = MutyaOfferings.Of(branch, circle);
            var lines = new List<DialogueLine>
            {
                L($"When the water settled, something small and smooth lay in her palm: {m.looks}."),
            };
            switch (branch)
            {
                case BranchId.FirstCatch:
                    lines.Add(N("A <i>Mutya ng Dagat</i>. A jewel of the sea. They form in the deepest trenches, or inside the oldest <i>taklobo</i>."));
                    lines.Add(L("In the old stories, whatever passes between the shore and the sea leaves a <i>mutya</i> behind, the way a pearl grows around a grain of sand."));
                    lines.Add(N("The guardians of the water were meant to keep them. Keep this one close. It belongs in Maguayan's temple."));
                    break;
                case BranchId.MoonEater:
                    lines.Add(N("Another <i>mutya</i>. Take it to the temple. The second bowl has been empty a long time."));
                    break;
                default:
                    lines.Add(N("The last <i>mutya</i>. Bring it to the temple, {player}. The sea is waiting to read all three."));
                    break;
            }
            return lines;
        }

        /// <summary>The Sirena's Talk in the temple while a mutya is waiting to be offered.</summary>
        public static List<DialogueLine> Waiting(BranchId branch)
        {
            switch (branch)
            {
                case BranchId.FirstCatch: return new List<DialogueLine>
                {
                    N("You brought a <i>mutya</i> back with you. I can feel it from here."),
                    N("Once, the <i>Bantay Tubig</i> laid every <i>Mutya ng Dagat</i> they kept in this temple's bowls. Sirena, Kataw, Maguayan herself."),
                    N("Two old bowls stand outside the doors. Lay it in the one on your left as you face the doors. It has waited the longest."),
                };
                case BranchId.MoonEater: return new List<DialogueLine>
                {
                    N("Another <i>mutya</i>. The bowl on the right of the doors is still empty."),
                };
                default: return new List<DialogueLine>
                {
                    N("The last bowl stands just inside the doorway, under the dome."),
                    N("Lay your <i>mutya</i> there, and the sea will know everything you chose."),
                };
            }
        }

        /// <summary>Laying the mutya in its bowl. <paramref name="offeredBefore"/> is how many were offered before this one.</summary>
        public static List<DialogueLine> Offering(BranchId branch, int circle, int offeredBefore)
        {
            MutyaOfferings.Info m = MutyaOfferings.Of(branch, circle);
            var lines = new List<DialogueLine>
            {
                L($"{{player}} laid the {m.name} in the bowl. The water inside it caught its light and held it."),
            };
            bool quiet = m.strength < 0.99f;
            switch (offeredBefore)
            {
                case 0:
                    lines.Add(L(quiet
                        ? "Deep inside the temple Laot answered, faintly: one slow beat of light, like a heart turning over in its sleep."
                        : "Deep inside the temple Laot answered: a slow beat of light, like a heart remembering how."));
                    break;
                case 1:
                    lines.Add(L(quiet
                        ? "Laot beat again. A little brighter, though the light was thin."
                        : "Laot beat again, brighter, and the water around it shivered."));
                    break;
                default:
                    lines.Add(L("Laot, the heart of the sea, blazed up under the dome, and every bowl in the temple glowed with it."));
                    lines.Add(L("For a moment the whole Realm of Maguayan held still, the way the sea holds still before the tide turns."));
                    break;
            }
            return lines;
        }
    }
}
