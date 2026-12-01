using System.Collections.Generic;
using UnityEngine;
using Lalim.Core;

namespace Lalim.Abilities
{
    /// <summary>
    /// A pocket of clean spring water inside polluted water (the middle of each Mindanao maze
    /// tunnel): while the diver is in it the toxic drain stops (ToxicWaterTracker reads
    /// <see cref="PlayerInside"/>), so they can rest while Seagrass Mend recharges. Bubbles rise from
    /// it so it can be found in the dark. Put a HidingZone on the same object to make it cover too.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CleanWaterSpring : MonoBehaviour
    {
        [SerializeField] private Material _bubbleMaterial;
        [SerializeField, Min(0.5f)] private float _bubbleRadius = 2.5f;

        private static readonly HashSet<CleanWaterSpring> _occupied = new HashSet<CleanWaterSpring>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _occupied.Clear();

        /// <summary>The diver is in clean spring water: no toxic drain.</summary>
        public static bool PlayerInside => _occupied.Count > 0;

        /// <summary>Raised when the diver swims into a spring (not between overlapping ones).</summary>
        public static event System.Action<CleanWaterSpring> PlayerEntered;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            BuildBubbles();
        }

        private void OnDisable() => _occupied.Remove(this);

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag(GameConstants.Tags.PLAYER)) return;
            bool was = _occupied.Count > 0;
            _occupied.Add(this);
            if (!was) PlayerEntered?.Invoke(this);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag(GameConstants.Tags.PLAYER)) _occupied.Remove(this);
        }

        private void BuildBubbles()
        {
            var go = new GameObject("SpringBubbles");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.down * 2f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.3f);
            main.startColor = new Color(0.85f, 1f, 1f, 0.8f);
            main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 30f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = _bubbleRadius;
            shape.rotation = new Vector3(-90f, 0f, 0f);   // the circle lies flat; bubbles rise up
            ParticleSystem.NoiseModule noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.3f;
            noise.frequency = 0.6f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            if (_bubbleMaterial != null) r.sharedMaterial = _bubbleMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
        }

#if UNITY_EDITOR
        public void EditorSetup(Material bubbles, float radius)
        {
            _bubbleMaterial = bubbles;
            _bubbleRadius = radius;
        }
#endif
    }
}
