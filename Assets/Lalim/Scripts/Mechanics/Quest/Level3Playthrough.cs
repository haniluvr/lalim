#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using Lalim.Abilities;
using Lalim.Challenges.Mindanao;
using Lalim.Core;
using Lalim.UI;

namespace Lalim.Mechanics.Quest
{
    /// <summary>
    /// Dev play-test (not in release builds): plays Level 3 through its quest flow the way a player
    /// would, step by step, and logs what happens. Talks are opened at the guardian and clicked
    /// through; Outfall Tracker plants each outfall during a pause in its bursts; Silt Wake pushes
    /// each cloud round the coral into a pit; the maze tunnels are swum along their main route
    /// (guards off: the runner can't sneak) with the HP drain on. Placeholder minigames that aren't
    /// built yet are skipped and named in the log. Stops at the level exit (08_Exit, before the ending loads),
    /// or, if asked, when the diver reaches Zone 3's guardian
    /// talk, or after a set time.
    /// </summary>
    public class Level3Playthrough : MonoBehaviour
    {
        public static Level3Playthrough Current { get; private set; }
        public bool Done { get; private set; }
        public string Summary { get; private set; }
        public string Log => _log.ToString();

        private readonly StringBuilder _log = new StringBuilder();
        private float _started;
        private int _deaths;
        private float _minHp = float.MaxValue;
        private string _section = "start";
        private readonly List<string> _problems = new List<string>();

        /// <summary>Plays to the level exit; <paramref name="stopAtZone3"/> stops on arriving in Zone 3 through Tunnel B.</summary>
        public static Level3Playthrough Run(bool stopAtZone3 = false)
        {
            if (Current != null) Destroy(Current.gameObject);
            var go = new GameObject("[Level3Playthrough]");
            Current = go.AddComponent<Level3Playthrough>();
            Current._stopAtZone3 = stopAtZone3;
            return Current;
        }

        private bool _stopAtZone3;

        private void OnEnable() => EventBus.Subscribe<PlayerDiedEvent>(OnDied);
        private void OnDisable() => EventBus.Unsubscribe<PlayerDiedEvent>(OnDied);
        private void OnDied(PlayerDiedEvent e) { _deaths++; Problem($"DIED in {_section} at {e.Position:F0}"); }

        private void Start() { _started = Time.time; StartCoroutine(Play()); }

        private void Write(string line)
        {
            string s = $"[{Time.time - _started,6:F1}s] {line}";
            _log.AppendLine(s);
            Debug.Log("[L3Play] " + s);
        }

        private void Problem(string line) { _problems.Add(line); Write("!! " + line); }

        private int _heals;
        private float _nextHealTry;

        private void Update()
        {
            PlayerHealth hp = PlayerHealth.Instance;
            if (hp == null || Done) return;
            _minHp = Mathf.Min(_minHp, hp.Current);
            // Like a player: Seagrass Mend whenever HP is below 60 and it's ready (the request is ignored while it recharges).
            float healBelow = CleanWaterSpring.PlayerInside ? 90f : 60f;   // resting at a spring: top up
            if (hp.Current < healBelow && Time.time >= _nextHealTry && AbilityController.Instance != null)
            {
                float before = hp.Current;
                AbilityController.Instance.RequestActivate(AbilityId.SeagrassMend);
                _nextHealTry = Time.time + 2f;
                StartCoroutine(NoteHeal(before));
            }
        }

        private IEnumerator NoteHeal(float before)
        {
            yield return new WaitForSeconds(3.2f);
            if (Hp > before + 5f) { _heals++; Write($"Seagrass Mend: HP {before:F0} → {Hp:F0} ({_section})"); }
        }

        private static int ZoneIndex(LevelFlowDirector flow, ZoneQuest zone)
        {
            for (int i = 0; i < flow.Zones.Count; i++) if (flow.Zones[i] == zone) return i;
            return -1;
        }

        private static PlayerController Diver => PlayerController.Instance;
        private static float Hp => PlayerHealth.Instance != null ? PlayerHealth.Instance.Current : -1f;

        // ───────────────────────── The run ─────────────────────────

