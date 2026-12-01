using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Lalim.Challenges.Mindanao;
using Lalim.Core;
using Lalim.DDA;
using Lalim.UI;

namespace Lalim.Mechanics.Quest
{
    /// <summary>
    /// Laguindingan, game 1: Outfall Tracker (3rd person). A toxic trail drifts through Bulalakaw's
    /// cavern, growing thicker toward its source. The diver follows it upstream, leg by leg, to each
    /// outfall and plants a Coral Seed there during a pause in its bursts; the seed grows into a filter
    /// bed and that leg of the trail clears. The next leg starts at the new filter bed.
    ///
    ///  - Some legs fork: the decoy branches carry only cloudy runoff and thin out. Swimming far
    ///    enough down one fades it and counts as an error; three errors restart the leg from its start.
    ///  - The compass gives only the bearing to the outfall; the trail itself shows the way.
    ///  - Spirit Sense paints the trail red and the harmless runoff green for 15 s; the hint bulb
    ///    marks the right branch at the next fork (or the outfall when there is none).
    ///  - DDA: outfalls, forks, decoy branches per fork, plant time and the pause between bursts.
    ///    Each planted outfall is one ChallengeManager task and is saved.
    /// </summary>
    public class OutfallTrackerStep : QuestStep
    {
        [Serializable]
        public class Leg
        {
            public TrailPlume trail;
            public List<TrailPlume> decoys = new List<TrailPlume>();
            public Outfall outfall;
        }

        [SerializeField] private List<Leg> _legs = new List<Leg>();

        [Header("Rules")]
        [Tooltip("How far down a decoy (0 fork … 1 its end) the diver swims before it fades: an error.")]
        [SerializeField, Range(0.2f, 1f)] private float _lostAfter = 0.65f;
        [Tooltip("Within this many metres of a path counts as following it.")]
        [SerializeField, Min(2f)] private float _onPath = 16f;
        [SerializeField, Min(1)] private int _errorLimit = 3;
        [SerializeField, Min(1f)] private float _senseSeconds = 15f;
        [SerializeField] private Color _senseToxic = new Color(1f, 0.25f, 0.2f, 0.7f);
        [SerializeField] private Color _senseClean = new Color(0.35f, 1f, 0.55f, 0.55f);
        [SerializeField] private Material _hintMaterial;

        [Header("DDA")]
        [SerializeField] private MinigameDifficultyProfile _profile;
        [SerializeField, Min(1)] private int _hintBudget = 2;
        [SerializeField, Min(1f)] private float _expectedSecondsPerOutfall = 80f;
        [SerializeField] private string _counterFormat = "Outfalls filtered: {0} / {1}";

        private int _total;
        private int _done;
        private int _current = -1;
        private int _errors;
        private bool _started;
        private int _forksLeft;
        private bool _currentForked;
        private readonly List<TrailPlume> _liveDecoys = new List<TrailPlume>();
        private readonly HashSet<Outfall> _warnedBurst = new HashSet<Outfall>();
        private GameObject _hintMarker;
        private Coroutine _next;

        private static SaveData Save => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

        private void Awake()
        {
            foreach (Leg leg in _legs) HideLeg(leg, snap: true);
        }

        private void OnEnable()
        {
            foreach (Leg leg in _legs) if (leg.outfall != null) { leg.outfall.PlantedNow += OnPlanted; leg.outfall.SeedKnockedLoose += OnKnockedLoose; }
            EventBus.Subscribe<ChallengeCompletedEvent>(OnChallengeCompleted);
            EventBus.Subscribe<HintRequestedEvent>(OnHint);
            EventBus.Subscribe<SpiritSenseActivatedEvent>(OnSpiritSense);
        }

        private void OnDisable()
        {
            foreach (Leg leg in _legs) if (leg.outfall != null) { leg.outfall.PlantedNow -= OnPlanted; leg.outfall.SeedKnockedLoose -= OnKnockedLoose; }
            EventBus.Unsubscribe<ChallengeCompletedEvent>(OnChallengeCompleted);
            EventBus.Unsubscribe<HintRequestedEvent>(OnHint);
            EventBus.Unsubscribe<SpiritSenseActivatedEvent>(OnSpiritSense);
        }

        // ───────────────────────── Begin / restore ─────────────────────────

