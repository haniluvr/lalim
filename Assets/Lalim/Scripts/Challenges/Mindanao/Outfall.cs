using System;
using UnityEngine;
using Lalim.Abilities;
using Lalim.Core;
using Lalim.Mechanics;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// A polluted outfall at the source of a toxic trail (Outfall Tracker, Level 3). While armed it
    /// pulses: a burst of murk with lightly toxic water at the mouth, then a pause. Hold the interact
    /// button at the mouth during a pause to plant a Coral Seed; a burst while planting knocks the
    /// seed loose and the hold starts again. Once planted, the seed grows into a filter bed and the
    /// outfall runs clear.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class Outfall : MonoBehaviour, IInteractable, IInteractionIcon, IInteractionAnchor
    {
        [SerializeField] private Transform _mouth;
        [SerializeField] private ToxicWaterVolume _toxic;
        [SerializeField] private GameObject _filterBed;
        [SerializeField] private Transform _seedling;
        [SerializeField] private Material _murkMaterial;
        [SerializeField] private Color _murkColour = new Color(0.4f, 0.36f, 0.16f, 0.75f);
        [SerializeField, Min(0.5f)] private float _burstSeconds = 2.5f;
        [SerializeField, Min(0.5f)] private float _pauseSeconds = 6f;
        [SerializeField, Min(0.5f)] private float _plantSeconds = 4f;
        [Tooltip("The diver must stay this close to the mouth while holding.")]
        [SerializeField, Min(1f)] private float _plantReach = 4.5f;
        [SerializeField, Min(0.1f)] private float _growSeconds = 2.2f;

        public event Action<Outfall> PlantedNow;
        public event Action<Outfall> SeedKnockedLoose;

        private ParticleSystem _burst;
        private bool _armed;
        private bool _planted;
        private bool _planting;
        private bool _bursting;
        private float _cycle;
        private float _progress;
        private float _grow = -1f;
        private Vector3 _bedScale = Vector3.one;

        public bool Armed => _armed;
        public bool Planted => _planted;
        public bool Bursting => _bursting;
        public float PlantProgress => _plantSeconds > 0f ? Mathf.Clamp01(_progress / _plantSeconds) : 0f;
        public Transform Mouth => _mouth != null ? _mouth : transform;

        private void Awake()
        {
            GetComponent<SphereCollider>().isTrigger = true;
            if (_filterBed != null) { _bedScale = _filterBed.transform.localScale; if (!_planted) _filterBed.SetActive(false); }
            if (_seedling != null) _seedling.gameObject.SetActive(false);
            if (_toxic != null) _toxic.gameObject.SetActive(false);
            BuildBurst();
        }

        private void BuildBurst()
        {
            var go = new GameObject("Burst");
            go.transform.SetParent(Mouth, false);
            _burst = go.AddComponent<ParticleSystem>();
            _burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = _burst.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 3.4f);
            main.startColor = _murkColour;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 400;
            ParticleSystem.EmissionModule emission = _burst.emission;
            emission.rateOverTime = 55f;
            ParticleSystem.ShapeModule shape = _burst.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.6f;
            ParticleSystem.LimitVelocityOverLifetimeModule drag = _burst.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.limit = 0.6f;
            drag.dampen = 0.08f;
            ParticleSystem.ColorOverLifetimeModule col = _burst.colorOverLifetime;
            col.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = fade;
            ParticleSystem.SizeOverLifetimeModule size = _burst.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = _murkMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>The outfall's leg of the trail is the current one: it pulses and can be planted.</summary>
        public void Arm(float pauseSeconds, float plantSeconds)
        {
            if (_planted) return;
            _pauseSeconds = Mathf.Max(pauseSeconds, plantSeconds + 1.5f);   // a pause is always long enough to plant in
            _plantSeconds = plantSeconds;
            _armed = true;
            _cycle = 0f;
            SetBursting(true);
        }

        public void Disarm()
        {
            _armed = false;
            CancelPlanting();
            SetBursting(false);
        }

        /// <summary>Restoring a save, or the debug skip: a grown filter bed, no burst.</summary>
        public void SetPlanted()
        {
            _planted = true;
            _armed = false;
            _planting = false;
            SetBursting(false);
            if (_seedling != null) _seedling.gameObject.SetActive(false);
            if (_filterBed != null) { _filterBed.SetActive(true); _filterBed.transform.localScale = _bedScale; }
            _grow = -1f;
        }

        private void SetBursting(bool on)
        {
            _bursting = on;
            if (_toxic != null) _toxic.gameObject.SetActive(on);
            if (_burst == null) return;
            if (on) _burst.Play(); else _burst.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        private void Update()
        {
            if (_grow >= 0f) Grow();
            if (!_armed || _planted) return;

            _cycle += Time.deltaTime;
            if (_bursting && _cycle >= _burstSeconds) { _cycle = 0f; SetBursting(false); }
            else if (!_bursting && _cycle >= _pauseSeconds) { _cycle = 0f; SetBursting(true); }

            if (!_planting) return;
            PlayerController pc = PlayerController.Instance;
            bool near = pc != null && Vector3.Distance(pc.transform.position, transform.position) <= _plantReach;
            if (!near || !InteractHeld()) { CancelPlanting(); return; }
            if (_bursting)
            {
                CancelPlanting();
                SeedKnockedLoose?.Invoke(this);
                return;
            }
            _progress += Time.deltaTime;
            if (_seedling != null) _seedling.localScale = Vector3.one * Mathf.Lerp(0.15f, 1f, PlantProgress);
            if (_progress >= _plantSeconds) FinishPlanting();
        }

        private static bool InteractHeld()
        {
            if (InputManager.Instance != null && InputManager.Instance.InteractHeld) return true;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            return kb != null && kb.eKey.isPressed;
        }

        private void CancelPlanting()
        {
            _planting = false;
            _progress = 0f;
            if (_seedling != null) _seedling.gameObject.SetActive(false);
        }

        private void FinishPlanting()
        {
            _planting = false;
            _planted = true;
            _armed = false;
            SetBursting(false);
            if (_seedling != null) _seedling.gameObject.SetActive(false);
            if (_filterBed != null)
            {
                _filterBed.SetActive(true);
                _filterBed.transform.localScale = _bedScale * 0.05f;
                _grow = 0f;
            }
            Sfx.PlayAt(SfxCue.Correct, transform.position);
            PlantedNow?.Invoke(this);
        }

        private void Grow()
        {
            _grow += Time.deltaTime / _growSeconds;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_grow));
            if (_filterBed != null) _filterBed.transform.localScale = _bedScale * Mathf.Lerp(0.05f, 1f, t);
            if (_grow >= 1f) _grow = -1f;
        }

        // ───────────────────────── Interaction ─────────────────────────

        public void Interact()
        {
            if (!_armed || _planted || _planting) return;
            _planting = true;
            _progress = 0f;
            if (_seedling != null) { _seedling.gameObject.SetActive(true); _seedling.localScale = Vector3.one * 0.15f; }
        }

        public string GetInteractionPrompt()
        {
            if (!_armed || _planted) return null;
            if (_planting) return $"Planting… {Mathf.RoundToInt(PlantProgress * 100f)}%";
            return _bursting ? "Wait for the outfall to pause" : "Hold to plant a Coral Seed";
        }

        public InteractionIcon Icon => InteractionIcon.Interact;
        public Vector3 PromptAnchor => transform.position + Vector3.up * 1.2f;

#if UNITY_EDITOR
        public void EditorSetup(Transform mouth, ToxicWaterVolume toxic, GameObject filterBed, Transform seedling, Material murk)
        {
            _mouth = mouth;
            _toxic = toxic;
            _filterBed = filterBed;
            _seedling = seedling;
            _murkMaterial = murk;
        }
#endif
    }
}
