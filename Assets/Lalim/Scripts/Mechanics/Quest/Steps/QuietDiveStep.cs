using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Lalim.Challenges.Mindanao;
using Lalim.Core;
using Lalim.DDA;
using Lalim.UI;

namespace Lalim.Mechanics.Quest
{
    /// <summary>
    /// Hinatuan, game 1: Quiet Dive (3rd person). Yúmud's test: plant survey stakes in the glowing
    /// sockets across the fragile floor of her pool without stirring up the silt.
    ///
    ///  - A silt meter sits on the HUD. Swimming faster than a calm pace, Surge dashing, Riptide and
    ///    swimming low over a pale crust fill it; a calm pace lets it drain.
    ///  - When it fills, silt billows up and the pool clouds over: be still (barely moving) for about
    ///    8 s until it settles. Each fill is an error; too many restart the round (stakes pulled up).
    ///  - Spring currents push across the pool; their push doesn't count, only the diver's own pace.
    ///  - Spirit Sense draws a safe line round the crusts to the nearest socket for 15 s and rings
    ///    the crusts; the hint bulb drains the meter (and settles a billow) once.
    ///  - DDA: stakes, fill rate, calm pace limit, spring strength, error limit.
    /// </summary>
    public class QuietDiveStep : QuestStep
    {
        [Tooltip("In order; DDA arms the first N.")]
        [SerializeField] private List<StakeSocket> _sockets = new List<StakeSocket>();
        [SerializeField] private List<FragileCrust> _crusts = new List<FragileCrust>();
        [SerializeField] private List<TideCurrent> _springs = new List<TideCurrent>();
        [SerializeField] private Material _senseMaterial;
        [SerializeField] private Material _murkMaterial;

        [Header("Silt meter (0–1)")]
        [Tooltip("Per second at full speed, scaled by how far over the calm pace the diver is.")]
        [SerializeField, Min(0f)] private float _paceFill = 0.5f;
        [SerializeField, Min(0f)] private float _dashFill = 0.3f;
        [SerializeField, Min(0f)] private float _riptideFill = 0.6f;
        [SerializeField, Min(0f)] private float _crustFill = 0.6f;
        [SerializeField, Min(0f)] private float _drain = 0.12f;
        [SerializeField, Min(1f)] private float _billowSeconds = 8f;
        [Tooltip("Pace (fraction of top speed) that counts as holding still while the silt settles.")]
        [SerializeField, Range(0f, 1f)] private float _stillPace = 0.2f;
        [SerializeField, Min(0.2f)] private float _plantSeconds = 1.5f;
        [SerializeField, Min(1f)] private float _senseSeconds = 15f;

        [Header("DDA")]
        [SerializeField] private MinigameDifficultyProfile _profile;
        [SerializeField, Min(1)] private int _hintBudget = 2;
        [SerializeField, Min(1f)] private float _expectedSeconds = 200f;

        private int _total, _done, _errors, _errorLimit = 3;
        private float _calm = 0.55f, _fillRate = 1f;
        private bool _started, _riptide, _wasDashing, _warnedRising;
        private float _silt, _billowLeft, _crustSaidAt = -99f, _senseUntil;
        private bool _billowing;
        private SiltMeter _meter;
        private ParticleSystem _billow;
        private readonly List<GameObject> _senseLines = new List<GameObject>();

        public float Silt => _silt;
        public bool Billowing => _billowing;
        public int Errors => _errors;

        private void Awake()
        {
            foreach (TideCurrent s in _springs) if (s != null) s.gameObject.SetActive(false);
            foreach (StakeSocket s in _sockets) if (s != null) s.Blocked = () => _billowing;
        }

        private void OnEnable()
        {
            foreach (StakeSocket s in _sockets) if (s != null) s.PlantedNow += OnPlanted;
            EventBus.Subscribe<ChallengeCompletedEvent>(OnChallengeCompleted);
            EventBus.Subscribe<HintRequestedEvent>(OnHint);
            EventBus.Subscribe<SpiritSenseActivatedEvent>(OnSpiritSense);
            EventBus.Subscribe<AbilityActivatedEvent>(OnAbility);
            EventBus.Subscribe<AbilityEndedEvent>(OnAbilityEnded);
        }

