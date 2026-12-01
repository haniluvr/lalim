using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Lalim.UI;
using Lalim.Mechanics;

namespace Lalim.Tutorial
{
    /// <summary>
    /// One step of the tutorial (TUTORIAL_IMPLEMENTATION_PLAN §0). The director runs beats in order;
    /// each ends on something the player does or a condition in the game, never on a timer (except
    /// camera moves). Build them with the helpers:
    ///  - <see cref="Talk"/>: a conversation in the long dialogue box;
    ///  - <see cref="Coach"/>: lines in the small Sirena box while play goes on;
    ///  - <see cref="Spotlight"/>: dim + one lit HUD element + "Tap to use …", until a condition;
    ///  - <see cref="WaitFor"/>: a game condition;
    ///  - <see cref="Reveal"/>: HUD parts that appear and stay;
    ///  - <see cref="Do"/> / <see cref="Run"/>: anything else in the world (fade, spawn, camera).
    /// </summary>
    public sealed class TutorialBeat
    {
        public string Name { get; }
        private readonly Func<TutorialDirector, IEnumerator> _run;
        private Action<TutorialDirector> _restore;

        /// <summary>Set on checkpoint beats: the Checkpoint (by id) the director records here.</summary>
        public string CheckpointId { get; private set; }

        /// <summary>
        /// What this beat leaves behind (unlocks, revealed HUD parts), applied at once without
        /// playing it — so resuming at a later checkpoint has everything taught before it.
        /// </summary>
        public TutorialBeat Restores(Action<TutorialDirector> restore)
        {
            _restore = restore;
            return this;
        }

        public void ApplyRestore(TutorialDirector director) => _restore?.Invoke(director);

        /// <summary>Records a resume point (TUTORIAL_IMPLEMENTATION_PLAN §2.7). The director handles it.</summary>
        public static TutorialBeat Checkpoint(string checkpointId) =>
            new TutorialBeat("Checkpoint " + checkpointId, d => null) { CheckpointId = checkpointId };

        /// <summary>A conversation that only plays while <paramref name="needed"/> is true (e.g. not on a resume that already had it).</summary>
        public static TutorialBeat TalkIf(string name, Func<bool> needed, Func<List<DialogueLine>> lines) =>
            new TutorialBeat(name, d => needed() ? TalkRoutine(lines(), true) : null);

        private TutorialBeat(string name, Func<TutorialDirector, IEnumerator> run)
        {
            Name = name;
            _run = run;
        }

        public IEnumerator Play(TutorialDirector director) => _run(director);

        /// <summary>A conversation in the long dialogue box; ends when the player has read it.</summary>
        public static TutorialBeat Talk(string name, Func<List<DialogueLine>> lines, bool withSirena = true) =>
            new TutorialBeat(name, d => TalkRoutine(lines(), withSirena));

        /// <summary>
        /// Lines in the small Sirena box. The last one is the instruction and stays up; the beat ends
        /// once it is on screen (or, with <paramref name="waitForRead"/>, once it has finished typing).
        /// </summary>
        public static TutorialBeat Coach(string name, bool waitForRead, params string[] lines) =>
            new TutorialBeat(name, d => CoachRoutine(lines, waitForRead));

        /// <summary>Dims the screen and lights a HUD part until <paramref name="done"/> is true.</summary>
        public static TutorialBeat Spotlight(string name, HudPart target, string label, Func<bool> done, params HudPart[] alsoLight) =>
            new TutorialBeat(name, d => SpotlightRoutine(d, target, label, done, alsoLight));

        public static TutorialBeat WaitFor(string name, Func<bool> done) =>
            new TutorialBeat(name, d => WaitRoutine(done));

        /// <summary>HUD parts that fade in and stay.</summary>
        public static TutorialBeat Reveal(string name, params HudPart[] parts) =>
            new TutorialBeat(name, d => RevealRoutine(parts));

        public static TutorialBeat Do(string name, Action<TutorialDirector> action) =>
            new TutorialBeat(name, d => DoRoutine(d, action));

        public static TutorialBeat Run(string name, Func<TutorialDirector, IEnumerator> routine) =>
            new TutorialBeat(name, routine);

        // ─────────────────────────────────────────────
        // Helpers for lessons written as one routine
        // ─────────────────────────────────────────────

        private const float RemindAfter = 12f;
        private const float SkillToastHold = 1.5f;   // plan §3.4: shorter than the levels' 3 s
        public const string SkillUnlockedTitle = "SKILL UNLOCKED";

        /// <summary>Waits for <paramref name="done"/>; every 12 s without it, the Sirena says <paramref name="reminder"/> again.</summary>
        public static IEnumerator Until(Func<bool> done, string reminder = null)
        {
            float since = 0f;
            while (done != null && !done())
            {
                since += Lalim.Core.PauseClock.DeltaTime;
                if (reminder != null && since >= RemindAfter)
                {
                    SirenaCoachUI.Say(reminder);
                    since = 0f;
                }
                yield return null;
            }
        }

