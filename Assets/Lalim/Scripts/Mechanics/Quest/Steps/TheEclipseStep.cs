using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Lalim.Abilities;
using Lalim.Challenges.Mindanao;
using Lalim.Core;
using Lalim.DDA;
using Lalim.Mechanics.Branch;
using Lalim.UI;

namespace Lalim.Mechanics.Quest
{
    /// <summary>
    /// Hinatuan, game 2: The Eclipse (3rd person; Level 3 Zone 2, 2026-11-28). The six gongs hang on the Oracle's chains
    /// again; night falls, the full Moon fills the skylight over the Oracle, and Tambanokano climbs the moonlight up the
    /// middle of the ring to reach her: the eclipse of his legend. Ring the gongs the way the people once did, to bring
    /// him home.
    ///
    ///  - He faces one side of the ring at a time, reaching up. Ring the gong on that side (a Surge dash into it, or
    ///    "Ring") and he flinches and sinks a step, then turns to another side. A gong behind him does nothing. He also
    ///    turns by himself every few seconds. Drive him all the way down into his hole to clear a stage; he rises again
    ///    for the next, turning faster.
    ///  - His claws sweep the water in front of him: his eye flickers with lightning and the water to be swept glows red,
    ///    then the claws cross it. Caught: HP and a shove (the Bubble Barrier takes one). The higher he climbs, the
    ///    higher his claws reach: low, they sweep under the gongs; high, right across them.
    ///  - Every eighth of his climb sends a tide surge round the ring that pushes her off her line.
    ///  - If he reaches the Moon it goes dark (the eclipse): an error, and the stage starts over.
    ///  - A climb meter at the top of the screen shows how high he is. The compass points at the gong he faces.
    ///  - Hint bulb: rings the gong he faces for you. Spirit Sense: that gong glows (15 s, following his turns).
    ///  - DDA: stages, climb speed, how soon he turns, the claw warning, claw damage, surge strength.
    ///    Each stage is one ChallengeManager task.
    /// </summary>
    public class TheEclipseStep : QuestStep
    {
        private enum Phase { Idle, Intro, Rising, Climbing, StageClear, Eclipsed, Ending }
        private enum Claw { Rest, Warn, Strike }

        [SerializeField] private List<GongChain> _chains = new List<GongChain>();
        [SerializeField] private TambanokanoWalker _walker;
        [SerializeField] private StatueDialogueRouter _router;
        [SerializeField] private EclipseSky _sky;
        [Tooltip("Where the diver waits as the Moon rises (and comes back to after a respawn): outside the ring, facing in.")]
        [SerializeField] private Transform _staging;

        [Header("The climb")]
        [SerializeField] private Vector3 _centre = new Vector3(1700f, -80f, 400.5f);
        [SerializeField] private float _floorY = -80f;
        [SerializeField] private float _topY = -34f;
        [Tooltip("His hole under the Oracle: low enough that none of him shows.")]
        [SerializeField] private float _holeY = -96f;
        [SerializeField, Range(0f, 1f)] private float _stageStart = 0.3f;
        [SerializeField, Range(0.05f, 0.6f)] private float _ringSink = 0.28f;
        [Tooltip("Seconds from the floor to the Moon at climb speed 1.")]
        [SerializeField, Min(5f)] private float _climbSeconds = 55f;
        [SerializeField, Range(0f, 60f)] private float _rearDegrees = 28f;
        [SerializeField, Min(5f)] private float _turnDegreesPerSecond = 55f;
        [SerializeField, Min(0.5f)] private float _riseSpeed = 5f;

        [Header("Claws")]
        [SerializeField, Min(0f)] private float _clawInner = 5f;
        [SerializeField, Min(1f)] private float _clawOuter = 26f;
        [SerializeField, Range(10f, 90f)] private float _clawHalfAngle = 50f;
        [SerializeField, Min(1f)] private float _clawHalfHeight = 7f;
        [SerializeField, Min(0.1f)] private float _strikeSeconds = 0.5f;
        [Tooltip("Seconds between claw sweeps (random in this range; shorter each stage).")]
        [SerializeField] private Vector2 _clawRest = new Vector2(3f, 5f);

