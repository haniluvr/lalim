using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Lalim.Mechanics
{
    /// <summary>
    /// Turns on the depth-texture underwater fog (Lalim/Underwater Depth Fog, a Full Screen Pass on
    /// the URP renderers) for this scene and feeds it the water's look each frame: how fast red,
    /// green and blue are absorbed with distance, where it starts, and the water colour (the live
    /// fog colour, so pollution and the dark well carry through). Off in scenes without it.
    /// The Full Screen Pass itself is switched on only while at least one of these is enabled: left on, it copied
    /// the screen and drew a full-screen pass every frame in every scene (menus, the cutscene) even with the fog off.
    /// </summary>
    public class UnderwaterDepthFog : MonoBehaviour
    {
        private static readonly int FogId = Shader.PropertyToID("_LalimDepthFog");
        private static readonly int AbsorbId = Shader.PropertyToID("_LalimDepthFogAbsorb");
        private static readonly int ColorId = Shader.PropertyToID("_LalimDepthFogColor");

        [SerializeField, Range(0f, 1f)] private float _strength = 1f;
        [Tooltip("Clear water right around the camera (metres) before absorption starts.")]
        [SerializeField, Min(0f)] private float _startDistance = 2f;
        [Tooltip("Light lost per metre for red, green and blue (red goes first in real water).")]
        [SerializeField] private Vector3 _absorption = new Vector3(0.045f, 0.018f, 0.008f);
        [SerializeField, Min(0f)] private float _density = 1f;
        [Tooltip("World height of the water surface; surfaces deeper than this sit in darker water.")]
        [SerializeField] private float _surfaceY;
        [Tooltip("How much darker the water gets per metre of depth.")]
        [SerializeField, Min(0f)] private float _darkeningPerMetre = 0.006f;
        [Tooltip("Convert the fog colour to linear before the shader uses it, so far geometry fades to exactly " +
                 "the sky dome's colour (no lighter band on the horizon). Off keeps Level 1's tuned look.")]
        [SerializeField] private bool _linearWaterColor;

        /// <summary>Per-zone multiplier on the density (PollutionDirector sets it; 1 = as authored).</summary>
        public static float ZoneDensityScale = 1f;

        /// <summary>The renderer feature's name on the URP renderers (EnvironmentPrefabsBuilder adds it, switched off).</summary>
        public const string PassName = "UnderwaterDepthFog";

        private static int s_users;
        private static readonly List<ScriptableRendererFeature> s_passes = new List<ScriptableRendererFeature>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_users = 0;
            s_passes.Clear();
        }

        private void OnEnable()
        {
            if (s_users++ == 0) SetPassActive(true);
        }

        private void LateUpdate()
        {
            Shader.SetGlobalVector(FogId, new Vector4(_strength, _startDistance, _density * ZoneDensityScale, _darkeningPerMetre));
            Shader.SetGlobalVector(AbsorbId, new Vector4(_absorption.x, _absorption.y, _absorption.z, _surfaceY));
            Color water = RenderSettings.fogColor;
            if (_linearWaterColor && QualitySettings.activeColorSpace == ColorSpace.Linear) water = water.linear;
            Shader.SetGlobalColor(ColorId, water);
        }

        private void OnDisable()
        {
            Shader.SetGlobalVector(FogId, Vector4.zero);
            if (--s_users <= 0)
            {
                s_users = 0;
                SetPassActive(false);
            }
        }

        /// <summary>Switches the depth-fog Full Screen Pass on or off on every loaded URP renderer that has it.</summary>
        private static void SetPassActive(bool on)
        {
            if (s_passes.Count == 0)
                foreach (FullScreenPassRendererFeature f in Resources.FindObjectsOfTypeAll<FullScreenPassRendererFeature>())
                    if (f != null && f.name == PassName) s_passes.Add(f);
            foreach (ScriptableRendererFeature f in s_passes)
                if (f != null) f.SetActive(on);
        }
    }
}
