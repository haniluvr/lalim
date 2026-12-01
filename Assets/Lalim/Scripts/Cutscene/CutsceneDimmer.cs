using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

namespace Lalim.Cutscene
{
    /// <summary>
    /// Slowly dims things on the director's clock (0C-1: the Heart of the Sea losing its glow as the pacts fray):
    /// lights' intensity, a material float (e.g. a halo's "_Intensity") and emission colour, eased from full at
    /// <see cref="_start"/> to their "dim" fraction at <see cref="_end"/>. Follows scrubs both ways; restores on disable.
    /// </summary>
    public class CutsceneDimmer : MonoBehaviour
    {
        [Serializable]
        public class Target
        {
            public Light light;
            public Renderer renderer;
            [Tooltip("Float property to scale on the renderer (e.g. _Intensity); empty = none.")]
            public string floatProperty;
            [Tooltip("Scale the renderer's emission colour too.")]
            public bool emission;
            [Range(0f, 1f)] public float dim;   // what's left at the end (0 = out)
            [NonSerialized] public float baseLight = -1f, baseFloat = -1f;
            [NonSerialized] public Color baseEmission;
        }

        [SerializeField] private PlayableDirector _director;
        [SerializeField] private float _start = 17f, _end = 21f;
        [SerializeField] private List<Target> _targets = new List<Target>();

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock _block;

        private void LateUpdate()
        {
            if (_director == null) return;
            float u = Mathf.Clamp01(((float)_director.time - _start) / Mathf.Max(0.01f, _end - _start));
            Apply(u * u * (3f - 2f * u));
        }

        private void OnDisable() => Apply(0f);

        private void Apply(float k)
        {
            if (_block == null) _block = new MaterialPropertyBlock();
            foreach (Target t in _targets)
            {
                float f = Mathf.Lerp(1f, t.dim, k);
                if (t.light != null)
                {
                    if (t.baseLight < 0f) t.baseLight = t.light.intensity;
                    t.light.intensity = t.baseLight * f;
                }
                if (t.renderer == null) continue;
                Material m = t.renderer.sharedMaterial;
                if (m == null) continue;
                t.renderer.GetPropertyBlock(_block);
                if (!string.IsNullOrEmpty(t.floatProperty) && m.HasProperty(t.floatProperty))
                {
                    if (t.baseFloat < 0f) t.baseFloat = m.GetFloat(t.floatProperty);
                    _block.SetFloat(t.floatProperty, t.baseFloat * f);
                }
                if (t.emission && m.HasProperty(EmissionId))
                {
                    if (t.baseLight < -0.5f || t.baseEmission == default) t.baseEmission = m.GetColor(EmissionId);
                    _block.SetColor(EmissionId, t.baseEmission * f);
                }
                t.renderer.SetPropertyBlock(_block);
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(PlayableDirector director, float start, float end, List<Target> targets)
        {
            _director = director; _start = start; _end = end; _targets = targets;
        }
#endif
    }
}
