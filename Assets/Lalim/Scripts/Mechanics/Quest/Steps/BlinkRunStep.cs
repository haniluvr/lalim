using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Lalim.Abilities;
using Lalim.Challenges.Gathering;
using Lalim.Core;
using Lalim.DDA;
using Lalim.UI;

namespace Lalim.Mechanics.Quest
{
    /// <summary>
    /// City of Mati, game 2: Blink Run (3rd person), the level's finale. Tambanokano wakes; the
    /// trench goes black, and only his lightning blinks light it: a rumble, then a ~1.5 s flash.
    /// Memorise the way during each flash and swim blind to the next tide-marker; touch it to light it.
    ///
    ///  - Touching rock in the dark stuns the diver for ~3 s (time, not health): an error.
    ///  - The Pearl ("a moon I swallowed") can be unwrapped to see around you, but he hunts the
    ///    Moon: after a moment lit, his claw-shadow sweeps the trench, and being caught under it in
    ///    the open throws the diver back to the last marker. Cover (a crevice, riding the dugong,
    ///    and later Yúmud's Stillness) lets it pass.
    ///  - The Compass points at the next marker. Spirit Sense lifts the dark for 2 s; the hint bulb
    ///    calls an extra flash.
    ///  - DDA: blink interval, flash length, stun time, claw-shadow speed, Spirit Sense light time.
    ///    Always the spec's three markers.
    /// The dark is a screen overlay under the HUD (the scene's own cave lighting is left alone).
    /// </summary>
    public class BlinkRunStep : QuestStep
    {
        [Tooltip("In order; DDA uses the first N.")]
        [SerializeField] private List<Transform> _markers = new List<Transform>();
        [SerializeField] private Transform _start;
        [SerializeField, Min(1f)] private float _markerRadius = 3.5f;
        [SerializeField] private Material _markerLitMaterial;

        [Header("DDA")]
        [SerializeField] private MinigameDifficultyProfile _profile;
        [SerializeField, Min(1)] private int _hintBudget = 2;
        [SerializeField, Min(1f)] private float _expectedSecondsPerMarker = 60f;

        private const float RumbleSeconds = 1.1f;
        private const float LitBeforeShadow = 1.5f;

        private int _total, _lit;
        private bool _started;
        private float _nextBlink, _flashUntil, _senseUntil;
        private bool _rumbled;
        private float _stunnedUntil, _litFor;
        private bool _sweeping;
        private float _sweepT, _sweepZ, _sweepFrom;
        private const float SweepReach = 40f;
        private Vector3 _lastSafe;
        private readonly List<bool> _done = new List<bool>();
        private Overlay _overlay;

        private static SaveData Save => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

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
            if (_overlay != null) _overlay.Remove();
        }

        private int Knob(string key, int fallback) => _profile != null && _profile.Has(key) ? _profile.GetInt(key) : fallback;
        private float Knob(string key, float fallback) => _profile != null && _profile.Has(key) ? _profile.Get(key) : fallback;
        private string MarkerId(int i) => $"{StepId}_marker_{i}";

        // ───────────────────────── Begin / restore ─────────────────────────

        protected override void OnBegin()
        {
            _total = Mathf.Min(3, _markers.Count);   // the spec's three tide-markers at every difficulty
            _done.Clear();
            _lit = 0;
            for (int i = 0; i < _markers.Count; i++)
            {
                bool used = i < _total;
                bool done = used && Save != null && Save.HasChallengeId(MarkerId(i));
                _done.Add(done);
                _markers[i].gameObject.SetActive(used);
                if (done) { _lit++; LightMarker(i, quiet: true); }
            }
            int remaining = _total - _lit;
            if (remaining <= 0) { Complete(); return; }

            _started = true;
            _lastSafe = _lit > 0 ? _markers[_lit - 1].position : (_start != null ? _start.position : PlayerController.Instance.transform.position);
            _overlay = Overlay.Ensure();
            _nextBlink = Time.time + 2.5f;   // a first look straight away
            _rumbled = false;
            QuestObjectiveUI.Instance?.SetObjective(DialogueManager.ResolveTokens(ObjectiveText), true);
            UpdateCounter();
            PointAtNext();
            CalloutUI.Say(Level3DialogueScripts.Tambanokano, Level3DialogueScripts.CalloutBlinkIntro, 5.5f);

            EventBus.Publish(new ChallengeStartedEvent
            {
                Type = ChallengeType.BlinkRun,
                ChallengeId = StepId,
                TaskQuantity = remaining,
                TimeLimit = 0f,
                HintBudget = _hintBudget,
                Perspective = ChallengePerspective.ThirdPerson
            });
            ChallengeManager.Instance?.SetExpectedCompletionTime(remaining * _expectedSecondsPerMarker);
            if (_profile != null) ChallengeManager.Instance?.SetExpectedFirstActionTime(_profile.expectedFirstActionSeconds);
        }

        public override void RestoreCompleted()
        {
            for (int i = 0; i < _markers.Count; i++) LightMarker(i, quiet: true);
        }

