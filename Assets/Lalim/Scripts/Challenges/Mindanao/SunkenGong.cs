using System;
using UnityEngine;
using Lalim.Mechanics;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// One of the six lost gongs of Sunken Gongs (Level 3, Zone 2, 2026-11-27): the people hung them round
    /// Tambanokano's hole, and the floods carried them off into the bones, the clams and the caves.
    /// The diver picks one up (interact) and carries it to an empty chain on the Oracle's ring.
    /// While carried it sings when it is knocked (swimming fast, a Surge dash, brushing rock); a song fires
    /// <see cref="Rang"/>, and Tambanokano, if he hears it, walks over to look. The step decides what a pick-up
    /// and a hang do; this moves, sounds and shows the gong.
    /// </summary>
    public class SunkenGong : MonoBehaviour, IInteractable, IInteractionAnchor
    {
        public enum State { Hidden, Lying, Carried, Hung }

        [SerializeField, Min(0.1f)] private float _singSpeed = 3.2f;   // m/s while carried
        [SerializeField, Min(0.1f)] private float _knockRadius = 0.85f;
        [SerializeField, Min(0.1f)] private float _ringCooldown = 1.4f;

        /// <summary>A carried gong was knocked and sang (the gong, where).</summary>
        public static event Action<SunkenGong, Vector3> Rang;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Rang = null;

        /// <summary>Set by the step: the diver wants to pick this up.</summary>
        public Func<SunkenGong, bool> PickRequested;
        public Func<bool> HandsFree;
        /// <summary>Set by the step (the hint bulb): the next knock makes no sound.</summary>
        public Func<bool> ConsumeMute;

        public State Current { get; private set; } = State.Lying;
        public float SingSpeed { get => _singSpeed; set => _singSpeed = Mathf.Max(0.1f, value); }
        public Vector3 PromptAnchor => transform.position + Vector3.up * 1.2f;

        private Vector3 _homePos;
        private Quaternion _homeRot;
        private Transform _homeParent;
        private bool _homeKnown;
        private Collider _pick;
        private Collider _solid;   // the bronze itself, so she and the dugong bump it (2026-11-28); off while carried
        private Renderer[] _renderers;
        private AudioSource _audio;
        private float _lastRing = -10f;
        private float _flyT = -1f, _flySeconds = 0.6f;
        private Vector3 _flyFrom, _flyTo;
        private Quaternion _flyFromRot, _flyToRot;
        private bool _flyLocal;
        private MaterialPropertyBlock _mpb;
        private float _glowUntil;
        private int _voice;   // a slightly different pitch and sway per gong

        private void Awake() => RememberHome();

        private void RememberHome()
        {
            if (_homeKnown) return;
            _homeKnown = true;
            _homeParent = transform.parent;
            _homePos = transform.position;
            _homeRot = transform.rotation;
            _pick = GetComponent<Collider>();
            Transform solid = transform.Find("Solid");
            _solid = solid != null ? solid.GetComponent<Collider>() : null;
            _voice = Mathf.Abs(name.GetHashCode()) % 7;
            _renderers = GetComponentsInChildren<Renderer>(true);
            _audio = GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0.85f;
                _audio.minDistance = 6f;
                _audio.maxDistance = 90f;
                _audio.rolloffMode = AudioRolloffMode.Linear;
            }
        }

        // ───────────────────────── Interaction ─────────────────────────

        public string GetInteractionPrompt()
        {
            if (Current == State.Hung) return RingRequested != null && RingRequested(this, false) ? "Ring" : null;
            if (Current != State.Lying || PickRequested == null) return null;
            if (HandsFree != null && !HandsFree()) return null;
            return "Pick up";
        }

        public void Interact()
        {
            if (Current == State.Lying) PickRequested?.Invoke(this);
            else if (Current == State.Hung) RingRequested?.Invoke(this, true);
        }

        /// <summary>
        /// The Eclipse (2026-11-28): a hung gong can be rung. Called with false to ask whether it can be rung now (the
        /// "Ring" prompt), with true to ring it. Null outside The Eclipse.
        /// </summary>
        public Func<SunkenGong, bool, bool> RingRequested;

        /// <summary>Lets a hung gong be reached (its trigger on) or not.</summary>
        public void SetRingable(bool on)
        {
            if (_pick == null) RememberHome();
            if (_pick != null && Current == State.Hung) _pick.enabled = on;
        }

        /// <summary>Struck hard: it swings on its chain for a few seconds.</summary>
        public void Strike(float strength)
        {
            _swingUntil = Time.time + 3.5f;
            _swingStrength = Mathf.Max(_swingStrength * 0.5f, strength);
            _swingStart = Time.time;
        }

        private float _swingUntil, _swingStrength, _swingStart;

        // ───────────────────────── States ─────────────────────────

        /// <summary>Shut in a clam: not seen, not picked up, until <see cref="Reveal"/>.</summary>
        public void Hide()
        {
            RememberHome();
            Current = State.Hidden;
            SetVisible(false);
        }

        /// <summary>Out of the clam: it slides out in front of it and lies there.</summary>
        public void Reveal(Vector3 to, Quaternion rot)
        {
            RememberHome();
            Current = State.Lying;
            SetVisible(true);
            _homePos = to; _homeRot = rot;
            FlyWorld(to, rot, 1.2f);
        }

        /// <summary>Back where it lay (a respawn while carrying it, or a restart).</summary>
        public void ReturnHome()
        {
            RememberHome();
            _flyT = -1f;
            Current = State.Lying;
            SetVisible(true);
            transform.SetParent(_homeParent, true);
            transform.SetPositionAndRotation(_homePos, _homeRot);
        }

        public void Carry(Transform holder)
        {
            Current = State.Carried;
            if (_pick != null) _pick.enabled = false;
            UpdateSolid();
            transform.SetParent(holder, true);
            _flyFrom = transform.localPosition; _flyFromRot = transform.localRotation;
            // Laid flat, face up, trailing low behind her, so it never hides her from the camera (2026-11-28).
            _flyTo = new Vector3(0f, 0.05f, -1.35f); _flyToRot = Quaternion.Euler(-90f, 0f, 0f);
            _flySeconds = 0.35f; _flyT = 0f; _flyLocal = true;
            _lastRing = Time.time;   // no song for being picked up
        }

        /// <summary>Onto its chain's hook. <paramref name="seconds"/> 0 = at once (a restored save, or one hung at the start).</summary>
        public void HangOn(Transform hook, float seconds)
        {
            Current = State.Hung;
            SetVisible(true);
            if (_pick != null) _pick.enabled = false;
            transform.SetParent(hook, true);
            if (seconds <= 0f) { transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity; _flyT = -1f; UpdateSolid(); return; }
            _flyFrom = transform.localPosition; _flyFromRot = transform.localRotation;
            _flyTo = Vector3.zero; _flyToRot = Quaternion.identity;
            _flySeconds = seconds; _flyT = 0f; _flyLocal = true;
        }

        private void SetVisible(bool on)
        {
            if (_renderers == null) RememberHome();
            foreach (Renderer r in _renderers) if (r != null) r.enabled = on;
            if (_pick != null) _pick.enabled = on && Current == State.Lying;
            UpdateSolid();
        }

        /// <summary>Solid while it lies still or hangs, not while carried, flying, or shut in a clam.</summary>
        private void UpdateSolid()
        {
            if (_solid == null) return;
            bool visible = _renderers == null || _renderers.Length == 0 || _renderers[0] == null || _renderers[0].enabled;
            bool on = visible && _flyT < 0f && (Current == State.Hung || Current == State.Lying);
            if (_solid.enabled != on) _solid.enabled = on;
        }

        // ───────────────────────── Sound ─────────────────────────

        /// <summary>Rings. <paramref name="heard"/>: loud enough to fire <see cref="Rang"/> (a knock); a soft ring (hanging it) is not.</summary>
        public void Ring(float volume, bool heard)
        {
            if (_audio == null) RememberHome();
            _audio.pitch = 0.92f + _voice * 0.025f;
            _audio.PlayOneShot(GongClip(), Mathf.Clamp01(volume) * Lalim.Core.GameAudio.Gain(Lalim.Core.AudioChannel.Sfx));
            _lastRing = Time.time;
            if (heard) Rang?.Invoke(this, transform.position);
        }

        private static AudioClip _clip;

        /// <summary>A bronze gong made from a few inharmonic partials with long decays and a soft beat (no asset needed).</summary>
        public static AudioClip GongClip()
        {
            if (_clip != null) return _clip;
            const int rate = 22050;
            const float seconds = 3.2f;
            int n = Mathf.RoundToInt(rate * seconds);
            var data = new float[n];
            float[] freq = { 110f, 163f, 221f, 297f, 412f, 545f };
            float[] amp = { 1f, 0.55f, 0.42f, 0.3f, 0.18f, 0.1f };
            float[] decay = { 0.9f, 1.4f, 1.8f, 2.6f, 3.6f, 5f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float s = 0f;
                for (int k = 0; k < freq.Length; k++)
                {
                    float f = freq[k] * (1f + 0.004f * Mathf.Exp(-t * 3f));      // the pitch settles a touch after the strike
                    float beat = 1f + 0.12f * Mathf.Sin(t * 6.2832f * (0.7f + k * 0.3f));
                    s += amp[k] * beat * Mathf.Exp(-t * decay[k]) * Mathf.Sin(6.2832f * f * t);
                }
                float attack = Mathf.Clamp01(t / 0.006f);
                data[i] = s * 0.32f * attack;
            }
            _clip = AudioClip.Create("Gong_Synth", n, 1, rate, false);
            _clip.SetData(data, 0);
            return _clip;
        }

        // ───────────────────────── Update ─────────────────────────

        private void Update()
        {
            if (_flyT >= 0f)
            {
                _flyT += Time.deltaTime / Mathf.Max(0.01f, _flySeconds);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_flyT));
                if (_flyLocal)
                {
                    transform.localPosition = Vector3.Lerp(_flyFrom, _flyTo, k);
                    transform.localRotation = Quaternion.Slerp(_flyFromRot, _flyToRot, k);
                }
                else
                {
                    transform.position = Vector3.Lerp(_flyFrom, _flyTo, k);
                    transform.rotation = Quaternion.Slerp(_flyFromRot, _flyToRot, k);
                }
                if (_flyT >= 1f)
                {
                    _flyT = -1f;
                    if (Current == State.Lying && _pick != null) _pick.enabled = true;
                    UpdateSolid();
                }
            }

            if (Current == State.Carried) CheckKnocks();
            else if (Current == State.Hung) Sway();
            if (_glowUntil > 0f && Time.time > _glowUntil) { _glowUntil = 0f; SetGlow(Color.black); }
            else if (_glowUntil > 0f && _renderers != null && _renderers.Length > 0 && _renderers[0] != null)
            {
                Material m = _renderers[0].sharedMaterial;
                if (m != null && !m.IsKeywordEnabled("_EMISSION")) m.EnableKeyword("_EMISSION");
            }
        }

        private void CheckKnocks()
        {
            if (Time.time - _lastRing < _ringCooldown) return;
            PlayerController pc = PlayerController.Instance;
            if (pc == null) return;
            bool knocked = pc.IsDashing || pc.Velocity.magnitude > _singSpeed;
            if (!knocked)
            {
                foreach (Collider c in Physics.OverlapSphere(transform.position, _knockRadius, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (c.transform.IsChildOf(transform) || c.transform.IsChildOf(pc.transform)) continue;
                    if (c.GetComponentInParent<Lalim.Abilities.DugongCompanion>() != null) continue;
                    knocked = true;
                    break;
                }
            }
            if (!knocked) return;
            if (ConsumeMute != null && ConsumeMute()) { _lastRing = Time.time; return; }
            Ring(1f, true);
        }

        private void Sway()
        {
            float t = Time.time * 0.6f + _voice * 0.9f;
            float hit = 0f;
            if (Time.time < _swingUntil)
            {
                float since = Time.time - _swingStart;
                hit = Mathf.Sin(since * 7f) * Mathf.Exp(-since * 1.2f) * 22f * _swingStrength;   // a struck gong swings back on its chain
            }
            transform.localRotation = Quaternion.Euler(Mathf.Sin(t) * 3f + hit, 0f, Mathf.Sin(t * 0.7f) * 2f);
        }

        private void FlyWorld(Vector3 pos, Quaternion rot, float seconds)
        {
            _flyFrom = transform.position; _flyFromRot = transform.rotation;
            _flyTo = pos; _flyToRot = rot;
            _flySeconds = seconds; _flyT = 0f; _flyLocal = false;
            if (_pick != null) _pick.enabled = false;
            UpdateSolid();
        }

        // ───────────────────────── Spirit Sense ─────────────────────────

        public void Glow(Color emission, float seconds)
        {
            SetGlow(emission);
            _glowUntil = Time.time + seconds;
        }

        private void SetGlow(Color emission)
        {
            if (_renderers == null) _renderers = GetComponentsInChildren<Renderer>(true);
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            foreach (Renderer r in _renderers)
            {
                if (r == null) continue;
                // The glow needs the material's emission on; something switches it off as the scene loads (2026-11-28).
                if (emission.maxColorComponent > 0f && r.sharedMaterial != null && !r.sharedMaterial.IsKeywordEnabled("_EMISSION")) r.sharedMaterial.EnableKeyword("_EMISSION");
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_EmissionColor", emission);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