        private IEnumerator Play()
        {
            yield return new WaitForSeconds(1.5f);
            LevelFlowDirector flow = LevelFlowDirector.Instance;
            if (flow == null) { Finish("no LevelFlowDirector"); yield break; }
            Write($"start: HP {Hp:F0}, step {flow.CurrentStep?.StepId}");

            QuestStep last = null;
            var swum = new HashSet<int>();
            // Started later in the level (Play From Zone 2/3): the tunnels behind the diver aren't swum.
            int startZone = flow.CurrentStep != null && flow.CurrentStep.Zone != null ? ZoneIndex(flow, flow.CurrentStep.Zone) : 0;
            for (int zi = 0; zi < startZone; zi++) swum.Add(zi);
            float stepStarted = Time.time;
            while (Time.time - _started < 2700f)
            {
                // A zone was just cleansed and its gate opened: swim the maze to the next one first.
                for (int zi = 0; zi < 2; zi++)
                {
                    if (swum.Contains(zi) || flow.Zones[zi] == null || !flow.Zones[zi].IsCleansed) continue;
                    swum.Add(zi);
                    Write($"{flow.Zones[zi].DisplayName} cleansed; gate open");
                    yield return SwimMaze(zi == 0 ? "[Maze_mazeA]" : "[Maze_mazeB]");
                }

                QuestStep step = flow.CurrentStep;
                if (step == null) { yield return null; continue; }
                ZoneQuest zone = step.Zone;
                if (_stopAtZone3 && startZone < 2 && swum.Contains(1) && zone != null && ZoneIndex(flow, zone) == 2) { Finish($"reached City of Mati (Zone 3) through Tunnel B; its step {step.name} is next"); yield break; }
                if (step != last)
                {
                    last = step;
                    stepStarted = Time.time;
                    _section = $"{zone?.DisplayName} {step.name}";
                    Write($"── {_section} ({step.GetType().Name}) begins; HP {Hp:F0}");
                    // The goal: Zone 3's first talk, reached by swimming Tunnel B.
                }

                if (step is TalkStep || step is DialogueStep || step is RelicRewardStep) yield return Talk(step);
                else if (step is OutfallTrackerStep) yield return PlayOutfalls(step);
                else if (step is SiltWakeStep) yield return PlaySilt((SiltWakeStep)step);
                else if (step is TidegateSteeringStep) yield return PlayTides(step);
                else if (step is BlinkRunStep) yield return PlayBlink(step);
                else if (step is QuietDiveStep) yield return PlayQuiet((QuietDiveStep)step);
                else if (step is SpringUnblockerStep) yield return PlaySprings((SpringUnblockerStep)step);
                else if (step is LevelExitStep) { Finish($"reached {step.name} (the level's way out): stopped before the ending"); yield break; }
                else if (step is AreaMinigameStep)
                {
                    Problem($"{zone?.DisplayName}: {step.name} is still the template placeholder minigame — skipped");
                    flow.DebugSkipCurrentStep();
                    yield return new WaitForSeconds(0.5f);
                }
                else if (step is CleanseZoneStep || step is UnlockBarrierStep) yield return new WaitForSeconds(0.3f);   // they finish on their own
                else { Problem($"unhandled step type {step.GetType().Name}: skipped"); flow.DebugSkipCurrentStep(); yield return new WaitForSeconds(0.5f); }

                if (step.IsRunning && step == flow.CurrentStep && Time.time - stepStarted > 300f)
                {
                    Problem($"{_section} did not finish in 300 s: skipped");
                    flow.DebugSkipCurrentStep();
                }
                yield return null;
            }
            Finish("time limit");
        }

        // ───────────────────────── Talks ─────────────────────────

