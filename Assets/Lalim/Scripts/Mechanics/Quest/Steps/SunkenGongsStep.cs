using System.Collections.Generic;
using UnityEngine;
using Lalim.Abilities;
using Lalim.Challenges.Mindanao;
using Lalim.Core;
using Lalim.DDA;
using Lalim.UI;

namespace Lalim.Mechanics.Quest
{
    /// <summary>
    /// Hinatuan, game 1: Sunken Gongs (3rd person; Level 3 Zone 2 rework, 2026-11-27). Long ago the people hung six
    /// gongs round Tambanokano's hole under the Oracle; floods carried them into the basin. Find them and hang them
    /// back on the Oracle's six chains while he walks his loop round it.
    ///
    ///  - Gongs lie in the two whale skeletons, inside two giant clams and in the west and east side caves.
    ///    Pick one up (interact); while it is carried the objective arrow points at the free chains.
    ///  - A giant clam is shut under silt: a Surge dash beside it blows the silt off, and it opens by itself.
    ///  - A carried gong sings when knocked (swimming fast, a Surge dash, brushing rock). If Tambanokano hears it he
    ///    walks over to look. His footfall near the diver costs HP and shoves her (contact damage: the Bubble
    ///    Barrier takes one). Each ring he hears counts as an error for DDA. Dying while carrying puts the gong back.
    ///  - The lure (2026-12-01): a gong already back on its chain can be rung on purpose (its Ring prompt, or a Surge
    ///    dash into it, hands free). The Oracle carries the note across the whole bowl, so he always comes: he walks to
    ///    the ring's edge and looks a while, and the stretch of his loop he left is clear. No DDA error (she meant it);
    ///    each hung gong rests a while before it can call again.
    ///  - Hint bulb: the carried gong's next knock is silent. Spirit Sense: the gongs glow for 15 s.
    ///  - DDA: gongs already hung, the speed that makes a gong sing, his loop time, his hearing, how long a lure holds
    ///    him, footfall damage.
    ///    Each hung gong is one ChallengeManager task and is saved.
    /// </summary>
    public class SunkenGongsStep : QuestStep
    {
        [SerializeField] private List<SunkenGong> _gongs = new List<SunkenGong>();
        [SerializeField] private List<GongChain> _chains = new List<GongChain>();
        [SerializeField] private List<GiantClam> _clams = new List<GiantClam>();
        [SerializeField] private TambanokanoWalker _walker;
        [Tooltip("A footfall this close to the diver (across the floor) hurts her...")]
        [SerializeField, Min(1f)] private float _footfallReach = 5f;
        [Tooltip("...if she is this low over it: under his feet, not swimming above them.")]
        [SerializeField, Min(1f)] private float _footfallHeight = 4f;
        [SerializeField, Min(0.2f)] private float _hurtCooldown = 2f;
        [Tooltip("Footfalls shake the camera within this range.")]
        [SerializeField, Min(1f)] private float _shakeRange = 45f;
        [SerializeField, Min(1f)] private float _senseSeconds = 15f;

        [Header("The lure (ringing a hung gong)")]
        [Tooltip("Seconds a hung gong rests after it's rung before it can call him again.")]
        [SerializeField, Min(0f)] private float _lureCooldown = 20f;
        [Tooltip("A Surge dash this close to a hung gong rings it.")]
        [SerializeField, Min(0.5f)] private float _lureDashReach = 3.5f;
        [SerializeField] private Color _lureGlow = new Color(1f, 0.7f, 0.35f) * 1.6f;

        [Header("DDA")]
        [SerializeField] private MinigameDifficultyProfile _profile;
        [SerializeField, Min(1)] private int _hintBudget = 2;
        [SerializeField, Min(1f)] private float _expectedSecondsPerGong = 50f;

        [Header("Quest text (2026-11-28: the goal only; how to play is in Tambanokano's talk)")]
        [SerializeField, TextArea] private string _textSearching = "Find the six lost gongs and place them on the Oracle's chains.";
        private SunkenGong _carried;
        private bool _started, _muteNext;
        private int _total, _done;
        private float _footDamage = 12f;
        private float _lastHurt = -10f;
        private int _surgeSerial, _lastSurge = -1, _lureSurge = -1;
        private float _lureSeconds = 10f;
        private readonly Dictionary<SunkenGong, float> _lureReadyAt = new Dictionary<SunkenGong, float>();

