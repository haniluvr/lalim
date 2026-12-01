using NUnit.Framework;
using UnityEngine;
using Lalim.Core;

namespace Lalim.Tests
{
    public class GameSettingsTests
    {
        [Test]
        public void MutedChannelIsSilentButKeepsItsLevel()
        {
            var s = new GameSettings { sfx = 6 };
            s.SetMuted(AudioChannel.Sfx, true);
            Assert.AreEqual(0f, s.Gain(AudioChannel.Sfx));
            Assert.AreEqual(6, s.GetVolume(AudioChannel.Sfx));
            s.SetMuted(AudioChannel.Sfx, false);
            Assert.AreEqual(0.36f, s.Gain(AudioChannel.Sfx), 1e-4f);
        }

        [Test]
        public void GainIsZeroAtZeroAndOneAtMax()
        {
            var s = new GameSettings();
            s.SetVolume(AudioChannel.Music, 0);
            s.SetVolume(AudioChannel.Voice, GameSettings.VolumeSteps);
            Assert.AreEqual(0f, s.Gain(AudioChannel.Music));
            Assert.AreEqual(1f, s.Gain(AudioChannel.Voice));
        }

        [Test]
        public void SanitizeClampsOutOfRangeValues()
        {
            var s = new GameSettings { music = 99, sfx = -3, graphicsPreset = 12, cameraSensitivity = 0 };
            s.Sanitize();
            Assert.AreEqual(GameSettings.VolumeSteps, s.music);
            Assert.AreEqual(0, s.sfx);
            Assert.AreEqual(GameSettings.GraphicsPresetNames.Length - 1, s.graphicsPreset);
            Assert.AreEqual(1, s.cameraSensitivity);
        }

        [Test]
        public void LookMultiplierIsOneAtDefaultAndMonotonic()
        {
            var s = new GameSettings();
            Assert.AreEqual(1f, s.LookMultiplier, 1e-4f);
            float last = 0f;
            for (int i = 1; i <= GameSettings.SensitivitySteps; i++)
            {
                s.cameraSensitivity = i;
                Assert.Greater(s.LookMultiplier, last);
                last = s.LookMultiplier;
            }
        }

        [Test]
        public void CloneIsIndependentAndSameAsDetectsChanges()
        {
            var a = new GameSettings();
            var b = a.Clone();
            Assert.IsTrue(a.SameAs(b));
            b.autoSwim = !b.autoSwim;
            Assert.IsFalse(a.SameAs(b));
            Assert.AreNotEqual(a.autoSwim, b.autoSwim);
        }

        [Test]
        public void JsonRoundTripKeepsEverything()
        {
            var a = new GameSettings { music = 3, ambientMuted = true, graphicsPreset = 3, lowPowerMode = true, invertCameraY = true,
                                       haptics = false, spatialAudio = false, gyroscope = true, rightHandedMode = false, textureQuality = 0, sssQuality = true,
                                       postProcessingQuality = 0, antiAliasing = 2, depthOfField = true, ultimateQuality = true };
            var b = JsonUtility.FromJson<GameSettings>(JsonUtility.ToJson(a));
            Assert.IsTrue(a.SameAs(b));
        }

        [Test]
        public void EveryPresetMapsToARealQualityLevel()
        {
            for (int p = 0; p < GameSettings.CustomizePreset; p++)
            {
                int level = SettingsManager.QualityLevelForPreset(p);
                Assert.That(level, Is.InRange(0, QualitySettings.names.Length - 1));
            }
            Assert.Less(SettingsManager.QualityLevelForPreset(0), SettingsManager.QualityLevelForPreset(3));
        }

        [Test]
        public void PresetsSetEveryRowAndUltraBeatsSmooth()
        {
            var s = new GameSettings();
            s.ApplyPreset(0);
            int smooth = 0;
            foreach (QualityRow row in System.Enum.GetValues(typeof(QualityRow))) smooth += s.GetTier(row);
            s.ApplyPreset(3);
            int ultra = 0;
            foreach (QualityRow row in System.Enum.GetValues(typeof(QualityRow))) ultra += s.GetTier(row);
            Assert.Greater(ultra, smooth);
            Assert.AreEqual(3, s.graphicsPreset);
            Assert.IsTrue(s.sssQuality);
        }

