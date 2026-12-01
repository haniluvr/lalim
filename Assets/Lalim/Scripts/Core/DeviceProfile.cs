using UnityEngine;

namespace Lalim.Core
{
    /// <summary>
    /// Reads the device's specs once and picks the graphics preset that should run smoothly on it.
    /// The settings start on this preset on a fresh install, and Reset Settings returns to it.
    ///
    ///  Phones / tablets  memory (RAM) is the best single sign of how much a phone can draw;
    ///                    few CPU cores, or a very low GPU memory figure, nudge it down a step.
    ///                    iPhones get one step more than an Android phone with the same RAM
    ///                    (Apple GPUs are stronger for their memory).
    ///  Desktop / editor  Ultra, or High on integrated graphics with little video memory.
    /// </summary>
    public static class DeviceProfile
    {
        public const int Smooth = 0, Medium = 1, High = 2, Ultra = 3;

        private static int _recommended = -1;

        /// <summary>Preset index (0 Smooth … 3 Ultra) recommended for this device.</summary>
        public static int RecommendedPreset
        {
            get
            {
                if (_recommended < 0) _recommended = Recommend(
                    Application.isMobilePlatform, Application.platform == RuntimePlatform.IPhonePlayer,
                    SystemInfo.systemMemorySize, SystemInfo.processorCount, SystemInfo.graphicsMemorySize);
                return _recommended;
            }
        }

        /// <summary>The rule itself, separate from SystemInfo so it can be tested.</summary>
        public static int Recommend(bool mobile, bool ios, int ramMB, int cores, int gpuMemoryMB)
        {
            if (!mobile)
                return gpuMemoryMB > 0 && gpuMemoryMB < 2048 ? High : Ultra;

            float ramGB = ramMB / 1024f;
            int preset;
            if (ramGB < 3.5f) preset = Smooth;        // 3 GB and below
            else if (ramGB < 5.5f) preset = Medium;   // 4 GB
            else if (ramGB < 7.5f) preset = High;     // 6 GB
            else preset = Ultra;                      // 8 GB and up

            if (ios) preset++;                        // iPhones: stronger GPU for the same memory
            if (cores > 0 && cores < 6) preset--;     // old quad-core chips
            if (gpuMemoryMB > 0 && gpuMemoryMB < 512) preset--; // phones share RAM, so only a very low figure means much

            return Mathf.Clamp(preset, Smooth, Ultra);
        }

        /// <summary>One line for logs and the debug overlay.</summary>
        public static string Describe() =>
            $"{SystemInfo.deviceModel}: {SystemInfo.systemMemorySize} MB RAM, {SystemInfo.processorCount} cores, " +
            $"{SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsMemorySize} MB) → " +
            GameSettings.GraphicsPresetNames[RecommendedPreset];
    }
}
