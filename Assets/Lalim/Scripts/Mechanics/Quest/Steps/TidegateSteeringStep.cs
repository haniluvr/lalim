using System.Collections.Generic;
using UnityEngine;
using Lalim.Challenges.Mindanao;
using Lalim.Core;
using Lalim.DDA;
using Lalim.UI;

namespace Lalim.Mechanics.Quest
{
    /// <summary>
    /// City of Mati, game 1: Tidegate Steering (3rd person). The tide comes in from the sea inlet;
    /// stone tide-gates on pivots bend it. Each gate sends its stream the way its arrow points; when
    /// every gate points at the next, one unbroken stream runs from the inlet into Tambanokano's
    /// clogged tide-hole and flushes it. Streams carry the diver (they're Moontide currents, shown
    /// for this game), so ride one to the next gate, turn it, and ride on.
    ///
    ///  - A stream from a gate that points nowhere just fizzles out. Three fizzles in a row and the
    ///    next gate's arrow glows the right way for a while.
    ///  - Every so often the tide turns and every stream runs backward for a few seconds.
    ///  - Drift jams a misaligned gate now and then; a Surge dash knocks it clear (and a Surge into a
    ///    free gate turns it, like interact).
    ///  - Spirit Sense glows every arrow the right way for 15 s; the hint bulb sets the next gate.
    ///  - DDA: gate count, tide-turn interval and length, jams per minute, stream speed.
    ///  Nothing here harms the diver.
    /// </summary>
    public class TidegateSteeringStep : QuestStep
    {
        [SerializeField] private Transform _inlet;
        [SerializeField] private Transform _hole;
        [Tooltip("In order from the inlet; DDA uses the first N.")]
        [SerializeField] private List<TideGate> _gates = new List<TideGate>();
        [Tooltip("One per segment: inlet→gate 1, gate 1→gate 2, … , last gate→hole (Count = gates + 1).")]
        [SerializeField] private List<TideCurrent> _streams = new List<TideCurrent>();
        [SerializeField, Min(2f)] private float _fizzleMetres = 14f;
        [SerializeField, Min(1f)] private float _surgeReach = 4f;
        [SerializeField] private ParticleSystem _flush;

        [Header("DDA")]
        [SerializeField] private MinigameDifficultyProfile _profile;
        [SerializeField, Min(1)] private int _hintBudget = 2;
        [SerializeField, Min(1f)] private float _expectedSeconds = 150f;

        private int _count;
        private bool _started;
        private bool _reversed;
        private float _nextTurn, _turnEnds;
        private bool _warned;
        private float _nextJam;
        private int _fizzles;
        private float _senseUntil, _glowUntil;
        private TideGate _glowGate;
        private bool _wasDashing;
        private readonly HashSet<TideGate> _hitThisDash = new HashSet<TideGate>();

        private static readonly Color Right = new Color(0.4f, 1f, 0.6f);

        private void Awake()
        {
            // No tide until the game starts (or a save restores it finished).
            foreach (TideCurrent s in _streams) if (s != null) s.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            foreach (TideGate g in _gates) if (g != null) g.Turned += OnTurned;
            EventBus.Subscribe<ChallengeCompletedEvent>(OnChallengeCompleted);
            EventBus.Subscribe<HintRequestedEvent>(OnHint);
            EventBus.Subscribe<SpiritSenseActivatedEvent>(OnSpiritSense);
        }

        private void OnDisable()
        {
            foreach (TideGate g in _gates) if (g != null) g.Turned -= OnTurned;
            EventBus.Unsubscribe<ChallengeCompletedEvent>(OnChallengeCompleted);
            EventBus.Unsubscribe<HintRequestedEvent>(OnHint);
            EventBus.Unsubscribe<SpiritSenseActivatedEvent>(OnSpiritSense);
        }

        private int Knob(string key, int fallback) => _profile != null && _profile.Has(key) ? _profile.GetInt(key) : fallback;
        private float Knob(string key, float fallback) => _profile != null && _profile.Has(key) ? _profile.Get(key) : fallback;

        private Vector3 Node(int i) => i < 0 ? _inlet.position : i >= _count ? _hole.position : _gates[i].transform.position;

        // ───────────────────────── Begin / restore ─────────────────────────

