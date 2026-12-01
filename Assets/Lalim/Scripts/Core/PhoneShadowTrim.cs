using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Lalim.Core
{
    /// <summary>
    /// On phones (and the lower quality tiers), small props and plants stop casting shadows. The levels
    /// hold tens of thousands of seaweed, coral and kelp renderers that all cast shadows by default;
    /// each one is drawn a second time into the shadow map for a dark blob nobody notices under water.
    /// Terrain, large rocks and characters (skinned meshes) keep their shadows. Runs once per loaded
    /// scene, so desktop on the higher tiers looks exactly as authored.
    /// </summary>
    public static class PhoneShadowTrim
    {
        /// <summary>World-space bounds diagonal (metres) below which a static prop casts no shadow.</summary>
        private const float SmallPropSize = 4f;
        private static readonly string[] PlantWords = { "Plant", "Seaweed", "Kelp", "Coral", "Urchin", "urchin", "coral", "kelp", "seaweed" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>Phones always; elsewhere only on Medium and below (where shadows are cheap and hard anyway).</summary>
        public static bool Active =>
            Application.isMobilePlatform || QualitySettings.GetQualityLevel() <= LowestDesktopTierWithFullShadows;

        private static int LowestDesktopTierWithFullShadows
        {
            get
            {
                string[] names = QualitySettings.names;
                for (int i = 0; i < names.Length; i++)
                    if (names[i] == "Medium") return i;
                return -1;
            }
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!Active) return;
            int trimmed = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r.shadowCastingMode != ShadowCastingMode.On) continue;
                    if (r.bounds.size.magnitude >= SmallPropSize && !IsPlant(r.name)) continue;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    trimmed++;
                }
            }
            if (trimmed > 0 && Debug.isDebugBuild)
                Debug.Log($"[PhoneShadowTrim] {scene.name}: {trimmed} small props and plants no longer cast shadows.");
        }

        private static bool IsPlant(string name)
        {
            foreach (string w in PlantWords)
                if (name.Contains(w)) return true;
            return false;
        }
    }
}