        /// <summary>Waits until the Sirena box shows its last line (the player tapped through the others).</summary>
        public static IEnumerator UntilCoachLastLine()
        {
            SirenaCoachUI coach = SirenaCoachUI.Instance;
            while (coach != null && !coach.OnLastLine) yield return null;
        }

        /// <summary>The confirmation after an action: "Nice!" and a short breath before the next step.</summary>
        public static IEnumerator Nice(string line = "Nice!")
        {
            SirenaCoachUI.Say(line);
            yield return Lalim.Core.PauseClock.Wait(0.8f);
        }

        /// <summary>The skill's name alone, as its lesson starts (plan §3.4).</summary>
        public static void SkillToast(string skill) => ActToastUI.Post("", skill, ToastKind.Act, SkillToastHold);

        /// <summary>"SKILL UNLOCKED" + the skill's name; waits until it has gone so the next lesson's toast never queues behind it.</summary>
        public static IEnumerator SkillUnlocked(string skill)
        {
            ActToastUI.Post(SkillUnlockedTitle, skill, ToastKind.Reward, SkillToastHold);
            yield return null;
            while (ActToastUI.IsBusy) yield return null;
        }

        // ─────────────────────────────────────────────

        /// <summary>
        /// A conversation, filmed the way Maguayan films the Sirena's talks (MaguayanArrival). With the Sirena close by:
        /// behind the first cut she is set beside the player (a conversation's gap, her eyes level with the player's,
        /// the two facing each other, cheated toward the camera), the camera looking past them at the cave; the talk
        /// is a 35 mm medium two-shot with a soft fill on their faces, the narration a wider shot of the two of them.
        /// Alone (waking, before the Sirena shows herself), the narration is a high shot down on her, the unknown
        /// voice a low one looking up past her to the light, her own lines an eye-level medium shot, the Sirena
        /// always behind the camera. A LineDirector cuts between them line by line.
        /// </summary>
        private static IEnumerator TalkRoutine(List<DialogueLine> lines, bool withSirena)
        {
            DialogueManager dm = DialogueManager.Instance;
            if (dm == null || lines == null || lines.Count == 0) yield break;
            TutorialDirector dir = TutorialDirector.Instance;
            TutorialSirena sirena = dir != null ? dir.Sirena : null;
            PlayerController player = PlayerController.Instance;
            if (dir == null || player == null)
            {
                bool plain = false;
                dm.StartDialogue(lines, () => plain = true);
                while (!plain) yield return null;
                yield break;
            }

            bool pair = withSirena && sirena != null && sirena.isActiveAndEnabled &&
                        Vector3.Distance(sirena.transform.position, player.transform.position) <= TwoShotWithin;
            // the Sirena's body measured before she's staged (a body's box lags a frame behind a move); the player's is
            // measured live for each shot (she may be lying on the sand as the talk starts, standing by its end)
            Bounds sirenaBody = sirena != null ? CinemaShots.Relative(sirena.transform) : default;
            Vector3 backdrop = dir.Cave != null ? dir.Cave.MouthPoint : player.transform.position + player.transform.forward * 12f;
            if (pair) sirena.StageBeside(player.transform, backdrop, TalkGap);
            else if (sirena != null && sirena.isActiveAndEnabled)
                CinemaShots.TurnPlayer(Quaternion.LookRotation(CinemaShots.Flat(sirena.transform.position - player.transform.position)));   // she faces where the Sirena is: the camera, in front of her, keeps the Sirena behind it

            var shots = new CinemaShots(null);
            string Kind(int i)
            {
                if (i < 0 || i >= lines.Count) return null;
                DialogueLine l = lines[i];
                if (pair) return l.isNarration ? "wide" : "pair";
                if (l.isNarration) return "high";
                return !l.isPlayer && l.speakerName == "Unknown" ? "voice" : "solo";
            }
            IEnumerator Play(string kind)
            {
                Transform p = player.transform;
                switch (kind)
                {
                    case "pair":
                    case "wide":
                    {
                        // Maguayan's two-shot, but with the camera at their eye height: from below (as Maguayan's), the
                        // nearer of the two looks the taller and their eyes stop lining up
                        bool wide = kind == "wide";
                        float mm = wide ? WideLens : PairLens;
                        CinemaShots.TwoShotPose(CinemaShots.Body(p), CinemaShots.At(sirena.transform, sirenaBody), backdrop, mm, wide ? WideHeight : PairHeight,
                                                out Vector3 pos, out Vector3 target);
                        float eyes = TutorialSirena.EyeY(p);
                        pos = CinemaShots.Clear(target, pos);   // in front of any rock first (it pulls toward the aim), then at eye height
                        pos.y = eyes;
                        // looking a touch down (~6°, a little more on the wide), so their eyes sit above the middle of the
                        // frame, clear of the dialogue box below
                        float dist = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(target.x, target.z));
                        target.y = eyes - dist * (wide ? 0.16f : 0.11f);
                        shots.Cut(pos, target, mm);
                        shots.Fill(wide ? Fill * 0.75f : Fill);
                        yield break;
                    }
                }
                Bounds body = CinemaShots.Body(p);
                Vector3 facing = CinemaShots.Flat(p.forward);
                Vector3 side = Vector3.Cross(Vector3.up, facing);
                if (kind == "solo")
                {
                    // waist up, at her eye level, 30° off her front
                    Vector3 look = Quaternion.Euler(0f, SoloAngle, 0f) * -facing;   // the way the camera looks: back at her face
                    Bounds upper = body;
                    upper.SetMinMax(new Vector3(body.min.x, body.max.y - body.size.y * 0.6f, body.min.z), body.max);
                    CinemaShots.Frame(upper, look, SoloLens, 1.2f, 0.35f, -0.05f, out Vector3 pos, out Vector3 target);
                    shots.Cut(CinemaShots.Clear(target, pos), target, SoloLens);
                    shots.Fill(Fill);
                }
                else if (kind == "high")
                {
                    // high and in front, looking down on her on the sand, sinking slowly toward her
                    Vector3 from = CinemaShots.Clear(body.center, body.center + facing * 3.2f + side * 1.2f + Vector3.up * 4.2f);
                    shots.Fill(Fill * 0.6f);
                    yield return shots.Move(from, Vector3.Lerp(from, body.center, 0.18f), body.center, body.center, HighLens, 7f);
                }
                else   // "voice": low in front of her, looking up past her to the light far above
                {
                    // she sits in the lower part of the frame, the light opening above and behind her
                    Vector3 from = CinemaShots.Clear(body.center, body.center + facing * 2.4f + side * 0.6f - Vector3.up * 0.15f);
                    Vector3 aimFrom = body.center + Vector3.up * (body.size.y * 0.45f);   // her face in the middle of the frame, clear of the dialogue box
                    Vector3 aimTo = body.center + Vector3.up * (body.size.y * 0.75f) - facing * 0.5f;
                    shots.Fill(Fill * 0.6f);
                    yield return shots.Move(from, from + Vector3.up * 0.2f, aimFrom, aimTo, VoiceLens, 6f);
                }
            }