        private int Next() { for (int i = 0; i < _total; i++) if (!_done[i]) return i; return -1; }

        private void PointAtNext()
        {
            int n = Next();
            if (n >= 0) ObjectiveTracker.Instance?.SetObjective(_markers[n]);
            else ObjectiveTracker.Instance?.Clear();
        }

        private void UpdateCounter() => QuestObjectiveUI.Instance?.SetCounter(_lit, _total, "Tide-markers lit: {0} / {1}");

        // ───────────────────────── Play ─────────────────────────

        private void Update()
        {
            if (!IsRunning || !_started) return;
            PlayerController pc = PlayerController.Instance;
            if (pc == null) return;
            float now = Time.time;
            Vector3 p = pc.transform.position;

            // His blinks: a rumble, then the flash.
            if (!_rumbled && now >= _nextBlink - RumbleSeconds)
            {
                _rumbled = true;
                CameraController.Instance?.Shake(0.12f, RumbleSeconds);
            }
            if (now >= _nextBlink)
            {
                _flashUntil = now + Knob(Level3DifficultyKnobs.FlashSeconds, 1.5f);
                _nextBlink = now + Knob(Level3DifficultyKnobs.BlinkEvery, 7f);
                _rumbled = false;
                _overlay.Flash();
            }
            bool bright = now < _flashUntil || now < _senseUntil;
            _overlay.SetDark(bright ? 0f : 1f, PearlLight.IsLit);

            // Rock in the dark: stunned for a few seconds.
            if (!bright && now >= _stunnedUntil && pc.TouchingRock)
            {
                _stunnedUntil = now + Knob(Level3DifficultyKnobs.RockStun, 3f) + 1f;
                StartCoroutine(Stun(pc));
            }

            // The Pearl lit for a moment calls his claw-shadow across the trench.
            _litFor = PearlLight.IsLit && !bright ? _litFor + Time.deltaTime : 0f;
            if (!_sweeping && _litFor >= LitBeforeShadow) BeginSweep();
            if (_sweeping) Sweep(pc, p);

            // Touch the next marker to light it.
            int n = Next();
            if (n >= 0 && Vector3.Distance(p, _markers[n].position) <= _markerRadius)
            {
                _done[n] = true;
                _lit++;
                _lastSafe = _markers[n].position;
                if (Save != null) Save.AddChallengeId(MarkerId(n));
                LightMarker(n, quiet: false);
                UpdateCounter();
                PointAtNext();
                ChallengeManager.Instance?.ReportCorrectAction();
                if (_lit < _total) CalloutUI.Say(Level3DialogueScripts.Tambanokano, Level3DialogueScripts.CalloutBlinkMarker(_total - _lit), 4f);
                ChallengeManager.Instance?.ReportTaskCompleted();   // the last one completes the challenge
            }
        }

        private IEnumerator Stun(PlayerController pc)
        {
            ChallengeManager.Instance?.ReportError();
            Sfx.PlayAt(SfxCue.Wrong, pc.transform.position);
            CameraController.Instance?.Shake(0.3f, 0.4f);
            pc.SetMovementEnabled(false);
            yield return new WaitForSeconds(Knob(Level3DifficultyKnobs.RockStun, 3f));
            if (pc != null) pc.SetMovementEnabled(true);
        }

        private void BeginSweep()
        {
            _sweeping = true;
            _sweepT = 0f;
            Vector3 p = PlayerController.Instance.transform.position;
            _sweepFrom = p.z - SweepReach;
            _sweepZ = _sweepFrom;
            CalloutUI.Say(Level3DialogueScripts.Tambanokano, Level3DialogueScripts.CalloutBlinkShadow, 3.5f);
            CameraController.Instance?.Shake(0.25f, 1f);
        }

        /// <summary>
        /// The claw-shadow: a band that starts behind the diver and sweeps past them at the knob's
        /// speed (mostly faster than a swim): hide, or Surge clear of it.
        /// </summary>
        private void Sweep(PlayerController pc, Vector3 p)
        {
            float speed = Mathf.Max(1f, Knob(Level3DifficultyKnobs.ClawShadowSpeed, 6f));
            _sweepT += Time.deltaTime * speed / (SweepReach * 2f);
            float prevZ = _sweepZ;
            _sweepZ = _sweepFrom + SweepReach * 2f * Mathf.Clamp01(_sweepT);
            _overlay.Shadow(Mathf.Sin(Mathf.Clamp01(_sweepT) * Mathf.PI));
            bool crossed = p.z >= Mathf.Min(prevZ, _sweepZ) - 3f && p.z <= Mathf.Max(prevZ, _sweepZ) + 3f;
            if (crossed && !HidingZone.PlayerHidden)
            {
                _sweeping = false;
                _overlay.Shadow(0f);
                StartCoroutine(ThrowBack(pc));
                return;
            }
            if (_sweepT >= 1f) { _sweeping = false; _overlay.Shadow(0f); }
        }

