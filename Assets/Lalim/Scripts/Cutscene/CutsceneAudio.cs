using System;
using System.Collections.Generic;
using Lalim.Core;
using UnityEngine;
using UnityEngine.Playables;

namespace Lalim.Cutscene
{
    /// <summary>
    /// The intro's sound, keyed to the director's time (so it holds with the line holds and follows any jump):
    ///  - music: which track plays when, through the game's MusicDirector (crossfades, the Music volume setting);
    ///  - ambience: looping beds that fade in and out over time ranges, on the Ambient volume;
    ///  - one-shot sounds at moments, on the SFX volume.
    /// The storm, sea and cabin sounds are CC0 recordings from OpenGameArt (Audio/Cutscene, see its CREDITS.md); a bed can
    /// be low-passed to sound heard through the cabin walls. A bed or hit with no clip can still be synthesized at start-up
    /// from filtered noise (used for the low pressure rumble), looped seamlessly.
    /// </summary>
    public class CutsceneAudio : MonoBehaviour
    {
        public enum Synth { None, Rain, Wind, SurfCalm, SurfRough, Thunder, Splash, RopeSnap, DoorBang, Rumble }

        [Serializable] public class MusicCue { public float start; public AudioClip clip; public float level = 1f; }

        [Serializable]
        public class Bed
        {
            public string name;
            public AudioClip clip;
            public Synth synth;
            public float start, end, fadeIn = 1.5f, fadeOut = 1.5f, level = 1f;
            public float pitch = 1f;
            [Tooltip("Low-pass cutoff in Hz, for a bed heard through walls or water; 0 = unfiltered.")]
            public float lowPass;
            [NonSerialized] public AudioSource source;
        }

        [Serializable]
        public class Hit
        {
            public float time;
            public AudioClip clip;
            public Synth synth;
            public float level = 1f;
            public float pitch = 1f;
        }

        [SerializeField] private PlayableDirector _director;
        [SerializeField] private List<MusicCue> _music = new List<MusicCue>();
        [SerializeField] private List<Bed> _beds = new List<Bed>();
        [SerializeField] private List<Hit> _hits = new List<Hit>();

        private readonly Dictionary<Synth, AudioClip> _made = new Dictionary<Synth, AudioClip>();
        private int _musicIndex = -2;
        private float _last = -1f;
        private readonly AudioSource[] _voices = new AudioSource[10];
        private int _nextVoice;
        private const int Rate = 44100;

        private void Start()
        {
            foreach (Bed b in _beds)
            {
                var go = new GameObject("Bed_" + b.name);
                go.transform.SetParent(transform, false);
                b.source = go.AddComponent<AudioSource>();
                b.source.clip = b.clip != null ? b.clip : Make(b.synth);
                b.source.loop = true;
                b.source.playOnAwake = false;
                b.source.spatialBlend = 0f;
                b.source.pitch = b.pitch;
                b.source.volume = 0f;
                if (b.lowPass > 0f) go.AddComponent<AudioLowPassFilter>().cutoffFrequency = b.lowPass;
            }
            // a few voices for one-shots, so each keeps its own pitch while others still ring
            for (int i = 0; i < _voices.Length; i++)
            {
                _voices[i] = gameObject.AddComponent<AudioSource>();
                _voices[i].playOnAwake = false;
                _voices[i].spatialBlend = 0f;
            }
            foreach (Hit h in _hits) if (h.clip == null && h.synth != Synth.None) Make(h.synth);
        }

