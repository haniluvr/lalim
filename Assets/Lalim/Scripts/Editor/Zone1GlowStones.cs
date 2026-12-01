using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Tools ▸ Lalim ▸ Level 3 ▸ Build Zone 1 Glow Stones — Laguindingan's cavern is sealed rock with no
    /// light from above, so like Level 2's Zone 3 glow stones, clusters of fluorescent pebbles (and a
    /// soft light with some of them) line the foot of the cavern walls along the main cave, the north
    /// loop and the south pocket, and gather in a ring around the hiding rocks. Rebuilds from scratch each run.
    /// </summary>
    public static class Zone1GlowStones
    {
        private const string Parent = "Mindanao_Dressing";
        private const string RootName = "Zone1_GlowStones";
        private const string MaterialFolder = "Assets/Lalim/Materials/Mindanao";
        private static readonly string[] StoneModels =
        {
            "Assets/Davis3D/LowpolyOceanPack/Prefabs/Rocks/SM_Rock_Flat_1 Variant.prefab",
            "Assets/Davis3D/LowpolyOceanPack/Prefabs/Rocks/SM_Rock_Flat_2 Variant.prefab",
            "Assets/Davis3D/LowpolyOceanPack/Prefabs/Rocks/SM_Rock_Flat_3 Variant.prefab",
        };

        private static readonly Color Mint = new Color(0.45f, 1f, 0.72f);
        private static readonly Color Cyan = new Color(0.4f, 0.92f, 1f);

        // Laguindingan's cave paths as laid out in Mindanao.blend: (x, z, floor y, half width).
        private static readonly Vector4[] MainCave =
        {
            new Vector4(0f, 30f, -15f, 45f), new Vector4(80f, 95f, -17f, 55f), new Vector4(170f, 190f, -20f, 70f),
            new Vector4(260f, 300f, -24f, 85f), new Vector4(360f, 385f, -27f, 95f), new Vector4(460f, 430f, -30f, 80f),
            new Vector4(560f, 400f, -33f, 90f), new Vector4(650f, 340f, -35f, 75f), new Vector4(740f, 385f, -38f, 65f),
            new Vector4(825f, 410f, -40f, 55f),
        };
        private static readonly Vector4[] NorthLoop =
        {
            new Vector4(300f, 340f, -25f, 30f), new Vector4(370f, 560f, -28f, 34f), new Vector4(510f, 630f, -31f, 30f),
            new Vector4(630f, 540f, -34f, 28f), new Vector4(700f, 400f, -37f, 26f),
        };
        private static readonly Vector4[] SouthPocket =
        {
            new Vector4(430f, 420f, -29f, 26f), new Vector4(470f, 200f, -31f, 28f), new Vector4(600f, 150f, -33f, 24f),
            new Vector4(690f, 300f, -36f, 22f),
        };
        private static readonly Vector3 HidingRocks = new Vector3(370f, 0f, 395f);
        private static readonly float[] HidingRings = { 80f, 100f };

        [MenuItem("Tools/Lalim/Level 3/Build Zone 1 Glow Stones")]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            Physics.SyncTransforms();
            Transform parent = GameObject.Find(Parent)?.transform;
            if (parent == null) return $"No {Parent} in the open scene.";
            Transform old = parent.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(RootName).transform;
            root.SetParent(parent, false);

            Material mint = GlowMaterial("M_GlowStone_Mint", Mint, 18f);
            Material cyan = GlowMaterial("M_GlowStone_Cyan", Cyan, 20f);
            var models = new List<GameObject>();
            foreach (string path in StoneModels) { var m = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (m != null) models.Add(m); }
            if (models.Count == 0) return "No stone models.";

            var rng = new System.Random(7);
            int clusters = 0, stones = 0, lights = 0;

            // 1. Along the foot of the cavern walls, alternating sides, down every path.
            foreach (var (name, path, step) in new[] { ("MainCave", MainCave, 16f), ("NorthLoop", NorthLoop, 14f), ("SouthPocket", SouthPocket, 14f) })
            {
                Transform group = Group(root, name);
                int side = 1;
                for (int s = 0; s < path.Length - 1; s++)
                {
                    Vector4 a = path[s], b = path[s + 1];
                    Vector3 along = new Vector3(b.x - a.x, 0f, b.y - a.y);
                    float length = along.magnitude;
                    along /= length;
                    Vector3 across = new Vector3(-along.z, 0f, along.x);
                    for (float d = 0f; d < length; d += step, side = -side)
                    {
                        float t = d / length;
                        Vector3 mid = new Vector3(Mathf.Lerp(a.x, b.x, t), Mathf.Lerp(a.z, b.z, t) + 6f, Mathf.Lerp(a.y, b.y, t));
                        float reach = Mathf.Lerp(a.w, b.w, t) * 1.8f + 25f;
                        if (!Physics.Raycast(mid, across * side, out RaycastHit wall, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                        Vector3 foot = wall.point + wall.normal * 1.2f;
                        if (!Physics.Raycast(foot + Vector3.up * 2f, Vector3.down, out RaycastHit floor, 14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                        stones += Cluster(group, floor.point, floor.normal, 6, 3.2f, models, (clusters % 3 == 2) ? cyan : mint, clusters % 3 == 0, rng, ref lights);
                        clusters++;
                    }
                }
            }

            // 2. Rings around the hiding rocks, so their shapes read against the dark.
            Transform ring = Group(root, "HidingRocks");
            foreach (float r in HidingRings)
            {
                int n = Mathf.RoundToInt(r / 10f);
                for (int i = 0; i < n; i++)
                {
                    float a = (i + 0.5f) / n * Mathf.PI * 2f;
                    Vector3 p = HidingRocks + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    if (!Physics.Raycast(new Vector3(p.x, -8f, p.z), Vector3.down, out RaycastHit hit, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    stones += Cluster(ring, hit.point, hit.normal, 5, 3.6f, models, (i % 3 == 0) ? cyan : mint, i % 4 == 0, rng, ref lights);
                    clusters++;
                }
            }

            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            return $"Zone 1 glow stones: {clusters} clusters, {stones} stones, {lights} lights.";
        }

        private static Transform Group(Transform root, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            return t;
        }

        /// <summary>A small cluster of glowing pebbles lying on the surface at <paramref name="at"/>, and maybe a soft light over them.</summary>
        private static int Cluster(Transform parent, Vector3 at, Vector3 normal, int count, float spread, List<GameObject> models,
                                   Material mat, bool light, System.Random rng, ref int lights)
        {
            var cluster = new GameObject("GlowStones").transform;
            cluster.SetParent(parent, false);
            cluster.position = at;
            Vector3 tangent = Vector3.Cross(normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
            Vector3 bitangent = Vector3.Cross(normal, tangent);
            int made = 0;
            for (int i = 0; i < count; i++)
            {
                float ang = (float)rng.NextDouble() * Mathf.PI * 2f, rad = Mathf.Sqrt((float)rng.NextDouble()) * spread;
                Vector3 guess = at + (tangent * Mathf.Cos(ang) + bitangent * Mathf.Sin(ang)) * rad;
                Vector3 p = guess, n = normal;
                if (Physics.Raycast(guess + normal * 1.5f, -normal, out RaycastHit hit, 3.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { p = hit.point; n = hit.normal; }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(models[rng.Next(models.Count)], cluster);
                go.name = "GlowStone";
                foreach (Collider c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                go.transform.rotation = Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                go.transform.localScale = Vector3.one;
                Bounds b = Bounds(go);
                float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                float size = Mathf.Lerp(1.6f, 3.4f, (float)rng.NextDouble());
                go.transform.localScale = Vector3.one * (size / Mathf.Max(0.001f, longest));
                go.transform.position = p + n * 0.02f;
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                {
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int k = 0; k < mats.Length; k++) mats[k] = mat;
                    r.sharedMaterials = mats;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                made++;
            }
            if (light)
            {
                var l = new GameObject("Glow").AddComponent<Light>();
                l.transform.SetParent(cluster, false);
                l.transform.position = at + normal * 1.6f;
                l.type = LightType.Point;
                l.color = mat.GetColor("_BaseColor");
                l.range = 18f;
                l.intensity = 3f;
                l.shadows = LightShadows.None;
                lights++;
            }
            return made;
        }

        private static Bounds Bounds(GameObject go)
        {
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            bool any = false;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            return b;
        }

        private static Material GlowMaterial(string name, Color colour, float glow)
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Lalim/Materials", "Mindanao");
            string path = $"{MaterialFolder}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", Color.Lerp(colour, Color.white, 0.35f));
            m.SetFloat("_Smoothness", 0.45f);
            m.SetFloat("_Metallic", 0f);
            m.SetColor("_EmissionColor", colour * glow);
            // URP re-derives _EMISSION from the GI flags: realtime emissive keeps it on.
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.EnableKeyword("_EMISSION");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