        private void OnDisable()
        {
            foreach (StakeSocket s in _sockets) if (s != null) s.PlantedNow -= OnPlanted;
            EventBus.Unsubscribe<ChallengeCompletedEvent>(OnChallengeCompleted);
            EventBus.Unsubscribe<HintRequestedEvent>(OnHint);
            EventBus.Unsubscribe<SpiritSenseActivatedEvent>(OnSpiritSense);
            EventBus.Unsubscribe<AbilityActivatedEvent>(OnAbility);
            EventBus.Unsubscribe<AbilityEndedEvent>(OnAbilityEnded);
            if (_meter != null) _meter.Remove();
        }

        private int Knob(string key, int fallback) => _profile != null && _profile.Has(key) ? _profile.GetInt(key) : fallback;
        private float Knob(string key, float fallback) => _profile != null && _profile.Has(key) ? _profile.Get(key) : fallback;

        // ───────────────────────── Begin / restore ─────────────────────────

        protected override void OnBegin()
        {
            _total = Mathf.Clamp(Knob(Level3DifficultyKnobs.Stakes, 5), 1, _sockets.Count);
            _fillRate = Knob(Level3DifficultyKnobs.SiltFillRate, 1f);
            _calm = Mathf.Clamp(Knob(Level3DifficultyKnobs.CalmPaceLimit, 0.55f), 0.2f, 0.95f);
            _errorLimit = Mathf.Max(1, Knob(Level3DifficultyKnobs.QuietErrorLimit, 3));
            float spring = Knob(Level3DifficultyKnobs.SpringCurrent, 1f);
            foreach (TideCurrent s in _springs)
            {
                if (s == null) continue;
                s.gameObject.SetActive(true);
                s.SetSpeedScale(spring);
            }

            ArmSockets();
            _silt = 0f;
            _errors = 0;
            _billowing = false;
            _started = true;
            _meter = SiltMeter.Ensure();
            _meter.Set(0f, false);

            QuestObjectiveUI.Instance?.SetObjective(DialogueManager.ResolveTokens(ObjectiveText), true);
            UpdateCounter();
            PointNavigation();
            CalloutUI.Say(Level3DialogueScripts.Yumud, Level3DialogueScripts.CalloutQuietIntro, 4f);

            EventBus.Publish(new ChallengeStartedEvent
            {
                Type = ChallengeType.QuietDive,
                ChallengeId = StepId,
                TaskQuantity = _total,
                TimeLimit = 0f,
                HintBudget = _hintBudget,
                Perspective = ChallengePerspective.ThirdPerson
            });
            ChallengeManager.Instance?.SetExpectedCompletionTime(_profile != null ? _profile.expectedSeconds : _expectedSeconds);
            if (_profile != null) ChallengeManager.Instance?.SetExpectedFirstActionTime(_profile.expectedFirstActionSeconds);
        }

        private void ArmSockets()
        {
            _done = 0;
            for (int i = 0; i < _sockets.Count; i++)
            {
                StakeSocket s = _sockets[i];
                if (s == null) continue;
                s.gameObject.SetActive(i < _total);
                if (i < _total) s.Arm(_plantSeconds); else s.Disarm();
            }
        }

        public override void RestoreCompleted()
        {
            int n = Mathf.Clamp(Knob(Level3DifficultyKnobs.Stakes, 5), 1, _sockets.Count);
            for (int i = 0; i < _sockets.Count; i++)
            {
                if (_sockets[i] == null) continue;
                _sockets[i].gameObject.SetActive(i < n);
                if (i < n) _sockets[i].SetPlanted();
            }
        }

        // ───────────────────────── The silt meter ─────────────────────────

        private void OnAbility(AbilityActivatedEvent e) { if (e.Ability == AbilityId.Riptide) _riptide = true; }
        private void OnAbilityEnded(AbilityEndedEvent e) { if (e.Ability == AbilityId.Riptide) _riptide = false; }

