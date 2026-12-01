using System.IO;
using UnityEditor;
using UnityEngine;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Builds the intro cutscene's ambience loops and trimmed hits from the CC0 recordings in Audio/Cutscene/Source
    /// (OpenGameArt; see Audio/Cutscene/CREDITS.md): surf loops assembled from single recorded waves, rain and wind cut
    /// into seamless loops at an even loudness, and the long thunder roll cut out of its rain recording.
    /// Writes 16-bit WAVs to Audio/Cutscene, imported as compressed Vorbis. Re-run after changing a source.
    /// </summary>
    public static class CutsceneAudioBaker
    {
        private const string SourceDir = "Assets/Lalim/Audio/Cutscene/Source";
        private const string OutDir = "Assets/Lalim/Audio/Cutscene";
        private const int Rate = 44100;

        [MenuItem("Tools/Lalim/Cutscene/Bake Cutscene Audio")]
        public static void Bake()
        {
            // the sea: calm from the gentle beach waves, rough from the heavier surf waves pitched down, densely layered
            Write("AMB_Cutscene_SurfCalm", Rms(Surf(40f, new[] { "Wave_Beach_1", "Wave_Beach_2", "Wave_Beach_3", "Wave_Beach_4" },
                gap: 1.7f, jitter: 0.8f, pitchMin: 0.9f, pitchMax: 1.05f, layers: 1, seed: 11), 0.09f));
            Write("AMB_Cutscene_SurfRough", Rms(Mix(
                Surf(32f, new[] { "Wave_Surf_1", "Wave_Surf_2", "Wave_Surf_3", "Wave_Surf_4" }, 0.75f, 0.45f, 0.62f, 0.85f, 2, 23),
                Surf(32f, new[] { "Wave_Beach_1", "Wave_Beach_3", "Wave_Beach_4" }, 1.3f, 0.6f, 0.55f, 0.7f, 1, 37), 0.7f), 0.14f));
            // rain: heavy on deck, the medium recording for the cabin (low-passed there by CutsceneAudio)
            Write("AMB_Cutscene_RainHeavy", Rms(Seam(Load("Rain_2"), 1.5f), 0.12f));
            Write("AMB_Cutscene_RainSoft", Rms(Seam(Load("Rain_1"), 1.5f), 0.1f));
            // wind: a soft breeze for the golden-hour deck, the howling ambience (first 50 s) for the storm
            Write("AMB_Cutscene_WindLight", Rms(Seam(Load("Wind_1"), 3f), 0.06f));
            Write("AMB_Cutscene_WindStorm", Rms(Seam(Cut(Load("Wind_Ambience"), 0f, 50f), 3f), 0.16f));
            // the long thunder roll from its rain recording (the strike lands at about 21 s)
            Write("SFX_Cutscene_ThunderRoll", Peak(Fade(Cut(Load("Thunder_RainLong"), 20.6f, 38f), 0.05f, 4f), 0.9f));
            AssetDatabase.Refresh();
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { OutDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.StartsWith(SourceDir)) continue;
                var imp = (AudioImporter)AssetImporter.GetAtPath(path);
                AudioImporterSampleSettings s = imp.defaultSampleSettings;
                bool bed = Path.GetFileName(path).StartsWith("AMB_");
                s.loadType = bed ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = bed ? 0.45f : 0.6f;
                s.preloadAudioData = !bed;
                imp.defaultSampleSettings = s;
                imp.loadInBackground = bed;
                imp.SaveAndReimport();
            }
            Debug.Log("[CutsceneAudioBaker] Baked the cutscene's ambience and hits into " + OutDir + ".");
        }

        // ───────────────────────── stereo buffers (interleaved L R, 44.1 kHz) ─────────────────────────

        private static float[] Load(string name)
        {
            string path = null;
            foreach (string guid in AssetDatabase.FindAssets(name + " t:AudioClip", new[] { SourceDir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(p) == name) { path = p; break; }
            }
            var clip = path != null ? AssetDatabase.LoadAssetAtPath<AudioClip>(path) : null;
            if (clip == null) throw new FileNotFoundException("Missing cutscene audio source " + name);
            var imp = (AudioImporter)AssetImporter.GetAtPath(path);
            AudioImporterSampleSettings set = imp.defaultSampleSettings;
            if (set.loadType != AudioClipLoadType.DecompressOnLoad)
            {
                set.loadType = AudioClipLoadType.DecompressOnLoad;
                imp.defaultSampleSettings = set;
                imp.SaveAndReimport();
                clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            clip.LoadAudioData();
            var raw = new float[clip.samples * clip.channels];
            clip.GetData(raw, 0);
            // to stereo at Rate (linear resample)
            int frames = Mathf.RoundToInt(clip.samples * (Rate / (float)clip.frequency));
            var o = new float[frames * 2];
            float step = clip.frequency / (float)Rate;
            for (int i = 0; i < frames; i++)
            {
                float src = i * step;
                int a = Mathf.Min((int)src, clip.samples - 1), b = Mathf.Min(a + 1, clip.samples - 1);
                float f = src - a;
                for (int ch = 0; ch < 2; ch++)
                {
                    int c = Mathf.Min(ch, clip.channels - 1);
                    o[i * 2 + ch] = Mathf.Lerp(raw[a * clip.channels + c], raw[b * clip.channels + c], f);
                }
            }
            return o;
        }

        /// <summary>Waves dropped one after another round a loop of <paramref name="seconds"/>; writes wrap, so it loops seamlessly.</summary>
        private static float[] Surf(float seconds, string[] waves, float gap, float jitter, float pitchMin, float pitchMax, int layers, int seed)
        {
            var rng = new System.Random(seed);
            float R() => (float)rng.NextDouble();
            var src = new float[waves.Length][];
            for (int i = 0; i < waves.Length; i++) src[i] = Load(waves[i]);
            int frames = (int)(seconds * Rate);
            var o = new float[frames * 2];
            for (int layer = 0; layer < layers; layer++)
            {
                float t = R() * gap;
                int last = -1;
                while (t < seconds)
                {
                    int w; do w = rng.Next(src.Length); while (w == last && src.Length > 1);
                    last = w;
                    float pitch = Mathf.Lerp(pitchMin, pitchMax, R());
                    float gain = 0.7f + 0.3f * R();
                    float pan = (R() - 0.5f) * 0.6f;           // a little left or right
                    bool swap = R() > 0.5f;
                    float[] s = src[w];
                    int sFrames = s.Length / 2;
                    int start = (int)(t * Rate);
                    int outLen = (int)(sFrames / pitch);
                    for (int i = 0; i < outLen; i++)
                    {
                        float p = i * pitch;
                        int a = (int)p; if (a >= sFrames - 1) break;
                        float f = p - a;
                        float l = Mathf.Lerp(s[a * 2], s[a * 2 + 2], f), r = Mathf.Lerp(s[a * 2 + 1], s[a * 2 + 3], f);
                        if (swap) { float x = l; l = r; r = x; }
                        float edge = Mathf.Clamp01(i / (0.02f * Rate)) * Mathf.Clamp01((outLen - i) / (0.15f * Rate));
                        int k = ((start + i) % frames) * 2;
                        o[k] += l * gain * edge * (1f - pan);
                        o[k + 1] += r * gain * edge * (1f + pan);
                    }
                    t += Mathf.Max(0.2f, gap + (R() - 0.5f) * 2f * jitter);
                }
            }
            return o;
        }

        private static float[] Mix(float[] a, float[] b, float bGain)
        {
            var o = (float[])a.Clone();
            for (int i = 0; i < o.Length; i++) o[i] += b[i % b.Length] * bGain;
            return o;
        }

        private static float[] Cut(float[] d, float from, float to)
        {
            int a = Mathf.Clamp((int)(from * Rate), 0, d.Length / 2), b = Mathf.Clamp((int)(to * Rate), a, d.Length / 2);
            var o = new float[(b - a) * 2];
            System.Array.Copy(d, a * 2, o, 0, o.Length);
            return o;
        }

        private static float[] Fade(float[] d, float fadeIn, float fadeOut)
        {
            int frames = d.Length / 2, fi = (int)(fadeIn * Rate), fo = (int)(fadeOut * Rate);
            for (int i = 0; i < frames; i++)
            {
                float g = Mathf.Min(fi > 0 ? Mathf.Clamp01(i / (float)fi) : 1f, fo > 0 ? Mathf.Clamp01((frames - 1 - i) / (float)fo) : 1f);
                d[i * 2] *= g; d[i * 2 + 1] *= g;
            }
            return d;
        }

        /// <summary>A seamless loop: the last <paramref name="seconds"/> crossfaded (equal power) over the start, then cut off.</summary>
        private static float[] Seam(float[] d, float seconds)
        {
            int frames = d.Length / 2, x = Mathf.Min((int)(seconds * Rate), frames / 3), n = frames - x;
            var o = new float[n * 2];
            System.Array.Copy(d, 0, o, 0, n * 2);
            for (int i = 0; i < x; i++)
            {
                float u = i / (float)x, gIn = Mathf.Sin(u * Mathf.PI * 0.5f), gOut = Mathf.Cos(u * Mathf.PI * 0.5f);
                for (int ch = 0; ch < 2; ch++) o[i * 2 + ch] = d[i * 2 + ch] * gIn + d[(n + i) * 2 + ch] * gOut;
            }
            return o;
        }

        private static float[] Rms(float[] d, float target)
        {
            double s = 0; foreach (float v in d) s += v * v;
            float rms = (float)System.Math.Sqrt(s / Mathf.Max(1, d.Length));
            float g = rms > 1e-6f ? target / rms : 1f, peak = 0f;
            foreach (float v in d) peak = Mathf.Max(peak, Mathf.Abs(v * g));
            if (peak > 0.95f) g *= 0.95f / peak;      // never clip
            for (int i = 0; i < d.Length; i++) d[i] *= g;
            return d;
        }

        private static float[] Peak(float[] d, float target)
        {
            float p = 0f; foreach (float v in d) p = Mathf.Max(p, Mathf.Abs(v));
            if (p > 1e-6f) for (int i = 0; i < d.Length; i++) d[i] *= target / p;
            return d;
        }

        private static void Write(string name, float[] d)
        {
            string path = Path.Combine(OutDir, name + ".wav");
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int bytes = d.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes); w.Write(new[] { 'W', 'A', 'V', 'E' });
                w.Write(new[] { 'f', 'm', 't', ' ' }); w.Write(16); w.Write((short)1); w.Write((short)2);
                w.Write(Rate); w.Write(Rate * 4); w.Write((short)4); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
                foreach (float v in d) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(v * 32767f), -32768, 32767));
            }
        }
    }
}