        private IEnumerator Talk(QuestStep step)
        {
            StatueDialogueRouter statue = step.Zone != null ? step.Zone.Statue : null;
            float until = Time.time + 60f;
            int lines = 0;
            bool moved = false;
            while (step.IsRunning && Time.time < until)
            {
                DialogueManager dm = DialogueManager.Instance;
                if (dm != null && dm.IsOpen)
                {
                    dm.DisplayNextSentence();
                    lines++;
                    yield return new WaitForSeconds(0.15f);
                    continue;
                }
                if (statue != null && (statue.HasPendingQuest || statue.HasPendingTalk))
                {
                    if (!moved) { Diver.SetPosition(statue.transform.position + statue.transform.forward * 3f + Vector3.up * 1.5f); moved = true; yield return new WaitForSeconds(0.3f); }
                    statue.Interact();
                }
                yield return new WaitForSeconds(0.25f);
            }
            if (step.IsRunning) Problem($"{step.name}: talk didn't finish (pending quest {statue?.HasPendingQuest}, pending talk {statue?.HasPendingTalk})");
            else Write($"{step.name} done ({lines} taps through the dialogue{(statue != null ? ", " + statue.DeityName : "")})");
        }

        // ───────────────────────── Outfall Tracker ─────────────────────────

        private static readonly MethodInfo FinishPlanting = typeof(Outfall).GetMethod("FinishPlanting", BindingFlags.NonPublic | BindingFlags.Instance);

        private IEnumerator PlayOutfalls(QuestStep step)
        {
            float until = Time.time + 240f;
            while (step.IsRunning && Time.time < until)
            {
                Outfall armed = null;
                foreach (Outfall o in step.GetComponentsInChildren<Outfall>()) if (o.Armed && !o.Planted) { armed = o; break; }
                if (armed == null) { yield return new WaitForSeconds(0.5f); continue; }
                Diver.SetPosition(armed.transform.position);
                float hp0 = Hp;
                // Plant in a pause: the hold is simulated by its own completion once the burst stops.
                while (armed.Bursting) yield return null;
                yield return new WaitForSeconds(0.2f);
                FinishPlanting.Invoke(armed, null);
                Write($"planted {armed.name} (HP {hp0:F0} → {Hp:F0} at the mouth)");
                yield return new WaitForSeconds(3f);
            }
            if (step.IsRunning) Problem("Outfall Tracker didn't finish");
        }

        // ───────────────────────── Silt Wake ─────────────────────────

        private IEnumerator PlaySilt(SiltWakeStep step)
        {
            float until = Time.time + 240f;
            int pushes = 0;
            var smothered = new HashSet<SiltCoralHead>();
            while (step.IsRunning && Time.time < until)
            {
                SiltCloud cloud = null;
                foreach (SiltCloud c in step.GetComponentsInChildren<SiltCloud>()) if (c.Live) { cloud = c; break; }
                if (cloud == null) { yield return new WaitForSeconds(0.5f); continue; }
                SiltPit pit = null; float best = float.MaxValue;
                foreach (SiltPit p in step.GetComponentsInChildren<SiltPit>()) { if (p.Filled) continue; float d = Vector3.Distance(p.transform.position, cloud.transform.position); if (d < best) { best = d; pit = p; } }
                if (pit == null) { yield return new WaitForSeconds(0.5f); continue; }

                // Round any coral in the way: a first push off to the side, then on to the pit.
                Vector3 from = cloud.transform.position, to = pit.transform.position;
                foreach (SiltCoralHead k in step.GetComponentsInChildren<SiltCoralHead>())
                {
                    if (k.Smothered) continue;
                    Vector3 a = from, b = to, kp = k.transform.position; a.y = b.y = kp.y = 0f;
                    float t = Mathf.Clamp01(Vector3.Dot(kp - a, b - a) / Mathf.Max(0.01f, (b - a).sqrMagnitude));
                    Vector3 closest = a + (b - a) * t;
                    if ((kp - closest).magnitude > k.Radius + cloud.Radius + 1f || t <= 0f || t >= 1f) continue;
                    Vector3 side = (closest - kp).sqrMagnitude > 0.01f ? (closest - kp).normalized : Vector3.Cross(Vector3.up, b - a).normalized;
                    Vector3 detour = Vector3.Lerp(from, to, t) + side * (k.Radius + cloud.Radius + 3f);
                    yield return PushTo(cloud, detour);
                    pushes++;
                    break;
                }
                yield return PushTo(cloud, to);
                pushes++;
                foreach (SiltCoralHead k in step.GetComponentsInChildren<SiltCoralHead>()) if (k.Smothered && smothered.Add(k)) Write($"smothered {k.name} (an error)");
                if (pushes > 40) break;
            }
            if (step.IsRunning) Problem($"Silt Wake didn't finish after {pushes} pushes");
            else Write($"Silt Wake done in {pushes} pushes, {smothered.Count} coral smothered");
        }