        private static SaveData Save => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
        private string GongId(int i) => $"{StepId}_gong_{i}";
        private bool IsSaved(int i) => Save != null && Save.HasChallengeId(GongId(i));

        public SunkenGong Carried => _carried;
        public IReadOnlyList<SunkenGong> Gongs => _gongs;
        public IReadOnlyList<GongChain> Chains => _chains;
        public TambanokanoWalker Walker => _walker;

        private int Knob(string key, int fallback) => _profile != null && _profile.Has(key) ? _profile.GetInt(key) : fallback;
        private float Knob(string key, float fallback) => _profile != null && _profile.Has(key) ? _profile.Get(key) : fallback;

        private void Awake()
        {
            foreach (SunkenGong g in _gongs)
            {
                if (g == null) continue;
                g.PickRequested = OnPick;
                g.HandsFree = () => IsRunning && _started && _carried == null;   // no "Pick up" before his talk starts the game (2026-11-28)
                g.ConsumeMute = ConsumeMute;
            }
            foreach (GongChain c in _chains)
            {
                if (c == null) continue;
                c.CarryingGong = () => _started && _carried != null;
                c.HangRequested = OnHang;
            }
        }

        private void OnEnable()
        {
            SunkenGong.Rang += OnRang;
            if (_walker != null) _walker.Footfall += OnFootfall;
            EventBus.Subscribe<ChallengeCompletedEvent>(OnChallengeCompleted);
            EventBus.Subscribe<HintRequestedEvent>(OnHint);
            EventBus.Subscribe<SpiritSenseActivatedEvent>(OnSpiritSense);
            EventBus.Subscribe<AbilityActivatedEvent>(OnAbility);
            EventBus.Subscribe<PlayerRespawnedEvent>(OnRespawned);
        }

        private void OnDisable()
        {
            SunkenGong.Rang -= OnRang;
            if (_walker != null) _walker.Footfall -= OnFootfall;
            EventBus.Unsubscribe<ChallengeCompletedEvent>(OnChallengeCompleted);
            EventBus.Unsubscribe<HintRequestedEvent>(OnHint);
            EventBus.Unsubscribe<SpiritSenseActivatedEvent>(OnSpiritSense);
            EventBus.Unsubscribe<AbilityActivatedEvent>(OnAbility);
            EventBus.Unsubscribe<PlayerRespawnedEvent>(OnRespawned);
        }

        // ───────────────────────── Begin / restore ─────────────────────────

