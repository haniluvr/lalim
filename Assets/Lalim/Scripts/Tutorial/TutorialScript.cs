using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Lalim.Abilities;
using Lalim.Core;
using Lalim.Mechanics;
using Lalim.UI;
using static Lalim.Tutorial.TutorialBeat;

namespace Lalim.Tutorial
{
    /// <summary>
    /// The tutorial's beats in order (TUTORIAL_IMPLEMENTATION_PLAN §2.2 and §4) and its lines.
    /// Story lines (Waking, Meeting, KitGift, Farewell, FollowMe) follow Story/plot-outline.md, with
    /// Lola's narration (L) between them; the coach lines teach the controls. {player} is the saved player name.
    ///
    /// Each lesson unlocks what it teaches (TutorialGate), reveals its HUD part, and ends on the
    /// player doing it — by touch or keyboard — with anything it needs (charge, cooldown, swim bar)
    /// set right before, so nothing can stall.
    /// </summary>
    public static class TutorialScript
    {
        public const string Sirena = "Sirena";

        // Skill names on the act toasts (plan §3.4). "Seagrass Mend" is a placeholder in the code too.
        public const string SurgeAndRiptide = "Surge and Riptide";
        public const string SpiritSenseName = "Spirit Sense";
        public const string TidebondName = "Tidebond";
        // Tidebond and Seagrass Mend are both the dugong's: one act toast for the pair as Tidebond starts,
        // then each gets its own SKILL UNLOCKED.
        public const string DugongName = "Dugong";
        public const string SeagrassMendName = "Seagrass Mend";
        public const string BubbleBarrierName = "Bubble Barrier";

        public static List<TutorialBeat> Beats() => new List<TutorialBeat>
        {
            // ── Opening (§2.2) ──
            Checkpoint("cp_tut_0"),
            Run("Opening", d => d.Opening()),
            Talk("Waking", Waking, withSirena: false),   // she hasn't come yet (the next beat): solo shots, the Sirena behind the camera
            // The player can't act yet, so no drain while she swims over.
            Run("The Sirena arrives", d => d.WithoutDrain("arrival", d.Sirena != null ? d.Sirena.Approach() : null)),
            Talk("Meeting the Sirena", Meeting),
            Checkpoint("cp_tut_1"),

            // ── Lessons (§4). Restores: what a resume past the lesson needs (§2.7). ──
            Run("1 HP", HealthLesson).Restores(d => Reveal(HudPart.Health)),
            Run("2 Movement", MovementLesson).Restores(d =>
            {
                TutorialGate.UnlockMovement();
                Reveal(HudPart.Joystick);
                if (d.Sirena != null) d.Sirena.Following = true;
            }),
            Checkpoint("cp_tut_2"),
            Run("3 Surge", SurgeLesson).Restores(d => { TutorialGate.Unlock(AbilityId.Surge); Reveal(HudPart.Surge); }),
            Run("4 Riptide", RiptideLesson).Restores(d => { TutorialGate.Unlock(AbilityId.Riptide); Reveal(HudPart.SwimBar); }),
            Checkpoint("cp_tut_3"),
            // Spirit Sense leads to the Sirena's lost kit; the inventory lesson picks it up.
            Run("5 Spirit Sense", SpiritSenseLesson).Restores(d => { TutorialGate.Unlock(AbilityId.SpiritSense); Reveal(HudPart.Shells, HudPart.SpiritSense); }),
            Run("6 Inventory", InventoryLesson).Restores(d =>
            {
                TutorialDirector.GrantKit();   // picked up before this checkpoint
                TutorialGate.UnlockInventory();
                Reveal(HudPart.Inventory);
            }),
            Checkpoint("cp_tut_4"),
            Run("7 Tidebond", TidebondLesson).Restores(d => { TutorialGate.Unlock(AbilityId.Tidebond); Reveal(HudPart.Tidebond); }),
            Checkpoint("cp_tut_5"),
            Run("8 Seagrass Mend", SeagrassMendLesson).Restores(d => { TutorialGate.Unlock(AbilityId.SeagrassMend); Reveal(HudPart.SeagrassMend); }),
            Checkpoint("cp_tut_6"),
            Run("9 Bubble Barrier", BubbleBarrierLesson).Restores(d => { TutorialGate.Unlock(AbilityId.BubbleBarrier); Reveal(HudPart.BubbleBarrier); }),

            // ── Ending (§2.6) ──
            Run("10 End", Ending),
        };

