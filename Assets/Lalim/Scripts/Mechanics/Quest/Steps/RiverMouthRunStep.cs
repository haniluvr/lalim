using System.Collections;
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
    /// Laguindingan, game 2: River Mouth Run (3rd person). The Tubod woke too fast; its river lurches into
    /// motion toward the mouth, and the gas trapped under the riverbed bursts up as geysers. Ride the
    /// current behind Bulalakaw, steer clear of the geysers, and break the three junk dams at the mouth
    /// with Surge as the river sweeps you past them.
    ///
    ///  - The river is a <see cref="TideCurrent"/> that always shows and carries. It is one path down the long
    ///    channel; where the cavern splits round its two rock islands it becomes three (the main river keeps the
    ///    middle passage, <see cref="_branches"/> take the north and south ones) and they meet again before the
    ///    last stretch to the mouth, where it is one again. Bulalakaw keeps to the main river. Each geyser warns (a ring
    ///    of bubbles, about 1.5 s) then erupts (about 2 s); every vent wakes, each at random. No callout lines
    ///    (removed on request). The quake from the Tubod's wake shakes on all through the run.
    ///  - A geyser hit costs HP (it knocks her aside but does not restart her). A Bubble Barrier takes the hit
    ///    instead and pops. If she runs out of HP she wakes at the last eddy she passed.
    ///  - A dam only gives to a Surge that hits it mid-dash (each Surge is one strike); swimming into it without
    ///    one bounces her back upstream. (It used Riptide until 2026-11-26.)
    ///  - Spirit Sense (15 s) shows every geyser's state (green safe, red waking); the hint bulb calms the
    ///    next geyser ahead once.
    ///  - DDA: river speed, how many vents wake, warning and eruption length, the rest between eruptions, geyser
    ///    damage, dam strength.
    ///    Each broken dam is a ChallengeManager task and is saved.
    ///  - Bulalakaw swims ahead at its own pace and does not wait. Pull (the reward of Light the Tubod) is an
    ///    offer: when she falls 18 m behind and it is on screen, a button appears on Bulalakaw for 3 s, its ring
    ///    draining counter-clockwise. Tap in time and it draws her to it (a dash; a blink through the dark when
    ///    rock stands between them, e.g. from a side passage); miss it and it is gone, no pull, until the next
    ///    offer 6 s later (if she is still behind).
    ///  - The river ends at the mouth of Maze A; Bulalakaw, reaching the end, swims to its place just short of
    ///    the maze entrance and waits there (the closing talk happens there, quake still on).
    /// </summary>
    public class RiverMouthRunStep : QuestStep
    {
        [SerializeField] private TideCurrent _river;
        [Tooltip("Side currents that leave the river where the cavern splits and rejoin it (north and south of the islands).")]
        [SerializeField] private List<TideCurrent> _branches = new List<TideCurrent>();
        [SerializeField] private List<RiverGeyser> _geysers = new List<RiverGeyser>();
        [SerializeField] private List<JunkDam> _dams = new List<JunkDam>();
        [Tooltip("Calm spots beside the river, in order down it; the first is the start.")]
        [SerializeField] private List<Transform> _eddies = new List<Transform>();

        [Header("Bulalakaw")]
        [SerializeField] private Transform _guide;                 // PF_Bulalakaw
        [SerializeField] private GuardianCircling _circling;
        [SerializeField] private Animator _guideAnimator;
        [SerializeField] private string _swimState = "Bulalakaw_Swim";
        [SerializeField] private string _floatState = "Bulalakaw_Float";
        [SerializeField] private Transform _guardianRoot;          // the zone's Guardian (statue, talk spot and camera)
        [Tooltip("Where the Guardian stands at the mouth after the run (position and facing).")]
        [SerializeField] private Transform _mouthPose;
        [SerializeField, Min(2f)] private float _leadMetres = 14f;
        [Tooltip("Bulalakaw's pace as a share of the river's: it swims on ahead and does not wait.")]
        [SerializeField, Min(0.5f)] private float _guidePace = 1.2f;

        [Header("Pull (Bulalakaw's help, the reward of Light the Tubod)")]
        [SerializeField] private Sprite _pullIcon;
        [SerializeField] private TMPro.TMP_FontAsset _pullFont;
        [Tooltip("Where the pull leaves her: this far behind Bulalakaw's tail (its body's back end), along the river.")]
        [SerializeField, Min(0.5f)] private float _pullBehindTail = 1.5f;
        [Tooltip("A dam gives to a Surge that hits it mid-dash: this long after a Surge starts counts as mid-dash.")]
        [SerializeField, Min(0.1f)] private float _surgeHitWindow = 0.6f;
        [Tooltip("Bulalakaw offers the Pull once she has fallen this far behind it (metres).")]
        [SerializeField, Min(2f)] private float _offerGap = 18f;
        [Tooltip("How long an offer stays open: the button's ring drains over this. Miss it and there is no pull.")]
        [SerializeField, Min(0.5f)] private float _offerSeconds = 3f;
        [Tooltip("After an offer (taken or missed), this long before the next one.")]
        [SerializeField, Min(0f)] private float _offerEvery = 6f;

        [Header("Rules")]
        [SerializeField, Min(0f)] private float _graceSeconds = 1.5f;
        [SerializeField] private RiverQuake _quake;
        [SerializeField, Min(1f)] private float _senseSeconds = 15f;

        [Header("DDA")]
        [SerializeField] private MinigameDifficultyProfile _profile;
        [SerializeField, Min(1)] private int _hintBudget = 2;
        [SerializeField, Min(1f)] private float _expectedSeconds = 200f;
        [SerializeField] private string _counterFormat = "Dams broken: {0} / {1}";

        private readonly List<float> _geyserAlong = new List<float>();
        private readonly List<float> _eddyAlong = new List<float>();
        private readonly List<float> _damAlong = new List<float>();
        private readonly HashSet<RiverGeyser> _live = new HashSet<RiverGeyser>();
        private readonly Dictionary<JunkDam, int> _damHits = new Dictionary<JunkDam, int>();
        private int _total, _done, _errors, _damStrength = 1;
        private float _damage = 15f;
        private bool _started;
        private float _surgeUntil = -1f;
        private int _surgeSerial, _lastDamSerial = -1;
        private float _graceUntil, _bumpUntil;
        private int _lastEddy;
        private float _baseCarry = 11f;
        private bool _guideSwimming;
        private float _guideAlong;
        private bool _guideOff;           // set off once she is in the current
        private GuidePullButton _pull;
        private float _nextOfferAt;

        private static SaveData Save => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
        private string DamId(int i) => $"{StepId}_dam_{i}";
        private bool IsDamSaved(int i) => Save != null && Save.HasChallengeId(DamId(i));

        private void Awake()
        {
            SetCurrents(false);
        }

        private void SetCurrents(bool on)
        {
            if (_river != null) _river.gameObject.SetActive(on);
            foreach (TideCurrent b in _branches) if (b != null) b.gameObject.SetActive(on);
        }

        private void OnEnable()
        {
            foreach (JunkDam d in _dams) if (d != null) d.BrokenNow += OnDamBroken;
            EventBus.Subscribe<ChallengeCompletedEvent>(OnChallengeCompleted);
            EventBus.Subscribe<HintRequestedEvent>(OnHint);
            EventBus.Subscribe<SpiritSenseActivatedEvent>(OnSpiritSense);
            EventBus.Subscribe<AbilityActivatedEvent>(OnAbility);
            EventBus.Subscribe<AbilityEndedEvent>(OnAbilityEnded);
            EventBus.Subscribe<PlayerRespawnedEvent>(OnRespawned);
        }

        private void OnDisable()
        {
            foreach (JunkDam d in _dams) if (d != null) d.BrokenNow -= OnDamBroken;
            EventBus.Unsubscribe<ChallengeCompletedEvent>(OnChallengeCompleted);
            EventBus.Unsubscribe<HintRequestedEvent>(OnHint);
            EventBus.Unsubscribe<SpiritSenseActivatedEvent>(OnSpiritSense);
            EventBus.Unsubscribe<AbilityActivatedEvent>(OnAbility);
            EventBus.Unsubscribe<AbilityEndedEvent>(OnAbilityEnded);
            EventBus.Unsubscribe<PlayerRespawnedEvent>(OnRespawned);
        }

        // Each Surge is one strike on a dam, counted while its dash is under way.
        private void OnAbility(AbilityActivatedEvent e) { if (e.Ability == AbilityId.Surge) { _surgeUntil = Time.time + _surgeHitWindow; _surgeSerial++; } }
        private void OnAbilityEnded(AbilityEndedEvent e) { }
        private bool Surging => Time.time < _surgeUntil;

        private int Knob(string key, int fallback) => _profile != null && _profile.Has(key) ? _profile.GetInt(key) : fallback;
        private float Knob(string key, float fallback) => _profile != null && _profile.Has(key) ? _profile.Get(key) : fallback;

        // ───────────────────────── Begin / restore ─────────────────────────

        protected override void OnBegin()
        {
            _total = _dams.Count;
            _done = 0;
            for (int i = 0; i < _dams.Count; i++)
            {
                if (IsDamSaved(i)) { _dams[i].SetBroken(); _done++; }
                else _dams[i].Restore();
            }
            if (_done >= _total) { SettleAtMouth(); Complete(); return; }

            SetCurrents(true);
            float speedScale = Knob(Level3DifficultyKnobs.RiverSpeed, _baseCarry) / _baseCarry;
            _river.SetSpeedScale(speedScale);
            foreach (TideCurrent b in _branches) if (b != null) b.SetSpeedScale(speedScale);
            _damStrength = Mathf.Max(1, Knob(Level3DifficultyKnobs.DamStrength, 1));
            _damage = Knob(Level3DifficultyKnobs.GeyserDamage, 15f);
            float share = Mathf.Clamp01(Knob(Level3DifficultyKnobs.GeysersPerStretch, 1f));
            float warn = Knob(Level3DifficultyKnobs.GeyserWarn, 1.5f), erupt = Knob(Level3DifficultyKnobs.GeyserErupt, 2f);
            float restMin = Knob(Level3DifficultyKnobs.GeyserRestMin, 2f), restMax = Knob(Level3DifficultyKnobs.GeyserRestMax, 6f);

            _geyserAlong.Clear(); _eddyAlong.Clear(); _damAlong.Clear();
            _live.Clear();
            for (int i = 0; i < _geysers.Count; i++)
            {
                RiverGeyser g = _geysers[i];
                _geyserAlong.Add(_river.Locate(g.Vent, out _));
                // Which vents wake (all of them by default): a fixed, even spread, so the count follows DDA.
                // Each one erupts at random: its rest between eruptions is a fresh random length every time.
                bool on = Mathf.Repeat(i * 0.618034f, 1f) < share || i == 0;
                g.ConfigureRandom(warn, erupt, 1.5f, restMin, restMax);
                g.Run(on);
                if (on) _live.Add(g);
            }
            foreach (Transform e in _eddies) _eddyAlong.Add(_river.Locate(e.position, out _));
            foreach (JunkDam d in _dams) _damAlong.Add(_river.Locate(d.transform.position, out _));
            _lastEddy = 0;
            _errors = 0;
            _damHits.Clear();

            if (_circling != null) _circling.enabled = false;
            _guideAlong = _leadMetres;
            _guideOff = false;
            if (_pull == null) { _pull = GuidePullButton.Create(_pullIcon, _pullFont); _pull.Pressed += DoPull; }
            if (_guide != null) _pull.Show(_guide);
            _pull.EndOffer();
            _nextOfferAt = Time.time + _offerEvery;
            // The ground keeps shaking all through the run (it started at the Tubod's wake).
            if (_quake != null) { if (_quake.Running) _quake.SetLevel(0.7f); else _quake.Begin(0.7f); }
            _started = true;
            QuestObjectiveUI.Instance?.SetObjective(DialogueManager.ResolveTokens(ObjectiveText), true);
            UpdateCounter();
            EventBus.Publish(new ChallengeStartedEvent
            {
                Type = ChallengeType.RiverMouthRun,
                ChallengeId = StepId,
                TaskQuantity = _total - _done,
                TimeLimit = 0f,
                HintBudget = _hintBudget,
                Perspective = ChallengePerspective.ThirdPerson
            });
            ChallengeManager.Instance?.SetExpectedCompletionTime(_expectedSeconds);
            if (_profile != null) ChallengeManager.Instance?.SetExpectedFirstActionTime(_profile.expectedFirstActionSeconds);
            ObjectiveTracker.Instance?.SetObjective(_eddies.Count > 0 ? _eddies[0] : _river.transform);
        }

        public override void RestoreCompleted()
        {
            if (_pull != null) _pull.Hide();
            for (int i = 0; i < _dams.Count; i++) _dams[i].SetBroken();
            foreach (RiverGeyser g in _geysers) g.Run(false);
            SetCurrents(false);   // calm again (its streaks would cross the talk at the mouth)
            if (_quake != null) _quake.Stop();
            SettleAtMouth();
        }

        // ───────────────────────── The run ─────────────────────────

        private void Update()
        {
            if (!IsRunning || !_started) return;
            PlayerController pc = PlayerController.Instance;
            if (pc == null) return;
            Vector3 p = pc.transform.position;
            float along = _river.Locate(p, out float off);

            // Eddies passed (the restart point moves on).
            for (int i = _lastEddy + 1; i < _eddyAlong.Count; i++)
            {
                if (along < _eddyAlong[i]) break;
                _lastEddy = i;
            }

            // Geysers.
            if (Time.time >= _graceUntil)
            {
                foreach (RiverGeyser g in _live)
                {
                    if (!g.Hits(p)) continue;
                    OnHit(g, pc);
                    break;
                }
            }

            // Dams: a Surge that hits one mid-dash breaks it (Riptide was buggy here, 2026-11-26); without a
            // Surge she bounces off.
            for (int i = 0; i < _dams.Count; i++)
            {
                JunkDam d = _dams[i];
                if (d.Broken) continue;
                // Up against the wall's face (it fills the channel; its box stops her about a metre short).
                if (!d.Touching(p, 1.8f, out Vector3 contact)) continue;
                if (Surging && _lastDamSerial != _surgeSerial)
                {
                    _lastDamSerial = _surgeSerial;
                    int hits = (_damHits.TryGetValue(d, out int h) ? h : 0) + 1;
                    _damHits[d] = hits;
                    Vector3 flow = _river.FlowAt(d.transform.position);
                    if (flow.sqrMagnitude < 1f) { _river.Sample(_damAlong[i], out Vector3 t); flow = t * 8f; }
                    if (hits >= _damStrength) d.Break(flow, contact);   // a hole where she struck, then the collapse
                    else { Sfx.PlayAt(SfxCue.Correct, d.transform.position); pc.Knockback(-flow.normalized, 4f, 0.35f); }
                }
                else if (!Surging && Time.time >= _bumpUntil)
                {
                    _bumpUntil = Time.time + 1.2f;
                    pc.Knockback(-d.transform.forward, 6f, 0.4f);
                    Sfx.PlayAt(SfxCue.Wrong, d.transform.position);
                }
            }

            MoveGuide(along);
            OfferPull(p);
        }

        /// <summary>
        /// Bulalakaw doesn't wait, but when she falls behind it offers its Pull: the button appears on it for
        /// <see cref="_offerSeconds"/>, its ring draining. Miss it and there is no pull until the next offer
        /// (<see cref="_offerEvery"/> later, if she is still behind). Only while Bulalakaw is on screen.
        /// </summary>
        private void OfferPull(Vector3 p)
        {
            if (_pull == null || _guide == null || !_guideOff || _pull.Offering || Time.time < _nextOfferAt) return;
            if ((p - _guide.position).magnitude < _offerGap || !_pull.InView) return;
            _pull.Offer(_offerSeconds);
            _nextOfferAt = Time.time + _offerSeconds + _offerEvery;
        }

        private void OnHit(RiverGeyser g, PlayerController pc)
        {
            _graceUntil = Time.time + _graceSeconds;
            _errors++;
            ChallengeManager.Instance?.ReportError();
            Sfx.PlayAt(SfxCue.Wrong, g.Vent);

            // A Bubble Barrier takes the blow and pops; otherwise it costs HP.
            var barrier = AbilityController.Instance != null ? AbilityController.Instance.Get<Lalim.Abilities.BubbleBarrierAbility>(AbilityId.BubbleBarrier) : null;
            bool shielded = barrier != null && barrier.IsActive;
            if (Lalim.Abilities.PlayerHealth.Instance != null) Lalim.Abilities.PlayerHealth.Instance.TakeDamage(_damage, DamageKind.Contact);
            if (shielded) barrier.ForceEnd();

            // Knocked aside, out of the column (she stays in the river and carries on).
            float along = _river.Locate(pc.transform.position, out _);
            _river.Sample(along, out Vector3 tangent);
            Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
            Vector3 away = pc.transform.position - g.Vent; away.y = 0f;
            if (Vector3.Dot(away, side) < 0f) side = -side;
            pc.Knockback((side + Vector3.up * 0.4f).normalized, shielded ? 3f : 5f, 0.4f);
        }

        /// <summary>Out of HP during the run: she wakes at the last eddy she passed, and the run goes on.</summary>
        private void OnRespawned(PlayerRespawnedEvent e)
        {
            if (!IsRunning || !_started) return;
            StartCoroutine(BackToEddy());
        }

        private IEnumerator BackToEddy()
        {
            yield return null;   // after the respawn has put her at the checkpoint
            PlayerController pc = PlayerController.Instance;
            Transform eddy = _eddies.Count > 0 ? _eddies[Mathf.Clamp(_lastEddy, 0, _eddies.Count - 1)] : null;
            if (pc != null && eddy != null) { pc.SetPosition(eddy.position); pc.SyncFacingToTransform(); }
            _graceUntil = Time.time + 2.5f;
        }

        private void OnDamBroken(JunkDam d)
        {
            if (!IsRunning || !_started) return;
            int i = _dams.IndexOf(d);
            if (i < 0) return;
            if (Save != null) Save.AddChallengeId(DamId(i));
            _done++;
            UpdateCounter();
            Sfx.PlayAt(SfxCue.Correct, d.transform.position);
            ChallengeManager.Instance?.ReportCorrectAction();
            ChallengeManager.Instance?.ReportTaskCompleted();   // the last one completes the challenge
        }


        // ───────────────────────── Bulalakaw in the current ─────────────────────────

        private void MoveGuide(float playerAlong)
        {
            if (_guide == null) return;
            // It sets off once she is in the current, then keeps its own pace: it does not wait for her.
            PlayerController pc = PlayerController.Instance;
            if (!_guideOff && pc != null && InAnyCurrent(pc.transform.position)) _guideOff = true;
            if (_guideOff) _guideAlong = Mathf.Min(_river.Length - 2f, _guideAlong + BaseRiverSpeed * _guidePace * Time.deltaTime);
            float bob = Mathf.Sin(Time.time * 1.3f) * 0.6f;
            bool swimming;
            if (_guideOff && _guideAlong >= _river.Length - 2.5f && _mouthPose != null)
            {
                // The end of the river: it swims to its place just short of the maze mouth (where the closing talk
                // happens) and waits there, facing back up the river for her.
                Vector3 wait = _mouthPose.position + _mouthPose.rotation * _guideHomeLocal + Vector3.up * bob * 0.5f;
                Quaternion waitRot = _mouthPose.rotation * _guideHomeLocalRot;
                _guide.position = Vector3.MoveTowards(_guide.position, wait, BaseRiverSpeed * _guidePace * 0.6f * Time.deltaTime);
                float left = Vector3.Distance(_guide.position, wait);
                Vector3 heading = wait - _guide.position; heading.y *= 0.3f;
                Quaternion want = left > 3f && heading.sqrMagnitude > 0.01f ? Quaternion.LookRotation(heading.normalized) : waitRot;
                _guide.rotation = Quaternion.Slerp(_guide.rotation, want, Time.deltaTime * 2f);
                swimming = left > 3f;
            }
            else
            {
                Vector3 pos = _river.Sample(_guideAlong, out Vector3 tangent) + Vector3.up * (1.5f + bob);
                _guide.position = Vector3.Lerp(_guide.position, pos, Time.deltaTime * 3f);
                Vector3 look = tangent; look.y *= 0.3f;
                if (look.sqrMagnitude > 0.01f) _guide.rotation = Quaternion.Slerp(_guide.rotation, Quaternion.LookRotation(look.normalized), Time.deltaTime * 3f);
                swimming = _guideOff;
            }
            if (swimming != _guideSwimming && _guideAnimator != null) { _guideSwimming = swimming; _guideAnimator.CrossFadeInFixedTime(swimming ? _swimState : _floatState, 0.4f); }
        }

        private bool InAnyCurrent(Vector3 p)
        {
            if (_river.IsInside(p)) return true;
            foreach (TideCurrent b in _branches) if (b != null && b.IsInside(p)) return true;
            return false;
        }

        private float BaseRiverSpeed => Knob(Level3DifficultyKnobs.RiverSpeed, _baseCarry);

        /// <summary>Pull: Bulalakaw draws her straight to it (a fast dash), still in the river's way of geysers.</summary>
        private void DoPull()
        {
            if (!IsRunning || !_started || _guide == null || _pull == null || !_pull.Ready) return;
            PlayerController pc = PlayerController.Instance;
            if (pc == null || !pc.IsMovementEnabled) return;
            _river.Sample(_guideAlong, out Vector3 tangent);
            // Just behind Bulalakaw: 1–2 m back from its tail, not up against its middle.
            Vector3 to = _guide.position - tangent * (TailReach(tangent) + _pullBehindTail);
            Vector3 d = to - pc.transform.position;
            float dist = d.magnitude;
            if (dist < 2f) return;
            float seconds = Mathf.Clamp(dist / 45f, 0.25f, 0.7f);
            // The pull was too strong (2026-11-26): the dash kept half its speed as a glide when it ended (some
            // 20 m/s on a long pull) and the current pushed her on top, so she shot past the spot. Now it stops
            // where it aims (no glide), and the aim allows for the current carrying her during the dash and for
            // Bulalakaw swimming on meanwhile, so she ends up just behind its tail.
            Vector3 drift = _river.FlowAt(pc.transform.position) * seconds;
            Vector3 guideOn = _guideOff ? tangent.normalized * BaseRiverSpeed * _guidePace * seconds : Vector3.zero;
            Vector3 aim = to + guideOn - drift;
            Vector3 da = aim - pc.transform.position;
            float aimDist = da.magnitude;
            // A clear line: a dash. Rock in the way (she is in a side passage): a blink through the dark.
            if (Physics.SphereCast(pc.transform.position + Vector3.up * 0.8f, 0.6f, d / dist, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<PlayerController>() == null && !hit.collider.transform.IsChildOf(_guide))
                StartCoroutine(Blink(to));
            else if (aimDist > 0.5f)
                pc.Dash(da / aimDist, aimDist, seconds, 0f);
            _pull.EndOffer();
            _nextOfferAt = Time.time + _offerEvery;
            Sfx.PlayAt(SfxCue.Correct, pc.transform.position);
            ChallengeManager.Instance?.ReportCorrectAction();
        }

        private Transform[] _guideTail;

        /// <summary>
        /// How far Bulalakaw's body reaches behind its pivot along the river (its tail tip), metres: from its
        /// tail bones (Tail.00 … Tail.09), plus a little for the fluke past the last bone. A bounding box was
        /// far too generous on its long, angled body (12 m against a real 7–8 m).
        /// </summary>
        private float TailReach(Vector3 tangent)
        {
            if (_guideTail == null)
            {
                var list = new List<Transform>();
                foreach (Transform t in _guide.GetComponentsInChildren<Transform>())
                    if (t.name.StartsWith("Tail")) list.Add(t);
                _guideTail = list.ToArray();
            }
            Vector3 back = -tangent.normalized;
            float reach = 0f;
            foreach (Transform t in _guideTail)
                if (t != null) reach = Mathf.Max(reach, Vector3.Dot(t.position - _guide.position, back));
            return _guideTail.Length > 0 ? reach + 0.8f : 6f;
        }

        private IEnumerator Blink(Vector3 to)
        {
            ScreenFader fader = ScreenFader.Instance;
            if (fader != null) yield return fader.FadeOut(0.12f);
            PlayerController pc = PlayerController.Instance;
            if (pc != null) { pc.SetPosition(to); pc.SyncFacingToTransform(); }
            if (fader != null) yield return fader.FadeIn(0.18f);
        }

        /// <summary>Bulalakaw (and its talk spot) waits at the mouth.</summary>
        private void SettleAtMouth()
        {
            if (_guardianRoot != null && _mouthPose != null)
            {
                _guardianRoot.SetPositionAndRotation(_mouthPose.position, _mouthPose.rotation);
                if (_guide != null && _circling != null)
                {
                    // Its rest pose relative to the Guardian is its editor pose; restore that at the new place.
                    _guide.localPosition = _guideHomeLocal;
                    _guide.localRotation = _guideHomeLocalRot;
                }
            }
            if (_circling != null) { _circling.enabled = true; _circling.Rehome(null, 13f); }
            if (_guideAnimator != null) _guideAnimator.CrossFadeInFixedTime(_floatState, 0.4f);
            _guideSwimming = false;
        }

        [SerializeField, HideInInspector] private Vector3 _guideHomeLocal;
        [SerializeField, HideInInspector] private Quaternion _guideHomeLocalRot = Quaternion.identity;

        // ───────────────────────── Hints ─────────────────────────

        private void OnSpiritSense(SpiritSenseActivatedEvent e)
        {
            if (!IsRunning || !_started) return;
            foreach (RiverGeyser g in _live) g.SenseTint(new Color(0.35f, 1f, 0.5f), _senseSeconds);
        }

        private void OnHint(HintRequestedEvent e)
        {
            if (!IsRunning || !_started) return;
            Sfx.Play(SfxCue.Hint);
            PlayerController pc = PlayerController.Instance;
            float along = pc != null ? _river.Locate(pc.transform.position, out _) : 0f;
            RiverGeyser next = null; float best = float.MaxValue;
            for (int i = 0; i < _geysers.Count; i++)
            {
                if (!_live.Contains(_geysers[i])) continue;
                float ahead = _geyserAlong[i] - along;
                if (ahead < 0f || ahead > best) continue;
                best = ahead; next = _geysers[i];
            }
            if (next != null) next.Calm();
        }

        // ───────────────────────── Finish ─────────────────────────

        private void UpdateCounter() => QuestObjectiveUI.Instance?.SetCounter(_done, _total, _counterFormat);

        private void OnChallengeCompleted(ChallengeCompletedEvent evt)
        {
            if (!IsRunning || evt.ChallengeId != StepId) return;
            StartCoroutine(FinishSoon());
        }

        private IEnumerator FinishSoon()
        {
            _started = false;
            if (_pull != null) _pull.Hide();
            yield return new WaitForSeconds(2.5f);
            foreach (RiverGeyser g in _geysers) g.Run(false);
            SetCurrents(false);
            if (_quake != null) _quake.SetLevel(0.5f);   // still shaking through the closing talk; it settles inside Maze A
            ObjectiveTracker.Instance?.Clear();
            QuestObjectiveUI.Instance?.ClearCounter();
            SettleAtMouth();
            Complete();
        }

        private void DebugForceComplete()
        {
            for (int i = 0; i < _dams.Count; i++) if (Save != null) Save.AddChallengeId(DamId(i));
            for (int i = 0; i < _dams.Count; i++) _dams[i].SetBroken();
            if (ChallengeManager.Instance != null && ChallengeManager.Instance.IsChallengeActive) ChallengeManager.Instance.CompleteChallenge(true);
            if (IsRunning) StartCoroutine(FinishSoon());
        }

#if UNITY_EDITOR
        public void EditorSetup(TideCurrent river, List<RiverGeyser> geysers, List<JunkDam> dams, List<Transform> eddies,
                                Transform guide, GuardianCircling circling, Animator guideAnimator, Transform guardianRoot, Transform mouthPose,
                                MinigameDifficultyProfile profile, float baseCarry, RiverQuake quake, Sprite pullIcon, TMPro.TMP_FontAsset pullFont,
                                List<TideCurrent> branches)
        {
            _quake = quake; _pullIcon = pullIcon; _pullFont = pullFont;
            _river = river; _geysers = geysers; _dams = dams; _eddies = eddies;
            _branches = branches ?? new List<TideCurrent>();
            _guide = guide; _circling = circling; _guideAnimator = guideAnimator; _guardianRoot = guardianRoot; _mouthPose = mouthPose;
            _profile = profile; _baseCarry = baseCarry;
            if (guide != null) { _guideHomeLocal = guide.localPosition; _guideHomeLocalRot = guide.localRotation; }
        }

        /// <summary>Play-test driver: break the next dam as if a Surge hit it.</summary>
        public void EditorBreakNextDam()
        {
            foreach (JunkDam d in _dams) if (!d.Broken) { d.Break(Vector3.forward * 8f); return; }
        }

        public string EditorState => $"started={_started} done={_done}/{_total} hits={_errors} eddy={_lastEddy} live={_live.Count} quake={(_quake != null && _quake.Running)}";
#endif
    }
}
