using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Lalim.Abilities;
using Lalim.Challenges.Gathering;
using Lalim.Core;
using Lalim.Inventory;
using Lalim.Mechanics;
using Lalim.Mechanics.Quest;
using Lalim.UI;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// One of Mindanao's dark maze tunnels (Level 3) and the syokoys that guard it. The guards only
    /// swim while the diver is near the maze; inside it the predator alert (red edges, arrows,
    /// "Hide here" marks on the crevices) is on. A syokoy that catches the diver sends them back to
    /// the last checkpoint they reached in the maze, and every guard returns to its stretch.
    /// Halfway through, a clean spring (no toxic drain, and cover) lets the diver rest.
    /// Inside it is pitch black (sun and ambient out, the water black and thick), so the Pearl of Luminescence
    /// is the light: everything beyond its glow is gone. No callout lines (removed on request, 2026-11-26).
    /// The maze is not a quest step: it is the way from one zone to the next.
    /// </summary>
    public class SyokoyMaze : MonoBehaviour
    {
        [SerializeField] private string _mazeName = "Tunnels A";
        [Tooltip("The maze's floor plan (world X/Z, any Y); the guards wake when the diver is within the margin of it.")]
        [SerializeField] private Rect _area = new Rect(890f, 130f, 410f, 550f);
        [SerializeField, Min(0f)] private float _wakeMargin = 40f;
        [SerializeField] private List<Syokoy> _guards = new List<Syokoy>();
        [Tooltip("The maze's own checkpoints (the entrance one first): a catch before any of them is reached goes to the entrance.")]
        [SerializeField] private List<Checkpoint> _checkpoints = new List<Checkpoint>();

        [Header("Darkness")]
        [Tooltip("How dark it gets inside (1 = sun and ambient light fully out).")]
        [SerializeField, Range(0f, 1f)] private float _darkness = 1f;
        [Tooltip("The water's fog density inside: thick, so nothing past the pearl's glow shows.")]
        [SerializeField, Min(0f)] private float _fogDensity = 0.14f;
        [Tooltip("Exposure drop inside (EV) at full dark, on top of the level's grade, so nothing lifts the black.")]
        [SerializeField] private float _exposureDrop = -1.2f;
        [Tooltip("How far outside the floor plan the dark starts to come on (metres).")]
        [SerializeField, Min(0f)] private float _darkFade = 12f;
        [SerializeField, Min(0.1f)] private float _darkPerSecond = 0.7f;

        private bool _awake;
        private bool _inside;
        private bool _spokeOnEntry;
        private bool _spokeOnSpotted;

        private void Awake() => SetGuards(false);

        private void OnEnable()
        {
            Syokoy.Spotted += OnSpotted;
            Syokoy.Caught += OnCaught;
            EventBus.Subscribe<PlayerRespawnedEvent>(OnRespawned);
            CleanWaterSpring.PlayerEntered += OnSpring;
        }

        private void OnDisable()
        {
            Syokoy.Spotted -= OnSpotted;
            Syokoy.Caught -= OnCaught;
            EventBus.Unsubscribe<PlayerRespawnedEvent>(OnRespawned);
            CleanWaterSpring.PlayerEntered -= OnSpring;
            if (_awake) PredatorAlertUI.Remove();
            if (_darkApplied) RestoreLight();
            _dark = 0f;
        }

        private bool Within(Vector3 p, float margin) =>
            p.x >= _area.xMin - margin && p.x <= _area.xMax + margin && p.z >= _area.yMin - margin && p.z <= _area.yMax + margin;

        private void Update()
        {
            PlayerController player = PlayerController.Instance;
            if (player == null) return;
            Vector3 p = player.transform.position;

            bool near = Within(p, _wakeMargin);
            if (near != _awake)
            {
                _awake = near;
                SetGuards(near);
                // The "Hidden" tag follows the maze rule (no lit Pearl; the bubble hides too), not Level 2's.
                if (near) PredatorAlertUI.Ensure(null, null, () => Syokoy.DiverHidden); else PredatorAlertUI.Remove();
            }

            bool inside = Within(p, 0f);
            if (inside && !_inside && !_spokeOnEntry) { _spokeOnEntry = true; OnFirstEntry(); }
            _inside = inside;
        }

        // ───────────────────────── Pitch black inside ─────────────────────────

        private float _dark;          // 0 outside … 1 fully dark
        private bool _darkApplied;
        private Color _baseFog, _lastFog;
        private float _baseDensity, _lastDensity;
        private UnityEngine.Rendering.SphericalHarmonicsL2 _baseProbe, _lastProbe;
        private Light _sun;
        private float _baseSun, _lastSun;
        private float _appliedK = -1f;
        private UnityEngine.Rendering.Volume _darkVolume;
        private UnityEngine.Rendering.VolumeProfile _darkProfile;

        /// <summary>How far inside the maze's floor plan the point is: 1 inside, fading to 0 at <see cref="_darkFade"/> outside.</summary>
        private float DarkTarget(Vector3 p)
        {
            float dx = Mathf.Max(_area.xMin - p.x, 0f, p.x - _area.xMax);
            float dz = Mathf.Max(_area.yMin - p.z, 0f, p.z - _area.yMax);
            float outBy = Mathf.Sqrt(dx * dx + dz * dz);
            return _darkFade <= 0f ? (outBy <= 0f ? 1f : 0f) : 1f - Mathf.Clamp01(outBy / _darkFade);
        }

        // On top of whatever set the fog and light this frame (the zone looks, the depth fog), like CaveDarkness;
        // everything goes back once she is out.
        private void LateUpdate()
        {
            PlayerController player = PlayerController.Instance;
            float target = player != null ? DarkTarget(player.transform.position) * _darkness : 0f;
            _dark = Mathf.MoveTowards(_dark, target, Time.deltaTime * _darkPerSecond);
            if (_dark <= 0f) { if (_darkApplied) RestoreLight(); return; }

            if (_sun == null) _sun = RenderSettings.sun;
            if (!_darkApplied || RenderSettings.fogColor != _lastFog) _baseFog = RenderSettings.fogColor;
            if (!_darkApplied || !Mathf.Approximately(RenderSettings.fogDensity, _lastDensity)) _baseDensity = RenderSettings.fogDensity;
            if (!_darkApplied || RenderSettings.ambientProbe != _lastProbe) _baseProbe = RenderSettings.ambientProbe;
            if (_sun != null && (!_darkApplied || !Mathf.Approximately(_sun.intensity, _lastSun))) _baseSun = _sun.intensity;

            float k = Mathf.SmoothStep(0f, 1f, _dark);
            // Only written when the dark level has moved: rewriting the scene's lighting every frame while it
            // stood still was the likeliest cause of the editor freezing inside the maze (2026-11-26). The
            // reflection strength is left alone for the same reason (changing it can make the editor redo its
            // environment lighting); the exposure drop and the black water already hide the rock.
            if (_darkApplied && Mathf.Abs(k - _appliedK) < 0.002f && RenderSettings.fogColor == _lastFog) return;
            _appliedK = k;
            _lastFog = Color.Lerp(_baseFog, Color.black, k);
            _lastDensity = Mathf.Lerp(_baseDensity, Mathf.Max(_baseDensity, _fogDensity), k);
            _lastProbe = _baseProbe * (1f - k);
            RenderSettings.fogColor = _lastFog;
            RenderSettings.fogDensity = _lastDensity;
            RenderSettings.ambientProbe = _lastProbe;
            if (_sun != null) { _lastSun = _baseSun * (1f - k); _sun.intensity = _lastSun; }
            DarkVolume().weight = k;
            _darkApplied = true;
        }

        private UnityEngine.Rendering.Volume DarkVolume()
        {
            if (_darkVolume != null) return _darkVolume;
            var go = new GameObject("MazeDarkVolume (runtime)");
            go.transform.SetParent(transform, false);
            _darkVolume = go.AddComponent<UnityEngine.Rendering.Volume>();
            _darkVolume.isGlobal = true;
            _darkVolume.priority = 70f;   // over the level's grade and the polluted look
            _darkProfile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
            var adj = _darkProfile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true);
            adj.postExposure.Override(_exposureDrop);
            _darkVolume.profile = _darkProfile;
            _darkVolume.weight = 0f;
            return _darkVolume;
        }

        private void OnDestroy()
        {
            if (_darkProfile != null) Destroy(_darkProfile);
        }

        private void RestoreLight()
        {
            RenderSettings.fogColor = _baseFog;
            RenderSettings.fogDensity = _baseDensity;
            RenderSettings.ambientProbe = _baseProbe;
            if (_sun != null) _sun.intensity = _baseSun;
            if (_darkVolume != null) _darkVolume.weight = 0f;
            _darkApplied = false;
            _appliedK = -1f;
        }

        private void SetGuards(bool on)
        {
            foreach (Syokoy g in _guards) if (g != null && g.gameObject.activeSelf != on) g.gameObject.SetActive(on);
        }

        private void OnFirstEntry()
        {
            const string pearl = GameConstants.Relics.PEARL_OF_LUMINESCENCE;
            InventoryManager inv = InventoryManager.Instance;
            if (inv != null && !inv.HasItem(pearl))
            {
                // Bakunawa gives it in Level 2; a test run that skipped it still needs one here.
                Debug.LogWarning("[SyokoyMaze] The save has no Pearl of Luminescence (Level 2 reward); granting it for this run.");
                inv.AddItem(pearl);
            }
            // No callouts (removed on request): Bulalakaw's closing and her own line before it cover the pearl.
        }

        private bool _spokeAtSpring;

        private void OnSpring(CleanWaterSpring spring)
        {
            if (_spokeAtSpring || !spring.transform.IsChildOf(transform)) return;
            _spokeAtSpring = true;
        }

        private void OnSpotted(Syokoy s)
        {
            if (!_guards.Contains(s)) return;
            if (_spokeOnSpotted) return;
            _spokeOnSpotted = true;
        }

        /// <summary>A bite (2026-11-27): felt and seen, but she stays where she is and must get away. Only running
        /// out of HP sends her back (the usual death and respawn), and then the syokoys go back to roaming.</summary>
        private void OnCaught(Syokoy s)
        {
            if (!_guards.Contains(s)) return;
            PredatorAlertUI.Flash(s.LastBiteHarmed ? 1f : 0.4f);
            CameraController.Instance?.Shake(s.LastBiteHarmed ? 0.4f : 0.15f, 0.45f);
        }

        private void OnRespawned(PlayerRespawnedEvent e)
        {
            if (e.IsResume) return;
            foreach (Syokoy g in _guards) if (g != null && g.isActiveAndEnabled) g.ResetToRoute();
        }

#if UNITY_EDITOR
        public IReadOnlyList<Checkpoint> EditorCheckpoints => _checkpoints;
        public void EditorSetGuards(List<Syokoy> guards) => _guards = guards;

        public void EditorSetup(string mazeName, Rect area, List<Syokoy> guards, List<Checkpoint> checkpoints)
        {
            _mazeName = mazeName;
            _area = area;
            _guards = guards;
            _checkpoints = checkpoints;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.9f, 0.3f, 0.3f, 0.6f);
            Vector3 c = new Vector3(_area.center.x, -40f, _area.center.y);
            Gizmos.DrawWireCube(c, new Vector3(_area.width, 60f, _area.height));
        }
#endif
    }
}