        [Header("Gongs")]
        [SerializeField, Min(1f)] private float _dashRingReach = 3.6f;
        [SerializeField, Min(1f)] private float _senseSeconds = 15f;

        [Header("DDA")]
        [SerializeField] private MinigameDifficultyProfile _profile;
        [SerializeField, Min(1)] private int _hintBudget = 2;

        [Header("Quest text (the goal only; how to play is in the bridge lines, 2026-11-28)")]
        [SerializeField, TextArea] private string _text = "Ring the gongs to bring Tambanokano home.";

        private Phase _phase = Phase.Idle;
        private Claw _claw = Claw.Rest;
        private int _stage, _stages, _side, _lastSurge;
        private float _climb, _bodyY, _yaw, _yawTarget, _flinch, _sweep, _phaseUntil;
        private float _nextTurnAt, _clawAt, _clawEnd, _senseUntil;
        private float _climbMul = 1f, _turnSeconds = 7f, _warnSeconds = 1f, _clawDamage = 12f, _surge = 1f;
        private bool _clawHit, _introDone, _challengeOn;
        private readonly Dictionary<SunkenGong, float> _lastRing = new Dictionary<SunkenGong, float>();
        private ClimbMeter _meter;

        public float Climb => _climb;
        public int Stage => _stage;
        public int FacingSide => _side;
        public IReadOnlyList<GongChain> Chains => _chains;
        public bool Playing => IsRunning && _phase == Phase.Climbing;

        private int Knob(string key, int fallback) => _profile != null && _profile.Has(key) ? _profile.GetInt(key) : fallback;
        private float Knob(string key, float fallback) => _profile != null && _profile.Has(key) ? _profile.Get(key) : fallback;
        private float StageFactor => Mathf.Max(0.55f, 1f - 0.15f * (_stage - 1));

        private void OnEnable()
        {
            EventBus.Subscribe<ChallengeCompletedEvent>(OnChallengeCompleted);
            EventBus.Subscribe<HintRequestedEvent>(OnHint);
            EventBus.Subscribe<SpiritSenseActivatedEvent>(OnSpiritSense);
            EventBus.Subscribe<PlayerRespawnedEvent>(OnRespawned);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ChallengeCompletedEvent>(OnChallengeCompleted);
            EventBus.Unsubscribe<HintRequestedEvent>(OnHint);
            EventBus.Unsubscribe<SpiritSenseActivatedEvent>(OnSpiritSense);
            EventBus.Unsubscribe<PlayerRespawnedEvent>(OnRespawned);
            if (_meter != null) Destroy(_meter.gameObject);
        }

        // ───────────────────────── Begin ─────────────────────────

        protected override void OnBegin()
        {
            _stages = Mathf.Max(1, Knob(Level3DifficultyKnobs.EclipseStages, 3));
            _climbMul = Mathf.Max(0.2f, Knob(Level3DifficultyKnobs.ClimbSpeed, 1f));
            _turnSeconds = Mathf.Max(2f, Knob(Level3DifficultyKnobs.TurnSeconds, 7f));
            _warnSeconds = Mathf.Max(0.3f, Knob(Level3DifficultyKnobs.ClawWarnSeconds, 1f));
            _clawDamage = Knob(Level3DifficultyKnobs.ClawDamage, 12f);
            _surge = Knob(Level3DifficultyKnobs.SurgeStrength, 1f);
            _stage = 1;
            _challengeOn = false;
            foreach (GongChain c in _chains)
            {
                if (c == null || c.Hung == null) continue;
                c.Hung.RingRequested = OnRingRequested;
                c.Hung.SetRingable(true);
            }
            StartCoroutine(Intro());
        }