        /// <summary>
        /// Each tutorial checkpoint and the beat a resume there starts at (the one after it in
        /// <see cref="Beats"/>) — the scene builder writes these into the Checkpoints' section ids.
        /// </summary>
        public static List<KeyValuePair<string, string>> CheckpointSections()
        {
            var list = new List<KeyValuePair<string, string>>();
            List<TutorialBeat> beats = Beats();
            for (int i = 0; i < beats.Count - 1; i++)
                if (beats[i].CheckpointId != null) list.Add(new KeyValuePair<string, string>(beats[i].CheckpointId, beats[i + 1].Name));
            return list;
        }

        // ─────────────────────────────────────────────
        // 1 · HP
        // ─────────────────────────────────────────────

        private static IEnumerator HealthLesson(TutorialDirector d)
        {
            Reveal(HudPart.Health);
            SirenaCoachUI.Say(
                "This is your life. The water here is sick, and it wears you down slowly.",
                "Stay close to me, and I'll show you how to move.");
            // Read with a tap on her box (or E): the bar itself isn't a button.
            yield return d.WithoutDrain("spotlight", SpotlightUntil(HudPart.Health, "Your life", UntilCoachLastLine()));
        }

        // ─────────────────────────────────────────────
        // 2 · Movement
        // ─────────────────────────────────────────────

        private const float StartSwimmingAfter = 0.6f;   // metres moved = "they've got it"
        private const float LeadDistance = 12f;          // how far ahead she waits
        private const float ReachedHer = 4.5f;           // flat distance: swimming past slightly above or below counts

        private static IEnumerator MovementLesson(TutorialDirector d)
        {
            TutorialGate.UnlockMovement();
            Reveal(HudPart.Joystick);
            Transform player = PlayerController.Instance.transform;
            Vector3 start = player.position;

            SirenaCoachUI.Say("Drag here to swim.");
            yield return d.WithoutDrain("spotlight", SpotlightUntil(HudPart.Joystick, "Drag to swim",
                Until(() => Moved(player, start) > StartSwimmingAfter, "Drag here to swim.")));

            // She leads the way; the lesson ends when the player reaches her.
            TutorialSirena sirena = d.Sirena;
            Vector3 lead = LeadPoint(player, sirena);
            if (sirena != null) sirena.SwimTo(lead);
            SirenaCoachUI.Say("That's it. Now follow me!");
            yield return Until(() => sirena == null || (sirena.Arrived && Moved(player, sirena.transform.position) <= ReachedHer),
                               "This way. Swim to me!");
            if (sirena != null) sirena.Following = true;
            yield return Nice();
            SirenaCoachUI.Say("Swim around a little. I'll stay close.");
            yield return FreeSwim(d, 20f, 30f);
        }

        private static float Moved(Transform player, Vector3 from) =>
            Vector3.ProjectOnPlane(player.position - from, Vector3.up).magnitude;

        /// <summary>Further along the way she came from the player, above the seabed, in open water they can reach.</summary>
        private static Vector3 LeadPoint(Transform player, TutorialSirena sirena)
        {
            Vector3 dir = sirena != null ? sirena.transform.position - player.position : player.forward;
            return TutorialDirector.OpenPointAhead(player.position, dir, LeadDistance, 2.7f);
        }

        // ─────────────────────────────────────────────
        // 3 · Surge
        // ─────────────────────────────────────────────

