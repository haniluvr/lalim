using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lalim.Core
{
    /// <summary>
    /// Stops far-away scenery from costing anything. The levels hold 40–55k static props (seaweed,
    /// coral, rocks); every frame Unity culls each one against the camera, even when the fog has
    /// long since swallowed it. This sorts the scenery into a grid of cells and, through a
    /// <see cref="CullingGroup"/>, switches whole cells off by distance:
    ///  - small props (plants, pebbles, coral) beyond <see cref="SmallDistance"/>,
    ///  - decorative point lights (lanterns, glow stones) a little further out,
    ///  - everything else beyond the camera's far clip (already invisible, now also free).
    /// Only scenery is touched: objects with a game script on themselves or their parent, and anything
    /// under an Animator or Rigidbody, keep their own rendering (they may move or swap). Renderers are
    /// hidden with <c>forceRenderingOff</c>, which no game code uses,
    /// so scripts that switch renderers on and off (transitions, minigames) are never overridden.
    /// Added automatically to each gameplay scene.
    /// </summary>
    public class DistanceCuller : MonoBehaviour
    {
        private const float CellSize = 24f;
        private const float SmallPropSize = 4f;      // bounds diagonal (m) below which a prop is "small"
        private const float LightExtra = 30f;        // lights stay on this much further than small props
        private const float FarMargin = 20f;

        private static readonly string[] SkipScenes = { "Boot", "Splash", "Menu", "Loading", "NameInput", "Cutscene" };

        private class Cell
        {
            public Bounds bounds;
            public readonly List<Renderer> small = new List<Renderer>();
            public readonly List<Renderer> large = new List<Renderer>();
            public readonly List<Light> lights = new List<Light>();
            public int band = -1;
        }

        private readonly List<Cell> _cells = new List<Cell>();
        private CullingGroup _group;
        private BoundingSphere[] _spheres;
        private Camera _camera;
        private float _farClip = -1f;
        private float _small;
        private float _recheck;

        /// <summary>How far small props stay drawn, by quality tier (the fog hides them well before).</summary>
        public static float SmallDistance
        {
            get
            {
                int q = QualitySettings.GetQualityLevel();
                string n = q >= 0 && q < QualitySettings.names.Length ? QualitySettings.names[q] : "";
                float d;
                switch (n)
                {
                    case "Very Low": d = 45f; break;
                    case "Low": d = 55f; break;
                    case "Medium": d = 70f; break;
                    case "High": d = 100f; break;
                    default: d = 140f; break;
                }
                // Ultimate Picture Quality: draw small props half as far again.
                return SettingsManager.Active.ultimateQuality ? d * 1.5f : d;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (string s in SkipScenes) if (scene.name.Contains(s)) return;
            var go = new GameObject("DistanceCuller (runtime)");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<DistanceCuller>().Collect(scene);
        }

        private void Collect(Scene scene)
        {
            var cellIndex = new Dictionary<Vector3Int, Cell>();
            var mbs = new List<MonoBehaviour>();
            // depth since the nearest game script: 0 = on this object, 1 = on its parent, 2+ = further up or none
            var stack = new Stack<(Transform t, int sinceScript)>();
            foreach (GameObject root in scene.GetRootGameObjects()) stack.Push((root.transform, 2));
            while (stack.Count > 0)
            {
                (Transform t, int since) = stack.Pop();
                // Animated or physics hierarchies move: leave the whole subtree alone.
                if (t.TryGetComponent(out Animator _) || t.TryGetComponent(out Rigidbody _)) continue;
                if (HasGameScript(t, mbs)) since = 0;
                foreach (Transform c in t) stack.Push((c, Mathf.Min(since + 1, 2)));
                // Pickups, items and props a script moves or swaps keep the script on themselves or their parent.
                if (since < 2) continue;

                if (t.TryGetComponent(out MeshRenderer r))
                {
                    Bounds b = r.bounds;
                    Cell cell = CellAt(cellIndex, b.center);
                    if (b.size.magnitude < SmallPropSize) cell.small.Add(r); else cell.large.Add(r);
                    Grow(cell, b);
                }
                if (t.TryGetComponent(out Light l) && l.type != LightType.Directional && l.enabled)
                {
                    Cell cell = CellAt(cellIndex, t.position);
                    cell.lights.Add(l);
                    Grow(cell, new Bounds(t.position, Vector3.one * Mathf.Min(l.range, 10f)));
                }
            }
            _cells.AddRange(cellIndex.Values);
            _spheres = new BoundingSphere[_cells.Count];
            for (int i = 0; i < _cells.Count; i++)
                _spheres[i] = new BoundingSphere(_cells[i].bounds.center, _cells[i].bounds.extents.magnitude);
        }

        private static Cell CellAt(Dictionary<Vector3Int, Cell> index, Vector3 p)
        {
            var k = new Vector3Int(Mathf.FloorToInt(p.x / CellSize), Mathf.FloorToInt(p.y / CellSize), Mathf.FloorToInt(p.z / CellSize));
            if (!index.TryGetValue(k, out Cell cell)) { cell = new Cell(); index[k] = cell; }
            return cell;
        }

        private static void Grow(Cell cell, Bounds b)
        {
            if (cell.bounds.size == Vector3.zero && cell.bounds.center == Vector3.zero) cell.bounds = b;
            else cell.bounds.Encapsulate(b);
        }

        /// <summary>True when one of the game's own scripts sits on this object.</summary>
        private static bool HasGameScript(Transform t, List<MonoBehaviour> mbs)
        {
            t.GetComponents(mbs);
            foreach (MonoBehaviour mb in mbs)
            {
                if (mb == null) continue;
                string ns = mb.GetType().Namespace;
                if (ns != null && ns.StartsWith("Lalim")) return true;
            }
            return false;
        }

        private void Update()
        {
            if (_cells.Count == 0) return;
            _recheck -= Time.unscaledDeltaTime;
            if (_group == null || _recheck <= 0f)
            {
                _recheck = 1f;
                Camera cam = Camera.main;
                if (cam == null) return;
                if (_group == null)
                {
                    _group = new CullingGroup();
                    _group.SetBoundingSpheres(_spheres);
                    _group.SetBoundingSphereCount(_spheres.Length);
                    _group.onStateChanged = OnStateChanged;
                }
                float small = SmallDistance;
                if (cam != _camera || !Mathf.Approximately(cam.farClipPlane, _farClip) || !Mathf.Approximately(small, _small))
                {
                    _camera = cam;
                    _farClip = cam.farClipPlane;
                    _small = small;
                    _group.targetCamera = cam;
                    _group.SetDistanceReferencePoint(cam.transform);
                    _group.SetBoundingDistances(new[] { small, small + LightExtra, Mathf.Max(_farClip + FarMargin, small + LightExtra + 1f) });
                    for (int i = 0; i < _cells.Count; i++) Apply(i, _group.GetDistance(i));
                }
            }
        }

        private void OnStateChanged(CullingGroupEvent e)
        {
            if (e.currentDistance != e.previousDistance) Apply(e.index, e.currentDistance);
        }

        // Bands: 0 = near, 1 = small props hidden, 2 = lights off too, 3 = beyond the far clip.
        private void Apply(int index, int band)
        {
            Cell cell = _cells[index];
            if (cell.band == band) return;
            cell.band = band;
            bool smallOn = band <= 0, lightsOn = band <= 1, largeOn = band <= 2;
            foreach (Renderer r in cell.small) if (r != null) r.forceRenderingOff = !smallOn;
            foreach (Renderer r in cell.large) if (r != null) r.forceRenderingOff = !largeOn;
            foreach (Light l in cell.lights) if (l != null) l.enabled = lightsOn;
        }

        /// <summary>Switching the component off shows everything again (handy for comparing in the profiler).</summary>
        private void OnDisable()
        {
            foreach (Cell c in _cells)
            {
                c.band = -1;
                foreach (Renderer r in c.small) if (r != null) r.forceRenderingOff = false;
                foreach (Renderer r in c.large) if (r != null) r.forceRenderingOff = false;
                foreach (Light l in c.lights) if (l != null) l.enabled = true;
            }
            _camera = null;
        }

        private void OnDestroy()
        {
            if (_group != null) { _group.Dispose(); _group = null; }
        }

        /// <summary>Counts for debugging: cells, and props/lights currently switched off.</summary>
        public string Stats()
        {
            int smallOff = 0, largeOff = 0, lightsOff = 0, small = 0, large = 0, lights = 0;
            foreach (Cell c in _cells)
            {
                small += c.small.Count; large += c.large.Count; lights += c.lights.Count;
                foreach (Renderer r in c.small) if (r != null && r.forceRenderingOff) smallOff++;
                foreach (Renderer r in c.large) if (r != null && r.forceRenderingOff) largeOff++;
                foreach (Light l in c.lights) if (l != null && !l.enabled) lightsOff++;
            }
            return $"cells={_cells.Count} small {smallOff}/{small} off, large {largeOff}/{large} off, lights {lightsOff}/{lights} off";
        }
    }
}