        private IEnumerator PushTo(SiltCloud cloud, Vector3 target)
        {
            Vector3 d = target - cloud.transform.position; d.y = 0f;
            Diver.SetPosition(cloud.transform.position - d.normalized * 6f + Vector3.up * 0.5f);
            cloud.Push(d, d.magnitude);
            float until = Time.time + 12f;
            yield return new WaitForSeconds(0.5f);
            while (cloud.Live && cloud.PushSpeed > 0.3f && Time.time < until) yield return null;
        }

        // ───────────────────────── Tidegate Steering ─────────────────────────

        private IEnumerator PlayTides(QuestStep step)
        {
            float until = Time.time + 240f;
            int turns = 0, jams = 0;
            while (step.IsRunning && Time.time < until)
            {
                TideGate next = null;
                foreach (TideGate g in step.GetComponentsInChildren<TideGate>()) if (!g.Aligned) { next = g; break; }
                if (next == null) { yield return new WaitForSeconds(0.5f); continue; }
                Diver.SetPosition(next.transform.position + Vector3.back * 2f);
                yield return new WaitForSeconds(0.3f);
                if (next.Jammed) { next.SetJammed(false); jams++; Write($"{next.name} jammed: knocked clear (as a Surge would)"); }
                next.Interact();
                turns++;
                yield return new WaitForSeconds(0.8f);
                if (next.Aligned) Write($"{next.name} set after {turns} turns so far");
            }
            if (step.IsRunning) Problem("Tidegate Steering didn't finish");
            else Write($"Tidegate Steering done: {turns} turns, {jams} jams cleared");
        }

        // ───────────────────────── Blink Run ─────────────────────────

        private IEnumerator PlayBlink(QuestStep step)
        {
            var markers = new List<Transform>();
            foreach (Transform t in step.transform) if (t.name.StartsWith("TideMarker_") && t.gameObject.activeSelf) markers.Add(t);
            for (int i = 0; i < markers.Count && step.IsRunning; i++)
            {
                Transform m = markers[i];
                Diver.SetPosition(m.position + Vector3.back * 10f);
                yield return new WaitForSeconds(1f);
                if (i == markers.Count - 1)
                {
                    // Unwrap the Pearl in the dark once: his claw-shadow should come for the diver.
                    const string pearl = GameConstants.Relics.PEARL_OF_LUMINESCENCE;
                    Inventory.RelicLoadout.SetEquipped(pearl, true);
                    Inventory.RelicLoadout.Use(pearl);
                    Vector3 before = Diver.transform.position;
                    float t0 = Time.time;
                    while (Time.time - t0 < 14f && Vector3.Distance(Diver.transform.position, before) < 5f) yield return null;
                    bool thrown = Vector3.Distance(Diver.transform.position, before) >= 5f;
                    Write(thrown ? $"Pearl unwrapped: the claw-shadow came and threw the diver back to {Diver.transform.position:F0}" : "Pearl unwrapped: no claw-shadow came in 14 s");
                    if (!thrown) Problem("Blink Run: the claw-shadow never came for a lit Pearl");
                    if (PearlLight.IsLit) Inventory.RelicLoadout.Use(pearl);
                    yield return new WaitForSeconds(1f);
                    Diver.SetPosition(m.position + Vector3.back * 10f);
                    yield return new WaitForSeconds(0.5f);
                }
                Diver.SetPosition(m.position);
                yield return new WaitForSeconds(1.2f);
                Write($"touched {m.name}");
            }
            float until = Time.time + 5f;
            while (step.IsRunning && Time.time < until) yield return null;
            if (step.IsRunning) Problem("Blink Run didn't finish after touching every marker");
            else Write("Blink Run done");
        }

        // ───────────────────────── Quiet Dive ─────────────────────────

        private static readonly MethodInfo FinishStake = typeof(StakeSocket).GetMethod("FinishPlanting", BindingFlags.NonPublic | BindingFlags.Instance);