        protected override void OnBegin()
        {
            _total = Mathf.Min(_gongs.Count, _chains.Count);
            _done = 0;
            _carried = null;
            _footDamage = Knob(Level3DifficultyKnobs.FootfallDamage, 12f);
            _lureSeconds = Knob(Level3DifficultyKnobs.CrabLureSeconds, 10f);
            _lureReadyAt.Clear();
            float sing = Knob(Level3DifficultyKnobs.GongSingSpeed, 0.65f) * GameConstants.Player.MOVE_SPEED;
            foreach (SunkenGong g in _gongs) if (g != null) g.SingSpeed = sing;
            foreach (GiantClam c in _clams) if (c != null) c.ResetShut();

            int preHung = Mathf.Clamp(Knob(Level3DifficultyKnobs.GongsPreHung, 1), 0, _total);
            for (int i = 0; i < _total; i++)
            {
                if (IsSaved(i) || i < preHung) { HangNow(i); _done++; continue; }
                SunkenGong g = _gongs[i];
                bool inClam = false;
                foreach (GiantClam c in _clams) if (c != null && c.Gong == g) inClam = true;
                if (!inClam) g.ReturnHome();
            }

            if (_walker != null)
            {
                float loopLength = 0f;
                for (int i = 0; i < _walker.Loop.Count; i++) loopLength += Vector3.Distance(_walker.Loop[i], _walker.Loop[(i + 1) % _walker.Loop.Count]);
                float loopSeconds = Knob(Level3DifficultyKnobs.CrabLoopSeconds, 110f);
                if (loopLength > 1f) _walker.Speed = loopLength / Mathf.Max(20f, loopSeconds);
                _walker.HearRange = Knob(Level3DifficultyKnobs.CrabHearRange, 60f);
            }

            int remaining = _total - _done;
            if (remaining <= 0) { Finish(); return; }

            _started = true;
            SetLures(true);
            _walker?.StartLoop();
            QuestObjectiveUI.Instance?.SetObjective(DialogueManager.ResolveTokens(_textSearching), true);
            UpdateCounter();
            PointNavigation();

            EventBus.Publish(new ChallengeStartedEvent
            {
                Type = ChallengeType.SunkenGongs,
                ChallengeId = StepId,
                TaskQuantity = remaining,
                TimeLimit = 0f,
                HintBudget = _hintBudget,
                Perspective = ChallengePerspective.ThirdPerson
            });
            ChallengeManager.Instance?.SetExpectedCompletionTime(remaining * _expectedSecondsPerGong);
            if (_profile != null) ChallengeManager.Instance?.SetExpectedFirstActionTime(_profile.expectedFirstActionSeconds);
        }

        public override void RestoreCompleted()
        {
            for (int i = 0; i < Mathf.Min(_gongs.Count, _chains.Count); i++) HangNow(i);
            foreach (GiantClam c in _clams) if (c != null) c.SetOpen();
            _walker?.PlaceHome();
        }

        private void HangNow(int i)
        {
            if (_chains[i].Hung == null) _chains[i].Take(_gongs[i], 0f);
        }

        // ───────────────────────── Carrying and hanging ─────────────────────────

        private bool OnPick(SunkenGong g)
        {
            if (!IsRunning || !_started || _carried != null) return false;
            PlayerController pc = PlayerController.Instance;
            if (pc == null) return false;
            _carried = g;
            g.Carry(pc.transform);
            SetLures(false);   // hands full: no ringing (and the chains' Place prompts aren't crowded)
            foreach (GongChain c in _chains) if (c != null) c.ShowGlow(true);
            Sfx.PlayAt(SfxCue.ItemPickup, g.transform.position);
            ChallengeManager.Instance?.ReportPlayerAction();
            ChallengeManager.Instance?.ReportCorrectAction();
            PointNavigation();
            return true;
        }

        private void OnHang(GongChain chain)
        {
            if (!IsRunning || !_started || _carried == null || chain.Hung != null) return;
            SunkenGong g = _carried;
            _carried = null;
            chain.Take(g, 0.8f);
            foreach (GongChain c in _chains) if (c != null) c.ShowGlow(false);
            g.Ring(0.45f, false);   // a soft ring as it settles; he only pauses, uneasy
            _lureReadyAt[g] = Time.time + _lureCooldown * 0.5f;   // still humming: it can't call him straight away
            SetLures(true);
            int i = _gongs.IndexOf(g);
            if (i >= 0 && Save != null) Save.AddChallengeId(GongId(i));
            _done++;
            UpdateCounter();
            PointNavigation();
            Sfx.PlayAt(SfxCue.Correct, chain.Hook.position);
            ChallengeManager.Instance?.ReportPlayerAction();
            ChallengeManager.Instance?.ReportTaskCompleted();   // the last one completes the challenge
        }

        private bool ConsumeMute()
        {
            if (!_muteNext) return false;
            _muteNext = false;
            return true;
        }

        // ───────────────────────── Tambanokano ─────────────────────────

        // ───────────────────────── The lure ─────────────────────────

        /// <summary>Hung gongs can be rung (true) or not (false: she is carrying one, or the game is over).</summary>
        private void SetLures(bool on)
        {
            foreach (GongChain c in _chains)
            {
                if (c == null || c.Hung == null) continue;
                c.Hung.RingRequested = on ? OnLureRequested : (System.Func<SunkenGong, bool, bool>)null;
                c.Hung.SetRingable(on);
            }
        }

