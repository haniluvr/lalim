using UnityEngine;
using Lalim.Challenges.MoonRitual;

namespace Lalim.Mechanics.Branch
{
    /// <summary>
    /// One old stone circle on the Waterline's sand. Built like the moon ritual's circles, but every
    /// circle looks exactly the same (same stone, same moonlight colour, no carving), so nothing on
    /// it says what the choice means or whether it is right. The diver chooses by swimming into the
    /// column above it and holding still; the rim fills like a slow breath. Swimming out empties it.
    ///  - Hidden: not there yet (before the scene's opening lines finish).
    ///  - Ready: faint stone and rim, breathing softly.
    ///  - Chosen: the rim stays full and a column of light rises.
    ///  - Gone: fades away (the circles not chosen).
    /// </summary>
    public class ChoiceCircle : MonoBehaviour
    {
        public enum Look { Hidden, Ready, Chosen, Gone }

        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public int Index { get; private set; }
        public float Radius { get; private set; } = 2.2f;
        public Look Current { get; private set; } = Look.Hidden;
        /// <summary>0…1 while the diver holds still in the column.</summary>
        public float Hold { get; set; }
        /// <summary>The faint secret circle: dimmer while waiting.</summary>
        public bool Faint { get; set; }

        private Color _light = new Color(0.8f, 0.92f, 1f);
        private Renderer _stone, _rim, _pool, _columnA, _columnB;
        private Light _glowLight;
        private MaterialPropertyBlock _mpb;
        private float _shown, _chosen, _seed;

        public static ChoiceCircle Create(Transform marker, int index, float radius, Material stone, Material glow, Color light)
        {
            var go = new GameObject($"ChoiceCircle_{index}");
            go.transform.SetParent(marker, false);
            var c = go.AddComponent<ChoiceCircle>();
            c.Index = index;
            c._light = light;
            c.Build(radius, stone, glow);
            return c;
        }

        private void Build(float radius, Material stone, Material glow)
        {
            Radius = radius;
            _mpb = new MaterialPropertyBlock();
            _seed = Random.value * 10f;

            GameObject drum = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            drum.name = "Stone";
            Destroy(drum.GetComponent<Collider>());
            drum.transform.SetParent(transform, false);
            drum.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            drum.transform.localScale = new Vector3(radius * 2.1f, 0.18f, radius * 2.1f);
            _stone = drum.GetComponent<Renderer>();
            if (stone != null) _stone.sharedMaterial = stone;
            _stone.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            _pool = Flat("Pool", radius * 2.6f, 0.2f, glow, MoonPhases.Disc);
            _rim = Flat("Rim", radius * 2.2f, 0.24f, glow, MoonPhases.Ring);
            _columnA = Upright("ColumnA", radius * 2f, 12f, 0f, glow);
            _columnB = Upright("ColumnB", radius * 2f, 12f, 90f, glow);

            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            _glowLight = lightGo.AddComponent<Light>();
            _glowLight.type = LightType.Point;
            _glowLight.range = radius * 5f;
            _glowLight.color = _light;
            _glowLight.shadows = LightShadows.None;
            _glowLight.enabled = false;

            Apply();
        }

        public void Show(Look look) => Current = look;

        /// <summary>The diver is in the column above the stone.</summary>
        public bool Contains(Vector3 p, float height) =>
            new Vector2(p.x - transform.position.x, p.z - transform.position.z).sqrMagnitude <= Radius * Radius
            && p.y - transform.position.y <= height && p.y - transform.position.y >= -1f;

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float target = Current == Look.Hidden || Current == Look.Gone ? 0f : 1f;
            _shown = Mathf.MoveTowards(_shown, target, dt * (Current == Look.Gone ? 0.4f : 0.6f));
            _chosen = Mathf.MoveTowards(_chosen, Current == Look.Chosen ? 1f : 0f, dt * 1.2f);
            Apply();
        }

        private void Apply()
        {
            float t = Time.time;
            float breathe = 0.8f + 0.2f * Mathf.Sin(t * 0.9f + _seed);   // slow, like breathing
            float faint = Faint && Current == Look.Ready ? 0.45f : 1f;
            float full = Mathf.Max(Hold, _chosen);

            Tint(_stone, new Color(1f, 1f, 1f, _shown));
            Tint(_rim, WithA(_light * (1f + 0.6f * full), Mathf.Lerp(0.35f * breathe, 1f, full) * _shown * faint));
            Tint(_pool, WithA(_light, (0.12f + 0.3f * Hold + 0.6f * _chosen) * _shown * faint));

            float colA = 0.7f * _chosen * (0.85f + 0.15f * Mathf.Sin(t * 1.7f + _seed)) * _shown;
            Color col = WithA(_light * 1.3f, colA);
            Tint(_columnA, col);
            Tint(_columnB, col);

            float li = (1.2f * Hold + 5f * _chosen) * _shown;
            _glowLight.enabled = li > 0.02f;
            _glowLight.intensity = li;
        }

        private Renderer Flat(string name, float size, float height, Material glow, Texture2D tex)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(transform, false);
            q.transform.localPosition = new Vector3(0f, height, 0f);
            q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            q.transform.localScale = new Vector3(size, size, 1f);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = glow;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            SetTex(r, tex);
            return r;
        }

        private Renderer Upright(string name, float width, float height, float yaw, Material glow)
        {
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(transform, false);
            q.transform.localPosition = new Vector3(0f, height * 0.5f + 0.2f, 0f);
            q.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            q.transform.localScale = new Vector3(width, height, 1f);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = glow;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            SetTex(r, MoonPhases.Column);
            return r;
        }

        private void SetTex(Renderer r, Texture2D tex)
        {
            r.GetPropertyBlock(_mpb);
            _mpb.SetTexture(BaseMap, tex);
            r.SetPropertyBlock(_mpb);
        }

        private void Tint(Renderer r, Color c)
        {
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColor, c);
            r.SetPropertyBlock(_mpb);
            r.enabled = c.a > 0.003f;
        }

        private static Color WithA(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }
    }
}