        private static IEnumerator SurgeLesson(TutorialDirector d)
        {
            SkillToast(SurgeAndRiptide);
            TutorialGate.Unlock(AbilityId.Surge);
            Reveal(HudPart.Surge);
            int before = d.Uses(AbilityId.Surge);

            SirenaCoachUI.Say("Tap for a quick burst of speed.");
            yield return d.WithoutDrain("spotlight", SpotlightUntil(HudPart.Surge, "Tap to use Surge",
                Until(() => d.Uses(AbilityId.Surge) > before, "Tap the lit button.")));

            // A full combo: the third surge in a row starts Surge's cooldown.
            AbilityBase surge = Ability(AbilityId.Surge);
            SirenaCoachUI.Say("Again, three times in a row!");
            yield return Until(() => surge == null || surge.State == AbilityState.Cooldown, "Three quick taps in a row!");
            yield return Nice("Like a fish!");
        }

        // ─────────────────────────────────────────────
        // 4 · Riptide and the stamina bar (SwimStaminaPool)
        // ─────────────────────────────────────────────

        private static IEnumerator RiptideLesson(TutorialDirector d)
        {
            // The combo's cooldown is shared with Riptide; don't make them wait it out.
            AbilityController.Instance.ResetAllCooldowns();
            TutorialGate.Unlock(AbilityId.Riptide);
            Reveal(HudPart.SwimBar);
            AbilityBase riptide = Ability(AbilityId.Riptide);
            SwimStaminaPool swim = Swim();
            if (swim != null && swim.FullSegments < 1) swim.Refill();

            // 4a · ride
            SirenaCoachUI.Say(
                "See the thin line under your life? That's your stamina bar.",
                "Hold the button to ride a Riptide. It drinks from that line.");
            yield return d.WithoutDrain("spotlight", SpotlightUntil(HudPart.Surge, "Hold Surge for Riptide",
                Until(() => riptide == null || riptide.IsActive, "Hold the lit button down."), HudPart.SwimBar));

            // 4b · let go (no dim: they're steering)
            SirenaCoachUI.Say("Hold it again to let go.");
            yield return UndimmedUntil(HudPart.Surge, "Hold again to stop",
                Until(() => riptide == null || !riptide.IsActive, "Hold the button again to stop."));

            // 4c · charge the bar back up
            AbilityController.Instance.ResetAllCooldowns();
            if (swim != null) swim.SetCurrent(4f);   // room to see a whole piece fill
            SirenaCoachUI.Say(
                "Surges fill your stamina bar back up.",
                "One surge fills a third of a piece, two in a row fill half.",
                "Three in a row fill a whole piece. Try it!");
            yield return UndimmedUntil(HudPart.SwimBar, null,
                Until(() => swim == null || swim.FullSegments >= 5, "Three surges in a row fill a whole piece."));

            yield return Nice();
            SirenaCoachUI.Say("Now try them out. Surge, and Riptide when your stamina bar is full.");
            yield return FreeSwim(d, 25f, 30f);
            yield return SkillUnlocked(SurgeAndRiptide);
        }

        // ─────────────────────────────────────────────
        // 5 · Spirit Sense and the stamina orbs (the shells): it leads to the Sirena's lost kit
        // ─────────────────────────────────────────────

        private const float KitNearest = 22f, KitFarthest = 35f;   // metres from the player: a real search
        private const float FoundIt = 3f;

