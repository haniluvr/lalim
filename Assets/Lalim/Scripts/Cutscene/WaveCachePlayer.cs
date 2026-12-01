using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lalim.Cutscene
{
    /// <summary>
    /// Plays the provided "water wave" animation (a Maya point cache, which Unity can't read) from a
    /// compact frames file: Models/Cutscene/WaterWave/WaterWave_frames.bytes.
    /// File layout: int32 grid, int32 frames, int32 stride, int32 source fps, then
    /// frames × grid² × float3 vertex positions in meters (Unity axes). Every 6th source frame was
    /// kept (source 30 fps → 5 baked fps); playback blends neighbouring frames.
    ///
    /// The mesh is built when the object is enabled (also in the editor, so shots can be framed) and
    /// animated only in play mode, on game time: it keeps moving while the cutscene holds on a line
    /// and freezes with Pause / Settings (time scale 0). Wave height and size come from the transform.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class WaveCachePlayer : MonoBehaviour
    {
        [SerializeField] private TextAsset _frames;
        [Tooltip("Baked frames per second (source 30 fps sampled every 6th frame = 5).")]
        [SerializeField, Min(0.1f)] private float _framesPerSecond = 5f;
        [SerializeField, Min(0f)] private float _speed = 1f;
        [Tooltip("The source doesn't loop, so play forward then back.")]
        [SerializeField] private bool _pingPong = true;
        [SerializeField] private float _timeOffset;
        [SerializeField, Min(0.1f)] private float _uvTiles = 8f;

        private class FrameData
        {
            public int Grid;
            public Vector3[][] Frames;
            public int[] Triangles;
            public Vector2[] Uv;
            public Bounds Bounds;
        }

        // Calm and storm seas share the same frames in memory.
        private static readonly Dictionary<TextAsset, FrameData> Cache = new Dictionary<TextAsset, FrameData>();

        private FrameData _data;
        private Mesh _mesh;
        private Vector3[] _verts;

        /// <summary>The seas playing now (BoatBob rides the one that's on).</summary>
        public static readonly List<WaveCachePlayer> Active = new List<WaveCachePlayer>();

        /// <summary>
        /// The sea's height (world y) under a point, from the wave as it is this frame; false off its edge.
        /// The grid is regular in x/z, so the point is solved into grid space and the heights are blended.
        /// </summary>
        public bool TrySampleHeight(Vector3 world, out float height)
        {
            height = transform.position.y;
            if (_data == null || _data.Grid < 2) return false;
            Vector3[] v = _verts != null && Application.isPlaying ? _verts : _data.Frames[0];
            int g = _data.Grid;
            Vector3 local = transform.InverseTransformPoint(world);
            Vector3 o = _data.Frames[0][0], dc = _data.Frames[0][1] - o, dr = _data.Frames[0][g] - o;
            float det = dc.x * dr.z - dc.z * dr.x;
            if (Mathf.Abs(det) < 1e-8f) return false;
            float px = local.x - o.x, pz = local.z - o.z;
            float c = (px * dr.z - pz * dr.x) / det, r = (dc.x * pz - dc.z * px) / det;
            if (c < 0f || r < 0f || c > g - 1 || r > g - 1) return false;
            int c0 = Mathf.Min((int)c, g - 2), r0 = Mathf.Min((int)r, g - 2);
            float fc = c - c0, fr = r - r0;
            float y0 = Mathf.Lerp(v[r0 * g + c0].y, v[r0 * g + c0 + 1].y, fc);
            float y1 = Mathf.Lerp(v[(r0 + 1) * g + c0].y, v[(r0 + 1) * g + c0 + 1].y, fc);
            height = transform.TransformPoint(new Vector3(local.x, Mathf.Lerp(y0, y1, fr), local.z)).y;
            return true;
        }

        private void OnEnable()
        {
            _data = Load(_frames, _uvTiles);
            if (_data == null) return;
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "WaterWave (runtime)", indexFormat = IndexFormat.UInt16, hideFlags = HideFlags.DontSave };
                _mesh.MarkDynamic();
                _mesh.vertices = _data.Frames[0];
                _mesh.uv = _data.Uv;
                _mesh.triangles = _data.Triangles;
                _mesh.RecalculateNormals();
                _mesh.bounds = _data.Bounds;
            }
            _verts = new Vector3[_data.Frames[0].Length];
            System.Array.Copy(_data.Frames[0], _verts, _verts.Length);
            GetComponent<MeshFilter>().sharedMesh = _mesh;
            if (!Active.Contains(this)) Active.Add(this);
        }

        private void OnDisable() => Active.Remove(this);

        private void OnDestroy()
        {
            if (_mesh == null) return;
            if (Application.isPlaying) Destroy(_mesh); else DestroyImmediate(_mesh);
        }

        private void Update()
        {
            if (!Application.isPlaying || _data == null || _mesh == null) return;
            int last = _data.Frames.Length - 1;
            if (last < 1) return;

            float f = (Time.time + _timeOffset) * _framesPerSecond * _speed;
            f = _pingPong ? Mathf.PingPong(f, last) : Mathf.Repeat(f, last);
            int a = Mathf.Min(Mathf.FloorToInt(f), last);
            int b = Mathf.Min(a + 1, last);
            float t = f - a;

            Vector3[] fa = _data.Frames[a], fb = _data.Frames[b];
            for (int i = 0; i < _verts.Length; i++) _verts[i] = Vector3.LerpUnclamped(fa[i], fb[i], t);
            _mesh.SetVertices(_verts);
            _mesh.RecalculateNormals();
        }

        private static FrameData Load(TextAsset asset, float uvTiles)
        {
            if (asset == null) return null;
            if (Cache.TryGetValue(asset, out FrameData cached)) return cached;

            var data = new FrameData();
            using (var br = new BinaryReader(new MemoryStream(asset.bytes)))
            {
                data.Grid = br.ReadInt32();
                int count = br.ReadInt32();
                br.ReadInt32();   // stride
                br.ReadInt32();   // source fps
                int n = data.Grid * data.Grid;
                data.Frames = new Vector3[count][];
                Bounds bounds = new Bounds();
                for (int f = 0; f < count; f++)
                {
                    var pts = new Vector3[n];
                    for (int i = 0; i < n; i++)
                    {
                        pts[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                        if (f == 0 && i == 0) bounds = new Bounds(pts[i], Vector3.zero); else bounds.Encapsulate(pts[i]);
                    }
                    data.Frames[f] = pts;
                }
                data.Bounds = bounds;
            }

            int grid = data.Grid, cells = grid - 1;
            var tris = new int[cells * cells * 6];
            int k = 0;
            for (int r = 0; r < cells; r++)
            {
                for (int c = 0; c < cells; c++)
                {
                    int v = r * grid + c;
                    tris[k++] = v; tris[k++] = v + grid; tris[k++] = v + 1;
                    tris[k++] = v + 1; tris[k++] = v + grid; tris[k++] = v + grid + 1;
                }
            }
            // Make sure the surface faces up (the source's handedness was flipped on extraction).
            Vector3[] f0 = data.Frames[0];
            if (Vector3.Cross(f0[tris[1]] - f0[tris[0]], f0[tris[2]] - f0[tris[0]]).y < 0f)
                for (int i = 0; i < tris.Length; i += 3) { int tmp = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = tmp; }
            data.Triangles = tris;

            data.Uv = new Vector2[grid * grid];
            for (int r = 0; r < grid; r++)
                for (int c = 0; c < grid; c++)
                    data.Uv[r * grid + c] = new Vector2(c / (float)cells, r / (float)cells) * uvTiles;

            Cache[asset] = data;
            return data;
        }

#if UNITY_EDITOR
        public void EditorSetup(TextAsset frames, float speed, float timeOffset)
        {
            _frames = frames;
            _speed = speed;
            _timeOffset = timeOffset;
        }
#endif
    }
}