        protected override void OnBegin()
        {
            _count = Mathf.Clamp(Knob(Level3DifficultyKnobs.Gates, 3), 1, _gates.Count);
            float speed = Knob(Level3DifficultyKnobs.StreamSpeed, 1f);
            for (int i = 0; i < _gates.Count; i++)
            {
                TideGate g = _gates[i];
                g.SetActiveGate(i < _count);
                if (i >= _count) continue;
                int right = g.NotchToward(Node(i + 1) - g.transform.position);
                int start = right + 2 + (i * 3) % (g.Notches - 3);   // always wrong, never the same offset twice in a row
                g.Configure(right, start);
            }
            for (int i = 0; i < _streams.Count; i++) if (_streams[i] != null) _streams[i].SetSpeedScale(speed);

            _started = true;
            _reversed = false;
            _fizzles = 0;
            _nextTurn = Time.time + Knob(Level3DifficultyKnobs.TideTurnEvery, 22f);
            float jams = Knob(Level3DifficultyKnobs.JamsPerMinute, 1f);
            _nextJam = jams > 0f ? Time.time + 60f / jams : float.MaxValue;
            UpdateStreams();
            QuestObjectiveUI.Instance?.SetObjective(DialogueManager.ResolveTokens(ObjectiveText), true);
            UpdateCounter();
            PointAtFrontier();

            EventBus.Publish(new ChallengeStartedEvent
            {
                Type = ChallengeType.TidegateSteering,
                ChallengeId = StepId,
                TaskQuantity = 1,
                TimeLimit = 0f,
                HintBudget = _hintBudget,
                Perspective = ChallengePerspective.ThirdPerson
            });
            ChallengeManager.Instance?.SetExpectedCompletionTime(_profile != null ? _profile.expectedSeconds : _expectedSeconds);
            if (_profile != null) ChallengeManager.Instance?.SetExpectedFirstActionTime(_profile.expectedFirstActionSeconds);
        }

        public override void RestoreCompleted()
        {
            _count = Mathf.Clamp(Knob(Level3DifficultyKnobs.Gates, 3), 1, _gates.Count);
            for (int i = 0; i < _gates.Count; i++)
            {
                _gates[i].SetActiveGate(i < _count);
                if (i < _count) { int right = _gates[i].NotchToward(Node(i + 1) - _gates[i].transform.position); _gates[i].Configure(right, right); }
            }
            _reversed = false;
            UpdateStreams();
        }

        // ───────────────────────── Streams ─────────────────────────

        /// <summary>The first gate that doesn't point at the next node (or _count when they all do).</summary>
        private int Frontier()
        {
            for (int i = 0; i < _count; i++) if (!_gates[i].Aligned) return i;
            return _count;
        }

        private int AlignedCount()
        {
            int n = 0;
            for (int i = 0; i < _count; i++) if (_gates[i].Aligned) n++;
            return n;
        }

        /// <summary>
        /// The tide runs inlet → gate 1 always; from each gate it runs where the arrow points. Past
        /// the first gate that points nowhere, nothing flows (it fizzled there).
        /// </summary>
        private void UpdateStreams()
        {
            int frontier = Frontier();
            for (int s = 0; s < _streams.Count; s++)
            {
                TideCurrent stream = _streams[s];
                if (stream == null) continue;
                // Stream s leaves node s-1 (the inlet for s = 0).
                bool reached = s == 0 || s - 1 <= frontier;
                bool used = s <= _count;
                if (!used || !reached) { stream.gameObject.SetActive(false); continue; }
                Vector3 a = Node(s - 1);
                Vector3 b;
                if (s == 0) b = Node(0);
                else
                {
                    TideGate from = _gates[s - 1];
                    b = from.Aligned ? Node(s) : a + from.Direction * _fizzleMetres;
                }
                Vector3 mid = Vector3.Lerp(a, b, 0.5f);
                var nodes = new List<Vector3> { a + (b - a).normalized * 2.5f, mid, b };
                if (_reversed) nodes.Reverse();
                stream.gameObject.SetActive(true);
                stream.SetPath(nodes);
            }
            if (_flush != null)
            {
                bool through = frontier >= _count && !_reversed;
                if (through && !_flush.isPlaying) _flush.Play();
                else if (!through && _flush.isPlaying) _flush.Stop();
            }
        }

        private void OnTurned(TideGate gate)
        {
            if (!IsRunning || !_started) return;
            ChallengeManager.Instance?.ReportPlayerAction();
            int index = _gates.IndexOf(gate);
            UpdateStreams();
            UpdateCounter();
            if (gate.Aligned)
            {
                _fizzles = 0;
                ChallengeManager.Instance?.ReportCorrectAction();
                Sfx.PlayAt(SfxCue.Correct, gate.transform.position);
                PointAtFrontier();
                if (Frontier() >= _count) Flushed();
            }
            else if (index == Frontier())
            {
                // The stream from the gate it reached runs off into nothing.
                if (++_fizzles >= 3)
                {
                    _fizzles = 0;
                    Glow(gate, 10f);
                    CalloutUI.Say(Level3DialogueScripts.Yumud, Level3DialogueScripts.CalloutTideFizzles, 4.5f);
                }
            }
        }

        private void Flushed()
        {
            _started = false;
            UpdateStreams();
            CalloutUI.Say(Level3DialogueScripts.Yumud, Level3DialogueScripts.CalloutTideFlushed, 5f);
            ChallengeManager.Instance?.ReportTaskCompleted();   // completes the challenge
        }