        private bool LureReady(SunkenGong g) =>
            IsRunning && _started && _carried == null && g != null && g.Current == SunkenGong.State.Hung
            && (!_lureReadyAt.TryGetValue(g, out float at) || Time.time >= at);

        /// <summary>The Ring prompt (false asks whether it shows; true rings).</summary>
        private bool OnLureRequested(SunkenGong g, bool ring)
        {
            if (!LureReady(g)) return false;
            if (ring) Lure(g);
            return true;
        }

        private void Lure(SunkenGong g)
        {
            g.Ring(1f, false);   // not "heard" as a knock: no DDA error, she meant it
            g.Strike(1f);
            g.Glow(_lureGlow, 1.2f);
            _lureReadyAt[g] = Time.time + _lureCooldown;
            _walker?.Summon(g.transform.position, _lureSeconds);
            ChallengeManager.Instance?.ReportPlayerAction();
        }

        private void OnRang(SunkenGong g, Vector3 at)
        {
            if (!IsRunning || !_started || _walker == null) return;
            if (_walker.Hear(at)) ChallengeManager.Instance?.ReportError();
        }

        private void OnFootfall(Vector3 foot)
        {
            if (!IsRunning || !_started) return;
            PlayerController pc = PlayerController.Instance;
            if (pc == null) return;
            Vector3 me = pc.transform.position;
            float d = Vector3.Distance(foot, me);
            if (d < _shakeRange) CameraController.Instance?.Shake(Mathf.Lerp(0.18f, 0.02f, d / _shakeRange), 0.25f);
            Vector3 across = me - foot; float up = across.y; across.y = 0f;
            if (across.magnitude > _footfallReach || up > _footfallHeight || up < -2f || Time.time - _lastHurt < _hurtCooldown) return;
            _lastHurt = Time.time;
            PlayerHealth health = PlayerHealth.Instance;
            bool harmed = false;
            if (health != null && !health.IsInvulnerable)
            {
                float before = health.Current;
                health.TakeDamage(_footDamage, DamageKind.Contact);
                harmed = health.Current < before;
            }
            Vector3 away = me - foot; away.y = Mathf.Abs(away.y) * 0.3f + 0.5f;
            pc.Knockback(away.normalized, harmed ? 4f : 2f, 0.35f);
            CameraController.Instance?.Shake(harmed ? 0.4f : 0.15f, 0.4f);
        }

        // ───────────────────────── Clams ─────────────────────────

        private void OnAbility(AbilityActivatedEvent e)
        {
            if (e.Ability == AbilityId.Surge) _surgeSerial++;
        }

        private void Update()
        {
            if (!IsRunning || !_started) return;
            PlayerController pc = PlayerController.Instance;
            if (pc == null) return;
            DashLure(pc);
            if (_surgeSerial == _lastSurge) return;
            if (!pc.IsDashing) return;
            _lastSurge = _surgeSerial;
            foreach (GiantClam c in _clams)
            {
                if (c == null || c.Current != GiantClam.State.Silted) continue;
                if (Vector3.Distance(pc.transform.position, c.transform.position) > c.BlastReach + 2f) continue;
                if (c.Blast()) { ChallengeManager.Instance?.ReportPlayerAction(); ChallengeManager.Instance?.ReportCorrectAction(); }
                PointNavigation();
            }
        }

        /// <summary>A Surge dash into a hung gong rings it (once per dash).</summary>
        private void DashLure(PlayerController pc)
        {
            if (!pc.IsDashing || _lureSurge == _surgeSerial || _carried != null) return;
            foreach (GongChain c in _chains)
            {
                SunkenGong g = c != null ? c.Hung : null;
                if (g == null || Vector3.Distance(pc.transform.position, g.transform.position) > _lureDashReach) continue;
                _lureSurge = _surgeSerial;
                if (LureReady(g)) Lure(g);
                return;
            }
        }

        // ───────────────────────── Death ─────────────────────────

