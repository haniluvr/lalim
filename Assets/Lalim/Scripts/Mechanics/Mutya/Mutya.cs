using Lalim.Core;
using Lalim.Mechanics.Branch;
using UnityEngine;

namespace Lalim.Mechanics.Mutya
{
    /// <summary>
    /// The <i>mutya</i> (Story/plot-outline.md, "The mutya"): a pearl or charm stone that, in Philippine
    /// belief, forms inside a living thing and keeps whoever carries it. The <i>Mutya ng Dagat</i>, the
    /// jewel of the sea, is a luminous pearl or sea-stone formed in the deepest trenches or inside an
    /// ancient giant clam (<i>taklobo</i>), kept by the water guardians (<i>Bantay Tubig</i>): the Sirena,
    /// the Kataw, Maguayan. In the Realm, whatever passes between the shore and the sea leaves one
    /// behind, the way a pearl grows around a grain of sand. Each branch choice hardens into a mutya in her hand; she lays it in one of the
    /// temple's three offering bowls, and the Heart of the Sea brightens. The three mutya are the sea's
    /// record of her choices: what the ending reads.
    ///
    /// Each bowl's mutya has its own colour (Luzon sea blue, the Visayas moon gold, Mindanao sunrise
    /// rose). What it is, and how it is described, depends on the circle she chose. Nothing on screen
    /// names the leaning; a mutya from a broken promise is only quieter (paler, dimmer) and brightens the
    /// heart less.
    /// Offerings live in the save as tutorial flags (<see cref="FlagPrefix"/> + branch index).
    /// </summary>
    public static class MutyaOfferings
    {
        public const string FlagPrefix = "mutya_offered_";

        public struct Info
        {
            public string name;     // short, for the lines ("white pearl")
            public string looks;    // how it looks, one clause
            public Color colour;    // its glow (bowl, heart)
            public float strength;  // how much it brightens the heart: kept 1, taken 0.35
        }

        public static string Flag(BranchId branch) => FlagPrefix + (int)branch;

        public static bool IsOffered(SaveData save, BranchId branch) =>
            save != null && save.tutorialFlags != null && save.tutorialFlags.Contains(Flag(branch));

        public static void MarkOffered(SaveData save, BranchId branch)
        {
            if (save == null) return;
            if (!save.tutorialFlags.Contains(Flag(branch))) save.tutorialFlags.Add(Flag(branch));
        }

        /// <summary>The first branch that has a choice but whose mutya hasn't been laid in its bowl yet.</summary>
        public static BranchId? Waiting(SaveData save)
        {
            if (save == null) return null;
            for (int i = 0; i < BranchChoices.Count; i++)
            {
                var branch = (BranchId)i;
                if (BranchChoices.IsChosen(save, branch) && !IsOffered(save, branch)) return branch;
            }
            return null;
        }

        public static int OfferedCount(SaveData save)
        {
            int n = 0;
            for (int i = 0; i < BranchChoices.Count; i++) if (IsOffered(save, (BranchId)i)) n++;
            return n;
        }

        /// <summary>Each bowl's colour: Luzon sea blue, the Visayas moon gold, Mindanao sunrise rose.</summary>
        public static Color BowlColour(BranchId branch)
        {
            switch (branch)
            {
                case BranchId.FirstCatch: return new Color(0.25f, 0.75f, 1f);
                case BranchId.MoonEater: return new Color(1f, 0.78f, 0.3f);
                default: return new Color(1f, 0.42f, 0.62f);
            }
        }

        /// <summary>
        /// The mutya the chosen circle of a branch leaves behind. Every one has its own colour (they float over
        /// the circles side by side, so no two may look alike); a taken one is paler and dimmer.
        /// </summary>
        public static Info Of(BranchId branch, int circle)
        {
            switch (branch)
            {
                case BranchId.FirstCatch:
                    if (circle == BranchChoices.Sea) return Make("blue pearl", "a pearl as blue as deep water, cool against her skin", new Color(0.2f, 0.55f, 1f), true);
                    if (circle == BranchChoices.Shore) return Make("gold-hearted pearl", "an amber pearl with a warm light at its heart, like a searchlight seen from below", new Color(1f, 0.72f, 0.25f), true);
                    return Make("clouded pearl", "a sea-green pearl gone cloudy, still warm like the sand", new Color(0.3f, 0.85f, 0.55f), false);
                case BranchId.MoonEater:
                    if (circle == BranchChoices.Sea) return Make("moonstone", "a silver moonstone that hummed faintly against her skin", new Color(0.78f, 0.84f, 1f), true);
                    if (circle == BranchChoices.Shore) return Make("gong stone", "a bronze stone that rang, very softly, like a far-off gong", new Color(1f, 0.5f, 0.18f), true);
                    return Make("stained pearl", "a red pearl with a dark stain across it, like a moon half eaten", new Color(0.95f, 0.22f, 0.3f), false);
                default:
                    if (circle == BranchChoices.Guardian) return Make("tide pearl", "a turquoise pearl with a slow tide moving inside it", new Color(0.15f, 0.95f, 0.85f), true);
                    if (circle == BranchChoices.Home) return Make("dawn pearl", "a rose-gold pearl, the colour of sunrise on Dahican beach", new Color(1f, 0.55f, 0.6f), true);
                    if (circle == BranchChoices.Secret) return Make("clear pearl", "a pearl as clear as morning water, with a tiny <i>banca</i> caught inside", new Color(0.9f, 0.97f, 1f), true);
                    return Make("dusk pearl", "a violet pearl that darkened at its heart", new Color(0.6f, 0.35f, 1f), true);
            }
        }

        public static Info Of(SaveData save, BranchId branch) => Of(branch, BranchChoices.Get(save, branch));

        /// <summary>The heart's brightness: the sum of the offered mutya's strengths (0 to 3).</summary>
        public static float HeartLevel(SaveData save, out Color colour)
        {
            float level = 0f;
            Color sum = Color.black;
            for (int i = 0; i < BranchChoices.Count; i++)
            {
                var branch = (BranchId)i;
                if (!IsOffered(save, branch)) continue;
                Info m = Of(save, branch);
                level += m.strength;
                sum += m.colour * m.strength;
            }
            colour = level > 0f ? sum / level : new Color(0.55f, 0.85f, 1f);
            return level;
        }

        /// <summary>A quiet mutya (a broken promise) keeps its colour, paler and dimmer.</summary>
        private static Info Make(string name, string looks, Color c, bool kept)
        {
            if (!kept) c = Color.Lerp(c, new Color(0.45f, 0.45f, 0.48f), 0.45f);
            return new Info { name = name, looks = looks, colour = c, strength = kept ? 1f : 0.35f };
        }
    }
}