        private void UpdateCounter() => QuestObjectiveUI.Instance?.SetCounter(AlignedCount(), _count, "Gates set: {0} / {1}");

        private void PointAtFrontier()
        {
            int f = Frontier();
            ObjectiveTracker.Instance?.SetObjective(f < _count ? _gates[f].transform : _hole);
        }

        // ───────────────────────── Tide turns, jams, Surge ─────────────────────────

        private void Update()
        {
            if (!IsRunning || !_started) return;
            float now = Time.time;

            // The tide turns: a warning, then every stream runs backward for a while.
            if (!_reversed && !_warned && now >= _nextTurn - 2.5f)
            {
                _warned = true;
                CalloutUI.Say(Level3DialogueScripts.Yumud, Level3DialogueScripts.CalloutTideTurning, 2.5f);
            }
            if (!_reversed && now >= _nextTurn)
            {
                _reversed = true;
                _turnEnds = now + Knob(Level3DifficultyKnobs.TideTurnLasts, 6f);
                UpdateStreams();
            }
            else if (_reversed && now >= _turnEnds)
            {
                _reversed = false;
                _warned = false;
                _nextTurn = now + Knob(Level3DifficultyKnobs.TideTurnEvery, 22f);
                UpdateStreams();
            }

            // Drift jams a misaligned gate (one at a time).
            if (now >= _nextJam)
            {
                float jams = Knob(Level3DifficultyKnobs.JamsPerMinute, 1f);
                _nextJam = jams > 0f ? now + 60f / jams : float.MaxValue;
                bool anyJammed = false;
                foreach (TideGate g in _gates) if (g.Jammed) anyJammed = true;
                if (!anyJammed)
                {
                    int f = Frontier();
                    if (f < _count) _gates[f].SetJammed(true);
                }
            }

            // Surge into a gate: knocks a jam clear, or turns a free gate one notch.
            PlayerController pc = PlayerController.Instance;
            if (pc != null)
            {
                bool dashing = pc.IsDashing;
                if (dashing && !_wasDashing) _hitThisDash.Clear();
                _wasDashing = dashing;
                if (dashing)
                {
                    for (int i = 0; i < _count; i++)
                    {
                        TideGate g = _gates[i];
                        if (_hitThisDash.Contains(g) || Vector3.Distance(pc.transform.position, g.transform.position) > _surgeReach) continue;
                        _hitThisDash.Add(g);
                        if (g.Jammed) { g.SetJammed(false); Sfx.PlayAt(SfxCue.Correct, g.transform.position); ChallengeManager.Instance?.ReportPlayerAction(); }
                        else g.Turn();
                    }
                }
            }

            if (_glowGate != null && now >= _glowUntil) { _glowGate.ClearGlow(); _glowGate = null; }
            if (_senseUntil > 0f && now >= _senseUntil) { _senseUntil = 0f; foreach (TideGate g in _gates) g.ClearGlow(); }
        }

        private void Glow(TideGate gate, float seconds)
        {
            if (_glowGate != null) _glowGate.ClearGlow();
            _glowGate = gate;
            _glowUntil = Time.time + seconds;
            gate.Glow(Right);
        }

        // ───────────────────────── Hints ─────────────────────────

        private void OnHint(HintRequestedEvent e)
        {
            if (!IsRunning || !_started) return;
            Sfx.Play(SfxCue.Hint);
            int f = Frontier();
            if (f >= _count) return;
            TideGate g = _gates[f];
            g.SetJammed(false);
            g.SetNotch(g.CorrectNotch, animate: true);
            OnTurned(g);
        }

        private void OnSpiritSense(SpiritSenseActivatedEvent e)
        {
            if (!IsRunning || !_started) return;
            _senseUntil = Time.time + 15f;
            for (int i = 0; i < _count; i++) _gates[i].Glow(_gates[i].Aligned ? Right : new Color(1f, 0.85f, 0.3f));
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
            foreach (TideGate g in _gates) { g.ClearGlow(); g.SetJammed(false); }
            ObjectiveTracker.Instance?.Clear();
            QuestObjectiveUI.Instance?.ClearCounter();
            Complete();
        }

        private void DebugForceComplete()
        {
            for (int i = 0; i < _count; i++) { _gates[i].SetJammed(false); _gates[i].SetNotch(_gates[i].CorrectNotch, false); }
            _reversed = false;
            UpdateStreams();
            if (ChallengeManager.Instance != null && ChallengeManager.Instance.IsChallengeActive) ChallengeManager.Instance.CompleteChallenge(true);
            if (IsRunning) Finish();
        }

#if UNITY_EDITOR
        public void EditorSetup(Transform inlet, Transform hole, List<TideGate> gates, List<TideCurrent> streams, ParticleSystem flush, MinigameDifficultyProfile profile)
        {
            _inlet = inlet;
            _hole = hole;
            _gates = gates;
            _streams = streams;
            _flush = flush;
            _profile = profile;
        }
#endif
    }
}