        private static IEnumerator SpiritSenseLesson(TutorialDirector d)
        {
            Transform player = PlayerController.Instance.transform;
            HiddenObject hidden = d.SpiritTarget;
            if (hidden != null)
            {
                // The kit, somewhere far off on the reef (a new spot each time), where they can swim to it.
                hidden.transform.position = TutorialDirector.RandomOpenPoint(player.position, KitNearest, KitFarthest, 0.3f);
                if (d.Kit != null) d.Kit.ResetForLesson();
                hidden.Hide();
            }
            if (PlayerStamina.Instance != null && !PlayerStamina.Instance.HasFullOrbs(1)) PlayerStamina.Instance.RefillToFull();

            SkillToast(SpiritSenseName);
            TutorialGate.Unlock(AbilityId.SpiritSense);
            Reveal(HudPart.Shells, HudPart.SpiritSense);
            AbilityBase sense = Ability(AbilityId.SpiritSense);
            if (SpiritSense.Instance != null && hidden != null) SpiritSense.Instance.SetObjective(hidden.transform);

            SirenaCoachUI.Say(
                "The shells are your stamina orbs.",
                "Spirit Sense shows you what's hidden. It costs one stamina orb.",
                "Stamina orbs refill on their own.",
                "I lost something on this reef long ago, before you were born. Use Spirit Sense to find it!");
            yield return d.WithoutDrain("spotlight", SpotlightUntil(HudPart.SpiritSense, "Tap to use Spirit Sense",
                Until(() => sense == null || sense.IsActive, "Tap the lit button."), HudPart.Shells));

            SirenaCoachUI.Say("Follow the light.");
            yield return Until(() => hidden == null || Vector3.Distance(player.position, hidden.transform.position) <= FoundIt,
                               "It's still there. Use Spirit Sense again and follow the light.");

            if (SpiritSense.Instance != null) SpiritSense.Instance.ClearObjective();
            yield return Nice("You found it!");
            yield return SkillUnlocked(SpiritSenseName);
        }

        // ─────────────────────────────────────────────
        // 7 · Tidebond (the dugong comes and stays for the next lesson)
        // ─────────────────────────────────────────────

        private const float RideSeconds = 20f;   // after this long riding, she reminds them how to let go

        private static IEnumerator TidebondLesson(TutorialDirector d)
        {
            d.SpawnDugong();
            if (PlayerStamina.Instance != null) PlayerStamina.Instance.RefillToFull();   // it costs two stamina orbs
            AbilityController.Instance.ResetAllCooldowns();

            SkillToast(DugongName);
            TutorialGate.Unlock(AbilityId.Tidebond);
            Reveal(HudPart.Tidebond);
            AbilityBase tidebond = Ability(AbilityId.Tidebond);

            SirenaCoachUI.Say(
                "This is my friend, the dugong. Call it, and it will carry you.",
                "It costs two stamina orbs. Try it!");
            yield return d.WithoutDrain("spotlight", SpotlightUntil(HudPart.Tidebond, "Tap to use Tidebond",
                Until(() => tidebond == null || tidebond.IsActive, "Tap the lit button."), HudPart.Shells));

            // Ride it around until they let go themselves (or it tires); a reminder if they ride on and on.
            SirenaCoachUI.Say("Hold on! It's much faster than swimming. Ride it around.");
            d.FreeSwimming = true;
            float riding = 0f;
            while (tidebond != null && tidebond.IsActive)
            {
                riding += PauseClock.DeltaTime;
                if (riding >= RideSeconds && riding - PauseClock.DeltaTime < RideSeconds)
                    SirenaCoachUI.Say("Tap the dugong button again when you want to let go.");
                yield return null;
            }
            d.FreeSwimming = false;

            // The dugong stays: the next lesson is its seagrass.
            yield return Nice();
            yield return SkillUnlocked(TidebondName);
        }

        // ─────────────────────────────────────────────
        // 8 · Seagrass Mend
        // ─────────────────────────────────────────────

        private const float HurtAt = 0.7f;   // share of max HP, if the drain hasn't brought them below full