        private void Update()
        {
            if (!IsRunning || !_started) return;
            PlayerController pc = PlayerController.Instance;
            if (pc == null) return;

            float top = GameConstants.Player.MOVE_SPEED;
            float pace = pc.Velocity.magnitude / top;   // the diver's own stroke; currents don't count
            bool dashing = pc.IsDashing;
            bool dashStarted = dashing && !_wasDashing;
            _wasDashing = dashing;
            float dt = Time.deltaTime;

            if (_billowing)
            {
                if (pace <= _stillPace && !dashing) _billowLeft -= dt;
                _meter.Set(Mathf.Clamp01(_billowLeft / _billowSeconds), true);
                if (_billowLeft <= 0f) Settle();
            }
            else
            {
                float add = 0f;
                if (dashStarted) add += _dashFill;
                if (_riptide) add += _riptideFill * dt;
                if (pace > _calm) add += (pace - _calm) / Mathf.Max(0.05f, 1f - _calm) * _paceFill * dt;
                FragileCrust crust = CrustUnder(pc.transform.position);
                if (crust != null)
                {
                    add += _crustFill * dt;
                    crust.Crack();
                    if (Time.time - _crustSaidAt > 6f)
                    {
                        _crustSaidAt = Time.time;
                        CalloutUI.Say(Level3DialogueScripts.Yumud, Level3DialogueScripts.CalloutQuietCrust, 3f);
                    }
                }
                if (add > 0f) _silt += add * _fillRate;
                else _silt -= _drain * dt;
                _silt = Mathf.Clamp01(_silt);

                if (_silt >= 0.7f && !_warnedRising) { _warnedRising = true; CalloutUI.Say(Level3DialogueScripts.Yumud, Level3DialogueScripts.CalloutQuietRising, 2.5f); }
                if (_silt < 0.4f) _warnedRising = false;
                _meter.Set(_silt, false);
                if (_silt >= 1f) Billow(pc.transform.position);
            }

            if (_senseLines.Count > 0 && Time.time > _senseUntil) ClearSense();
        }

        private FragileCrust CrustUnder(Vector3 p)
        {
            foreach (FragileCrust c in _crusts) if (c != null && c.gameObject.activeInHierarchy && c.Touching(p)) return c;
            return null;
        }

        private void Billow(Vector3 at)
        {
            _billowing = true;
            _billowLeft = _billowSeconds;
            _errors++;
            ChallengeManager.Instance?.ReportError();
            Sfx.Play(SfxCue.Wrong);
            PlayBillow(at);
            _meter.Cloud(true);
            if (_errors >= _errorLimit)
            {
                _errors = 0;
                Sfx.Play(SfxCue.MinigameFailed);
                CalloutUI.Say(Level3DialogueScripts.Yumud, Level3DialogueScripts.CalloutQuietRestart, 5f);
                ArmSockets();
                UpdateCounter();
                PointNavigation();
            }
            else CalloutUI.Say(Level3DialogueScripts.Yumud, Level3DialogueScripts.CalloutQuietBillow, 4f);
        }

        private void Settle()
        {
            _billowing = false;
            _silt = 0.35f;
            _warnedRising = false;
            _meter.Cloud(false);
            if (_billow != null) _billow.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            CalloutUI.Say(Level3DialogueScripts.Yumud, Level3DialogueScripts.CalloutQuietSettled, 2.5f);
        }

        private void PlayBillow(Vector3 at)
        {
            if (_billow == null)
            {
                var go = new GameObject("SiltBillow");
                go.transform.SetParent(transform, false);
                _billow = go.AddComponent<ParticleSystem>();
                _billow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ParticleSystem.MainModule main = _billow.main;
                main.playOnAwake = false;
                main.loop = true;
                main.duration = 2f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(3f, 7f);
                main.startColor = new Color(0.45f, 0.4f, 0.3f, 0.7f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.maxParticles = 300;
                ParticleSystem.EmissionModule emission = _billow.emission;
                emission.rateOverTime = 40f;
                ParticleSystem.ShapeModule shape = _billow.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 6f;
                ParticleSystem.ColorOverLifetimeModule col = _billow.colorOverLifetime;
                col.enabled = true;
                var fade = new Gradient();
                fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                             new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.8f, 0.2f), new GradientAlphaKey(0f, 1f) });
                col.color = fade;
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = _murkMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            _billow.transform.position = at;
            _billow.Play();
        }

        // ───────────────────────── Stakes ─────────────────────────

        private void OnPlanted(StakeSocket s)
        {
            if (!IsRunning || !_started) return;
            _done++;
            UpdateCounter();
            PointNavigation();
            ChallengeManager.Instance?.ReportPlayerAction();
            ChallengeManager.Instance?.ReportCorrectAction();
            if (_done < _total) CalloutUI.Say(Level3DialogueScripts.Yumud, Level3DialogueScripts.CalloutQuietStake(_total - _done), 3f);
            ChallengeManager.Instance?.ReportTaskCompleted();   // the last one completes the challenge
        }