        protected override void OnBegin()
        {
            _total = Mathf.Clamp(Knob(Level3DifficultyKnobs.Outfalls, _legs.Count), 1, _legs.Count);
            _forksLeft = Knob(Level3DifficultyKnobs.Forks, _total);
            _done = 0;
            for (int i = 0; i < _total; i++)
            {
                if (!IsPlanted(i)) continue;
                _done++;
                _legs[i].outfall.SetPlanted();
            }
            int remaining = _total - _done;
            if (remaining <= 0) { Complete(); return; }

            _started = true;
            _errors = 0;
            QuestObjectiveUI.Instance?.SetObjective(DialogueManager.ResolveTokens(ObjectiveText), true);
            UpdateCounter();

            EventBus.Publish(new ChallengeStartedEvent
            {
                Type = ChallengeType.OutfallTracker,
                ChallengeId = StepId,
                TaskQuantity = remaining,
                TimeLimit = 0f,
                HintBudget = _hintBudget,
                Perspective = ChallengePerspective.ThirdPerson
            });
            ChallengeManager.Instance?.SetExpectedCompletionTime(remaining * _expectedSecondsPerOutfall);
            if (_profile != null) ChallengeManager.Instance?.SetExpectedFirstActionTime(_profile.expectedFirstActionSeconds);

            ArmLeg(NextUnplanted());
        }

        public override void RestoreCompleted()
        {
            foreach (Leg leg in _legs)
            {
                HideLeg(leg, snap: true);
                if (leg.outfall != null) leg.outfall.SetPlanted();
            }
        }

        private int Knob(string key, int fallback) => _profile != null && _profile.Has(key) ? _profile.GetInt(key) : fallback;
        private float Knob(string key, float fallback) => _profile != null && _profile.Has(key) ? _profile.Get(key) : fallback;

        private string OutfallId(int i) => $"{StepId}_outfall_{i}";
        private bool IsPlanted(int i) => Save != null && Save.HasChallengeId(OutfallId(i));

        private int NextUnplanted()
        {
            for (int i = 0; i < _total; i++) if (!_legs[i].outfall.Planted) return i;
            return -1;
        }

        // ───────────────────────── Legs ─────────────────────────

        private void ArmLeg(int index)
        {
            if (_current >= 0 && _current < _legs.Count) HideLeg(_legs[_current], snap: false);
            _current = index;
            if (index < 0) return;
            Leg leg = _legs[index];
            leg.trail.Show(true, 2f);

            // This leg forks if the run still has forks to give; it shows as many decoys as DDA allows.
            _liveDecoys.Clear();
            int decoys = _forksLeft > 0 ? Mathf.Min(Knob(Level3DifficultyKnobs.DecoyBranches, 1), leg.decoys.Count) : 0;
            _currentForked = decoys > 0;
            if (_currentForked) _forksLeft--;
            for (int i = 0; i < leg.decoys.Count; i++)
            {
                bool on = i < decoys;
                leg.decoys[i].Show(on, 2f);
                if (on) _liveDecoys.Add(leg.decoys[i]);
            }

            leg.outfall.Arm(Knob(Level3DifficultyKnobs.OutfallPause, 5f), Knob(Level3DifficultyKnobs.PlantSeconds, 4f));
            ObjectiveTracker.Instance?.SetObjective(leg.outfall.transform);
        }

        private static void HideLeg(Leg leg, bool snap)
        {
            if (leg.trail != null) { if (snap) leg.trail.Snap(false); else leg.trail.Show(false, 3f); }
            foreach (TrailPlume d in leg.decoys) if (d != null) { if (snap) d.Snap(false); else d.Show(false, 2f); }
            if (leg.outfall != null) leg.outfall.Disarm();
        }

        private void Update()
        {
            if (!IsRunning || !_started || _current < 0) return;
            PlayerController pc = PlayerController.Instance;
            if (pc == null) return;
            Vector3 p = pc.transform.position;
            Leg leg = _legs[_current];
            leg.trail.Progress(p, out float offTrail);

            for (int i = _liveDecoys.Count - 1; i >= 0; i--)
            {
                TrailPlume decoy = _liveDecoys[i];
                float along = decoy.Progress(p, out float off);
                if (along < _lostAfter || off > _onPath || off > offTrail) continue;
                // Down the wrong branch: the runoff thins away, and that's an error.
                _liveDecoys.RemoveAt(i);
                decoy.Show(false, 2.5f);
                OnError();
            }
        }

        private void OnError()
        {
            _errors++;
            ChallengeManager.Instance?.ReportError();
            Sfx.PlayAt(SfxCue.Wrong, PlayerController.Instance != null ? PlayerController.Instance.transform.position : transform.position);
            if (_errors >= _errorLimit) { RestartLeg(); return; }
            CalloutUI.Say(Level3DialogueScripts.Bulalakaw, Level3DialogueScripts.CalloutOutfallWrongBranch, 4.2f);
        }

        /// <summary>Three wrong branches: back to where this leg starts, with its forks as they were.</summary>
        private void RestartLeg()
        {
            _errors = 0;
            Sfx.Play(SfxCue.MinigameFailed);
            CalloutUI.Say(Level3DialogueScripts.Bulalakaw, Level3DialogueScripts.CalloutOutfallRestart, 4.8f);
            Leg leg = _legs[_current];
            PlayerController pc = PlayerController.Instance;
            if (pc != null) pc.SetPosition(leg.trail.Start + Vector3.up * 0.5f);
            if (_currentForked) _forksLeft++;   // re-arming spends this leg's fork again
            int index = _current;
            _current = -1;
            HideLeg(leg, snap: true);
            ArmLeg(index);
        }