        private IEnumerator ThrowBack(PlayerController pc)
        {
            ChallengeManager.Instance?.ReportError();
            Sfx.Play(SfxCue.MinigameFailed);
            CalloutUI.Say(Level3DialogueScripts.Tambanokano, Level3DialogueScripts.CalloutBlinkCaught, 4f);
            PearlLight.PutOut();
            if (ScreenFader.Instance != null) yield return ScreenFader.Instance.FadeOut(0.35f);
            pc.SetPosition(_lastSafe + Vector3.up * 1.5f);
            if (ScreenFader.Instance != null) yield return ScreenFader.Instance.FadeIn(0.5f);
        }

        private void LightMarker(int i, bool quiet)
        {
            Transform m = _markers[i];
            if (_markerLitMaterial != null) foreach (Renderer r in m.GetComponentsInChildren<Renderer>()) r.sharedMaterial = _markerLitMaterial;
            if (!quiet) Sfx.PlayAt(SfxCue.Correct, m.position);
        }

        // ───────────────────────── Hints ─────────────────────────

        private void OnHint(HintRequestedEvent e)
        {
            if (!IsRunning || !_started) return;
            Sfx.Play(SfxCue.Hint);
            _nextBlink = Time.time;   // an extra flash now
        }

        private void OnSpiritSense(SpiritSenseActivatedEvent e)
        {
            if (!IsRunning || !_started) return;
            _senseUntil = Time.time + Knob(Level3DifficultyKnobs.SenseLightSeconds, 2f);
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
            _sweeping = false;
            if (_overlay != null) { _overlay.Remove(); _overlay = null; }
            if (PlayerController.Instance != null) PlayerController.Instance.SetMovementEnabled(true);
            ObjectiveTracker.Instance?.Clear();
            QuestObjectiveUI.Instance?.ClearCounter();
            Complete();
        }

        private void DebugForceComplete()
        {
            for (int i = 0; i < _markers.Count; i++) { if (Save != null) Save.AddChallengeId(MarkerId(i)); LightMarker(i, quiet: true); }
            if (ChallengeManager.Instance != null && ChallengeManager.Instance.IsChallengeActive) ChallengeManager.Instance.CompleteChallenge(true);
            if (IsRunning) Finish();
        }

        // ───────────────────────── The dark (a screen overlay under the HUD) ─────────────────────────

        private class Overlay : MonoBehaviour
        {
            private Image _dark, _hole, _flash;
            private float _darkTarget, _holeTarget, _flashLevel, _shadow;
            private static Sprite _holeSprite;

            public static Overlay Ensure()
            {
                var go = new GameObject("[BlinkDark]", typeof(Canvas), typeof(CanvasScaler));
                var canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = -5;   // under the HUD
                var o = go.AddComponent<Overlay>();
                o._dark = o.Layer("Dark", null, Color.black);
                o._hole = o.Layer("PearlGlow", HoleSprite(), Color.black);
                o._flash = o.Layer("Flash", null, new Color(0.85f, 0.92f, 1f, 0f));
                return o;
            }

            private Image Layer(string name, Sprite sprite, Color colour)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                var img = go.GetComponent<Image>();
                img.sprite = sprite;
                img.color = new Color(colour.r, colour.g, colour.b, 0f);
                img.raycastTarget = false;
                return img;
            }

            /// <summary>Black with a soft clear circle in the middle (the Pearl's light).</summary>
            private static Sprite HoleSprite()
            {
                if (_holeSprite != null) return _holeSprite;
                const int size = 128;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "BlinkPearlHole" };
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x - size * 0.5f, y - size * 0.5f).magnitude / (size * 0.5f);
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.7f, d))));
                }
                tex.Apply();
                _holeSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
                return _holeSprite;
            }

            /// <summary>1 = dark, 0 = lit by a flash. With the Pearl unwrapped, a clear circle round the diver.</summary>
            public void SetDark(float level, bool pearl)
            {
                _darkTarget = pearl ? 0f : level * 0.96f;
                _holeTarget = pearl ? level * 0.97f : 0f;
            }

            public void Flash() => _flashLevel = 0.55f;
            public void Shadow(float level) => _shadow = level;
            public void Remove() { if (this != null) Destroy(gameObject); }

            private void Update()
            {
                float dt = Time.unscaledDeltaTime;
                Fade(_dark, Mathf.Max(_darkTarget, _shadow * 0.85f), dt * 6f);
                Fade(_hole, _holeTarget, dt * 6f);
                _flashLevel = Mathf.MoveTowards(_flashLevel, 0f, dt * 1.2f);
                Color f = _flash.color; f.a = _flashLevel; _flash.color = f;
            }

            private static void Fade(Image img, float target, float step)
            {
                Color c = img.color; c.a = Mathf.MoveTowards(c.a, target, step); img.color = c;
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(List<Transform> markers, Transform start, Material litMaterial, MinigameDifficultyProfile profile)
        {
            _markers = markers;
            _start = start;
            _markerLitMaterial = litMaterial;
            _profile = profile;
        }
#endif
    }
}