        private IEnumerator Intro()
        {
            _phase = Phase.Intro;
            ScreenFader fader = ScreenFader.Instance;
            if (fader != null) yield return fader.FadeOut(0.6f);

            // He waits in his hole, facing her side of the ring; she waits outside it.
            _walker?.Hold();
            _side = NearestSide(_staging != null ? _staging.position : _centre + Vector3.left * 30f);
            _yaw = _yawTarget = YawOf(_side);
            _climb = _stageStart;
            _bodyY = _holeY;
            _flinch = _sweep = 0f;
            ApplyPose(0f);
            PlaceDiver();
            CameraController.Instance?.SetExtraDistance(this, 5f);
            _sky?.Night(true);
            if (_meter == null) _meter = ClimbMeter.Create();
            _meter.Set(_stageStart);

            if (fader != null) yield return fader.FadeIn(0.8f);

            // The bridge: the Moon rises and he begins to climb (Lola remembers the last moon-eater she met).
            _introDone = false;
            int circle = BranchChoices.Get(SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null, BranchId.MoonEater);
            List<DialogueLine> lines = Level3DialogueScripts.TambanokanoEclipse(circle);
            yield return new WaitForSeconds(1.2f);
            if (_router != null) _router.PlayLines(lines, () => _introDone = true);
            else _introDone = true;
            while (!_introDone || Mathf.Abs(_bodyY - ClimbY(_stageStart)) > 0.5f) yield return null;
            StartGame();
        }

        private void StartGame()
        {
            _phase = Phase.Climbing;
            _challengeOn = true;
            _lastSurge = Mathf.FloorToInt(_climb * 8f);
            _nextTurnAt = Time.time + _turnSeconds;
            _clawAt = Time.time + 2.5f;
            _claw = Claw.Rest;
            _meter?.Show(true);
            QuestObjectiveUI.Instance?.SetObjective(DialogueManager.ResolveTokens(_text), true);
            QuestObjectiveUI.Instance?.SetCounter(_stage, _stages);
            PointAtFacing();
            Sfx.Play(SfxCue.MinigameStart);
            EventBus.Publish(new ChallengeStartedEvent
            {
                Type = ChallengeType.TheEclipse,
                ChallengeId = StepId,
                TaskQuantity = _stages,
                TimeLimit = 0f,
                HintBudget = _hintBudget,
                Perspective = ChallengePerspective.ThirdPerson
            });
            if (_profile != null)
            {
                ChallengeManager.Instance?.SetExpectedCompletionTime(_profile.expectedSeconds);
                ChallengeManager.Instance?.SetExpectedFirstActionTime(_profile.expectedFirstActionSeconds);
            }
        }

        // ───────────────────────── Each frame ─────────────────────────

        private void Update()
        {
            if (!IsRunning || _phase == Phase.Idle) return;
            float dt = Time.deltaTime;
            float want;

            switch (_phase)
            {
                case Phase.Intro:
                case Phase.Rising:
                    want = ClimbY(_stageStart);
                    _bodyY = Mathf.MoveTowards(_bodyY, want, _riseSpeed * dt);
                    if (_phase == Phase.Rising && Mathf.Abs(_bodyY - want) < 0.05f) BackToClimbing();
                    break;
                case Phase.Climbing:
                    UpdateClimbing(dt);
                    break;
                case Phase.Eclipsed:
                    if (Time.time >= _phaseUntil) EndEclipse();
                    break;
                case Phase.StageClear:
                case Phase.Ending:
                    _bodyY = Mathf.MoveTowards(_bodyY, _holeY, _riseSpeed * 1.2f * dt);
                    break;
            }

            if (_phase == Phase.Climbing || _phase == Phase.Eclipsed)
                _bodyY = Mathf.MoveTowards(_bodyY, ClimbY(_climb), 7f * dt);
            _yaw = Mathf.MoveTowardsAngle(_yaw, _yawTarget, _turnDegreesPerSecond * dt);
            _flinch = Mathf.MoveTowards(_flinch, 0f, dt * 1.6f);
            if (_claw != Claw.Strike) _sweep = Mathf.MoveTowards(_sweep, 0f, dt * 60f);
            ApplyPose(dt);
            _meter?.Set(_phase == Phase.StageClear || _phase == Phase.Ending ? 0f : Mathf.InverseLerp(_floorY, _topY, _bodyY));
        }

