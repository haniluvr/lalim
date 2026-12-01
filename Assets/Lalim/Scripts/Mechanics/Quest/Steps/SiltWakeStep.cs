using System.Collections.Generic;
using UnityEngine;
using Lalim.Challenges.Mindanao;
using Lalim.Core;
using Lalim.DDA;
using Lalim.UI;

namespace Lalim.Mechanics.Quest
{
    /// <summary>
    /// Laguindingan, game 2: Silt Wake (3rd person). With the outfalls filtered, the old silt still
    /// chokes Bulalakaw's river mouth. Drifting silt clouds must be moved, not destroyed: dash through
    /// a cloud with Surge to shove it about 8 m, or ride a Riptide wake through it to carry it much
    /// further, until it sinks into a settling pit. A Moontide current carries a cloud on its own.
    ///
    ///  - A cloud that reaches a living coral head smothers it: an error, and the cloud is knocked
    ///    back. Too many errors restart the round (clouds home, coral restored).
    ///  - Spirit Sense draws each cloud's drift in green and the coral danger rings in red for 15 s;
    ///    the hint bulb guides one cloud into the nearest free pit.
    ///  - DDA: cloud count, drift speed, pit size, coral heads in the way, error limit. Each settled
    ///    cloud is one ChallengeManager task and is saved.
    /// </summary>
    public class SiltWakeStep : QuestStep
    {
        [SerializeField] private List<SiltCloud> _clouds = new List<SiltCloud>();
        [SerializeField] private List<SiltPit> _pits = new List<SiltPit>();
        [Tooltip("In order of how much in the way they are; DDA turns on the first N.")]
        [SerializeField] private List<SiltCoralHead> _corals = new List<SiltCoralHead>();

        [Header("Pushing")]
        [SerializeField, Min(1f)] private float _surgePush = 8f;
        [SerializeField, Min(1f)] private float _riptidePush = 22f;
        [Tooltip("Extra reach beyond the cloud's radius that counts as dashing through it.")]
        [SerializeField, Min(0f)] private float _contactSlack = 1.5f;
        [SerializeField, Min(1f)] private float _senseSeconds = 15f;
        [SerializeField] private Material _senseMaterial;

        [Header("DDA")]
        [SerializeField] private MinigameDifficultyProfile _profile;
        [SerializeField, Min(1)] private int _hintBudget = 2;
        [SerializeField, Min(1f)] private float _expectedSecondsPerCloud = 55f;
        [SerializeField] private string _counterFormat = "Silt settled: {0} / {1}";

        private int _total;
        private int _done;
        private int _errors;
        private int _errorLimit = 3;
        private bool _started;
        private bool _riptide;
        private bool _wasDashing;
        private int _dashSerial;
        private readonly Dictionary<SiltCloud, int> _pushedOnDash = new Dictionary<SiltCloud, int>();
        private readonly Dictionary<SiltCloud, float> _riptideHitAt = new Dictionary<SiltCloud, float>();
        private readonly List<GameObject> _senseLines = new List<GameObject>();
        private float _senseUntil;

        private static SaveData Save => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

        private void Awake()
        {
            foreach (SiltCloud c in _clouds) if (c != null) c.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ChallengeCompletedEvent>(OnChallengeCompleted);
            EventBus.Subscribe<HintRequestedEvent>(OnHint);
            EventBus.Subscribe<SpiritSenseActivatedEvent>(OnSpiritSense);
            EventBus.Subscribe<AbilityActivatedEvent>(OnAbility);
            EventBus.Subscribe<AbilityEndedEvent>(OnAbilityEnded);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ChallengeCompletedEvent>(OnChallengeCompleted);
            EventBus.Unsubscribe<HintRequestedEvent>(OnHint);
            EventBus.Unsubscribe<SpiritSenseActivatedEvent>(OnSpiritSense);
            EventBus.Unsubscribe<AbilityActivatedEvent>(OnAbility);
            EventBus.Unsubscribe<AbilityEndedEvent>(OnAbilityEnded);
        }

        // ───────────────────────── Begin / restore ─────────────────────────