        private static IEnumerator SeagrassMendLesson(TutorialDirector d)
        {
            // Its seagrass: the dugong is still here from Tidebond (or comes back on a resume here).
            DugongCompanion dugong = DugongCompanion.Instance != null ? DugongCompanion.Instance : d.SpawnDugong();
            AbilityBase mend = Ability(AbilityId.SeagrassMend);
            if (mend != null) mend.RestoreFromSave(0f, 1f);   // fully charged: the support card is ready
            PlayerHealth health = PlayerHealth.Instance;
            if (health != null && health.IsAtFullHealth()) health.RestoreCurrent(health.Max * HurtAt);   // it can't heal a full bar

            // No act toast here: the "Dugong" one at Tidebond covers both of its skills.
            TutorialGate.Unlock(AbilityId.SeagrassMend);
            Reveal(HudPart.SeagrassMend);
            int before = d.Uses(AbilityId.SeagrassMend);

            SirenaCoachUI.Say(
                "The dugong looks after you, too. When you're hurt, its seagrass can heal you.",
                "When the support card is ready, tap it.");
            yield return d.WithoutDrain("spotlight", SpotlightUntil(HudPart.SeagrassMend, "Tap to use Seagrass Mend",
                Until(() => d.Uses(AbilityId.SeagrassMend) > before, "Tap the support card.")));

            yield return Nice("Feel that? Better.");
            yield return SkillUnlocked(SeagrassMendName);

            // Only now does the dugong go (TeleportScene brings it back for good).
            SirenaCoachUI.Say("The dugong has to go now. It'll be back when you need it.");
            yield return TutorialDugongExit.SwimAway(DugongCompanion.Instance != null ? DugongCompanion.Instance : dugong);
        }

        // ─────────────────────────────────────────────
        // 9 · Bubble Barrier
        // ─────────────────────────────────────────────


        private static IEnumerator BubbleBarrierLesson(TutorialDirector d)
        {
            AbilityBase barrier = Ability(AbilityId.BubbleBarrier);
            if (barrier != null) barrier.RestoreFromSave(0f, 1f);   // full: ready to use

            SkillToast(BubbleBarrierName);
            TutorialGate.Unlock(AbilityId.BubbleBarrier);
            Reveal(HudPart.BubbleBarrier);

            SirenaCoachUI.Say(
                "This fills up as you swim and use your skills.",
                "When it's full, a bubble keeps the sick water off you. Try it!");
            yield return d.WithoutDrain("spotlight", SpotlightUntil(HudPart.BubbleBarrier, "Tap to use Bubble Barrier",
                Until(() => barrier == null || barrier.IsActive, "Tap the lit button.")));

            // No dim: let them see the green haze ease off inside the bubble, and swim with it until it pops.
            SirenaCoachUI.Say("Inside it, the water can't hurt you. Swim around until it pops!");
            yield return FreeSwim(d, 0f, 0f, () => barrier == null || !barrier.IsActive);
            yield return SkillUnlocked(BubbleBarrierName);
        }

        // ─────────────────────────────────────────────
        // 6 · Inventory (the kit Spirit Sense found: pick it up, then open the bag)
        // ─────────────────────────────────────────────

        private static IEnumerator InventoryLesson(TutorialDirector d)
        {
            // 6a · pick up the kit Spirit Sense found: the interact prompt floats over it.
            TutorialKitPickup kit = d.Kit;
            HiddenObject hidden = d.SpiritTarget;
            if (hidden != null && !hidden.IsRevealed) hidden.Reveal();   // in case the sense wore off on the way
            if (kit != null && !kit.PickedUp)
            {
                kit.Offering = true;
                SirenaCoachUI.Say(
                    "That's my water sampling kit!",
                    "Tap the button over it to pick it up.");
                yield return Until(() => kit.PickedUp, "Swim up to the kit and tap Pickup.");
            }
            if (TutorialDirector.GrantKit())
                ActToastUI.Post("RELIC", Lalim.Mechanics.Quest.CleanseZoneStep.ReceivedLine(new[] { TutorialDirector.KitName }), ToastKind.Reward);
            yield return Talk("The Sirena's gift", KitGift).Play(d);

            // 6b · the bag
            TutorialGate.UnlockInventory();
            Reveal(HudPart.Inventory);
            // Said before it opens: her box steps aside while the inventory window is up.
            SirenaCoachUI.Say(
                "Your relics are kept here.",
                "Open it, tap a card to read it, then close it with the ×.");
            yield return d.WithoutDrain("spotlight", SpotlightUntil(HudPart.Inventory, "Tap to open Inventory",
                Until(InventoryOpen, "Tap the lit button.")));
            yield return Until(() => !InventoryOpen());

            yield return Nice("Keep it safe.");
        }