        private void OnRespawned(PlayerRespawnedEvent e)
        {
            if (!IsRunning || !_started || _carried == null) return;
            SunkenGong g = _carried;
            _carried = null;
            g.ReturnHome();
            foreach (GongChain c in _chains) if (c != null) c.ShowGlow(false);
            SetLures(true);
            PointNavigation();
        }

        // ───────────────────────── HUD ─────────────────────────

        private void UpdateCounter() => QuestObjectiveUI.Instance?.SetCounter(_done, _total, "Gongs hung: {0} / {1}");

        private void PointNavigation()
        {
            ObjectiveTracker tracker = ObjectiveTracker.Instance;
            if (tracker == null) return;
            var targets = new List<Transform>();
            if (_carried != null)
            {
                foreach (GongChain c in _chains) if (c != null && c.Hung == null) targets.Add(c.Hook);
                tracker.SetObjectiveSet(targets, t => _carried == null || IsChainTaken(t));
                return;
            }
            foreach (SunkenGong g in _gongs)
            {
                if (g == null || g.Current == SunkenGong.State.Hung) continue;
                Transform at = g.transform;
                foreach (GiantClam c in _clams) if (c != null && c.Gong == g && g.Current == SunkenGong.State.Hidden) at = c.transform;
                targets.Add(at);
            }
            tracker.SetObjectiveSet(targets, t => t == null || _carried != null || IsGongDone(t));
        }

        private bool IsChainTaken(Transform hook)
        {
            foreach (GongChain c in _chains) if (c != null && c.Hook == hook) return c.Hung != null;
            return true;
        }

        private bool IsGongDone(Transform t)
        {
            foreach (SunkenGong g in _gongs) if (g != null && g.transform == t) return g.Current != SunkenGong.State.Lying;
            foreach (GiantClam c in _clams) if (c != null && c.transform == t) return c.Current != GiantClam.State.Silted;
            return true;
        }

        // ───────────────────────── Hints ─────────────────────────

        private void OnHint(HintRequestedEvent e)
        {
            if (!IsRunning || !_started) return;
            Sfx.Play(SfxCue.Hint);
            _muteNext = true;
        }

        private void OnSpiritSense(SpiritSenseActivatedEvent e)
        {
            if (!IsRunning || !_started) return;
            foreach (SunkenGong g in _gongs)
                if (g != null && g.Current != SunkenGong.State.Hung) g.Glow(new Color(1f, 0.75f, 0.3f) * 2.2f, _senseSeconds);
            // A gong still shut in a clam can't be seen: the clam's silt glows instead.
            foreach (GiantClam c in _clams)
                if (c != null && c.Current == GiantClam.State.Silted) c.Glow(new Color(1f, 0.75f, 0.3f) * 0.8f, _senseSeconds);
        }

        // ───────────────────────── Finish ─────────────────────────

        private void OnChallengeCompleted(ChallengeCompletedEvent evt)
        {
            if (!IsRunning || evt.ChallengeId != StepId) return;
            Finish();
        }

        private void Finish()
        {
            SetLures(false);   // The Eclipse wires its own rings
            _started = false;
            _carried = null;
            _walker?.GoHome();
            ObjectiveTracker.Instance?.Clear();
            QuestObjectiveUI.Instance?.ClearCounter();
            Complete();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Play-test: hang every gong at once and finish.</summary>
        public void DebugHangAll()
        {
            for (int i = 0; i < Mathf.Min(_gongs.Count, _chains.Count); i++)
            {
                if (Save != null) Save.AddChallengeId(GongId(i));
                HangNow(i);
            }
            if (ChallengeManager.Instance != null && ChallengeManager.Instance.IsChallengeActive) ChallengeManager.Instance.CompleteChallenge(true);
            if (IsRunning) Finish();
        }
#endif

#if UNITY_EDITOR
        public void EditorSetup(List<SunkenGong> gongs, List<GongChain> chains, List<GiantClam> clams, TambanokanoWalker walker, MinigameDifficultyProfile profile)
        {
            _gongs = gongs;
            _chains = chains;
            _clams = clams;
            _walker = walker;
            _profile = profile;
        }
#endif
    }
}