        private void UpdateCounter() => QuestObjectiveUI.Instance?.SetCounter(_done, _total, "Stakes planted: {0} / {1}");

        private void PointNavigation()
        {
            ObjectiveTracker tracker = ObjectiveTracker.Instance;
            if (tracker == null) return;
            var targets = new List<Transform>();
            for (int i = 0; i < _total && i < _sockets.Count; i++) if (_sockets[i] != null && !_sockets[i].Planted) targets.Add(_sockets[i].transform);
            tracker.SetObjectiveSet(targets, t =>
            {
                if (t == null) return true;
                StakeSocket s = t.GetComponent<StakeSocket>();
                return s == null || s.Planted;
            });
        }

        // ───────────────────────── Hints ─────────────────────────

        private void OnHint(HintRequestedEvent e)
        {
            if (!IsRunning || !_started) return;
            Sfx.Play(SfxCue.Hint);
            _silt = 0f;
            if (_billowing) { _billowLeft = 0f; Settle(); _silt = 0f; }
            _meter.Set(0f, false);
        }

        private void OnSpiritSense(SpiritSenseActivatedEvent e)
        {
            if (!IsRunning || !_started) return;
            ClearSense();
            _senseUntil = Time.time + _senseSeconds;
            PlayerController pc = PlayerController.Instance;
            if (pc != null)
            {
                StakeSocket next = null;
                float best = float.MaxValue;
                for (int i = 0; i < _total && i < _sockets.Count; i++)
                {
                    StakeSocket s = _sockets[i];
                    if (s == null || s.Planted) continue;
                    float d = Vector3.Distance(pc.transform.position, s.transform.position);
                    if (d < best) { best = d; next = s; }
                }
                if (next != null) _senseLines.Add(Line("[Sense] Safe line", SafeLine(pc.transform.position, next.transform.position), new Color(0.35f, 1f, 0.5f, 0.9f), 0.3f));
            }
            foreach (FragileCrust c in _crusts)
            {
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                c.Glow(new Color(1f, 0.25f, 0.2f) * 2f);
                var ring = new Vector3[25];
                for (int j = 0; j < ring.Length; j++)
                {
                    float a = j / 24f * Mathf.PI * 2f;
                    ring[j] = c.transform.position + new Vector3(Mathf.Cos(a) * (c.Radius + 0.8f), 0.4f, Mathf.Sin(a) * (c.Radius + 0.8f));
                }
                _senseLines.Add(Line("[Sense] Crust", ring, new Color(1f, 0.3f, 0.25f, 0.9f), 0.2f));
            }
        }

        /// <summary>A line to the socket, high enough above the floor, bent round any crust in the way.</summary>
        private Vector3[] SafeLine(Vector3 from, Vector3 to)
        {
            var pts = new List<Vector3> { from };
            Vector3 a = from, b = to + Vector3.up * 1.5f;
            foreach (FragileCrust c in _crusts)
            {
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                Vector3 kp = c.transform.position, fa = a, fb = b;
                fa.y = fb.y = kp.y = 0f;
                float t = Mathf.Clamp01(Vector3.Dot(kp - fa, fb - fa) / Mathf.Max(0.01f, (fb - fa).sqrMagnitude));
                Vector3 closest = fa + (fb - fa) * t;
                if ((kp - closest).magnitude > c.Radius + 1.5f || t <= 0.02f || t >= 0.98f) continue;
                Vector3 side = (closest - kp).sqrMagnitude > 0.01f ? (closest - kp).normalized : Vector3.Cross(Vector3.up, fb - fa).normalized;
                Vector3 detour = Vector3.Lerp(a, b, t) + side * (c.Radius + 3f);
                detour.y = Mathf.Max(detour.y, c.transform.position.y + 3f);
                pts.Add(detour);
            }
            pts.Add(b);
            return pts.ToArray();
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
            foreach (FragileCrust c in _crusts) if (c != null) c.ClearGlow();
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
            _billowing = false;
            ClearSense();
            if (_billow != null) _billow.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (_meter != null) _meter.Remove();
            _meter = null;
            foreach (TideCurrent s in _springs) if (s != null) s.gameObject.SetActive(false);
            ObjectiveTracker.Instance?.Clear();
            QuestObjectiveUI.Instance?.ClearCounter();
            Complete();
        }