        private static bool InventoryOpen() => InventoryModalUI.Instance != null && InventoryModalUI.Instance.IsOpen;

        // ─────────────────────────────────────────────
        // 10 · Ending: the water clears, they leave together (§2.6)
        // ─────────────────────────────────────────────

        private const float WaterClearsSeconds = 3f;   // the look keeps clearing through the talk

        private static IEnumerator Ending(TutorialDirector d)
        {
            d.ClearWater();
            yield return PauseClock.Wait(WaterClearsSeconds);
            // The regular dialogue box from here on: the lessons are over.
            yield return Talk("Farewell", Farewell).Play(d);
            yield return d.LeaveThroughCave(FollowMe);
        }

        // ─────────────────────────────────────────────
        // Pieces
        // ─────────────────────────────────────────────

        /// <summary>
        /// Time to try it out before the next step: free swimming until the player has swum
        /// <paramref name="metres"/> (or <paramref name="maxSeconds"/> have passed, so standing still
        /// never stalls it), and, if given, until <paramref name="until"/> holds too.
        /// </summary>
        private static IEnumerator FreeSwim(TutorialDirector d, float metres, float maxSeconds, System.Func<bool> until = null)
        {
            d.FreeSwimming = true;
            try
            {
                Transform player = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
                Vector3 last = player != null ? player.position : Vector3.zero;
                float swum = 0f, t = 0f;
                while (((swum < metres && t < maxSeconds) || (until != null && !until())) && player != null)
                {
                    swum += Vector3.Distance(player.position, last);
                    last = player.position;
                    t += PauseClock.DeltaTime;
                    yield return null;
                }
            }
            finally { d.FreeSwimming = false; }
        }

        private static void Reveal(params HudPart[] parts)
        {
            HUDController hud = HUDController.Instance;
            if (hud != null) foreach (HudPart p in parts) hud.SetPartVisible(p, true);
        }

        /// <summary>Dim + lit part + label until <paramref name="wait"/> finishes.</summary>
        private static IEnumerator SpotlightUntil(HudPart target, string label, IEnumerator wait, params HudPart[] alsoLight)
        {
            TutorialSpotlightUI.Show(target, label, alsoLight);
            try { yield return wait; }
            finally { TutorialSpotlightUI.Hide(); }
        }

        /// <summary>Glow + label without the dim (the player is busy playing) until <paramref name="wait"/> finishes.</summary>
        private static IEnumerator UndimmedUntil(HudPart target, string label, IEnumerator wait)
        {
            TutorialSpotlightUI.ShowUndimmed(target, label);
            try { yield return wait; }
            finally { TutorialSpotlightUI.Hide(); }
        }

        private static AbilityBase Ability(AbilityId id) => AbilityController.Instance != null ? AbilityController.Instance.Get(id) : null;

        private static SwimStaminaPool Swim() => (Ability(AbilityId.Surge) as SurgeAbility)?.Swim;

        // ─────────────────────────────────────────────
        // Lines
        // ─────────────────────────────────────────────

        private static DialogueLine N(string text) => new DialogueLine { speakerName = Sirena, text = text };
        private static DialogueLine P(string text) => new DialogueLine { speakerName = "{player}", text = text, isPlayer = true };
        /// <summary>Lola's narration, in the cutscene's narration look. Third person ("she"), past tense.</summary>
        private static DialogueLine L(string text) => new DialogueLine { text = text, isNarration = true };
        /// <summary>Amansinaya, not yet named: the voice from the storm (INTRO_19_01, INTRO_22_01).</summary>
        private static DialogueLine Voice(string text) => new DialogueLine { speakerName = "Unknown", text = text };