        private void Update()
        {
            if (_director == null) return;
            float t = (float)_director.time;

            // music: the latest cue at or before now (a null clip fades the music out)
            int idx = -1;
            for (int i = 0; i < _music.Count; i++) if (_music[i].start <= t) idx = i;
            if (idx != _musicIndex)
            {
                _musicIndex = idx;
                MusicDirector md = MusicDirector.Instance;
                if (md != null)
                {
                    if (idx >= 0 && _music[idx].clip != null) md.Play(_music[idx].clip, _music[idx].level);
                    else MusicDirector.TakeOver(null, out _);   // nothing of ours: let the carry fade out
                }
            }

            // ambience
            float ambGain = GameAudio.Gain(AudioChannel.Ambient);
            foreach (Bed b in _beds)
            {
                if (b.source == null || b.source.clip == null) continue;
                float env = 0f;
                if (t >= b.start - b.fadeIn && t <= b.end + b.fadeOut)
                {
                    float up = b.fadeIn > 0f ? Mathf.Clamp01((t - (b.start - b.fadeIn)) / b.fadeIn) : (t >= b.start ? 1f : 0f);
                    float down = b.fadeOut > 0f ? Mathf.Clamp01((b.end + b.fadeOut - t) / b.fadeOut) : (t <= b.end ? 1f : 0f);
                    env = Mathf.Min(up, down);
                }
                b.source.volume = env * b.level * ambGain * GameAudio.ClipGain(b.source.clip);
                if (env > 0f && !b.source.isPlaying) { b.source.time = UnityEngine.Random.value * Mathf.Max(0f, b.source.clip.length - 0.1f); b.source.Play(); }
                else if (env <= 0f && b.source.isPlaying) b.source.Stop();
            }

            // one-shots crossed going forward (a big jump back resets; a jump forward skips them)
            if (_last >= 0f && t > _last && t - _last < 1.5f)
                foreach (Hit h in _hits)
                    if (h.time > _last && h.time <= t)
                    {
                        AudioClip c = h.clip != null ? h.clip : Make(h.synth);
                        if (c == null) continue;
                        AudioSource v = _voices[_nextVoice];
                        _nextVoice = (_nextVoice + 1) % _voices.Length;
                        v.Stop();
                        v.clip = c;
                        v.pitch = h.pitch;
                        v.volume = h.level * GameAudio.Gain(AudioChannel.Sfx) * GameAudio.ClipGain(c);
                        v.Play();
                    }
            _last = t;
        }

        // ───────────────────────── synthesis ─────────────────────────

        private AudioClip Make(Synth s)
        {
            if (s == Synth.None) return null;
            if (_made.TryGetValue(s, out AudioClip c)) return c;
            var rng = new System.Random((int)s * 7919 + 13);
            float[] d;
            bool loop = s == Synth.Rain || s == Synth.Wind || s == Synth.SurfCalm || s == Synth.SurfRough || s == Synth.Rumble;
            switch (s)
            {
                case Synth.Rain: d = Rain(rng, 6f); break;
                case Synth.Wind: d = Wind(rng, 9f); break;
                case Synth.SurfCalm: d = Surf(rng, 10f, 0.55f, 5f); break;
                case Synth.SurfRough: d = Surf(rng, 9f, 1f, 3f); break;
                case Synth.Rumble: d = RumbleBed(rng, 8f); break;
                case Synth.Thunder: d = Thunder(rng); break;
                case Synth.Splash: d = Splash(rng); break;
                case Synth.RopeSnap: d = RopeSnap(rng); break;
                case Synth.DoorBang: d = DoorBang(rng); break;
                default: return null;
            }
            if (loop) d = LoopSeam(d, (int)(Rate * 0.6f));
            Normalize(d, loop ? 0.6f : 0.9f);
            c = AudioClip.Create("Synth_" + s, d.Length, 1, Rate, false);
            c.SetData(d, 0);
            _made[s] = c;
            return c;
        }

        private static float White(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

        private static float[] Rain(System.Random r, float seconds)
        {
            int n = (int)(Rate * seconds);
            var d = new float[n];
            float hp = 0f, prev = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float w = White(r);
                hp = 0.92f * (hp + w - prev); prev = w;          // hiss: high-passed noise
                lp += 0.35f * (hp - lp);                          // take the harshest top off
                float drop = r.NextDouble() < 0.0016 ? White(r) * 2.2f : 0f;   // sparse drops on the deck
                d[i] = lp * 0.55f + drop;
            }
            return d;
        }

        private static float[] Brown(System.Random r, int n, float leak = 0.02f)
        {
            var d = new float[n];
            float b = 0f;
            for (int i = 0; i < n; i++) { b = (b + 0.02f * White(r)) * (1f - leak); d[i] = b; }
            return d;
        }