        private void UpdateClimbing(float dt)
        {
            PlayerController pc = PlayerController.Instance;
            _climb += dt / _climbSeconds * _climbMul;

            // A tide surge every eighth of the climb.
            int step = Mathf.FloorToInt(_climb * 8f);
            if (step > _lastSurge) { _lastSurge = step; Surge(pc); }
            else if (step < _lastSurge) _lastSurge = step;

            if (_climb >= 1f) { BeginEclipse(); return; }

            bool turning = Mathf.Abs(Mathf.DeltaAngle(_yaw, _yawTarget)) > 20f;
            if (Time.time >= _nextTurnAt && _claw == Claw.Rest) TurnToNewSide(false);

            UpdateClaws(pc, turning);

            // A Surge dash into a gong rings it.
            if (pc != null && pc.IsDashing)
            {
                Vector3 me = pc.transform.position + Vector3.up * 0.8f;
                foreach (GongChain c in _chains)
                    if (c != null && c.Hung != null && Vector3.Distance(me, c.Hung.transform.position) < _dashRingReach) RingGong(c.Hung);
            }

            // Spirit Sense: the gong he faces keeps glowing while it lasts.
            if (_senseUntil > Time.time) { SunkenGong g = Faced(); if (g != null) g.Glow(new Color(1f, 0.75f, 0.3f) * 2.4f, 0.3f); }
        }

        private void UpdateClaws(PlayerController pc, bool turning)
        {
            Vector3 facing = Dir(_yaw);
            float clawY = ClawY();
            switch (_claw)
            {
                case Claw.Rest:
                    if (Time.time >= _clawAt && !turning)
                    {
                        _claw = Claw.Warn;
                        _clawEnd = Time.time + _warnSeconds;
                        _sky?.EyeLightning(true);
                        _sky?.ClawZone(0.5f);
                    }
                    break;
                case Claw.Warn:
                    if (Time.time >= _clawEnd)
                    {
                        _claw = Claw.Strike;
                        _clawEnd = Time.time + _strikeSeconds;
                        _clawHit = false;
                        _sky?.ClawZone(1f);
                        CameraController.Instance?.Shake(0.12f, 0.3f);
                    }
                    break;
                case Claw.Strike:
                    float k = 1f - Mathf.Clamp01((_clawEnd - Time.time) / _strikeSeconds);
                    _sweep = Mathf.Lerp(-28f, 28f, Mathf.SmoothStep(0f, 1f, k));
                    if (!_clawHit && pc != null && InClawZone(pc.transform.position + Vector3.up * 0.8f, facing, clawY)) HitDiver(pc);
                    if (Time.time >= _clawEnd) RestClaws();
                    break;
            }
            if (_claw != Claw.Rest) _sky?.PlaceClawZone(new Vector3(_centre.x, clawY, _centre.z), facing, _clawInner, _clawOuter, _clawHalfAngle, _clawHalfHeight);
        }

        private void RestClaws()
        {
            _claw = Claw.Rest;
            _clawAt = Time.time + Random.Range(_clawRest.x, _clawRest.y) * StageFactor;
            _sky?.EyeLightning(false);
            _sky?.ClawZone(0f);
        }

        private bool InClawZone(Vector3 p, Vector3 facing, float clawY)
        {
            Vector3 d = p - _centre; d.y = 0f;
            float r = d.magnitude;
            if (r < _clawInner || r > _clawOuter) return false;
            if (Vector3.Angle(facing, d) > _clawHalfAngle) return false;
            return Mathf.Abs(p.y - clawY) <= _clawHalfHeight;
        }