            var director = new LineDirector(dir, shots, Kind, Play) { MinHold = ShotHold };
            director.Begin(dm);
            director.Show(Kind(0));
            bool done = false;
            dm.StartDialogue(lines, () => done = true);
            while (!done) yield return null;
            director.End();
        }

        // The tutorial's talk shots (lenses in mm, full frame), from Maguayan's (MaguayanArrival).
        private const float TwoShotWithin = 12f;   // metres: closer than this, the Sirena is staged beside the player
        private const float TalkGap = 1.7f;        // metres between them as they talk
        private const float PairLens = 40f, PairHeight = 1.1f;   // the two-shot: their heads and shoulders, face to face (the player is a small chibi beside a 2 m Sirena, so tighter than Maguayan's 1.8 m)
        private const float WideLens = 24f, WideHeight = 3.4f;   // the narration: more of them and of the reef
        private const float SoloLens = 50f, SoloAngle = 30f;     // her alone: eye level, 30° off her front
        private const float HighLens = 28f, VoiceLens = 24f;
        private const float Fill = 4f;                           // the soft light from the camera on their faces
        private const float ShotHold = 3.5f;

        private static IEnumerator CoachRoutine(string[] lines, bool waitForRead)
        {
            SirenaCoachUI.Say(lines);
            SirenaCoachUI coach = SirenaCoachUI.Instance;
            if (coach == null) yield break;
            // Earlier lines are read with a tap; the instruction (last line) ends the beat as it
            // appears, or once it has finished typing.
            while (!(waitForRead ? coach.AtLastLine : coach.OnLastLine)) yield return null;
        }

        private static IEnumerator SpotlightRoutine(TutorialDirector d, HudPart target, string label, Func<bool> done, HudPart[] alsoLight)
        {
            // No toxic drain while the player is being shown something (plan §2.5).
            const string drainKey = "spotlight";
            TutorialSpotlightUI.Show(target, label, alsoLight);
            d.SuppressDrain(drainKey, true);
            try
            {
                while (done != null && !done()) yield return null;
            }
            finally
            {
                TutorialSpotlightUI.Hide();
                d.SuppressDrain(drainKey, false);
            }
        }

        private static IEnumerator WaitRoutine(Func<bool> done)
        {
            while (done != null && !done()) yield return null;
        }

        private static IEnumerator RevealRoutine(HudPart[] parts)
        {
            HUDController hud = HUDController.Instance;
            if (hud != null) foreach (HudPart p in parts) hud.SetPartVisible(p, true);
            yield break;
        }

        private static IEnumerator DoRoutine(TutorialDirector d, Action<TutorialDirector> action)
        {
            action?.Invoke(d);
            yield break;
        }
    }
}
