using UnityEditor;
using UnityEngine;
using Lalim.Mechanics;

namespace Lalim.EditorTools
{
    /// <summary>
    /// The water overhead, shared by the tutorial and Level 1 builders:
    /// <list type="bullet">
    /// <item>"WaterSurface": a downward-facing plane with Lalim/Water Surface Underside (drifting ripples,
    /// Snell's window, sun glints, colours from the live fog). The map's ceiling is lowered just under
    /// it, so the player never swims through it.</item>
    /// <item><see cref="SeabedCaustics"/> on the sun: the moving light lines on the seabed.</item>
    /// </list>
    /// Both are idempotent: running them again only moves and re-wires what is there.
    /// </summary>
    public static class UnderwaterSurfaceBuilder
    {
        public const string WaterMaterial = "Assets/Lalim/Materials/Environment/M_TutorialWaterSurface.mat";
        private const string WaterShader = "Lalim/Water Surface Underside";
        private const string WaterNormals = "Assets/Davis3D/LowpolyOceanPack/Textures/T_Water_N.png";

        private const string CausticsShader = "Assets/Lalim/Shaders/CausticsCookie.shader";
        private const string CausticsTexture = "Assets/Davis3D/LowpolyOceanPack/Textures/T_Caustics.TGA";
        private const string CausticsFlow = "Assets/Davis3D/LowpolyOceanPack/Textures/T_CausticFlowMap.TGA";

        /// <summary>
        /// Places "WaterSurface" (a root object) at <paramref name="surfaceY"/> over <paramref name="centre"/>,
        /// <paramref name="sizeMetres"/> across, and lowers the map's ceiling to
        /// <paramref name="ceilingBelow"/> metres under it.
        /// </summary>
        public static string BuildWaterSurface(Vector2 centre, float surfaceY, float sizeMetres, float ceilingBelow)
        {
            GameObject water = null;
            foreach (GameObject r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (r.name == "WaterSurface") water = r;
            if (water == null)
            {
                water = new GameObject("WaterSurface", typeof(MeshFilter), typeof(MeshRenderer));
                GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Plane);
                water.GetComponent<MeshFilter>().sharedMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(temp);
            }
            water.transform.SetPositionAndRotation(new Vector3(centre.x, surfaceY, centre.y), Quaternion.Euler(180f, 0f, 0f));
            water.transform.localScale = new Vector3(sizeMetres / 10f, 1f, sizeMetres / 10f);   // the plane is 10 m
            var renderer = water.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = WaterSurfaceMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            string ceiling = "no map bounds";
            var bounds = Object.FindFirstObjectByType<UnderwaterBounds>(FindObjectsInactive.Include);
            if (bounds != null)
            {
                var so = new SerializedObject(bounds);
                Vector3 c = so.FindProperty("_boundsCenter").vector3Value, size = so.FindProperty("_boundsSize").vector3Value;
                float baseY = bounds.transform.position.y;   // _boundsCenter is relative to the object
                float bottom = c.y - size.y * 0.5f, top = surfaceY - ceilingBelow - baseY;
                so.FindProperty("_boundsCenter").vector3Value = new Vector3(c.x, (bottom + top) * 0.5f, c.z);
                so.FindProperty("_boundsSize").vector3Value = new Vector3(size.x, top - bottom, size.z);
                so.ApplyModifiedPropertiesWithoutUndo();
                bounds.EnsureColliders();
                ceiling = $"ceiling at {surfaceY - ceilingBelow:0.0}";
            }
            EditorUtility.SetDirty(water);
            return $"Water surface at y {surfaceY:0.0}, {sizeMetres:0} m across ({ceiling}).\n";
        }

        /// <summary>
        /// The surface's material (Lalim/Water Surface Underside). Made once with the pack's ripple normals;
        /// after that it is left alone, so tweaks to it stay (and show in every scene that uses it).
        /// </summary>
        public static Material WaterSurfaceMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(WaterMaterial);
            if (mat != null) return mat;
            Shader shader = Shader.Find(WaterShader);
            if (shader == null) { Debug.LogError("[UnderwaterSurfaceBuilder] Shader " + WaterShader + " not found."); return null; }
            mat = new Material(shader) { name = "M_TutorialWaterSurface" };
            mat.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(WaterNormals));
            AssetDatabase.CreateAsset(mat, WaterMaterial);
            return mat;
        }

        /// <summary>
        /// <see cref="SeabedCaustics"/> on the scene's sun (its brightest directional light). They fade out
        /// while the camera is inside <paramref name="quietInside"/>'s bounds (a cave; optional), and, when
        /// <paramref name="fullAboveY"/> is above <paramref name="goneBelowY"/>, as the camera goes deeper.
        /// </summary>
        public static string BuildCaustics(Renderer quietInside, float fullAboveY = 0f, float goneBelowY = 0f)
        {
            Light sun = null;
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (l.type == LightType.Directional && (sun == null || l.intensity > sun.intensity)) sun = l;
            if (sun == null) return "No sun: no caustics.\n";

            var caustics = sun.GetComponent<SeabedCaustics>();
            if (caustics == null) caustics = sun.gameObject.AddComponent<SeabedCaustics>();
            caustics.EditorSetup(AssetDatabase.LoadAssetAtPath<Shader>(CausticsShader),
                                 AssetDatabase.LoadAssetAtPath<Texture2D>(CausticsTexture),
                                 AssetDatabase.LoadAssetAtPath<Texture2D>(CausticsFlow), quietInside,
                                 fullAboveY, goneBelowY);
            EditorUtility.SetDirty(caustics);
            string depth = fullAboveY > goneBelowY ? $", fading from y {fullAboveY:0} to none by y {goneBelowY:0}" : "";
            return $"Caustics on {sun.name}{depth}.\n";
        }
    }
}
