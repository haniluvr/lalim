#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Lalim.Abilities;
using Lalim.Mechanics;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// Dev play-test helper (not in release builds): swims the diver along a maze's main route
    /// with real collisions, at swim speed (time can be sped up), and logs what happens: where it
    /// sticks, which checkpoints it passes, which syokoys spot or catch it. With guards off it
    /// checks the maze can be swum end to end; with guards on it shows where a careless swim gets
    /// caught. Started from the editor (MCP or a debug call): MazeRouteRunner.Run(...).
    /// </summary>
    public class MazeRouteRunner : MonoBehaviour
    {
        private readonly List<Vector3> _route = new List<Vector3>();
        private SyokoyMaze _maze;
        private bool _guards;
        private float _speed = 5f;
        private int _next;
        private float _checkAt;
        private float _bestToTarget = float.MaxValue;
        private int _bestFor = -1;
        private float _reacquireAt = -1f;
        private float _started;
        private int _stuck, _spotted, _caught, _lost;
        private float _restedAt = -1f, _restFrom;
        private bool _restDone;
        private string _lastCheckpoint;
        private readonly StringBuilder _log = new StringBuilder();
        private readonly List<Collider> _opened = new List<Collider>();

        public bool Done { get; private set; }
        public string Summary { get; private set; }
        public float Progress => _route.Count > 0 ? (float)_next / _route.Count : 0f;
        public static MazeRouteRunner Current { get; private set; }

        public static MazeRouteRunner Run(SyokoyMaze maze, bool guards, float timeScale)
        {
            if (Current != null) Destroy(Current.gameObject);
            var go = new GameObject("[MazeRouteRunner]");
            var r = go.AddComponent<MazeRouteRunner>();
            Current = r;
            r.Begin(maze, guards, timeScale);
            return r;
        }

        private void Begin(SyokoyMaze maze, bool guards, float timeScale)
        {
            _maze = maze;
            _guards = guards;
            Transform route = maze.transform.Find("MainRoute (editor reference)");
            foreach (Transform t in route) _route.Add(t.position);

            // The zone gates may still be shut in this save: open them for the run (play mode only).
            foreach (Collider c in FindObjectsByType<Collider>(FindObjectsInactive.Exclude))
                if (c.enabled && !c.isTrigger && c.name.Contains("Barrier")) { c.enabled = false; _opened.Add(c); }

            if (!guards)
            {
                maze.enabled = false;
                foreach (Syokoy s in maze.GetComponentsInChildren<Syokoy>(true)) s.gameObject.SetActive(false);
            }
            Syokoy.Spotted += OnSpotted;
            Syokoy.Caught += OnCaught;
            Syokoy.LostTrack += OnLost;

            PlayerController pc = PlayerController.Instance;
            pc.SetPosition(_route[0]);
            _next = 1;
            _started = Time.time;
            Time.timeScale = timeScale;
            Log($"start: guards {(guards ? "on" : "off")}, {_route.Count} route points, x{timeScale} time");
        }

        private void OnDestroy()
        {
            Syokoy.Spotted -= OnSpotted;
            Syokoy.Caught -= OnCaught;
            Syokoy.LostTrack -= OnLost;
            if (PlayerController.Instance != null) PlayerController.Instance.ClearFlow(this);
            foreach (Collider c in _opened) if (c != null) c.enabled = true;
            Time.timeScale = 1f;
            if (Current == this) Current = null;
        }

        private void Log(string line)
        {
            string s = $"[{Time.time - _started,6:F1}s] {line}";
            _log.AppendLine(s);
            Debug.Log("[MazeRun] " + s);
        }

        private void OnSpotted(Syokoy s) { _spotted++; Log($"spotted by {s.name} at {Pos():F0}"); }
        private void OnLost(Syokoy s) { _lost++; Log($"{s.name} lost track"); }

        private void OnCaught(Syokoy s)
        {
            _caught++;
            Log($"CAUGHT by {s.name} at {Pos():F0}");
            _reacquireAt = Time.time + 2.5f;   // after the fade and the move to the checkpoint
            if (_caught >= 12) Finish("gave up after 12 catches");
        }

        private Vector3 Pos() => PlayerController.Instance != null ? PlayerController.Instance.transform.position : Vector3.zero;

        private void Update()
        {
            if (Done) return;
            PlayerController pc = PlayerController.Instance;
            if (pc == null) return;
            Vector3 p = pc.transform.position;

            CheckpointManager cm = CheckpointManager.Instance;
            string cp = cm != null && cm.CurrentCheckpoint != null ? cm.CurrentCheckpoint.CheckpointId : null;
            if (cp != _lastCheckpoint) { _lastCheckpoint = cp; Log($"checkpoint {cp}"); }

            if (_reacquireAt > 0f)
            {
                pc.ClearFlow(this);
                if (Time.time < _reacquireAt) return;
                _reacquireAt = -1f;
                _next = Nearest(p) + 1;
                _bestFor = -1;
                Log($"back on the route at point {_next} of {_route.Count}");
            }

            // Like a player: rest in the clean spring until health is back up.
            if (CleanWaterSpring.PlayerInside && PlayerHealth.Instance != null && PlayerHealth.Instance.Current < 85f && _restedAt < 0f)
            {
                _restedAt = Time.time;
                _restFrom = PlayerHealth.Instance.Current;
                Log($"resting at the clean spring, HP {_restFrom:F0}");
            }
            if (_restedAt >= 0f && !_restDone)
            {
                pc.ClearFlow(this);
                _bestFor = -1;
                if (PlayerHealth.Instance.Current >= 85f || Time.time - _restedAt > 150f)
                {
                    _restDone = true;
                    Log($"rested {Time.time - _restedAt:F0} s: HP {_restFrom:F0} → {PlayerHealth.Instance.Current:F0}");
                }
                return;
            }

            while (_next < _route.Count && Flat(_route[_next] - p) < 3f) _next++;
            if (_next >= _route.Count) { Finish("reached the end of the route"); return; }

            Vector3 to = _route[_next] - p;
            pc.SetFlow(this, to.normalized * _speed);

            // Stuck = not getting any closer to the next point for 3 s (wedged or jittering against rock).
            float toTarget = to.magnitude;
            if (_bestFor != _next || toTarget < _bestToTarget - 0.8f) { _bestFor = _next; _bestToTarget = toTarget; _checkAt = Time.time + 3f; }
            if (Time.time >= _checkAt)
            {
                _stuck++;
                Log($"STUCK at {p:F0} heading for point {_next} {_route[_next]:F0}; nudged on");
                pc.SetPosition(_route[_next]);
                _next++;
                _bestFor = -1;
            }
        }

        private static float Flat(Vector3 v) { v.y *= 0.3f; return v.magnitude; }

        private int Nearest(Vector3 p)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < _route.Count; i++) { float d = (_route[i] - p).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            return best;
        }

        private void Finish(string why)
        {
            Done = true;
            Log($"END: {why}");
            Summary = $"{why}; {Time.time - _started:F0} s game time; stuck {_stuck}, spotted {_spotted}, caught {_caught}, lost track {_lost}\n" + _log;
            if (PlayerController.Instance != null) PlayerController.Instance.ClearFlow(this);
            Time.timeScale = 1f;
        }
    }
}
#endif
