using System;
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
    /// Hinatuan, game 2: Spring Unblocker (3rd person). Yúmud's springs are buried under fallen rock
    /// out on the cave ledges. Clear the rubble off each vent so clean water rises again.
    ///
    ///  - A Surge dash into a loose block tumbles it away. A dash into a heavy block (or the
    ///    keystone) only loosens it: call the dugong with Tidebond, hook the block (interact) and tow
    ///    it through the narrow rock passage to the dump hollow, where it sinks out of the way.
    ///  - Hooking a block opens a short current lane to the hollow (Bulalakaw's Talawahig Stone
    ///    answering) for about 6 s.
    ///  - The keystone holds the pile up: touching it before every other block is gone drops
    ///    pebbles and resets the whole pile (an error).
    ///  - Crabs and cave shrimp shelter under some blocks beside the pile (a faint glow). Dashing one
    ///    is an error; push around them.
    ///  - A tow that snags on rock, outlasts the dugong's strength, or loses the dugong slides back.
    ///  - Spirit Sense glows the next safe block green and the sheltered ones red for 15 s; the hint
    ///    bulb loosens (or shoves clear) the next safe block.
    ///  - DDA: blocks per pile, share of heavy blocks, passage width, sheltered blocks per pile,
    ///    dugong strength. Each cleared vent is one ChallengeManager task and is saved.
    /// </summary>
    public class SpringUnblockerStep : QuestStep
    {
        [Serializable]
        public class Vent
        {
            public Transform spot;
            public Transform dump;
            [Tooltip("Slot 0 is the keystone (bottom centre); DDA uses the first N.")]
            public List<RubbleBlock> pile = new List<RubbleBlock>();
            [Tooltip("Blocks beside the pile that animals may shelter under; DDA shelters the first N.")]
            public List<RubbleBlock> flank = new List<RubbleBlock>();
            public TideCurrent lane;
            public ParticleSystem spring;
            [Tooltip("Clean water round the vent once it runs (no toxic drain inside; CleanWaterSpring). Off until cleared.")]
            public GameObject clean;
            [Tooltip("Boulders lining the tow passage; children with local x < 0 are the left wall.")]
            public Transform walls;
        }

        [SerializeField] private List<Vent> _vents = new List<Vent>();
        [SerializeField, Min(1f)] private float _surgeShove = 8f;
        [Tooltip("Extra reach beyond a block's radius that counts as dashing into it.")]
        [SerializeField, Min(0f)] private float _reach = 2f;
        [SerializeField, Min(1f)] private float _dumpRadius = 5f;
        [SerializeField, Min(1f)] private float _laneSeconds = 6f;
        [SerializeField, Min(0.2f)] private float _snagSeconds = 1.2f;
        [SerializeField, Min(1f)] private float _senseSeconds = 15f;
        [SerializeField] private Material _ropeMaterial;
        [SerializeField] private ParticleSystem _pebbles;

        [Header("DDA")]
        [SerializeField] private MinigameDifficultyProfile _profile;
        [SerializeField, Min(1)] private int _hintBudget = 2;
        [SerializeField, Min(1f)] private float _expectedSecondsPerVent = 90f;

        private int _total, _done;
        private bool _started, _wasDashing, _heavySaid;
        private int _dashSerial, _lastHandledDash = -1;
        private float _dugongSeconds = 45f;
        private RubbleBlock _towed;
        private Vent _towVent;
        private float _towTime, _stuckTime, _laneUntil;
        private bool _debugTow;
        private float _senseUntil;
        private LineRenderer _rope;

        private static SaveData Save => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
        private string VentId(int i) => $"{StepId}_vent_{i}";
        private bool IsVentSaved(int i) => Save != null && Save.HasChallengeId(VentId(i));

        public RubbleBlock Towed => _towed;
        public IReadOnlyList<Vent> Vents => _vents;
        public int ActiveVents => _total;

        private void Awake()
        {
            foreach (Vent v in _vents)
            {
                if (v.lane != null) v.lane.gameObject.SetActive(false);
                foreach (RubbleBlock b in All(v)) { b.HookRequested = OnHookRequested; b.Riding = IsRiding; }
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ChallengeCompletedEvent>(OnChallengeCompleted);
            EventBus.Subscribe<HintRequestedEvent>(OnHint);
            EventBus.Subscribe<SpiritSenseActivatedEvent>(OnSpiritSense);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ChallengeCompletedEvent>(OnChallengeCompleted);
            EventBus.Unsubscribe<HintRequestedEvent>(OnHint);
            EventBus.Unsubscribe<SpiritSenseActivatedEvent>(OnSpiritSense);
        }

        private int Knob(string key, int fallback) => _profile != null && _profile.Has(key) ? _profile.GetInt(key) : fallback;
        private float Knob(string key, float fallback) => _profile != null && _profile.Has(key) ? _profile.Get(key) : fallback;

        private static IEnumerable<RubbleBlock> All(Vent v)
        {
            foreach (RubbleBlock b in v.pile) if (b != null) yield return b;
            foreach (RubbleBlock b in v.flank) if (b != null) yield return b;
        }

        private static bool IsRiding()
        {
            var tidebond = AbilityController.Instance != null ? AbilityController.Instance.Get<TidebondAbility>(AbilityId.Tidebond) : null;
            return tidebond != null && tidebond.IsRiding;
        }

        // ───────────────────────── Begin / restore ─────────────────────────

        protected override void OnBegin()
        {
            _total = _vents.Count;
            _dugongSeconds = Knob(Level3DifficultyKnobs.DugongStamina, 45f);
            float width = Knob(Level3DifficultyKnobs.TunnelWidth, 5f);
            _done = 0;
            for (int i = 0; i < _vents.Count; i++)
            {
                Vent v = _vents[i];
                SetPassage(v, width);
                if (IsVentSaved(i)) { SetVentCleared(v); _done++; continue; }
                ConfigurePile(v);
            }
            int remaining = _total - _done;
            if (remaining <= 0) { Complete(); return; }

            _started = true;
            _towed = null;
            QuestObjectiveUI.Instance?.SetObjective(DialogueManager.ResolveTokens(ObjectiveText), true);
            UpdateCounter();
            PointNavigation();
            if (_done == 0) CalloutUI.Say(Level3DialogueScripts.Tambanokano, Level3DialogueScripts.CalloutSpringIntro, 7f);

            EventBus.Publish(new ChallengeStartedEvent
            {
                Type = ChallengeType.SpringUnblocker,
                ChallengeId = StepId,
                TaskQuantity = remaining,
                TimeLimit = 0f,
                HintBudget = _hintBudget,
                Perspective = ChallengePerspective.ThirdPerson
            });
            ChallengeManager.Instance?.SetExpectedCompletionTime(remaining * _expectedSecondsPerVent);
            if (_profile != null) ChallengeManager.Instance?.SetExpectedFirstActionTime(_profile.expectedFirstActionSeconds);
        }

        public override void RestoreCompleted()
        {
            foreach (Vent v in _vents) SetVentCleared(v);
        }

        /// <summary>Keystone in slot 0, then the heavy blocks, then the loose ones; animals under the first flank blocks.</summary>
        private void ConfigurePile(Vent v)
        {
            int n = Mathf.Clamp(Knob(Level3DifficultyKnobs.BlocksPerPile, 4), 1, v.pile.Count);
            int heavy = Mathf.RoundToInt((n - 1) * Knob(Level3DifficultyKnobs.HeavyShare, 0.4f));
            int sheltered = Mathf.Clamp(Knob(Level3DifficultyKnobs.ShelteredPerPile, 1), 0, v.flank.Count);
            for (int k = 0; k < v.pile.Count; k++)
            {
                RubbleBlock b = v.pile[k];
                if (b == null) continue;
                if (k >= n) { b.SetCleared(); continue; }
                b.Configure(k == 0 ? RubbleBlock.Kind.Keystone : k <= heavy ? RubbleBlock.Kind.Heavy : RubbleBlock.Kind.Loose, false);
            }
            for (int k = 0; k < v.flank.Count; k++)
            {
                RubbleBlock b = v.flank[k];
                if (b == null) continue;
                if (k < sheltered) b.Configure(RubbleBlock.Kind.Loose, true);
                else b.SetCleared();
            }
            if (v.spring != null) v.spring.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (v.clean != null) v.clean.SetActive(false);
        }

        private void SetVentCleared(Vent v)
        {
            foreach (RubbleBlock b in v.pile) if (b != null) b.SetCleared();
            for (int k = 0; k < v.flank.Count; k++)
            {
                if (v.flank[k] == null) continue;
                int sheltered = Mathf.Clamp(Knob(Level3DifficultyKnobs.ShelteredPerPile, 1), 0, v.flank.Count);
                if (k < sheltered) v.flank[k].Configure(RubbleBlock.Kind.Loose, true); else v.flank[k].SetCleared();
            }
            if (v.spring != null && !v.spring.isPlaying) v.spring.Play();
            if (v.clean != null) v.clean.SetActive(true);
        }

        /// <summary>Moves the passage walls so the gap between them is <paramref name="width"/> metres.</summary>
        private static void SetPassage(Vent v, float width)
        {
            if (v.walls == null) return;
            foreach (Transform stone in v.walls)
            {
                Vector3 p = stone.localPosition;
                float r = stone.localScale.x * 0.5f;
                p.x = Mathf.Sign(p.x) * (width * 0.5f + r * 0.8f);
                stone.localPosition = p;
            }
        }

        private static bool IsVentClear(Vent v)
        {
            foreach (RubbleBlock b in v.pile) if (b != null && b.Current != RubbleBlock.State.Cleared) return false;
            return true;
        }

        private static bool OthersRemain(Vent v, RubbleBlock keystone)
        {
            foreach (RubbleBlock b in v.pile) if (b != null && b != keystone && b.Current != RubbleBlock.State.Cleared) return true;
            return false;
        }

        private Vent VentOf(RubbleBlock block)
        {
            foreach (Vent v in _vents) if (v.pile.Contains(block) || v.flank.Contains(block)) return v;
            return null;
        }

        // ───────────────────────── Dashing ─────────────────────────

        private void Update()
        {
            if (!IsRunning || !_started) return;
            PlayerController pc = PlayerController.Instance;
            if (pc == null) return;

            bool dashing = pc.IsDashing;
            if (dashing && !_wasDashing) _dashSerial++;
            _wasDashing = dashing;
            if (dashing && _lastHandledDash != _dashSerial)
            {
                RubbleBlock hit = BlockInReach(pc.transform.position);
                if (hit != null)
                {
                    _lastHandledDash = _dashSerial;
                    Vector3 dir = pc.Velocity.sqrMagnitude > 0.5f ? pc.Velocity : pc.transform.forward;
                    DashInto(hit, dir);
                }
            }

            if (_towed != null) Tow(pc);
            if (_laneUntil > 0f && Time.time > _laneUntil) { _laneUntil = 0f; foreach (Vent v in _vents) if (v.lane != null) v.lane.gameObject.SetActive(false); }
            if (_senseUntil > 0f && Time.time > _senseUntil) ClearSense();
        }

        private RubbleBlock BlockInReach(Vector3 p)
        {
            RubbleBlock best = null;
            float bestD = float.MaxValue;
            foreach (Vent v in _vents)
                foreach (RubbleBlock b in All(v))
                {
                    if (!b.gameObject.activeInHierarchy || b.Gone || b.Current == RubbleBlock.State.Towed) continue;
                    float d = Vector3.Distance(p, b.transform.position) - b.Radius;
                    if (d <= _reach && d < bestD) { bestD = d; best = b; }
                }
            return best;
        }

        private void DashInto(RubbleBlock b, Vector3 dir)
        {
            Vent v = VentOf(b);
            ChallengeManager.Instance?.ReportPlayerAction();
            if (b.Sheltered) { HitSheltered(b); return; }
            switch (b.BlockKind)
            {
                case RubbleBlock.Kind.Loose:
                    b.Shove(dir, _surgeShove);
                    b.ClearedNow -= OnBlockCleared;
                    b.ClearedNow += OnBlockCleared;
                    Sfx.PlayAt(SfxCue.Correct, b.transform.position);
                    ChallengeManager.Instance?.ReportCorrectAction();
                    break;
                case RubbleBlock.Kind.Keystone when v != null && OthersRemain(v, b):
                    KeystoneError(v);
                    break;
                default:
                    if (b.Current == RubbleBlock.State.InPile)
                    {
                        b.Loosen();
                        Sfx.PlayAt(SfxCue.Correct, b.transform.position);
                        if (!_heavySaid) { _heavySaid = true; CalloutUI.Say(Level3DialogueScripts.Tambanokano, Level3DialogueScripts.CalloutSpringHeavy, 5f); }
                    }
                    else b.Wobble();
                    break;
            }
        }

        private void HitSheltered(RubbleBlock b)
        {
            b.Wobble();
            ChallengeManager.Instance?.ReportError();
            Sfx.PlayAt(SfxCue.Wrong, b.transform.position);
            CalloutUI.Say(Level3DialogueScripts.Tambanokano, Level3DialogueScripts.CalloutSpringSheltered, 4f);
        }

        private void KeystoneError(Vent v)
        {
            ChallengeManager.Instance?.ReportError();
            Sfx.PlayAt(SfxCue.Wrong, v.spot.position);
            if (_pebbles != null) { _pebbles.transform.position = v.spot.position + Vector3.up * 4f; _pebbles.Play(); }
            if (_towed != null && _towVent == v) Release();
            ConfigurePile(v);
            CalloutUI.Say(Level3DialogueScripts.Tambanokano, Level3DialogueScripts.CalloutSpringKeystone, 5f);
        }

        // ───────────────────────── Towing ─────────────────────────

        private void OnHookRequested(RubbleBlock b)
        {
            if (!IsRunning || !_started || _towed != null) return;
            if (!IsRiding()) { CalloutUI.Say(Level3DialogueScripts.Tambanokano, Level3DialogueScripts.CalloutSpringHeavy, 4f); return; }
            Hook(b, false);
        }

        private bool Hook(RubbleBlock b, bool debug)
        {
            Vent v = VentOf(b);
            if (v == null || b.Current != RubbleBlock.State.Loosened) return false;
            if (b.BlockKind == RubbleBlock.Kind.Keystone && OthersRemain(v, b)) { KeystoneError(v); return false; }
            _towed = b;
            _towVent = v;
            _towTime = 0f;
            _stuckTime = 0f;
            _debugTow = debug;
            b.StartTow();
            ChallengeManager.Instance?.ReportPlayerAction();
            Sfx.PlayAt(SfxCue.Correct, b.transform.position);
            if (v.lane != null)
            {
                v.lane.gameObject.SetActive(true);
                _laneUntil = Time.time + _laneSeconds;
                CalloutUI.Say(Level3DialogueScripts.Tambanokano, Level3DialogueScripts.CalloutSpringCurrent, 3.5f);
            }
            ObjectiveTracker.Instance?.SetObjective(v.dump);
            EnsureRope().enabled = true;
            return true;
        }

        private void Tow(PlayerController pc)
        {
            RubbleBlock b = _towed;
            _towTime += Time.deltaTime;
            if (!_debugTow && !IsRiding()) { SlideBack(Level3DialogueScripts.CalloutSpringTired); return; }
            if (_towTime > _dugongSeconds) { SlideBack(Level3DialogueScripts.CalloutSpringTired); return; }

            // On a rope: the dugong lifts the block to the diver's height and it trails behind at a
            // fixed length, whichever way the diver faces.
            Vector3 fromDiver = b.transform.position - pc.transform.position;
            fromDiver.y = 0f;
            if (fromDiver.sqrMagnitude < 0.01f) fromDiver = -pc.transform.forward;
            Vector3 target = pc.transform.position + fromDiver.normalized * (b.Radius + 2.6f) + Vector3.down * 0.4f;
            float step = Mathf.Max(4f, Vector3.Distance(b.transform.position, target) * 4f) * Time.deltaTime;
            Vector3 next = Vector3.MoveTowards(b.transform.position, target, step);
            float r = b.Radius * 0.6f;
            if (!Blocked(next, r)) { _stuckTime = 0f; b.transform.position = next; }
            else
            {
                // Scrape over or round a small rock before calling it a snag.
                Vector3 over = next + Vector3.up * Mathf.Max(0.3f, step);
                Vector3 lift = b.transform.position + Vector3.up * Mathf.Max(0.3f, step);
                if (!Blocked(over, r)) { _stuckTime = 0f; b.transform.position = over; }
                else if (!Blocked(lift, r)) { _stuckTime += Time.deltaTime * 0.5f; b.transform.position = lift; }
                else _stuckTime += Time.deltaTime;
            }
            if (_stuckTime > _snagSeconds || Vector3.Distance(b.transform.position, pc.transform.position) > 12f) { SlideBack(Level3DialogueScripts.CalloutSpringSnagged); return; }

            if (_rope != null) { _rope.SetPosition(0, b.transform.position); _rope.SetPosition(1, pc.transform.position); }

            Vector3 d = b.transform.position - _towVent.dump.position;
            float up = Mathf.Abs(d.y);
            d.y = 0f;
            if (d.magnitude <= _dumpRadius && up < 7f) Deliver();
        }

        /// <summary>Rock in the way (not the diver, the dugong, other rubble, or the level's bounding planes).</summary>
        private static bool Blocked(Vector3 at, float radius)
        {
            foreach (Collider c in Physics.OverlapSphere(at, radius, ~0, QueryTriggerInteraction.Ignore))
            {
                if (c.GetComponentInParent<PlayerController>() != null) continue;
                if (c.GetComponentInParent<DugongCompanion>() != null) continue;
                if (c.GetComponentInParent<RubbleBlock>() != null) continue;
                if (c.name.EndsWith("_Barrier")) continue;
                return true;
            }
            return false;
        }

        private void Deliver()
        {
            RubbleBlock b = _towed;
            Vent v = _towVent;
            Release();
            b.ClearedNow -= OnBlockCleared;
            b.ClearedNow += OnBlockCleared;
            b.SinkInto(v.dump.position);
            Sfx.PlayAt(SfxCue.Correct, v.dump.position);
            ChallengeManager.Instance?.ReportCorrectAction();
            PointNavigation();
        }

        /// <summary>Why the last tow slid back (for the play-test log).</summary>
        public string LastSlideBack { get; private set; }

        private void SlideBack(string why)
        {
            RubbleBlock b = _towed;
            LastSlideBack = $"{b.name}: {why} (after {_towTime:F1} s, block at {b.transform.position:F0})";
            Release();
            b.ResetHome(true);
            CalloutUI.Say(Level3DialogueScripts.Tambanokano, why, 4f);
            PointNavigation();
        }

        private void Release()
        {
            _towed = null;
            _towVent = null;
            _debugTow = false;
            if (_rope != null) _rope.enabled = false;
        }

        private LineRenderer EnsureRope()
        {
            if (_rope != null) return _rope;
            var go = new GameObject("TowRope");
            go.transform.SetParent(transform, false);
            _rope = go.AddComponent<LineRenderer>();
            _rope.useWorldSpace = true;
            _rope.positionCount = 2;
            _rope.widthMultiplier = 0.12f;
            _rope.startColor = _rope.endColor = new Color(0.75f, 0.65f, 0.45f, 1f);
            _rope.sharedMaterial = _ropeMaterial;
            _rope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return _rope;
        }

        // ───────────────────────── Vents ─────────────────────────

        private void OnBlockCleared(RubbleBlock b)
        {
            b.ClearedNow -= OnBlockCleared;
            if (!IsRunning || !_started) return;
            Vent v = VentOf(b);
            if (v == null || !IsVentClear(v)) return;
            int i = _vents.IndexOf(v);
            if (IsVentSaved(i)) return;
            if (Save != null) Save.AddChallengeId(VentId(i));
            if (v.spring != null) v.spring.Play();
            if (v.clean != null) v.clean.SetActive(true);
            _done++;
            UpdateCounter();
            PointNavigation();
            Sfx.PlayAt(SfxCue.Correct, v.spot.position);
            CalloutUI.Say(Level3DialogueScripts.Tambanokano, Level3DialogueScripts.CalloutSpringVent(_total - _done), 4.5f);
            ChallengeManager.Instance?.ReportTaskCompleted();   // the last one completes the challenge
        }

        private void UpdateCounter() => QuestObjectiveUI.Instance?.SetCounter(_done, _total, "Springs cleared: {0} / {1}");

        private void PointNavigation()
        {
            ObjectiveTracker tracker = ObjectiveTracker.Instance;
            if (tracker == null || _towed != null) return;
            var targets = new List<Transform>();
            for (int i = 0; i < _vents.Count; i++) if (!IsVentSaved(i) && !IsVentClear(_vents[i])) targets.Add(_vents[i].spot);
            tracker.SetObjectiveSet(targets, t =>
            {
                if (t == null) return true;
                foreach (Vent v in _vents) if (v.spot == t) return IsVentClear(v);
                return true;
            });
        }

        /// <summary>The block to move next at this vent: a loose one first, then a heavy one, the keystone last.</summary>
        private static RubbleBlock NextSafe(Vent v)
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

        private Vent NearestOpenVent(Vector3 p)
        {
            Vent best = null;
            float bestD = float.MaxValue;
            foreach (Vent v in _vents)
            {
                if (IsVentClear(v)) continue;
                float d = Vector3.Distance(p, v.spot.position);
                if (d < bestD) { bestD = d; best = v; }
            }
            return best;
        }

        // ───────────────────────── Hints ─────────────────────────

        private void OnHint(HintRequestedEvent e)
        {
            if (!IsRunning || !_started) return;
            Sfx.Play(SfxCue.Hint);
            PlayerController pc = PlayerController.Instance;
            Vent v = NearestOpenVent(pc != null ? pc.transform.position : transform.position);
            RubbleBlock b = v != null ? NextSafe(v) : null;
            if (b == null) return;
            if (b.BlockKind == RubbleBlock.Kind.Loose)
            {
                Vector3 away = b.transform.position - v.spot.position;
                DashInto(b, away.sqrMagnitude > 0.01f ? away : Vector3.forward);
            }
            else if (b.Current == RubbleBlock.State.InPile) b.Loosen();
        }

        private void OnSpiritSense(SpiritSenseActivatedEvent e)
        {
            if (!IsRunning || !_started) return;
            _senseUntil = Time.time + _senseSeconds;
            foreach (Vent v in _vents)
            {
                RubbleBlock next = NextSafe(v);
                if (next != null) next.Glow(new Color(0.3f, 1f, 0.45f) * 1.8f);
                foreach (RubbleBlock b in v.flank) if (b != null && b.Sheltered && b.gameObject.activeInHierarchy) b.Glow(new Color(1f, 0.25f, 0.2f) * 1.8f);
            }
        }

        private void ClearSense()
        {
            _senseUntil = 0f;
            foreach (Vent v in _vents) foreach (RubbleBlock b in All(v)) b.ClearGlow();
        }

        // ───────────────────────── Finish ─────────────────────────

        private void OnChallengeCompleted(ChallengeCompletedEvent evt)
        {
            if (!IsRunning || evt.ChallengeId != StepId) return;
            Finish();
        }

        private void Finish()
        {
            _started = false;
            if (_towed != null) Release();
            ClearSense();
            foreach (Vent v in _vents) if (v.lane != null) v.lane.gameObject.SetActive(false);
            ObjectiveTracker.Instance?.Clear();
            QuestObjectiveUI.Instance?.ClearCounter();
            Complete();
        }

        private void DebugForceComplete()
        {
            for (int i = 0; i < _vents.Count; i++)
            {
                if (Save != null) Save.AddChallengeId(VentId(i));
                SetVentCleared(_vents[i]);
            }
            if (ChallengeManager.Instance != null && ChallengeManager.Instance.IsChallengeActive) ChallengeManager.Instance.CompleteChallenge(true);
            if (IsRunning) Finish();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Play-test driver: hook a loosened block without the dugong (when Tidebond can't be called).</summary>
        public bool DebugHook(RubbleBlock b) => _towed == null && Hook(b, true);
#endif

#if UNITY_EDITOR
        public void EditorSetup(List<Vent> vents, Material rope, ParticleSystem pebbles, MinigameDifficultyProfile profile)
        {
            _vents = vents;
            _ropeMaterial = rope;
            _pebbles = pebbles;
            _profile = profile;
        }
#endif
    }
}