        // The preset table agreed for the Quality tab. Columns: Texture, Mapping, Shadow, Ambient, SFX,
        // Post-Processing, Resolution (0 C, 1 B, 2 A), then Anti-Aliasing (0 OFF, 1 B, 2 A),
        // Depth of Field, Low Power Mode, SSS.
        [TestCase(0, new[] { 0, 0, 0, 0, 0, 0, 0 }, 0, false, true, false)]  // Smooth
        [TestCase(1, new[] { 1, 1, 1, 0, 0, 0, 0 }, 1, false, true, false)]  // Medium
        [TestCase(2, new[] { 2, 2, 2, 1, 1, 1, 1 }, 2, false, true, true)]   // High
        [TestCase(3, new[] { 2, 2, 2, 2, 2, 2, 2 }, 2, true, false, true)]   // Ultra
        public void PresetsMatchTheAgreedTable(int preset, int[] tiers, int aa, bool dof, bool lowPower, bool sss)
        {
            var s = new GameSettings();
            s.ApplyPreset(preset);
            QualityRow[] order = { QualityRow.Texture, QualityRow.Mapping, QualityRow.Shadow, QualityRow.Ambient,
                                   QualityRow.Sfx, QualityRow.PostProcessing, QualityRow.Resolution };
            for (int i = 0; i < order.Length; i++) Assert.AreEqual(tiers[i], s.GetTier(order[i]), order[i].ToString());
            Assert.AreEqual(aa, s.antiAliasing, "Anti-Aliasing");
            Assert.AreEqual(dof, s.depthOfField, "Depth of Field");
            Assert.AreEqual(lowPower, s.lowPowerMode, "Low Power Mode");
            Assert.AreEqual(sss, s.sssQuality, "SSS");
        }

        [Test]
        public void OldThirtyFpsSettingBecomesLowPowerMode()
        {
            var s = JsonUtility.FromJson<GameSettings>("{\"highFrameRate\":false}");
            s.Sanitize();
            Assert.IsTrue(s.lowPowerMode);
            Assert.AreEqual(30, s.TargetFrameRate);
        }

        [Test]
        public void UltimateUsesUltraLevelAndFourTimesMsaa()
        {
            var s = new GameSettings();
            s.ApplyPreset(0);
            s.ultimateQuality = true;
            Assert.AreEqual(3, s.EffectivePreset);
            Assert.AreEqual(4, s.MsaaSamples);
        }

        [Test]
        public void DeviceRecommendationFollowsMemory()
        {
            Assert.AreEqual(DeviceProfile.Smooth, DeviceProfile.Recommend(true, false, 3 * 1024, 8, 0));
            Assert.AreEqual(DeviceProfile.Medium, DeviceProfile.Recommend(true, false, 4 * 1024, 8, 0));
            Assert.AreEqual(DeviceProfile.High, DeviceProfile.Recommend(true, false, 6 * 1024, 8, 0));
            Assert.AreEqual(DeviceProfile.Ultra, DeviceProfile.Recommend(true, false, 12 * 1024, 8, 0));
            Assert.AreEqual(DeviceProfile.High, DeviceProfile.Recommend(true, true, 4 * 1024, 6, 0));   // iPhone, 4 GB
            Assert.AreEqual(DeviceProfile.Smooth, DeviceProfile.Recommend(true, false, 4 * 1024, 4, 0)); // old quad-core
            Assert.AreEqual(DeviceProfile.Ultra, DeviceProfile.Recommend(false, false, 16 * 1024, 8, 8192));
        }

        [Test]
        public void ChangingOneRowSwitchesToCustomizeAndKeepsTheRest()
        {
            var s = new GameSettings();
            s.ApplyPreset(2);
            int mapping = s.mappingQuality;
            s.SetTierCustom(QualityRow.Texture, 0);
            Assert.AreEqual(GameSettings.CustomizePreset, s.graphicsPreset);
            Assert.AreEqual(0, s.textureQuality);
            Assert.AreEqual(mapping, s.mappingQuality);

            s.ApplyPreset(GameSettings.CustomizePreset); // choosing Customize itself changes nothing
            Assert.AreEqual(0, s.textureQuality);
        }

        [Test]
        public void CustomizeFollowsTheClosestQualityLevel()
        {
            var s = new GameSettings();
            foreach (QualityRow row in System.Enum.GetValues(typeof(QualityRow))) s.SetTierCustom(row, 0);
            Assert.AreEqual(0, s.EffectivePreset);
            foreach (QualityRow row in System.Enum.GetValues(typeof(QualityRow))) s.SetTierCustom(row, 2);
            Assert.AreEqual(3, s.EffectivePreset);
        }
    }
}
