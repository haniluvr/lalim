using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Lalim.Mechanics
{
    /// <summary>
    /// Checks whether a camera shot really sees the people in it, whatever stands in the way. The level is
    /// built from huge merged meshes (stalactites, coral, mushrooms) with no colliders, and their meshes
    /// are not readable on device, so rays can't test them. Instead a hidden camera renders the shot tiny
    /// (160 × 90) twice: once as it is, once with the subjects hidden. Where the two pictures differ, a
    /// subject is in view; the share of a subject's screen box that differs is how much of it shows.
    /// No post effects or shadows, and the far plane is short, so each render is cheap.
    /// </summary>
    public sealed class ShotProbe
    {
        private const int W = 160, H = 90;
        private readonly Camera _cam;
        private readonly RenderTexture _rt;
        private readonly Texture2D _with, _without;
        private Color32[] _a, _b;

        public ShotProbe()
        {
            var go = new GameObject("[ShotProbe]") { hideFlags = HideFlags.HideAndDontSave };
            _cam = go.AddComponent<Camera>();
            if (Camera.main != null) _cam.CopyFrom(Camera.main);
            _cam.enabled = false;
            _cam.farClipPlane = 90f;
            _cam.aspect = Camera.main != null ? Camera.main.aspect : 16f / 9f;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.requiresDepthTexture = false;
            data.requiresColorTexture = false;
            _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { name = "ShotProbe", hideFlags = HideFlags.HideAndDontSave };
            _cam.targetTexture = _rt;
            _with = new Texture2D(W, H, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            _without = new Texture2D(W, H, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        }

        public void Dispose()
        {
            if (_cam != null) Object.Destroy(_cam.gameObject);
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); }
            if (_with != null) Object.Destroy(_with);
            if (_without != null) Object.Destroy(_without);
        }

        /// <summary>
        /// How much of each box shows (0..1: the share of its screen rectangle where the subjects change the
        /// picture; off-screen parts count as hidden) from a camera at <paramref name="pos"/> looking at
        /// <paramref name="target"/> through <paramref name="fov"/>. <paramref name="hide"/>: the subjects' renderers.
        /// </summary>
        public float[] Visible(Vector3 pos, Vector3 target, float fov, List<Renderer> hide, params Bounds[] boxes)
        {
            Vector3 d = target - pos;
            _cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(d.sqrMagnitude > 1e-6f ? d : Vector3.forward, Vector3.up));
            _cam.fieldOfView = fov;
            if (Camera.main != null) _cam.aspect = Camera.main.aspect;

            Grab(_with);
            var was = new bool[hide.Count];
            for (int i = 0; i < hide.Count; i++) if (hide[i] != null) { was[i] = hide[i].forceRenderingOff; hide[i].forceRenderingOff = true; }
            Grab(_without);
            for (int i = 0; i < hide.Count; i++) if (hide[i] != null) hide[i].forceRenderingOff = was[i];

            _a = _with.GetPixels32();
            _b = _without.GetPixels32();
            var result = new float[boxes.Length];
            for (int k = 0; k < boxes.Length; k++) result[k] = Share(boxes[k]);
            return result;
        }

        private void Grab(Texture2D into)
        {
            _cam.Render();
            RenderTexture was = RenderTexture.active;
            RenderTexture.active = _rt;
            into.ReadPixels(new Rect(0, 0, W, H), 0, 0, false);
            RenderTexture.active = was;
        }

        private float Share(Bounds box)
        {
            // The box's rectangle on the probe's screen (its full size, even where it runs off the edge).
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            Vector3 c = box.center, e = box.extents;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                Vector3 v = _cam.WorldToViewportPoint(corner);
                if (v.z <= 0.05f) return 0f;   // behind the camera
                min = Vector2.Min(min, new Vector2(v.x * W, v.y * H));
                max = Vector2.Max(max, new Vector2(v.x * W, v.y * H));
            }
            float area = Mathf.Max(1f, (max.x - min.x) * (max.y - min.y));
            int x0 = Mathf.Clamp(Mathf.FloorToInt(min.x), 0, W), x1 = Mathf.Clamp(Mathf.CeilToInt(max.x), 0, W);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(min.y), 0, H), y1 = Mathf.Clamp(Mathf.CeilToInt(max.y), 0, H);
            int seen = 0;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    Color32 p = _a[y * W + x], q = _b[y * W + x];
                    if (Mathf.Abs(p.r - q.r) + Mathf.Abs(p.g - q.g) + Mathf.Abs(p.b - q.b) > 12) seen++;
                }
            return seen / area;
        }
    }
}