        private void HitDiver(PlayerController pc)
        {
            _clawHit = true;
            PlayerHealth health = PlayerHealth.Instance;
            bool harmed = false;
            if (health != null && !health.IsInvulnerable)
            {
                float before = health.Current;
                health.TakeDamage(_clawDamage, DamageKind.Contact);
                harmed = health.Current < before;
            }
            Vector3 away = pc.transform.position - _centre; away.y = 0f;
            away = away.normalized + Vector3.down * 0.25f;
            pc.Knockback(away.normalized, harmed ? 6f : 3f, 0.4f);
            CameraController.Instance?.Shake(harmed ? 0.45f : 0.18f, 0.4f);
            ChallengeManager.Instance?.ReportError();
        }

        private void Surge(PlayerController pc)
        {
            CameraController.Instance?.Shake(0.1f, 0.6f);
            if (pc == null) return;
            Vector3 outward = pc.transform.position - _centre; outward.y = 0f;
            if (outward.magnitude > 70f) return;
            outward = outward.sqrMagnitude < 0.01f ? Vector3.forward : outward.normalized;
            Vector3 round = Vector3.Cross(Vector3.up, outward);
            Vector3 push = (round * 0.8f + outward * 0.5f + Vector3.down * 0.15f).normalized;
            pc.Knockback(push, 3f * _surge, 0.7f);
        }

        // ───────────────────────── Ringing ─────────────────────────

        private bool OnRingRequested(SunkenGong g, bool ring)
        {
            if (!ring) return Playing;
            if (Playing) RingGong(g);
            return true;
        }

        private void RingGong(SunkenGong g)
        {
            if (g == null) return;
            if (_lastRing.TryGetValue(g, out float last) && Time.time - last < 0.9f) return;
            _lastRing[g] = Time.time;
            g.Ring(1f, false);
            g.Strike(1f);
            ChallengeManager.Instance?.ReportPlayerAction();
            if (!Playing) return;
            bool facingIt = g == Faced() && Mathf.Abs(Mathf.DeltaAngle(_yaw, _yawTarget)) < 25f;
            if (facingIt) GoodRing();
        }

        /// <summary>The gong he faces rang: he flinches and sinks a step, then turns to another side.</summary>
        private void GoodRing()
        {
            ChallengeManager.Instance?.ReportCorrectAction();
            _climb = Mathf.Max(0f, _climb - _ringSink);
            _flinch = 1f;
            CameraController.Instance?.Shake(0.15f, 0.35f);
            if (_claw == Claw.Warn) { RestClaws(); _clawAt = Time.time + 1.5f; }
            if (_climb <= 0.001f) { ClearStage(); return; }
            _nextTurnAt = Time.time + 0.7f;
        }

        private void TurnToNewSide(bool fromRing)
        {
            int n = Mathf.Max(1, _chains.Count);
            int best = _side;
            for (int tries = 0; tries < 8 && best == _side; tries++)
            {
                int offset = Random.Range(1, 3) * (Random.value < 0.5f ? -1 : 1);
                int s = ((_side + offset) % n + n) % n;
                if (_chains[s] != null && _chains[s].Hung != null) best = s;
            }
            SunkenGong old = Faced();
            if (old != null && _senseUntil > Time.time) old.Glow(Color.black, 0.01f);
            _side = best;
            _yawTarget = YawOf(_side);
            float turnTime = Mathf.Abs(Mathf.DeltaAngle(_yaw, _yawTarget)) / _turnDegreesPerSecond;
            _nextTurnAt = Time.time + turnTime + _turnSeconds * StageFactor;
            PointAtFacing();
        }

        // ───────────────────────── Stages and the eclipse ─────────────────────────