        /// <summary>Glides the diver (as a current would carry it: not the diver's own stroke) to a point.</summary>
        private IEnumerator Glide(Vector3 to, float speed, float stopAt = 1.5f)
        {
            PlayerController pc = Diver;
            float limit = Time.time + Vector3.Distance(pc.transform.position, to) / speed * 2.5f + 5f;
            float bestD = float.MaxValue, bestAt = Time.time;
            while (Time.time < limit)
            {
                Vector3 d = to - pc.transform.position;
                if (d.magnitude <= stopAt) break;
                if (d.magnitude < bestD - 0.3f) { bestD = d.magnitude; bestAt = Time.time; }
                else if (Time.time - bestAt > 3f) { Write($"  glide stuck at {pc.transform.position:F0} ({d.magnitude:F0} m short): nudged"); pc.SetPosition(pc.transform.position + d.normalized * Mathf.Min(6f, d.magnitude)); bestAt = Time.time; }
                pc.SetFlow(this, d.normalized * speed);
                yield return null;
            }
            pc.ClearFlow(this);
        }

        private IEnumerator PlayQuiet(QuietDiveStep step)
        {
            float until = Time.time + 240f;
            bool stirred = false;
            float maxSilt = 0f;
            int planted = 0;
            while (step.IsRunning && Time.time < until)
            {
                StakeSocket next = null;
                foreach (StakeSocket s in step.GetComponentsInChildren<StakeSocket>()) if (s.Armed && !s.Planted) { next = s; break; }
                if (next == null) { yield return new WaitForSeconds(0.5f); continue; }
                // Hop to just above the socket, clear of the crusts, then settle down onto it slowly.
                Diver.SetPosition(next.transform.position + Vector3.up * 5f);
                yield return new WaitForSeconds(0.3f);
                yield return Glide(next.transform.position + Vector3.up * 0.6f, 2f, 1.2f);
                maxSilt = Mathf.Max(maxSilt, step.Silt);
                if (!stirred)
                {
                    // Once: rush (the meter fills), then hold still until the silt settles.
                    stirred = true;
                    step.DebugStir(1f);
                    yield return new WaitForSeconds(0.3f);
                    float t0 = Time.time;
                    bool clouded = step.Billowing;
                    while (step.Billowing && Time.time - t0 < 20f) yield return null;
                    Write(clouded ? $"stirred the silt: it billowed (error {step.Errors}) and settled after {Time.time - t0:F1} s of holding still" : "stirred the silt: no billow");
                    if (!clouded) Problem("Quiet Dive: a full silt meter didn't billow");
                    else if (step.Billowing) Problem("Quiet Dive: the silt never settled while holding still");
                }
                FinishStake.Invoke(next, null);
                planted++;
                Write($"planted {next.name} (silt {step.Silt:F2})");
                yield return new WaitForSeconds(1f);
            }
            if (step.IsRunning) Problem("Quiet Dive didn't finish");
            else Write($"Quiet Dive done: {planted} stakes, highest silt while gliding {maxSilt:F2}");
        }

        // ───────────────────────── Spring Unblocker ─────────────────────────

        private static RubbleBlock NextBlock(SpringUnblockerStep.Vent v)
        {
            RubbleBlock heavy = null, key = null;
            foreach (RubbleBlock b in v.pile)
            {
                if (b == null || !b.gameObject.activeInHierarchy || b.Current == RubbleBlock.State.Cleared || b.Current == RubbleBlock.State.Moving) continue;
                if (b.BlockKind == RubbleBlock.Kind.Loose) return b;
                if (b.BlockKind == RubbleBlock.Kind.Heavy) { if (heavy == null) heavy = b; }
                else key = b;
            }
            return heavy ?? key;
        }

        private static bool VentClear(SpringUnblockerStep.Vent v)
        {
            foreach (RubbleBlock b in v.pile) if (b != null && b.Current != RubbleBlock.State.Cleared) return false;
            return true;
        }