        private void DebugForceComplete()
        {
            for (int i = 0; i < _sockets.Count; i++) if (_sockets[i] != null && _sockets[i].gameObject.activeSelf) _sockets[i].SetPlanted();
            if (ChallengeManager.Instance != null && ChallengeManager.Instance.IsChallengeActive) ChallengeManager.Instance.CompleteChallenge(true);
            if (IsRunning) Finish();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Play-test driver: stir the silt by this much (as if the diver had rushed).</summary>
        public void DebugStir(float amount)
        {
            if (_billowing) return;
            _silt = Mathf.Clamp01(_silt + amount);
            PlayerController pc = PlayerController.Instance;
            if (_silt >= 1f && pc != null) Billow(pc.transform.position);
        }
#endif

#if UNITY_EDITOR
        public void EditorSetup(List<StakeSocket> sockets, List<FragileCrust> crusts, List<TideCurrent> springs, Material sense, Material murk, MinigameDifficultyProfile profile)
        {
            _sockets = sockets;
            _crusts = crusts;
            _springs = springs;
            _senseMaterial = sense;
            _murkMaterial = murk;
            _profile = profile;
        }
#endif

        // ───────────────────────── HUD ─────────────────────────

        /// <summary>The silt meter (top centre) and the brown cloud over the screen while the silt is up.</summary>
        private class SiltMeter : MonoBehaviour
        {
            private RectTransform _fill;
            private Image _fillImage, _cloud;
            private TextMeshProUGUI _label;
            private float _cloudTarget;

            public static SiltMeter Ensure()
            {
                var go = new GameObject("[SiltMeter]", typeof(Canvas), typeof(CanvasScaler));
                var canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 4;
                var scaler = go.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                var m = go.AddComponent<SiltMeter>();

                m._cloud = Box("Cloud", go.transform, new Color(0.32f, 0.27f, 0.18f, 0f));
                var crt = m._cloud.rectTransform;
                crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one; crt.offsetMin = crt.offsetMax = Vector2.zero;

                Image back = Box("Meter", go.transform, new Color(0f, 0f, 0f, 0.55f));
                RectTransform brt = back.rectTransform;
                brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 1f);
                brt.pivot = new Vector2(0.5f, 1f);
                brt.anchoredPosition = new Vector2(0f, -150f);
                brt.sizeDelta = new Vector2(460f, 30f);

                m._fillImage = Box("Fill", back.transform, new Color(0.4f, 0.85f, 0.5f, 0.95f));
                m._fill = m._fillImage.rectTransform;
                m._fill.anchorMin = Vector2.zero; m._fill.anchorMax = new Vector2(0f, 1f);
                m._fill.offsetMin = new Vector2(3f, 3f); m._fill.offsetMax = new Vector2(-3f, -3f);

                var labelGo = new GameObject("Label", typeof(RectTransform));
                labelGo.transform.SetParent(back.transform, false);
                m._label = labelGo.AddComponent<TextMeshProUGUI>();
                m._label.alignment = TextAlignmentOptions.Center;
                m._label.fontSize = 22f;
                m._label.color = Color.white;
                m._label.raycastTarget = false;
                var lrt = (RectTransform)labelGo.transform;
                lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = lrt.offsetMax = Vector2.zero;
                m._label.text = "Silt";
                return m;
            }

            private static Image Box(string name, Transform parent, Color colour)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                var img = go.GetComponent<Image>();
                img.color = colour;
                img.raycastTarget = false;
                return img;
            }

            /// <summary>The meter's level; while settling it shows the time left to hold still.</summary>
            public void Set(float level, bool settling)
            {
                _fill.anchorMax = new Vector2(Mathf.Clamp01(level), 1f);
                _fillImage.color = settling ? new Color(0.75f, 0.6f, 0.35f, 0.95f)
                    : Color.Lerp(new Color(0.4f, 0.85f, 0.5f, 0.95f), new Color(0.95f, 0.3f, 0.2f, 0.95f), Mathf.InverseLerp(0.4f, 1f, level));
                _label.text = settling ? "Silt is up: hold still" : "Silt";
            }

            public void Cloud(bool on) => _cloudTarget = on ? 0.72f : 0f;

            public void Remove() { if (this != null) Destroy(gameObject); }

            private void Update()
            {
                Color c = _cloud.color;
                c.a = Mathf.MoveTowards(c.a, _cloudTarget, Time.deltaTime * (_cloudTarget > c.a ? 1.5f : 0.4f));
                _cloud.color = c;
            }
        }
    }
}