        private void ClearStage()
        {
            _phase = Phase.StageClear;
            RestClaws();
            Sfx.Play(SfxCue.Correct);
            bool last = _stage >= _stages;
            ChallengeManager.Instance?.ReportTaskCompleted();   // the last one completes the challenge
            if (last) { if (_phase != Phase.Ending) StartCoroutine(Ending()); return; }
            StartCoroutine(NextStage());
        }

        private IEnumerator NextStage()
        {
            yield return new WaitForSeconds(3.5f);
            if (!IsRunning) yield break;
            _stage++;
            QuestObjectiveUI.Instance?.SetCounter(_stage, _stages);
            _climb = _stageStart;
            TurnToNewSide(false);
            _phase = Phase.Rising;
        }

        private void BackToClimbing()
        {
            _phase = Phase.Climbing;
            _lastSurge = Mathf.FloorToInt(_climb * 8f);
            _nextTurnAt = Time.time + _turnSeconds * StageFactor;
            _clawAt = Time.time + 2f;
        }

        private void BeginEclipse()
        {
            _phase = Phase.Eclipsed;
            _climb = 1f;
            _phaseUntil = Time.time + 3f;
            RestClaws();
            _sky?.Eclipse(true);
            _meter?.SetEclipsed(true);
            Sfx.Play(SfxCue.Wrong);
            CameraController.Instance?.Shake(0.3f, 0.8f);
            ChallengeManager.Instance?.ReportError();
        }

        /// <summary>The Moon shines again and the stage starts over: he slides back down to where it began.</summary>
        private void EndEclipse()
        {
            _sky?.Eclipse(false);
            _meter?.SetEclipsed(false);
            _climb = _stageStart;
            BackToClimbing();
        }

        // ───────────────────────── The end ─────────────────────────

        private void OnChallengeCompleted(ChallengeCompletedEvent evt)
        {
            if (!IsRunning || evt.ChallengeId != StepId || _phase == Phase.Ending) return;
            StartCoroutine(Ending());
        }

        /// <summary>He lowers himself into his hole like an old man into a bath; the day comes back, and he is home.</summary>
        private IEnumerator Ending()
        {
            _phase = Phase.Ending;
            _challengeOn = false;
            RestClaws();
            _meter?.Show(false);
            ObjectiveTracker.Instance?.Clear();
            QuestObjectiveUI.Instance?.ClearCounter();
            yield return new WaitForSeconds(3.5f);
            _sky?.Night(false);
            yield return new WaitForSeconds(3f);
            ScreenFader fader = ScreenFader.Instance;
            if (fader != null) yield return fader.FadeOut(0.6f);
            Release();
            if (fader != null) yield return fader.FadeIn(0.8f);
            _phase = Phase.Idle;
            Complete();
        }

        private void Release()
        {
            _phase = Phase.Idle;   // stop posing him before he goes home
            foreach (GongChain c in _chains)
            {
                if (c == null || c.Hung == null) continue;
                c.Hung.RingRequested = null;
                c.Hung.SetRingable(false);
            }
            _walker?.PlaceHome();
            CameraController.Instance?.ClearExtraDistance(this);
            if (_meter != null) { Destroy(_meter.gameObject); _meter = null; }
        }

        public override void RestoreCompleted()
        {
            _sky?.Night(false, true);
        }

        // ───────────────────────── Hints and death ─────────────────────────

        private void OnHint(HintRequestedEvent e)
        {
            if (!Playing) return;
            Sfx.Play(SfxCue.Hint);
            SunkenGong g = Faced();
            if (g == null) return;
            _lastRing[g] = Time.time;
            g.Ring(1f, false);
            g.Strike(1f);
            GoodRing();
        }

        private void OnSpiritSense(SpiritSenseActivatedEvent e)
        {
            if (!IsRunning || !_challengeOn) return;
            _senseUntil = Time.time + _senseSeconds;
        }