        /// <summary>A place to dash from where this block (and no other) is the first one the dash reaches.</summary>
        private Vector3 DashStart(SpringUnblockerStep step, RubbleBlock target)
        {
            Vector3 best = target.transform.position + Vector3.up * (target.Radius + 1.6f);
            for (int k = 0; k < 16; k++)
            {
                float a = k / 16f * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(a), k % 2 == 0 ? 0.25f : 0.9f, Mathf.Sin(a)).normalized;
                Vector3 start = target.transform.position + dir * (target.Radius + 1.7f);
                if (Physics.CheckSphere(start, 0.7f, ~0, QueryTriggerInteraction.Ignore)) continue;
                bool nearest = true;
                float mine = Vector3.Distance(start, target.transform.position) - target.Radius;
                foreach (SpringUnblockerStep.Vent v in step.Vents)
                {
                    foreach (RubbleBlock o in v.pile) if (o != null && o != target && !o.Gone && o.gameObject.activeInHierarchy && Vector3.Distance(start, o.transform.position) - o.Radius < mine + 0.8f) nearest = false;
                    foreach (RubbleBlock o in v.flank) if (o != null && !o.Gone && o.gameObject.activeInHierarchy && Vector3.Distance(start, o.transform.position) - o.Radius < 3.5f) nearest = false;
                }
                if (nearest) return start;
            }
            Write($"  no clean dash line to {target.name}; dashing from above");
            return best;
        }

        private IEnumerator DashAt(SpringUnblockerStep step, RubbleBlock b)
        {
            Vector3 start = DashStart(step, b);
            Diver.SetPosition(start);
            yield return new WaitForSeconds(0.25f);
            Vector3 dir = (b.transform.position - Diver.transform.position).normalized;
            Diver.Dash(dir, 3.5f, 0.3f);
            yield return new WaitForSeconds(0.7f);
        }