        protected override void OnBegin()
        {
            _total = Mathf.Clamp(Knob(Level3DifficultyKnobs.Clouds, 3), 1, Mathf.Min(_clouds.Count, _pits.Count));
            _errorLimit = Mathf.Max(1, Knob(Level3DifficultyKnobs.SiltErrorLimit, 3));
            float drift = Knob(Level3DifficultyKnobs.CloudDrift, 0.3f);
            float pitRadius = Knob(Level3DifficultyKnobs.PitRadius, 4.5f);
            int corals = Mathf.Clamp(Knob(Level3DifficultyKnobs.CoralHeadsInWay, 4), 0, _corals.Count);

            for (int i = 0; i < _pits.Count; i++)
            {
                _pits[i].SetRadius(pitRadius);
                _pits[i].Fill(false);
                _pits[i].gameObject.SetActive(i < _total);
            }
            for (int i = 0; i < _corals.Count; i++)
            {
                _corals[i].gameObject.SetActive(i < corals);
                _corals[i].Restore();
            }

            _done = 0;
            for (int i = 0; i < _clouds.Count; i++)
            {
                SiltCloud c = _clouds[i];
                bool used = i < _total;
                if (used && IsSettled(i)) { c.SetSettled(); _pits[_done].Fill(true); _done++; continue; }
                c.gameObject.SetActive(used);
                c.SetDriftSpeed(drift);
                if (used) c.ResetHome();
            }
            int remaining = _total - _done;
            if (remaining <= 0) { Complete(); return; }

            _started = true;
            _errors = 0;
            QuestObjectiveUI.Instance?.SetObjective(DialogueManager.ResolveTokens(ObjectiveText), true);
            UpdateCounter();
            PointNavigation();
            if (_done == 0) CalloutUI.Say(Level3DialogueScripts.Bulalakaw, Level3DialogueScripts.CalloutSiltIntro, 5.5f);

            EventBus.Publish(new ChallengeStartedEvent
            {
                Type = ChallengeType.SiltWake,
                ChallengeId = StepId,
                TaskQuantity = remaining,
                TimeLimit = 0f,
                HintBudget = _hintBudget,
                Perspective = ChallengePerspective.ThirdPerson
            });
            ChallengeManager.Instance?.SetExpectedCompletionTime(remaining * _expectedSecondsPerCloud);
            if (_profile != null) ChallengeManager.Instance?.SetExpectedFirstActionTime(_profile.expectedFirstActionSeconds);
        }

        public override void RestoreCompleted()
        {
            foreach (SiltCloud c in _clouds) if (c != null) c.SetSettled();
            foreach (SiltCoralHead k in _corals) if (k != null) k.Restore();
            int filled = Mathf.Min(_pits.Count, Mathf.Max(1, Knob(Level3DifficultyKnobs.Clouds, 3)));
            for (int i = 0; i < _pits.Count; i++) _pits[i].Fill(i < filled);
        }

        private int Knob(string key, int fallback) => _profile != null && _profile.Has(key) ? _profile.GetInt(key) : fallback;
        private float Knob(string key, float fallback) => _profile != null && _profile.Has(key) ? _profile.Get(key) : fallback;

        private string CloudId(int i) => $"{StepId}_cloud_{i}";
        private bool IsSettled(int i) => Save != null && Save.HasChallengeId(CloudId(i));

        // ───────────────────────── Play ─────────────────────────

        private void OnAbility(AbilityActivatedEvent e) { if (e.Ability == AbilityId.Riptide) _riptide = true; }
        private void OnAbilityEnded(AbilityEndedEvent e) { if (e.Ability == AbilityId.Riptide) _riptide = false; }