        private void OnRespawned(PlayerRespawnedEvent e)
        {
            if (!IsRunning || !_challengeOn) return;
            PlaceDiver();
            if (_phase == Phase.Climbing) { _climb = Mathf.Min(_climb, _stageStart); RestClaws(); }
        }

        // ───────────────────────── Helpers ─────────────────────────

        private float ClimbY(float climb) => Mathf.Lerp(_floorY, _topY, climb);

        /// <summary>Where his claws reach: they rise as he climbs and rears.</summary>
        private float ClawY()
        {
            float k = Mathf.InverseLerp(_floorY, _topY, _bodyY);
            return _bodyY + 4f + k * 8f;
        }

        private void ApplyPose(float dt)
        {
            if (_walker == null || _walker.Current != TambanokanoWalker.Mode.Held) return;
            float k = Mathf.Clamp01(Mathf.InverseLerp(_floorY, _topY, _bodyY));
            float pitch = _rearDegrees * k - _flinch * 10f;
            _walker.transform.SetPositionAndRotation(new Vector3(_centre.x, _bodyY, _centre.z), Quaternion.Euler(-pitch, _yaw + _sweep, 0f));
            bool turning = Mathf.Abs(Mathf.DeltaAngle(_yaw, _yawTarget)) > 2f;
            bool moving = _phase == Phase.Climbing || _phase == Phase.Rising || _phase == Phase.Intro || _phase == Phase.StageClear || _phase == Phase.Ending;
            _walker.HeldStepping = turning || _claw == Claw.Strike ? 1f : moving ? 0.6f : 0.15f;
        }

        private SunkenGong Faced() => _side >= 0 && _side < _chains.Count && _chains[_side] != null ? _chains[_side].Hung : null;

        private float YawOf(int side)
        {
            if (side < 0 || side >= _chains.Count || _chains[side] == null) return _yaw;
            Vector3 d = _chains[side].Hook.position - _centre; d.y = 0f;
            return Quaternion.LookRotation(d.normalized, Vector3.up).eulerAngles.y;
        }

        private static Vector3 Dir(float yaw) => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        private int NearestSide(Vector3 p)
        {
            Vector3 to = p - _centre; to.y = 0f;
            int best = 0; float bestA = 999f;
            for (int i = 0; i < _chains.Count; i++)
            {
                if (_chains[i] == null) continue;
                Vector3 d = _chains[i].Hook.position - _centre; d.y = 0f;
                float a = Vector3.Angle(d, to);
                if (a < bestA) { bestA = a; best = i; }
            }
            return best;
        }

        private void PointAtFacing()
        {
            SunkenGong g = Faced();
            if (g != null) ObjectiveTracker.Instance?.SetObjective(g.transform);
        }

        private void PlaceDiver()
        {
            PlayerController pc = PlayerController.Instance;
            if (pc == null || _staging == null) return;
            var cc = pc.GetComponent<CharacterController>();
            bool was = cc != null && cc.enabled;
            if (cc != null) cc.enabled = false;
            pc.transform.SetPositionAndRotation(_staging.position, _staging.rotation);
            if (cc != null) cc.enabled = was;
            Physics.SyncTransforms();
            CameraController.Instance?.SyncHeadingToPlayer();
            CameraController.Instance?.SnapToCurrentMode();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Play-test: skip the intro and start the game at once.</summary>
        public void DebugSkipIntro() => _introDone = true;

        /// <summary>Play-test: clear the current stage now.</summary>
        public void DebugClearStage()
        {
            if (!Playing) return;
            _climb = 0f;
            ClearStage();
        }
#endif

#if UNITY_EDITOR
        public void EditorSetup(List<GongChain> chains, TambanokanoWalker walker, StatueDialogueRouter router, EclipseSky sky, Transform staging, MinigameDifficultyProfile profile)
        {
            _chains = chains;
            _walker = walker;
            _router = router;
            _sky = sky;
            _staging = staging;
            _profile = profile;
        }
#endif
    }
}