        private static float[] Wind(System.Random r, float seconds)
        {
            int n = (int)(Rate * seconds);
            float[] b = Brown(r, n, 0.004f);
            float ph = (float)r.NextDouble() * 6.28f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)Rate;
                float gust = 0.55f + 0.45f * Mathf.Sin(u * 2f * Mathf.PI / seconds * 2f + ph) * Mathf.Sin(u * 0.9f + ph * 0.5f);
                b[i] *= gust;
            }
            return b;
        }

        private static float[] Surf(System.Random r, float seconds, float rough, float wavePeriod)
        {
            int n = (int)(Rate * seconds);
            var d = new float[n];
            float lp = 0f, lp2 = 0f;
            float waves = Mathf.Round(seconds / wavePeriod);
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float wave = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(u * waves * 2f * Mathf.PI), 2f);   // each wave swells and draws back
                float w = White(r);
                lp += (0.06f + 0.1f * rough * wave) * (w - lp);   // brighter as the wave breaks
                lp2 += 0.02f * (w - lp2);
                d[i] = (lp * (0.25f + 0.75f * wave) + lp2 * 1.2f) * (0.5f + 0.5f * rough);
            }
            return d;
        }

        private static float[] RumbleBed(System.Random r, float seconds)
        {
            int n = (int)(Rate * seconds);
            float[] b = Brown(r, n, 0.003f);
            float lp = 0f;
            for (int i = 0; i < n; i++) { lp += 0.01f * (b[i] - lp); b[i] = lp * 6f; }
            return b;
        }

        private static float[] Thunder(System.Random r)
        {
            int n = (int)(Rate * 4.2f);
            var d = new float[n];
            float lp = 0f, lp2 = 0f;
            float crackEnd = 0.18f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)Rate;
                float w = White(r);
                lp += 0.04f * (w - lp);
                lp2 += 0.008f * (w - lp2);
                float crack = u < crackEnd ? w * (1f - u / crackEnd) * 0.9f : 0f;                       // the crack
                float roll = (0.6f + 0.4f * Mathf.Sin(u * 7f + Mathf.Sin(u * 2.3f) * 3f));             // rolling peaks
                float rumble = (lp * 2.2f + lp2 * 9f) * Mathf.Exp(-u * 0.9f) * roll * Mathf.Clamp01(u * 8f);
                d[i] = crack + rumble;
            }
            return d;
        }

        private static float[] Splash(System.Random r)
        {
            int n = (int)(Rate * 1.6f);
            var d = new float[n];
            float lp = 0f, hp = 0f, prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)Rate;
                float w = White(r);
                hp = 0.85f * (hp + w - prev); prev = w;
                lp += 0.12f * (w - lp);
                float body = lp * 2.5f * Mathf.Exp(-u * 3.2f);
                float spray = hp * 0.6f * Mathf.Exp(-u * 1.6f) * (r.NextDouble() < 0.3 ? 1f : 0.4f);
                d[i] = (body + spray) * Mathf.Clamp01(u * 60f);
            }
            return d;
        }

        private static float[] RopeSnap(System.Random r)
        {
            int n = (int)(Rate * 0.9f);
            var d = new float[n];
            float hp = 0f, prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)Rate;
                float w = White(r);
                hp = 0.7f * (hp + w - prev); prev = w;
                float snap = hp * Mathf.Exp(-u * 40f) * 1.4f;                                  // the crack of the fibres
                float whip = Mathf.Sin(2f * Mathf.PI * (180f - 120f * u) * u) * Mathf.Exp(-u * 6f) * 0.35f;   // the line whipping free
                d[i] = snap + whip;
            }
            return d;
        }

        private static float[] DoorBang(System.Random r)
        {
            int n = (int)(Rate * 0.8f);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)Rate;
                float w = White(r);
                lp += 0.25f * (w - lp);
                float thump = Mathf.Sin(2f * Mathf.PI * 70f * u) * Mathf.Exp(-u * 11f);
                float knock = Mathf.Sin(2f * Mathf.PI * 190f * u) * Mathf.Exp(-u * 25f) * 0.5f;
                float click = lp * Mathf.Exp(-u * 70f) * 1.2f;
                d[i] = thump + knock + click;
            }
            return d;
        }

        private static float[] LoopSeam(float[] d, int fade)
        {
            int n = d.Length - fade;
            var o = new float[n];
            for (int i = 0; i < n; i++) o[i] = d[i];
            for (int i = 0; i < fade; i++)
            {
                float a = i / (float)fade;
                o[i] = d[i] * a + d[n + i] * (1f - a);   // the tail crossfaded into the head
            }
            return o;
        }

        private static void Normalize(float[] d, float peak)
        {
            float m = 1e-6f;
            for (int i = 0; i < d.Length; i++) m = Mathf.Max(m, Mathf.Abs(d[i]));
            float k = peak / m;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
        }

#if UNITY_EDITOR
        public void EditorSetup(PlayableDirector director, List<MusicCue> music, List<Bed> beds, List<Hit> hits)
        {
            _director = director;
            _music = music;
            _beds = beds;
            _hits = hits;
        }
#endif
    }
}