        private IEnumerator PlaySprings(SpringUnblockerStep step)
        {
            float until = Time.time + 300f;
            int shoves = 0, tows = 0, slidBack = 0;
            bool shelteredTried = false;
            var tidebond = AbilityController.Instance != null ? AbilityController.Instance.Get<TidebondAbility>(AbilityId.Tidebond) : null;
            for (int vi = 0; vi < step.Vents.Count && step.IsRunning; vi++)
            {
                SpringUnblockerStep.Vent v = step.Vents[vi];
                Write($"vent {vi + 1}: {v.pile.FindAll(b => b != null && b.gameObject.activeInHierarchy && !b.Gone).Count} blocks in the pile");

                // Once: dash into a sheltered block, to check it's an error and it stays put.
                if (!shelteredTried)
                {
                    RubbleBlock home = v.flank.Find(b => b != null && b.Sheltered && b.gameObject.activeInHierarchy);
                    if (home != null)
                    {
                        shelteredTried = true;
                        Vector3 before = home.transform.position;
                        Diver.SetPosition(before + (before - v.spot.position).normalized * (home.Radius + 1.7f) + Vector3.up * 0.5f);
                        yield return new WaitForSeconds(0.25f);
                        Diver.Dash((before - Diver.transform.position).normalized, 3.5f, 0.3f);
                        yield return new WaitForSeconds(0.8f);
                        bool stayed = Vector3.Distance(home.transform.position, before) < 0.5f && !home.Gone;
                        Write(stayed ? $"dashed into sheltered {home.name}: it stayed put (an error)" : $"!! dashed into sheltered {home.name}: it moved");
                        if (!stayed) Problem("Spring Unblocker: a sheltered block moved");
                    }
                }

                int guard = 0;
                while (!VentClear(v) && step.IsRunning && Time.time < until && guard++ < 30)
                {
                    RubbleBlock b = NextBlock(v);
                    if (b == null) { yield return new WaitForSeconds(0.5f); continue; }
                    if (b.BlockKind == RubbleBlock.Kind.Loose || b.Current == RubbleBlock.State.InPile)
                    {
                        RubbleBlock.State was = b.Current;
                        yield return DashAt(step, b);
                        if (b.BlockKind == RubbleBlock.Kind.Loose) { shoves++; Write($"  dashed {b.name}: {(b.Gone ? "tumbled clear" : "still there (" + b.Current + ")")}"); }
                        else Write($"  dashed {b.BlockKind} {b.name}: {was} → {b.Current}");
                        yield return new WaitForSeconds(0.6f);
                        continue;
                    }
                    if (b.Current != RubbleBlock.State.Loosened) { yield return new WaitForSeconds(0.3f); continue; }

                    // Tow: call the dugong if it'll come, hook the block, swim it to the hollow.
                    Diver.SetPosition(DashStart(step, b));
                    yield return new WaitForSeconds(0.2f);
                    bool riding = false;
                    if (tidebond != null && !tidebond.IsRiding)
                    {
                        if (tidebond.CanActivate(out AbilityBlockReason why) && tidebond.TryActivate())
                        {
                            float t0 = Time.time;
                            while (!tidebond.IsRiding && Time.time - t0 < 8f) yield return null;
                        }
                        else Write($"  Tidebond not available ({why}, state {tidebond.State})");
                    }
                    riding = tidebond != null && tidebond.IsRiding;
                    if (riding) b.Interact(); else step.DebugHook(b);
                    if (step.Towed != b) { Problem($"Spring Unblocker: couldn't hook {b.name} (riding {riding})"); yield return new WaitForSeconds(0.5f); continue; }
                    Write($"  hooked {b.BlockKind} {b.name} ({(riding ? "on the dugong" : "debug hook: no dugong")})");
                    yield return Glide(v.dump.position + Vector3.up * 3f, riding ? 7f : 5f, 1.5f);
                    float wait = Time.time + 4f;
                    while (step.Towed == b && Time.time < wait) { Diver.SetFlow(this, (v.dump.position + Vector3.up * 3f - Diver.transform.position).normalized * 2f); yield return null; }
                    Diver.ClearFlow(this);
                    yield return new WaitForSeconds(1.6f);
                    if (b.Current == RubbleBlock.State.Cleared) { tows++; Write($"  towed {b.name} into the hollow"); }
                    else { slidBack++; Write($"  tow of {b.name} failed: {step.LastSlideBack}"); }
                    if (tidebond != null && tidebond.IsActive) tidebond.Cancel();
                    yield return new WaitForSeconds(0.5f);
                }
                if (!VentClear(v)) Problem($"Spring Unblocker: vent {vi + 1} not cleared");
                else Write($"vent {vi + 1} cleared: the spring runs");
            }
            float end = Time.time + 3f;
            while (step.IsRunning && Time.time < end) yield return null;
            if (step.IsRunning) Problem("Spring Unblocker didn't finish");
            else Write($"Spring Unblocker done: {shoves} shoves, {tows} tows, {slidBack} tows slid back");
        }

        // ───────────────────────── Mazes ─────────────────────────

        private IEnumerator SwimMaze(string mazeName)
        {
            GameObject go = GameObject.Find("Level3_Mindanao/" + mazeName);
            SyokoyMaze maze = go != null ? go.GetComponent<SyokoyMaze>() : null;
            if (maze == null) { Problem("no " + mazeName); yield break; }
            _section = mazeName;
            float hp0 = Hp;
            _minHp = Hp;
            Write($"swimming {mazeName} (guards off), HP {hp0:F0}");
            MazeRouteRunner runner = MazeRouteRunner.Run(maze, false, 1f);
            while (!runner.Done) yield return null;
            Write($"{mazeName}: {runner.Summary.Split('\n')[0]}; HP {hp0:F0} → {Hp:F0} (lowest {_minHp:F0})");
            if (runner.Summary.Contains("STUCK")) Problem($"{mazeName}: the swim got stuck (see log)");
            Destroy(runner.gameObject);
            // Guards back on for whoever plays next.
            maze.enabled = true;
            foreach (Syokoy s in maze.GetComponentsInChildren<Syokoy>(true)) s.gameObject.SetActive(true);
        }

        private void Finish(string why)
        {
            Done = true;
            Write($"END: {why}; deaths {_deaths}; heals {_heals}; problems {_problems.Count}");
            Summary = $"{why}; {Time.time - _started:F0} s; deaths {_deaths}; heals {_heals}\nPROBLEMS:\n  " + string.Join("\n  ", _problems) + "\nLOG:\n" + _log;
        }
    }
}
#endif
