using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace Lalim.Cutscene
{
    /// <summary>
    /// Water on the LALIM title card: as the logo fades in, a splash bursts up from the letters' bases (glassy drops
    /// thrown up and out, falling back under gravity, stretching as they go), then drops keep forming under the
    /// letters, swelling, and dripping off. Everything is a function of the director's clock (no state), so it
    /// follows scrubs and holds; the drops are children of the title, so they fade and grow with it.
    /// </summary>
    public class TitleSplashes : MonoBehaviour
    {
        [SerializeField] private PlayableDirector _director;
        [SerializeField] private float _start = 41f, _end = 46f;
        [Tooltip("Where drops leave the logo: points on the letters' undersides, as fractions of the title's rect (0,0 = bottom-left).")]
        [SerializeField] private List<Vector2> _emitters = new List<Vector2>();
        [SerializeField] private List<Image> _drops = new List<Image>();
        [SerializeField] private int _splashCount = 26;
        [SerializeField] private float _gravity = 2200f;   // title units per s²

        private RectTransform _rect;

        private void LateUpdate()
        {
            if (_director == null || _drops.Count == 0 || _emitters.Count == 0) return;
            if (_rect == null) _rect = (RectTransform)transform;
            float t = (float)_director.time - _start;
            Vector2 size = _rect.rect.size;
            for (int i = 0; i < _drops.Count; i++)
            {
                Image img = _drops[i];
                if (img == null) continue;
                bool shown = t >= 0f && t <= _end - _start && (i < _splashCount ? Splash(i, t, size, img) : Drip(i - _splashCount, t, size, img));
                img.enabled = shown;
            }
        }

        // The burst: from a few letter bases, thrown up and out ~0.25 s after the fade starts.
        private bool Splash(int i, float t, Vector2 size, Image img)
        {
            float launch = 0.22f + Hash(i, 1) * 0.35f;
            float age = t - launch;
            float life = 0.85f + Hash(i, 2) * 0.45f;
            if (age < 0f || age > life) return false;
            Vector2 from = Emitter(Mathf.FloorToInt(Hash(i, 3) * _emitters.Count), size);
            float side = (Hash(i, 4) - 0.5f) * 2f;
            var v = new Vector2(side * (180f + Hash(i, 5) * 320f), 520f + Hash(i, 6) * 620f);
            Vector2 p = from + v * age + 0.5f * new Vector2(0f, -_gravity) * age * age;
            Vector2 vel = v + new Vector2(0f, -_gravity) * age;
            float s = (22f + Hash(i, 7) * 26f) * Mathf.Clamp01(age / 0.08f);
            Place(img, p, vel, s, 1f - Smooth(0.55f, 1f, age / life));
            return true;
        }

        // The drips: a drop swells under a letter, hangs, then falls away; one every ~0.4 s, round the letters.
        private bool Drip(int i, float t, Vector2 size, Image img)
        {
            const float period = 0.42f, form = 0.45f, fall = 0.75f;
            float born = 0.7f + i * period + Hash(i, 11) * 0.2f;
            float age = t - born;
            if (age < 0f || age > form + fall) return false;
            Vector2 at = Emitter(Mathf.FloorToInt(Hash(i, 12) * _emitters.Count), size);
            float s = 20f + Hash(i, 13) * 16f;
            if (age < form)
            {
                float k = age / form;   // swelling on the letter, sagging a little
                Place(img, at + new Vector2(0f, -s * 0.4f * k), new Vector2(0f, -1f), s * Mathf.SmoothStep(0.2f, 1f, k), Mathf.Clamp01(k * 3f), 1f + 0.25f * k);
            }
            else
            {
                float f = age - form;
                var vel = new Vector2(0f, -_gravity * 0.6f * f - 40f);
                Vector2 p = at + new Vector2(0f, -s * 0.4f - 40f * f - 0.3f * _gravity * f * f);
                Place(img, p, vel, s, 1f - Smooth(0.45f, 1f, f / fall), 1.25f + Mathf.Clamp01(f * 3f) * 0.5f);
            }
            return true;
        }

        private Vector2 Emitter(int k, Vector2 size)
        {
            Vector2 e = _emitters[Mathf.Clamp(k, 0, _emitters.Count - 1)];
            return new Vector2((e.x - 0.5f) * size.x, (e.y - 0.5f) * size.y);
        }

        // A teardrop, its round end leading, its tail toward where it came from, stretched with speed.
        private static void Place(Image img, Vector2 p, Vector2 vel, float size, float alpha, float stretch = -1f)
        {
            RectTransform r = img.rectTransform;
            r.anchoredPosition = p;
            float speed = vel.magnitude;
            if (stretch < 0f) stretch = 1f + Mathf.Clamp01(speed / 1800f) * 0.8f;
            r.sizeDelta = new Vector2(size, size * 1.35f * stretch);
            float ang = speed > 1f ? Mathf.Atan2(-vel.y, -vel.x) * Mathf.Rad2Deg - 90f : 0f;
            r.localRotation = Quaternion.Euler(0f, 0f, ang);
            Color c = img.color; c.a = Mathf.Clamp01(alpha); img.color = c;
        }

        /// <summary>0 below <paramref name="a"/>, 1 above <paramref name="b"/>, eased between (Mathf.SmoothStep interpolates values instead).</summary>
        private static float Smooth(float a, float b, float x)
        {
            float k = Mathf.Clamp01((x - a) / (b - a));
            return k * k * (3f - 2f * k);
        }

        private static float Hash(int i, int salt)
        {
            float x = Mathf.Sin(i * 127.1f + salt * 311.7f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }

#if UNITY_EDITOR
        public void EditorSetup(PlayableDirector director, float start, float end, List<Vector2> emitters, List<Image> drops, int splashCount)
        {
            _director = director; _start = start; _end = end; _emitters = emitters; _drops = drops; _splashCount = splashCount;
        }
#endif
    }
}
