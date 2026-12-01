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
    /// Laguindingan, game 1: Light the Tubod (3rd person). The spring's six glyph tiles were torn off and
    /// lost in the cavern; the standing stones still show their glyphs, faintly.
    ///
    ///  Part 1, find and set: pick each tile up (interact) and set it at the standing stone with the same
    ///  glyph. A heavy tile only moves while riding the dugong (Tidebond): it shows no prompt, and when the
    ///  diver comes near it the dugong leaves her side and circles it; some lie in bad water (Bubble
    ///  Barrier). A tile brought to the wrong stone is refused: an error; three errors and the carried tile
    ///  drops back where it was found.
    ///  Part 2, light the circle: sunlight from a roof hole falls on the first stone. Each stone with its
    ///  tile is a mirror: interact turns it a notch, and the light it catches leaves along its aim. Aim each
    ///  at the next stone round the circle, and the last into the crystal. Clouds over the holes can knock
    ///  an aimed stone a notch off (off since 2026-11-26: turning one stone never moves another).
    ///  The light goes KA, SU, M, PA, A, KO, then into the crystal, which fills with light and glows, and the
    ///  zone's water runs clean (its toxic drain stops for good and its murk clears: River Mouth Run is in clean
    ///  water); once it has cleared the Tubod wakes too fast: an earthquake (on through River Mouth Run), a pulse through the riverbed and the
    ///  first geyser. Bulalakaw's conversation follows (02a2_Wake), then River Mouth Run.
    ///
    ///  - No callout lines (removed on request, 2026-11-22): the quest box and the world show the way.
    ///  - Spirit Sense (15 s): lines from each lost tile to its stone (part 1), or the next bounce (part 2);
    ///    its guiding light leads to the nearest lost tile, the carried tile's stone, or the next stone to turn
    ///    (the step keeps the ObjectiveTracker on that).
    ///    The hint bulb sets the carried tile (or the nearest lost one), or aims the next stone.
    ///  - DDA: heavy tiles, tiles in bad water, notches per turn, cloud drift, error limit. Each set tile is
    ///    a ChallengeManager task and is saved; lighting the circle is the last task.
    /// </summary>
    public class LightTheTubodStep : QuestStep
    {
        [SerializeField] private List<TubodTile> _tiles = new List<TubodTile>();     // by glyph
        [SerializeField] private List<TubodStone> _stones = new List<TubodStone>();  // by glyph, clockwise round the circle
        [Tooltip("Lost-tile spots that lie in bad water, in the order DDA turns them on (the tile's index in the list).")]
        [SerializeField] private List<int> _toxicOrder = new List<int>();
        [SerializeField] private List<ToxicWaterVolume> _toxicWater = new List<ToxicWaterVolume>();   // by tile
        [Tooltip("Tiles that can be heavy, in the order DDA makes them so.")]
        [SerializeField] private List<int> _heavyOrder = new List<int>();
        [SerializeField] private Transform _crystal;
        [Tooltip("Where the sunlight comes down from (in a roof-hole shaft above the first stone).")]
        [SerializeField] private Transform _sunFrom;
        [SerializeField] private LineRenderer _sunBeam;
        [SerializeField] private RiverGeyser _wakeGeyser;
        [SerializeField] private Transform _pulse;            // a flat ring that races out over the riverbed
        [Tooltip("A copy of the crystal's mesh with the Lalim/Fill Glow material: the crystal fills with light.")]
        [SerializeField] private Renderer _crystalGlow;
        [SerializeField] private RiverQuake _quake;           // shakes on through River Mouth Run
        [SerializeField] private Material _senseLineMaterial;

        [Header("Rules")]
        [SerializeField, Min(1f)] private float _senseSeconds = 15f;
        [SerializeField, Range(0.4f, 1f)] private float _carrySpeed = 0.8f;
        [Tooltip("Within this of a heavy tile (not riding, hands free) the dugong leaves her side and circles it.")]
        [SerializeField, Min(1f)] private float _heavyHintDistance = 10f;
        [SerializeField, Min(1f)] private float _heavyCircleRadius = 2.4f;
        [Tooltip("\"Set the mark\" shows only with the diver in front of the stone's glyph: this close (flat) and within this angle of the way it faces.")]
        [SerializeField, Min(1f)] private float _setReach = 6f;
        [SerializeField, Range(10f, 90f)] private float _setAngle = 55f;
        [Tooltip("Part 2's quest text (part 1's is the step's objective).")]
        [SerializeField, TextArea] private string _partTwoObjective = "Sunlight touches only the first stone. The circle must carry it, stone to stone, into the crystal.";

        [Header("DDA")]
        [SerializeField] private MinigameDifficultyProfile _profile;
        [SerializeField, Min(1)] private int _hintBudget = 2;
        [SerializeField, Min(1f)] private float _expectedSeconds = 360f;
        [SerializeField] private string _counterFormat = "Marks set: {0} / {1}";

        private TubodTile _carried;
        private int _errors, _errorLimit = 3;
        private bool _started, _partTwo, _waking;
        private float _driftEvery, _nextDrift;
        private float _lastTurnAt;
        private TubodStone _lastTurned;
        private float _senseUntil;
        private readonly List<LineRenderer> _senseLines = new List<LineRenderer>();

        private static SaveData Save => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
        private string TileId(int glyph) => $"{StepId}_tile_{glyph}";
        private bool IsSetSaved(int glyph) => Save != null && Save.HasChallengeId(TileId(glyph));

        private static bool IsRiding()
        {
            var tidebond = AbilityController.Instance != null ? AbilityController.Instance.Get<TidebondAbility>(AbilityId.Tidebond) : null;
            return tidebond != null && tidebond.IsRiding;
        }

        private static TidebondAbility Tidebond => AbilityController.Instance != null ? AbilityController.Instance.Get<TidebondAbility>(AbilityId.Tidebond) : null;

        /// <summary>"Use Tidebond" on a heavy tile: calls the dugong, as the Tidebond button does.</summary>
        private void CallDugong()
        {
            TidebondAbility t = Tidebond;
            if (t != null && !t.IsActive) t.TryActivate();
        }

        private static bool DugongComing()
        {
            TidebondAbility t = Tidebond;
            return t != null && t.IsActive && !t.IsRiding;
        }

        private void Awake()
        {
            foreach (TubodTile t in _tiles)
            {
                if (t == null) continue;
                t.PickRequested = OnPick;
                t.Riding = IsRiding;
                t.HandsFree = () => _carried == null;
                t.CallDugong = CallDugong;
                t.DugongComing = DugongComing;
            }
            foreach (TubodStone s in _stones)
            {
                if (s == null) continue;
                s.PromptFor = StonePrompt;
                s.Interacted = OnStone;
            }
            foreach (ToxicWaterVolume v in _toxicWater) if (v != null) v.gameObject.SetActive(false);
            if (_sunBeam != null) _sunBeam.enabled = false;
            if (_pulse != null) _pulse.gameObject.SetActive(false);
            SetCrystalFill(0f, 0f);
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
            PlayerController.Instance?.ClearSpeedMultiplier(this);
            StopHeavyHint();
        }

        private int Knob(string key, int fallback) => _profile != null && _profile.Has(key) ? _profile.GetInt(key) : fallback;
        private float Knob(string key, float fallback) => _profile != null && _profile.Has(key) ? _profile.Get(key) : fallback;

        // ───────────────────────── Begin / restore ─────────────────────────

        protected override void OnBegin()
        {
            int heavy = Mathf.Clamp(Knob(Level3DifficultyKnobs.HeavyTiles, 1), 0, _heavyOrder.Count);
            int toxic = Mathf.Clamp(Knob(Level3DifficultyKnobs.ToxicTiles, 1), 0, _toxicOrder.Count);
            int notches = Mathf.Clamp(Knob(Level3DifficultyKnobs.Notches, 8), 4, 16);
            // Clouds knocking an aimed stone off are off (2026-11-26): to the player it looked like turning one
            // stone reset the others. The knob stays (0 = never) in case it comes back.
            _driftEvery = Knob(Level3DifficultyKnobs.ShaftDrift, 0f);
            _errorLimit = Mathf.Max(1, Knob(Level3DifficultyKnobs.TubodErrorLimit, 3));

            var heavySet = new HashSet<int>(_heavyOrder.GetRange(0, heavy));
            var toxicSet = new HashSet<int>(_toxicOrder.GetRange(0, toxic));
            int set = 0;
            for (int g = 0; g < _tiles.Count; g++)
            {
                TubodTile t = _tiles[g];
                t.Configure(g, heavySet.Contains(g), LostPos(g), LostRot(g));
                if (g < _toxicWater.Count && _toxicWater[g] != null) _toxicWater[g].gameObject.SetActive(toxicSet.Contains(g) && !IsSetSaved(g));
                if (IsSetSaved(g)) { SetTile(g, snap: true); set++; }
                else { t.Lose(); _stones[g].SetTile(false); }
            }
            for (int g = 0; g < _stones.Count; g++) _stones[g].SetNotches(notches, WrongNotch(g, notches));

            _started = true;
            _errors = 0;
            _partTwo = false;
            QuestObjectiveUI.Instance?.SetObjective(DialogueManager.ResolveTokens(ObjectiveText), true);
            UpdateCounter();
            TrackLostTiles();

            int remaining = (_tiles.Count - set) + 1;
            EventBus.Publish(new ChallengeStartedEvent
            {
                Type = ChallengeType.LightTheTubod,
                ChallengeId = StepId,
                TaskQuantity = remaining,
                TimeLimit = 0f,
                HintBudget = _hintBudget,
                Perspective = ChallengePerspective.ThirdPerson
            });
            ChallengeManager.Instance?.SetExpectedCompletionTime(_expectedSeconds);
            if (_profile != null) ChallengeManager.Instance?.SetExpectedFirstActionTime(_profile.expectedFirstActionSeconds);

            if (set == _tiles.Count) BeginPartTwo();
        }

        public override void RestoreCompleted()
        {
            for (int g = 0; g < _stones.Count; g++) _stones[g].SetNotches(8, CorrectNotch(g, 8));
            for (int g = 0; g < _tiles.Count; g++)
            {
                SetTile(g, snap: true);                   // the marks stay on their stones
                if (g < _toxicWater.Count && _toxicWater[g] != null) _toxicWater[g].gameObject.SetActive(false);
            }
            _partTwo = true;
            DrawChain(out _);      // the circle stays lit
            SetCrystalFill(1f, 1f); // and the crystal keeps its light
            CleanWater(instant: true);   // and the zone's water stays clean
        }

        /// <summary>
        /// The spring is lit: the zone's water runs clean, so its toxic drain stops (River Mouth Run is in clean
        /// water). Only the drain component goes: its collider stays, since the zone's bounds (which zone the
        /// diver is in, the cleanse area) come from it.
        /// </summary>
        private void CleanWater(bool instant = true)
        {
            if (Zone != null && Zone.ToxicVolume != null) Zone.ToxicVolume.enabled = false;
            foreach (ToxicWaterVolume v in _toxicWater) if (v != null) v.gameObject.SetActive(false);
            // And it looks clean: the zone's murk, fog and grade clear (as at a cleanse, without the cleanse),
            // with the zone-cleansed sound, as when any zone runs clean (not on loading a save).
            if (Zone != null) PollutionDirector.Instance?.MarkCleared(Zone.ZoneId, instant);
            if (!instant) Sfx.Play(SfxCue.ZoneCleansed);
        }

        // The lost spots are where the builder left each tile (its pose in the scene is the lost pose).
        [SerializeField] private List<Transform> _lostSpots = new List<Transform>();
        private Vector3 LostPos(int g) => g < _lostSpots.Count && _lostSpots[g] != null ? _lostSpots[g].position : _tiles[g].transform.position;
        private Quaternion LostRot(int g) => g < _lostSpots.Count && _lostSpots[g] != null ? _lostSpots[g].rotation : _tiles[g].transform.rotation;

        // ───────────────────────── Part 1: find and set ─────────────────────────

        private bool OnPick(TubodTile tile)
        {
            if (!IsRunning || !_started || _partTwo || _carried != null) return false;
            if (tile.Heavy && !IsRiding()) return false;   // its prompt says to call the dugong
            PlayerController pc = PlayerController.Instance;
            if (pc == null) return false;
            _carried = tile;
            tile.Carry(pc.transform);
            pc.SetSpeedMultiplier(this, _carrySpeed);
            Sfx.PlayAt(SfxCue.ItemPickup, tile.transform.position);
            StopHeavyHint();
            ObjectiveTracker.Instance?.SetObjective(_stones[tile.Glyph].transform);
            ChallengeManager.Instance?.ReportCorrectAction();
            return true;
        }

        private string StonePrompt(TubodStone stone)
        {
            if (!IsRunning || !_started || _waking) return null;
            if (!_partTwo)
            {
                if (_carried == null || stone.TileSet) return null;
                // Only right in front of the glyph, never from behind or beside the stone.
                PlayerController pc = PlayerController.Instance;
                return pc == null || stone.InFrontOfGlyph(pc.transform.position, _setReach, _setAngle) ? "Set the mark" : null;
            }
            return stone.TileSet ? "Turn" : null;
        }

        private void OnStone(TubodStone stone)
        {
            if (!IsRunning || !_started || _waking) return;
            if (_partTwo) { TurnStone(stone, 1); return; }
            if (_carried == null || stone.TileSet) return;

            if (_carried.Glyph != stone.Glyph)
            {
                // The wrong stone: a dull thud, and the tile stays in her hands.
                _errors++;
                ChallengeManager.Instance?.ReportError();
                Sfx.PlayAt(SfxCue.Wrong, stone.PromptAnchor);
                if (_errors >= _errorLimit) DropCarried();
                return;
            }

            int g = _carried.Glyph;
            _carried = null;
            PlayerController.Instance?.ClearSpeedMultiplier(this);
            SetTile(g, snap: false);
            if (Save != null) Save.AddChallengeId(TileId(g));
            if (g < _toxicWater.Count && _toxicWater[g] != null) _toxicWater[g].gameObject.SetActive(false);
            Sfx.PlayAt(SfxCue.Correct, stone.PromptAnchor);
            TrackLostTiles();
            ChallengeManager.Instance?.ReportCorrectAction();
            ChallengeManager.Instance?.ReportTaskCompleted();
            int left = CountUnset();
            UpdateCounter();
            if (left == 0) BeginPartTwo();
        }

        private void SetTile(int g, bool snap)
        {
            TubodStone stone = _stones[g];
            Transform s = stone.Socket != null ? stone.Socket : stone.transform;
            _tiles[g].SetAt(s.position, s.rotation, _tiles[g].SmallScale * 1.3f);
            stone.SetTile(true, _tiles[g]);
        }

        /// <summary>Too many wrong stones: the carried tile goes back where it was found.</summary>
        private void DropCarried()
        {
            _errors = 0;
            Sfx.Play(SfxCue.MinigameFailed);
            if (_carried != null) { _carried.Lose(); _carried = null; }
            PlayerController.Instance?.ClearSpeedMultiplier(this);
            TrackLostTiles();
        }

        /// <summary>Spirit Sense's guiding light and the audio compass lead to the nearest tile still lost.</summary>
        private void TrackLostTiles()
        {
            var lost = new List<Transform>();
            foreach (TubodTile t in _tiles) if (t != null) lost.Add(t.transform);
            if (CountUnset() == 0) { ObjectiveTracker.Instance?.Clear(); return; }
            ObjectiveTracker.Instance?.SetObjectiveSet(lost, x => { var t = x.GetComponent<TubodTile>(); return t == null || t.Current != TubodTile.State.Lost; });
        }

        // ───────────────────────── Heavy tiles: the dugong shows them ─────────────────────────

        private TubodTile _hinted;

        /// <summary>
        /// Near a heavy tile she can't lift yet (not riding, hands free), the dugong leaves her side and swims
        /// rings round it: this one needs it (Tidebond). It comes back once she's riding, carrying, or away.
        /// </summary>
        private void UpdateHeavyHint()
        {
            TubodTile want = null;
            PlayerController pc = PlayerController.Instance;
            if (!_partTwo && !_waking && _carried == null && pc != null && !IsRiding())
            {
                float best = _heavyHintDistance * _heavyHintDistance;
                foreach (TubodTile t in _tiles)
                {
                    if (t == null || !t.Heavy || t.Current != TubodTile.State.Lost) continue;
                    float d = (t.transform.position - pc.transform.position).sqrMagnitude;
                    // Already circling one: keep it until she's well away (no flip-flop at the edge).
                    if (t == _hinted) d *= 0.6f;
                    if (d < best) { best = d; want = t; }
                }
            }
            if (want == _hinted) return;
            _hinted = want;
            DugongCompanion dugong = DugongCompanion.Instance;
            if (dugong == null) return;
            if (want != null) dugong.CircleAround(want.transform.position, _heavyCircleRadius);
            else dugong.StopCircling();
        }

        private void StopHeavyHint()
        {
            if (_hinted == null) return;
            _hinted = null;
            DugongCompanion.Instance?.StopCircling();
        }

        private int CountUnset()
        {
            int n = 0;
            foreach (TubodStone s in _stones) if (!s.TileSet) n++;
            return n;
        }

        // ───────────────────────── Part 2: light the circle ─────────────────────────

        private void BeginPartTwo()
        {
            _partTwo = true;
            _nextDrift = Time.time + Mathf.Max(8f, _driftEvery);
            StopHeavyHint();
            QuestObjectiveUI.Instance?.SetObjective(DialogueManager.ResolveTokens(_partTwoObjective), true);
            QuestObjectiveUI.Instance?.ClearCounter();
            _nextStone = -1;
            TrackNextStone(0);
        }

        private void TurnStone(TubodStone stone, int by)
        {
            if (!stone.TileSet) return;
            stone.Turn(by);
            Sfx.PlayAt(SfxCue.ButtonTap, stone.BeamOrigin);
            _lastTurned = stone;
            _lastTurnAt = Time.time;
            ChallengeManager.Instance?.ReportCorrectAction();
        }

        private static int CorrectNotchFor(TubodStone from, Vector3 target, int notches)
        {
            Vector3 d = target - from.BeamOrigin; d.y = 0f;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            return Mathf.RoundToInt(Mathf.Repeat(yaw, 360f) / (360f / notches)) % notches;
        }

        private Vector3 TargetOf(int g) => g < _stones.Count - 1 ? _stones[g + 1].BeamOrigin : (_crystal != null ? _crystal.position : transform.position);
        private int CorrectNotch(int g, int notches) => CorrectNotchFor(_stones[g], TargetOf(g), notches);

        private int _nextStone = -1;

        /// <summary>Part 2: the guiding light (and compass) go to the first stone not yet passing the light on.</summary>
        private void TrackNextStone(int g)
        {
            if (g == _nextStone || g < 0 || g >= _stones.Count) return;
            _nextStone = g;
            ObjectiveTracker.Instance?.SetObjective(_stones[g].transform);
        }

        private int WrongNotch(int g, int notches)
        {
            int right = CorrectNotch(g, notches);
            int off = 2 + (g * 3) % Mathf.Max(1, notches - 3);   // a fixed, readable spread of wrong starts
            return (right + off) % notches;
        }

        /// <summary>
        /// Where a stone's beam ends while it isn't aimed right yet. Far off its mark it runs out flat (18 m).
        /// Within two notches of the right aim it tilts up or down toward the next stone's (or the crystal's)
        /// height, a little more the closer it turns, and reaches out to that distance, so on the last turn
        /// the ray climbs smoothly instead of jumping up when it lands (2026-11-26). The turn itself is
        /// animated, so the tilt follows it.
        /// </summary>
        private static Vector3 OffAimEnd(TubodStone s, Vector3 target)
        {
            Vector3 from = s.BeamOrigin;
            Vector3 aim = s.Aim;
            Vector3 to = target - from;
            Vector3 flat = new Vector3(to.x, 0f, to.z);
            float flatDist = flat.magnitude;
            if (flatDist < 0.5f) return from + aim * 18f;
            // How far the stone still has to turn: measured to its right notch, so the tilt is complete exactly
            // when it gets there (the right notch can sit up to half a notch off the exact direction).
            float step = 360f / Mathf.Max(3, s.Notches);
            float aimYaw = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
            float off = Mathf.Abs(Mathf.DeltaAngle(aimYaw, CorrectNotchFor(s, target, s.Notches) * step));
            float near = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Clamp01(off / (2f * step)));   // starts two notches out
            // In the last stretch the ray also bends onto the target itself, so it lands without a jump.
            Vector3 heading = Vector3.Slerp(aim, flat / flatDist, near * near * near).normalized;
            float pitch = Mathf.Atan2(to.y, flatDist) * near;               // radians, toward the target's height
            float length = Mathf.Lerp(18f, to.magnitude, near);
            Vector3 dir = heading * Mathf.Cos(pitch) + Vector3.up * Mathf.Sin(pitch);
            return from + dir * length;
        }

        /// <summary>Follows the light from the sun round the stones. Returns how many links are right.</summary>
        private int DrawChain(out bool reachedCrystal)
        {
            reachedCrystal = false;
            if (_sunBeam != null && _sunFrom != null && _stones.Count > 0)
            {
                _sunBeam.enabled = true;
                _sunBeam.positionCount = 2;
                _sunBeam.SetPosition(0, _sunFrom.position);
                _sunBeam.SetPosition(1, _stones[0].BeamOrigin);
            }
            int good = 0;
            bool lit = true;
            for (int g = 0; g < _stones.Count; g++)
            {
                TubodStone s = _stones[g];
                if (!lit)
                {
                    // Not reached by the light: no beam at all. Only the sunlight from the roof shows, and a
                    // stone's beam appears once the light really bounces off it.
                    s.Blaze(0f);
                    s.DrawBeam(false, Vector3.zero, 0f);
                    continue;
                }
                s.Blaze(1f);
                Vector3 target = TargetOf(g);
                bool hit = !s.Turning && s.Notch == CorrectNotchFor(s, target, s.Notches);
                if (hit)
                {
                    s.DrawBeam(true, target, 1f);
                    good++;
                    if (g == _stones.Count - 1) reachedCrystal = true;
                }
                else
                {
                    s.DrawBeam(true, OffAimEnd(s, target), 0.6f);
                    lit = false;
                }
            }
            return good;
        }

        private void Update()
        {
            if (!IsRunning || !_started) return;
            if (!_partTwo || _waking) { UpdateHeavyHint(); UpdateSense(); return; }

            int good = DrawChain(out bool done);
            if (done) { StartCoroutine(Wake()); return; }
            TrackNextStone(Mathf.Min(good, _stones.Count - 1));

            // Clouds over the roof holes: now and then an aimed stone slips a notch.
            if (_driftEvery > 0f && Time.time >= _nextDrift)
            {
                _nextDrift = Time.time + _driftEvery;
                if (good > 0)
                {
                    int g = good - 1;      // the furthest stone still passing the light on
                    TubodStone s = _stones[g];
                    if (!(s == _lastTurned && Time.time - _lastTurnAt < 4f)) s.Turn(g % 2 == 0 ? 1 : -1);
                }
            }
            UpdateSense();
        }

        // ───────────────────────── The wake ─────────────────────────

        /// <summary>
        /// KO's light reaches the crystal: it fills with light from the bottom up and starts to glow; then
        /// the Tubod wakes too fast. The ground shakes (the quake runs on through River Mouth Run), a pulse
        /// races out over the riverbed and the first geyser bursts. Bulalakaw's conversation follows.
        /// </summary>
        private IEnumerator Wake()
        {
            _waking = true;
            ObjectiveTracker.Instance?.Clear();
            Sfx.Play(SfxCue.Correct);

            // The crystal fills.
            const float fillSeconds = 2.8f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / fillSeconds)
            {
                SetCrystalFill(Mathf.SmoothStep(0f, 1f, t), 0.6f + 0.4f * t);
                yield return null;
            }
            // It glows, brighter and brighter for a breath.
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f)
            {
                SetCrystalFill(1f, 1f + Mathf.Sin(t * Mathf.PI) * 1.2f);
                yield return null;
            }
            SetCrystalFill(1f, 1f);

            // The spring is lit: the zone's water runs clean (the drain stops, the murk clears). The quake waits
            // until it has cleared (user's order, 2026-11-26: clean, then the quake at once, then the talk at once).
            CleanWater(instant: false);
            float clearing = PollutionDirector.Instance != null ? Mathf.Clamp(PollutionDirector.Instance.CleanseSeconds, 1.5f, 10f) : 2f;
            yield return new WaitForSeconds(clearing + 0.4f);

            // The earthquake, and straight into Bulalakaw's conversation (the next step, 02a2_Wake).
            if (_quake != null) _quake.Begin(1f);
            if (_pulse != null) StartCoroutine(Pulse());
            if (_wakeGeyser != null) _wakeGeyser.ForceErupt();
            if (_quake != null) _quake.SetLevel(0.7f);   // the talk opens straight away (its fade shows the shaking)
            ChallengeManager.Instance?.ReportTaskCompleted();   // the circle lit: the last task
        }

        private MaterialPropertyBlock _glowBlock;
        private static readonly int FillId = Shader.PropertyToID("_Fill");
        private static readonly int PulseId = Shader.PropertyToID("_Pulse");

        private void SetCrystalFill(float fill, float pulse)
        {
            if (_crystalGlow == null) return;
            _crystalGlow.enabled = fill > 0.001f;
            if (_glowBlock == null) _glowBlock = new MaterialPropertyBlock();
            _crystalGlow.GetPropertyBlock(_glowBlock);
            _glowBlock.SetFloat(FillId, fill);
            _glowBlock.SetFloat(PulseId, pulse);
            _crystalGlow.SetPropertyBlock(_glowBlock);
        }

        private void LateUpdate()
        {
            // After the wake the crystal breathes softly.
            if (_crystalGlow != null && _crystalGlow.enabled && !_waking && _partTwo && !IsRunning)
                SetCrystalFill(1f, 0.9f + Mathf.Sin(Time.time * 1.4f) * 0.15f);
        }

        private IEnumerator Pulse()
        {
            _pulse.gameObject.SetActive(true);
            var r = _pulse.GetComponent<Renderer>();
            var mpb = new MaterialPropertyBlock();
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 2.2f;
                float s = Mathf.Lerp(2f, 120f, Mathf.Sqrt(t));
                _pulse.localScale = new Vector3(s, 1f, s);
                mpb.SetFloat("_Intensity", (1f - t) * 2.5f);
                if (r != null) r.SetPropertyBlock(mpb);
                yield return null;
            }
            _pulse.gameObject.SetActive(false);
        }

        // ───────────────────────── Hints ─────────────────────────

        private void OnSpiritSense(SpiritSenseActivatedEvent e)
        {
            if (!IsRunning || !_started) return;
            _senseUntil = Time.time + _senseSeconds;
        }

        private void UpdateSense()
        {
            bool on = Time.time < _senseUntil;
            int used = 0;
            if (on)
            {
                if (!_partTwo)
                {
                    foreach (TubodTile t in _tiles)
                        if (t.Current == TubodTile.State.Lost || t.Current == TubodTile.State.Carried)
                            SenseLine(used++, t.transform.position, _stones[t.Glyph].PromptAnchor, t.Current == TubodTile.State.Carried ? 1f : 0.55f);
                }
                else
                {
                    for (int g = 0; g < _stones.Count; g++)
                    {
                        TubodStone s = _stones[g];
                        if (s.Notch == CorrectNotchFor(s, TargetOf(g), s.Notches)) continue;
                        SenseLine(used++, s.BeamOrigin, TargetOf(g), 0.8f);   // the next bounce
                        break;
                    }
                }
            }
            for (int i = used; i < _senseLines.Count; i++) _senseLines[i].enabled = false;
        }

        private void SenseLine(int i, Vector3 a, Vector3 b, float alpha)
        {
            while (_senseLines.Count <= i)
            {
                var go = new GameObject("[TubodSense]");
                go.transform.SetParent(transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.sharedMaterial = _senseLineMaterial;
                lr.widthMultiplier = 0.25f;
                lr.numCapVertices = 2;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _senseLines.Add(lr);
            }
            LineRenderer l = _senseLines[i];
            l.enabled = true;
            l.positionCount = 2;
            l.SetPosition(0, a);
            l.SetPosition(1, b);
            Color c = new Color(0.45f, 1f, 0.75f, alpha);
            l.startColor = c; l.endColor = new Color(c.r, c.g, c.b, alpha * 0.4f);
        }

        private void OnHint(HintRequestedEvent e)
        {
            if (!IsRunning || !_started || _waking) return;
            Sfx.Play(SfxCue.Hint);
            if (_partTwo)
            {
                for (int g = 0; g < _stones.Count; g++)
                {
                    TubodStone s = _stones[g];
                    int right = CorrectNotchFor(s, TargetOf(g), s.Notches);
                    if (s.Notch == right) continue;
                    s.Turn(right - s.Notch);
                    _lastTurned = s; _lastTurnAt = Time.time;
                    return;
                }
                return;
            }
            // Part 1: set the carried tile, or bring the nearest lost one home.
            TubodTile tile = _carried;
            if (tile == null)
            {
                float best = float.MaxValue;
                Vector3 p = PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position;
                foreach (TubodTile t in _tiles)
                {
                    if (t.Current != TubodTile.State.Lost) continue;
                    float d = (t.transform.position - p).sqrMagnitude;
                    if (d < best) { best = d; tile = t; }
                }
                if (tile == null) return;
                _carried = tile;
            }
            OnStone(_stones[tile.Glyph]);
        }

        // ───────────────────────── Finish ─────────────────────────

        private void UpdateCounter() => QuestObjectiveUI.Instance?.SetCounter(_tiles.Count - CountUnset(), _tiles.Count, _counterFormat);

        private void OnChallengeCompleted(ChallengeCompletedEvent evt)
        {
            if (!IsRunning || evt.ChallengeId != StepId) return;
            Finish();
        }

        private void Finish()
        {
            _started = false;
            _waking = false;
            PlayerController.Instance?.ClearSpeedMultiplier(this);
            StopHeavyHint();
            for (int i = 0; i < _senseLines.Count; i++) _senseLines[i].enabled = false;
            ObjectiveTracker.Instance?.Clear();
            QuestObjectiveUI.Instance?.ClearCounter();
            Complete();
        }

        private void DebugForceComplete()
        {
            for (int g = 0; g < _tiles.Count; g++) if (Save != null) Save.AddChallengeId(TileId(g));
            RestoreCompleted();
            if (ChallengeManager.Instance != null && ChallengeManager.Instance.IsChallengeActive) ChallengeManager.Instance.CompleteChallenge(true);
            if (IsRunning) Finish();
        }

#if UNITY_EDITOR
        public void EditorSetup(List<TubodTile> tiles, List<TubodStone> stones, List<Transform> lostSpots, List<ToxicWaterVolume> toxic,
                                List<int> toxicOrder, List<int> heavyOrder, Transform crystal, Transform sunFrom, LineRenderer sunBeam,
                                RiverGeyser wakeGeyser, Transform pulse, Material senseLine, MinigameDifficultyProfile profile,
                                Renderer crystalGlow, RiverQuake quake)
        {
            _crystalGlow = crystalGlow; _quake = quake;
            _tiles = tiles; _stones = stones; _lostSpots = lostSpots; _toxicWater = toxic; _toxicOrder = toxicOrder; _heavyOrder = heavyOrder;
            _crystal = crystal; _sunFrom = sunFrom; _sunBeam = sunBeam; _wakeGeyser = wakeGeyser; _pulse = pulse;
            _senseLineMaterial = senseLine; _profile = profile;
        }

        /// <summary>Play-test driver: walk the whole puzzle (set every tile, aim every stone).</summary>
        public void EditorSolveStep(bool tilesOnly)
        {
            for (int g = 0; g < _tiles.Count; g++)
            {
                if (_stones[g].TileSet) continue;
                _carried = _tiles[g];
                _tiles[g].Carry(PlayerController.Instance != null ? PlayerController.Instance.transform : transform);
                OnStone(_stones[g]);
            }
            if (tilesOnly) return;
            for (int g = 0; g < _stones.Count; g++)
            {
                int right = CorrectNotchFor(_stones[g], TargetOf(g), _stones[g].Notches);
                _stones[g].SetNotches(_stones[g].Notches, right);
            }
        }

        public string EditorState => $"started={_started} part2={_partTwo} waking={_waking} carried={(_carried != null ? _carried.name : "-")} unset={CountUnset()} errors={_errors} hinted={(_hinted != null ? _hinted.name : "-")}";
#endif
    }
}