        /// <summary>Alone on the reef, before the Sirena comes. Opens with the intro's last line (INTRO_22_01).</summary>
        public static List<DialogueLine> Waking() => new List<DialogueLine>
        {
            L("Sand under her cheek. Light, very far above her."),
            L("For a long moment, {player} didn't know which way was up."),
            Voice("Rise, child of the shore. The sea has been waiting for you."),
            L("She sat up too fast. Her mouth opened to scream, and the sea poured in."),
            L("And she breathed it."),
            P("I'm breathing. How am I breathing?"),
            P("The rope snapped. I fell, and then something pulled me down…"),
            L("The water tasted wrong, bitter and grey, and it stung wherever it touched her."),
        };

        /// <summary>The Sirena has come: who she is, how the player breathes, who took her and why.</summary>
        public static List<DialogueLine> Meeting() => new List<DialogueLine>
        {
            L("Something moved at the edge of the grey. A long dark tail, a face that was almost a woman's, and two eyes glowing green."),
            N("Easy. You're safe now. Breathe."),
            P("You're a… a <i>sirena</i>. That's not possible."),
            N("You're breathing seawater, and that's the part you can't believe?"),
            N("I'm the Sirena. I keep the deep roads, the paths that join every sea of our islands."),
            P("There was a storm. I fell, and something pulled me under."),
            N("You fell, and the sea caught you before the dark could. While it holds you, its breath is yours."),
            P("Then the current… it felt like hands."),
            N("That was no current. That was Amansinaya, the breath of the sea. She took you herself."),
            P("Why me? How do you even know my name?"),
            N("The sea has been saying it all night. On the boat, an old man thanked the waves, and you said somebody should. The sea heard you."),
            L("She remembered Kapitan Ariston tapping the rail twice. <i>Salamat po.</i>"),
            P("What happened to this place? Everything is so grey."),
            N("The sea is sick. This water will hurt you if you stay in it too long, and you aren't ready for it yet."),
            P("Then what do I do?"),
            N("You learn to move the way the sea moves. Stay close, {player}. I'll teach you."),
        };

        /// <summary>Once the player has picked up the lost Water Sampling Kit: she gives it to them (plan §2.9).
        /// It was the Sirena's own, from when she was human (Story/plot-outline.md): hinted, never said.</summary>
        public static List<DialogueLine> KitGift() => new List<DialogueLine>
        {
            L("It was a real field kit. Old, the plastic gone yellow, the labels in handwriting faded to brown."),
            P("This is a water sampling kit. A real one. Where did you get it?"),
            N("Someone left it on this reef a long time ago."),
            L("The Sirena didn't look at it when she said that."),
            N("Keep it, {player}. It reads the water's hidden moods: how sour it is, how salty, how warm."),
            P("pH, salinity, temperature. I know how to use one of these."),
            N("I thought you might. The guardians' waters will need it. Let me show you where to keep it."),
        };

        /// <summary>The water has cleared; she will take the player to the Realm of Maguayan.</summary>
        public static List<DialogueLine> Farewell() => new List<DialogueLine>
        {
            L("The grey drained out of the water like ink from a cloth. Colour came back to the reef, one coral at a time."),
            P("It's clear. It doesn't sting anymore."),
            N("You did that, {player}. You learned to move with the sea, and this little reef can breathe again."),
            P("So what happens now? Can I go home?"),
            N("Not yet. Amansinaya didn't call you down here to save one reef."),
            N("The other seas of our islands are hurting, and their guardians are calling. There's a place where all their roads meet. I'll take you there."),
            N("Its door is here, under the cliff. Watch."),
        };

        /// <summary>Once the cave in the cliff has opened.</summary>
        public static List<DialogueLine> FollowMe() => new List<DialogueLine>
        {
            N("The way is open. Follow me, {player}. The Realm of Maguayan is waiting."),
            L("She had never heard the name before. She would never forget it."),
        };
    }
}