        private void Update()
        {
            if (!IsRunning || !_started) return;
            PlayerController pc = PlayerController.Instance;
            if (pc == null) return;

            bool dashing = pc.IsDashing;
            if (dashing && !_wasDashing) _dashSerial++;
            _wasDashing = dashing;

            Vector3 p = pc.transform.position;
            Vector3 dir = pc.Velocity.sqrMagnitude > 0.5f ? pc.Velocity : pc.transform.forward;

            for (int i = 0; i < _total && i < _clouds.Count; i++)
            {
                SiltCloud c = _clouds[i];
                if (c == null || !c.Live) continue;

                // Dashed through: one shove per dash; a Riptide wake carries it much further.
                if ((dashing || _riptide) && Vector3.Distance(p, c.transform.position) <= c.Radius + _contactSlack)
                {
                    if (_riptide)
                    {
                        if (!_riptideHitAt.TryGetValue(c, out float last) || Time.time - last > 1.2f)
                        {
                            _riptideHitAt[c] = Time.time;
                            c.Push(dir, _riptidePush);
                            ChallengeManager.Instance?.ReportPlayerAction();
                        }
                    }
                    else if (!_pushedOnDash.TryGetValue(c, out int serial) || serial != _dashSerial)
                    {
                        _pushedOnDash[c] = _dashSerial;
                        c.Push(dir, _surgePush);
                        ChallengeManager.Instance?.ReportPlayerAction();
                    }
                }

                SiltPit pit = FreePitAt(c.transform.position);
                if (pit != null) { Settle(i, c, pit); continue; }

                SiltCoralHead coral = CoralUnder(c);
                if (coral != null) Smother(c, coral);
            }

            if (_senseLines.Count > 0 && Time.time > _senseUntil) ClearSense();
        }

        private SiltPit FreePitAt(Vector3 p)
        {
            foreach (SiltPit pit in _pits) if (pit != null && pit.gameObject.activeSelf && !pit.Filled && pit.Contains(p)) return pit;
            return null;
        }

        private SiltCoralHead CoralUnder(SiltCloud c)
        {
            foreach (SiltCoralHead k in _corals)
            {
                if (k == null || !k.gameObject.activeSelf || k.Smothered) continue;
                Vector3 d = c.transform.position - k.transform.position; d.y = 0f;
                if (d.magnitude <= k.Radius + c.Radius * 0.5f) return k;
            }
            return null;
        }

        private void Settle(int index, SiltCloud c, SiltPit pit)
        {
            pit.Fill(true);
            c.SinkInto(pit.transform.position);
            if (Save != null) Save.AddChallengeId(CloudId(index));
            _done++;
            UpdateCounter();
            PointNavigation();
            Sfx.PlayAt(SfxCue.Correct, pit.transform.position);
            ChallengeManager.Instance?.ReportCorrectAction();
            if (_done < _total) CalloutUI.Say(Level3DialogueScripts.Bulalakaw, Level3DialogueScripts.CalloutSiltSettled(_total - _done), 4f);
            ChallengeManager.Instance?.ReportTaskCompleted();   // the last one completes the challenge
        }

        private void Smother(SiltCloud c, SiltCoralHead coral)
        {
            coral.Smother();
            Vector3 away = c.transform.position - coral.transform.position;
            c.Bounce(away.sqrMagnitude > 0.01f ? away : -c.DriftDirection, 7f);
            _errors++;
            ChallengeManager.Instance?.ReportError();
            Sfx.PlayAt(SfxCue.Wrong, coral.transform.position);
            if (_errors >= _errorLimit) { RestartRound(); return; }
            CalloutUI.Say(Level3DialogueScripts.Bulalakaw, Level3DialogueScripts.CalloutSiltSmothered, 4.2f);
        }

        private void RestartRound()
        {
            _errors = 0;
            Sfx.Play(SfxCue.MinigameFailed);
            CalloutUI.Say(Level3DialogueScripts.Bulalakaw, Level3DialogueScripts.CalloutSiltRestart, 4.8f);
            for (int i = 0; i < _total && i < _clouds.Count; i++) if (_clouds[i] != null && _clouds[i].Live) _clouds[i].ResetHome();
            foreach (SiltCoralHead k in _corals) if (k != null) k.Restore();
            ClearSense();
        }

        // ───────────────────────── Hints ─────────────────────────

        private void OnHint(HintRequestedEvent e)
        {
            if (!IsRunning || !_started) return;
            Sfx.Play(SfxCue.Hint);
            PlayerController pc = PlayerController.Instance;
            Vector3 from = pc != null ? pc.transform.position : transform.position;
            SiltCloud best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < _total && i < _clouds.Count; i++)
            {
                SiltCloud c = _clouds[i];
                if (c == null || !c.Live) continue;
                float d = Vector3.Distance(from, c.transform.position);
                if (d < bestD) { bestD = d; best = c; }
            }
            if (best == null) return;
            SiltPit pit = NearestFreePit(best.transform.position);
            if (pit != null) best.GuideTo(pit.transform.position);
        }