        private void OnKnockedLoose(Outfall outfall)
        {
            if (!IsRunning || !_warnedBurst.Add(outfall)) return;
            CalloutUI.Say(Level3DialogueScripts.Bulalakaw, Level3DialogueScripts.CalloutOutfallBurst, 4.2f);
        }

        private void OnPlanted(Outfall outfall)
        {
            if (!IsRunning || !_started) return;
            int index = _legs.FindIndex(l => l.outfall == outfall);
            if (index < 0) return;
            if (Save != null) Save.AddChallengeId(OutfallId(index));
            _done++;
            UpdateCounter();
            HideHint();
            HideLeg(_legs[index], snap: false);
            _current = -1;
            ObjectiveTracker.Instance?.Clear();
            ChallengeManager.Instance?.ReportCorrectAction();
            if (_done < _total)
            {
                CalloutUI.Say(Level3DialogueScripts.Bulalakaw, Level3DialogueScripts.CalloutOutfallPlanted(_total - _done), 4.5f);
                if (_next != null) StopCoroutine(_next);
                _next = StartCoroutine(NextLegSoon());
            }
            ChallengeManager.Instance?.ReportTaskCompleted();   // the last one completes the challenge
        }

        private IEnumerator NextLegSoon()
        {
            yield return new WaitForSeconds(2.5f);
            _next = null;
            if (IsRunning) ArmLeg(NextUnplanted());
        }

        // ───────────────────────── Hints ─────────────────────────

        private void OnSpiritSense(SpiritSenseActivatedEvent e)
        {
            if (!IsRunning || !_started || _current < 0) return;
            Leg leg = _legs[_current];
            leg.trail.Tint(_senseToxic, _senseSeconds);
            foreach (TrailPlume d in _liveDecoys) d.Tint(_senseClean, _senseSeconds);
        }

        private void OnHint(HintRequestedEvent e)
        {
            if (!IsRunning || !_started || _current < 0) return;
            Sfx.Play(SfxCue.Hint);
            Leg leg = _legs[_current];
            Vector3 mark;
            if (_liveDecoys.Count > 0)
            {
                // A little way up the true trail past the first fork that's still open.
                TrailPlume fork = _liveDecoys[0];
                float at = leg.trail.Progress(fork.Start, out _) * leg.trail.Length;
                mark = leg.trail.Sample(at + 14f);
            }
            else mark = leg.outfall.transform.position + Vector3.up * 1.5f;
            ShowHint(mark);
        }

        private void ShowHint(Vector3 at)
        {
            if (_hintMarker == null)
            {
                _hintMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _hintMarker.name = "[OutfallHint]";
                Destroy(_hintMarker.GetComponent<Collider>());
                _hintMarker.transform.localScale = Vector3.one * 1.4f;
                var r = _hintMarker.GetComponent<Renderer>();
                if (_hintMaterial != null) r.sharedMaterial = _hintMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            _hintMarker.transform.position = at;
            _hintMarker.SetActive(true);
            CancelInvoke(nameof(HideHint));
            Invoke(nameof(HideHint), 14f);
        }

        private void HideHint() { if (_hintMarker != null) _hintMarker.SetActive(false); }

        // ───────────────────────── Finish ─────────────────────────

        private void UpdateCounter() => QuestObjectiveUI.Instance?.SetCounter(_done, _total, _counterFormat);

        private void OnChallengeCompleted(ChallengeCompletedEvent evt)
        {
            if (!IsRunning || evt.ChallengeId != StepId) return;
            Finish();
        }

        private void Finish()
        {
            _started = false;
            if (_next != null) { StopCoroutine(_next); _next = null; }
            HideHint();
            foreach (Leg leg in _legs) HideLeg(leg, snap: false);
            _current = -1;
            ObjectiveTracker.Instance?.Clear();
            QuestObjectiveUI.Instance?.ClearCounter();
            Complete();
        }

        private void DebugForceComplete()
        {
            for (int i = 0; i < _legs.Count; i++)
            {
                if (Save != null) Save.AddChallengeId(OutfallId(i));
                if (_legs[i].outfall != null) _legs[i].outfall.SetPlanted();
            }
            if (ChallengeManager.Instance != null && ChallengeManager.Instance.IsChallengeActive) ChallengeManager.Instance.CompleteChallenge(true);
            if (IsRunning) Finish();
        }

#if UNITY_EDITOR
        public void EditorSetup(List<Leg> legs, MinigameDifficultyProfile profile, Material hintMaterial)
        {
            _legs = legs;
            _profile = profile;
            _hintMaterial = hintMaterial;
        }
#endif
    }
}