        private SiltPit NearestFreePit(Vector3 p)
        {
            SiltPit best = null;
            float bestD = float.MaxValue;
            foreach (SiltPit pit in _pits)
            {
                if (pit == null || !pit.gameObject.activeSelf || pit.Filled) continue;
                float d = Vector3.Distance(p, pit.transform.position);
                if (d < bestD) { bestD = d; best = pit; }
            }
            return best;
        }

        private void OnSpiritSense(SpiritSenseActivatedEvent e)
        {
            if (!IsRunning || !_started) return;
            ClearSense();
            _senseUntil = Time.time + _senseSeconds;
            for (int i = 0; i < _total && i < _clouds.Count; i++)
            {
                SiltCloud c = _clouds[i];
                if (c == null || !c.Live) continue;
                Vector3 a = c.transform.position;
                Vector3 b = a + c.DriftDirection * Mathf.Max(8f, c.DriftSpeed * 25f);
                _senseLines.Add(Line("[Sense] Drift", new[] { a, b }, new Color(0.35f, 1f, 0.5f, 0.9f), 0.35f));
            }
            foreach (SiltCoralHead k in _corals)
            {
                if (k == null || !k.gameObject.activeSelf || k.Smothered) continue;
                var ring = new Vector3[25];
                float r = k.Radius + 1.75f;
                for (int j = 0; j < ring.Length; j++)
                {
                    float a = j / 24f * Mathf.PI * 2f;
                    ring[j] = k.transform.position + new Vector3(Mathf.Cos(a) * r, 0.6f, Mathf.Sin(a) * r);
                }
                _senseLines.Add(Line("[Sense] Coral", ring, new Color(1f, 0.3f, 0.25f, 0.9f), 0.25f));
            }
        }

        private GameObject Line(string name, Vector3[] points, Color colour, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = points.Length;
            lr.SetPositions(points);
            lr.widthMultiplier = width;
            lr.startColor = lr.endColor = colour;
            lr.sharedMaterial = _senseMaterial;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return go;
        }

        private void ClearSense()
        {
            foreach (GameObject g in _senseLines) if (g != null) Destroy(g);
            _senseLines.Clear();
        }

        // ───────────────────────── Finish ─────────────────────────

        private void PointNavigation()
        {
            ObjectiveTracker tracker = ObjectiveTracker.Instance;
            if (tracker == null) return;
            var targets = new List<Transform>();
            for (int i = 0; i < _total && i < _clouds.Count; i++) if (_clouds[i] != null && _clouds[i].Live) targets.Add(_clouds[i].transform);
            tracker.SetObjectiveSet(targets, t =>
            {
                if (t == null) return true;
                SiltCloud c = t.GetComponent<SiltCloud>();
                return c == null || !c.Live;
            });
        }

        private void UpdateCounter() => QuestObjectiveUI.Instance?.SetCounter(_done, _total, _counterFormat);

        private void OnChallengeCompleted(ChallengeCompletedEvent evt)
        {
            if (!IsRunning || evt.ChallengeId != StepId) return;
            Finish();
        }

        private void Finish()
        {
            _started = false;
            ClearSense();
            ObjectiveTracker.Instance?.Clear();
            QuestObjectiveUI.Instance?.ClearCounter();
            Complete();
        }

        private void DebugForceComplete()
        {
            for (int i = 0; i < _clouds.Count; i++)
            {
                if (Save != null) Save.AddChallengeId(CloudId(i));
                if (_clouds[i] != null) _clouds[i].SetSettled();
            }
            foreach (SiltPit pit in _pits) if (pit != null) pit.Fill(true);
            if (ChallengeManager.Instance != null && ChallengeManager.Instance.IsChallengeActive) ChallengeManager.Instance.CompleteChallenge(true);
            if (IsRunning) Finish();
        }

#if UNITY_EDITOR
        public void EditorSetup(List<SiltCloud> clouds, List<SiltPit> pits, List<SiltCoralHead> corals, MinigameDifficultyProfile profile, Material senseMaterial)
        {
            _clouds = clouds;
            _pits = pits;
            _corals = corals;
            _profile = profile;
            _senseMaterial = senseMaterial;
        }
#endif
    }
}
