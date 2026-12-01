using System;
using System.Collections.Generic;
using UnityEngine;
using Lalim.Challenges.Gathering;
using Lalim.Mechanics;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// A syokoy guarding a Mindanao maze tunnel (Level 3). Bulalakaw's warning, made rules: they
    /// "hunt what moves too quickly and shines too brightly".
    ///  - Patrol: swims back and forth along its stretch of tunnel.
    ///  - Sees the diver only along a clear line through the water, in a cone ahead of it. A lit
    ///    Pearl of Luminescence doubles that reach and shows from any side up close; swimming fast
    ///    (or dashing) is heard all round at short range. Cover (a crevice, or riding the dugong)
    ///    hides the diver completely.
    ///  - Alert: on first noticing the diver it stops and turns to look for a moment (the diver's
    ///    chance to duck out of sight); still seeing them after that, it gives chase.
    ///  - Chase: a little faster than the diver's swim. It follows the diver's own trail, so it
    ///    turns the maze's corners instead of hugging the wall. Loses them after a few seconds out
    ///    of sight, or tires; then it searches where it lost them and swims back to its stretch.
    ///  - Catch: within reach it grabs, and the maze sends the diver back to its last checkpoint.
    /// How it patrols depends on its role (the maze rebuild, 2026-11-21):
    ///  - Pacer: back and forth along a long stretch of tunnel (the long straights, with thickets
    ///    along the walls to slip between as it passes).
    ///  - Sentry: holds at a junction and turns to look down each branch in turn; it sees far but
    ///    narrowly, so the diver passes while it looks the other way.
    ///  - Wanderer: roams the tunnels like a Pac-Man ghost, picking any way but back at every junction
    ///    (it only turns round at a dead end), so it can turn up anywhere. Every so often (at random) it
    ///    swims to one of the maze's chambers and lingers there looking round, which leaves the tunnels
    ///    open for a while: the diver's chance to slip past (user, 2026-11-26). Both mazes use only these.
    /// </summary>
    public class Syokoy : MonoBehaviour, IHunter
    {
        public enum Mode { Patrol, Alert, Chase, Search, Return }
        public enum Role { Pacer, Sentry, Wanderer }

        [Header("Route")]
        [SerializeField] private Role _role = Role.Pacer;
        [Tooltip("Pacer: its stretch of tunnel, swum end to end and back. Sentry: its post (the first point).")]
        [SerializeField] private List<Vector3> _route = new List<Vector3>();
        [SerializeField, Min(0.5f)] private float _patrolSpeed = 2.6f;

        [Header("Sentry")]
        [Tooltip("Points down each branch of its junction, looked at in turn.")]
        [SerializeField] private List<Vector3> _lookAt = new List<Vector3>();
        [SerializeField, Min(0.2f)] private float _lookHoldSeconds = 2.4f;
        [SerializeField, Min(10f)] private float _turnDegreesPerSecond = 70f;

        [Header("Wanderer")]
        [Tooltip("The tunnel junctions and bends it may roam (world points).")]
        [SerializeField] private List<Vector3> _roamNodes = new List<Vector3>();
        [Tooltip("Tunnels between the roam nodes, as index pairs.")]
        [SerializeField] private List<int> _roamLinks = new List<int>();
        [SerializeField, Min(0f)] private float _deadEndPause = 1.6f;
        [Tooltip("Roam nodes it visits now and then (the maze's chambers).")]
        [SerializeField] private List<int> _dens = new List<int>();
        [Tooltip("Seconds of roaming between visits (random in this range).")]
        [SerializeField] private Vector2 _denEvery = new Vector2(10f, 24f);
        [Tooltip("Seconds it lingers at a chamber (random in this range).")]
        [SerializeField] private Vector2 _denStay = new Vector2(4f, 9f);

        [Header("Senses")]
        [SerializeField, Min(2f)] private float _sightRange = 15f;
        [SerializeField, Range(10f, 180f)] private float _sightHalfAngle = 65f;
        [Tooltip("Multiplier on sight while the diver's Pearl is lit.")]
        [SerializeField, Min(1f)] private float _pearlSightScale = 1.8f;
        [Tooltip("A lit Pearl is noticed from any side within this range.")]
        [SerializeField, Min(0f)] private float _pearlGlowRange = 9f;
        [Tooltip("Swimming faster than this fraction of top speed, or dashing, is heard within the hearing range.")]
        [SerializeField, Range(0.3f, 1.2f)] private float _loudSpeed = 0.85f;
        [SerializeField, Min(0f)] private float _hearingRange = 11f;

        [Header("Hunting")]
        [Tooltip("How long it stops and stares before giving chase.")]
        [SerializeField, Min(0f)] private float _startleSeconds = 0.8f;
        [SerializeField, Min(0.5f)] private float _chaseSpeed = 5.2f;
        [SerializeField, Min(1f)] private float _maxChaseSeconds = 11f;
        [SerializeField, Min(0.5f)] private float _loseAfterSeconds = 3f;
        [SerializeField, Min(5f)] private float _giveUpRange = 34f;
        [SerializeField, Min(0.5f)] private float _grabRange = 1.9f;
        [Tooltip("HP a bite takes (contact damage: the Bubble Barrier blocks one). It doesn't send her back.")]
        [SerializeField, Min(0f)] private float _biteDamage = 15f;
        [Tooltip("Seconds before it can bite again.")]
        [SerializeField, Min(0.2f)] private float _biteCooldown = 1.6f;
        [Tooltip("Seconds it holds still after a bite: her head start.")]
        [SerializeField, Min(0f)] private float _holdAfterBite = 0.7f;
        [SerializeField, Min(0.5f)] private float _searchSeconds = 4f;
        [SerializeField, Min(0f)] private float _rechaseDelay = 3f;
        [SerializeField, Min(0.2f)] private float _bodyRadius = 0.8f;

        [Header("Look")]
        [SerializeField] private Animator _animator;

        /// <summary>A syokoy saw the diver and started a chase.</summary>
        /// <summary>
        /// The diver is hidden from the syokoys: in weed or a crevice, on the dugong's back, or inside the Bubble
        /// Barrier (it camouflages her and the dugong with her), and only with the Pearl out: a lit Pearl gives her
        /// away wherever she hides (user, 2026-11-26).
        /// </summary>
        public static bool DiverHidden => (HidingZone.PlayerHidden || BubbleUp) && !PearlLight.IsLit;

        private static bool BubbleUp
        {
            get
            {
                Lalim.Abilities.PlayerHealth h = Lalim.Abilities.PlayerHealth.Instance;
                return h != null && h.Barrier != null && h.Barrier.IsActive;
            }
        }

        public static event Action<Syokoy> Spotted;
        /// <summary>A syokoy caught the diver (the maze sends them back).</summary>
        public static event Action<Syokoy> Caught;
        /// <summary>A chase ended without a catch.</summary>
        public static event Action<Syokoy> LostTrack;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Spotted = null; Caught = null; LostTrack = null; _claimedDens.Clear(); }

        private static readonly int ChasingId = Animator.StringToHash("Chasing");

        public Mode CurrentMode { get; private set; } = Mode.Patrol;

        private Vector3 _velocity;
        private int _target;
        private int _step = 1;
        private float _modeStarted;
        private float _lastSawAt;
        private float _noChaseUntil;
        private float _grabbedAt = -10f;
        private float _biteReadyAt, _holdUntil;
        private Vector3 _lastSeen;
        private readonly List<Vector3> _scent = new List<Vector3>();   // the diver's trail while chasing
        private readonly List<Vector3> _home = new List<Vector3>();    // its own way back to the route
        private int _look;                  // sentry: the branch it's looking down
        private float _lookUntil;
        private List<int>[] _roamAdj;       // wanderer: neighbours of each roam node
        private int _roamFrom = -1, _roamTo = -1;
        private float _pauseUntil;
        // A trip to a chamber: the nodes there, where it is on them, and whether it has arrived.
        private int _den = -1, _lastDen = -1;
        private List<int> _denPath;
        private int _denPathAt;
        private bool _lingering;
        private float _nextDenAt, _denGiveUpAt;
        // Chambers another syokoy is on its way to or waiting in (two never pile into one).
        private static readonly List<Vector3> _claimedDens = new List<Vector3>();
        private Vector3 _claim;
        private bool _claimed;

        public IReadOnlyList<Vector3> Route => _route;
        public Role GuardRole => _role;
        public IReadOnlyList<Vector3> RoamNodes => _roamNodes;
        public IReadOnlyList<Vector3> LookAt => _lookAt;

        // ───────────────────────── IHunter ─────────────────────────

        public Vector3 Position => transform.position;
        public bool IsHunting => CurrentMode == Mode.Chase;
        public bool IsAttacking => Time.time - _grabbedAt < 0.6f;
        public float Threat
        {
            get
            {
                PlayerController p = PlayerController.Instance;
                if (p == null) return 0f;
                return Mathf.InverseLerp(_giveUpRange, _grabRange, Vector3.Distance(transform.position, p.transform.position));
            }
        }

        private void OnEnable() { Hunters.Register(this); SetMode(Mode.Patrol); StartPatrol(); }
        private void OnDisable() { Hunters.Unregister(this); if (_animator != null) _animator.SetBool(ChasingId, false); if (_den >= 0) EndDenTrip(); }

        /// <summary>DDA / maze settings.</summary>
        public void Configure(float chaseSpeed, float sightRange)
        {
            _chaseSpeed = chaseSpeed;
            _sightRange = sightRange;
        }

        /// <summary>Back to its route at once (the diver was sent to a checkpoint).</summary>
        public void ResetToRoute()
        {
            if (_role == Role.Wanderer && _roamNodes.Count > 0) transform.position = _roamNodes[NearestRoamNode()];
            else if (_role == Role.Sentry && _route.Count > 0) transform.position = _route[0];
            else if (_route.Count > 0) transform.position = _route[NearestRoutePoint()];
            _velocity = Vector3.zero;
            _noChaseUntil = Time.time + _rechaseDelay;
            SetMode(Mode.Patrol);
            StartPatrol();
        }

        // ───────────────────────── Senses ─────────────────────────

        private bool Notices(PlayerController player, out float dist)
        {
            Vector3 eye = transform.position + Vector3.up * 0.6f;
            Vector3 diver = player.transform.position + Vector3.up * 0.5f;
            Vector3 to = diver - eye;
            dist = to.magnitude;
            if (DiverHidden || Time.time < _noChaseUntil) return false;

            bool lit = PearlLight.IsLit;
            // Never past the range it gives up at: a sighting it would drop at once is no sighting.
            float sight = Mathf.Min(_sightRange * (lit ? _pearlSightScale : 1f), _giveUpRange - 1f);
            bool inCone = dist <= sight && Vector3.Angle(Forward, to) <= _sightHalfAngle;
            bool glow = lit && dist <= _pearlGlowRange;
            bool loud = dist <= _hearingRange && (player.IsDashing || player.Velocity.magnitude > _loudSpeed * 5f);
            if (!inCone && !glow && !loud) return false;
            return loud || ClearLine(eye, diver);
        }

        private static bool ClearLine(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            foreach (RaycastHit h in Physics.RaycastAll(from, d.normalized, d.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.GetComponentInParent<PlayerController>() != null) continue;
                if (h.collider.GetComponentInParent<Syokoy>() != null) continue;
                return false;   // rock in the way
            }
            return true;
        }

        private Vector3 Forward => _velocity.sqrMagnitude > 0.04f ? _velocity.normalized : transform.forward;

        // ───────────────────────── Brain ─────────────────────────

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            PlayerController player = PlayerController.Instance;
            Vector3 pos = transform.position;
            float dist = float.MaxValue;
            bool sees = player != null && Notices(player, out dist);
            if (sees) _lastSawAt = Time.time;

            Vector3 goal = pos;
            float speed = _patrolSpeed;
            switch (CurrentMode)
            {
                case Mode.Patrol:
                    if (sees) { SetMode(Mode.Alert); _lastSeen = player.transform.position; goto case Mode.Alert; }
                    goal = PatrolGoal(pos);
                    break;

                case Mode.Alert:
                    // Out of sight again before it made up its mind: back to the patrol.
                    if (!sees && Time.time - _lastSawAt > 0.4f) { SetMode(Mode.Patrol); goal = PatrolGoal(pos); break; }
                    if (player != null && Time.time - _modeStarted >= _startleSeconds) { StartChase(player); goto case Mode.Chase; }
                    if (sees) _lastSeen = player.transform.position;
                    goal = pos + (_lastSeen - pos).normalized * 0.3f;   // stops and turns to look
                    speed = 0.8f;
                    break;

                case Mode.Chase:
                {
                    Vector3 diver = player != null ? player.transform.position : pos;
                    bool tired = Time.time - _modeStarted > _maxChaseSeconds;
                    bool lost = Time.time - _lastSawAt > _loseAfterSeconds || DiverHidden || dist > _giveUpRange;
                    if (tired || lost)
                    {
                        _noChaseUntil = Time.time + _rechaseDelay;
                        SetMode(Mode.Search);
                        LostTrack?.Invoke(this);
                        // It has just given up: this frame's sighting no longer counts. Without this, Search saw
                        // "sees" still true and jumped back to Chase, which gave up again, round and round inside
                        // one frame: the editor froze in Maze A whenever the lit Pearl let a sentry see her past
                        // its give-up range (2026-11-26).
                        sees = false;
                        goto case Mode.Search;
                    }
                    // Lay scent while it can see them; follow the scent round the corners.
                    if (sees) { _lastSeen = diver; Lay(_scent, diver, 2f); }
                    goal = FollowTrail(_scent, pos, sees ? diver : _lastSeen);
                    speed = _chaseSpeed;
                    Lay(_home, pos, 3f);
                    if (Time.time < _holdUntil) { goal = pos; speed = 0.5f; }   // just bit: a moment to get away
                    else if (player != null && Time.time >= _biteReadyAt && Vector3.Distance(pos, diver) <= _grabRange) Bite(player);
                    break;
                }

                case Mode.Search:
                    if (sees) { StartChase(player); goto case Mode.Chase; }
                    if (Time.time - _modeStarted > _searchSeconds) { SetMode(Mode.Return); goto case Mode.Return; }
                    float a = (Time.time - _modeStarted) * 1.5f;
                    goal = _lastSeen + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 3f;
                    speed = _patrolSpeed;
                    break;

                case Mode.Return:
                    if (sees) { StartChase(player); goto case Mode.Chase; }
                    // Back the way it came; once that's spent, the nearest point of its route.
                    while (_home.Count > 0 && Vector3.Distance(pos, _home[_home.Count - 1]) < 2f) _home.RemoveAt(_home.Count - 1);
                    if (_home.Count > 0) goal = _home[_home.Count - 1];
                    else { SetMode(Mode.Patrol); StartPatrol(); goal = PatrolGoal(pos); }
                    speed = _patrolSpeed * 1.2f;
                    break;
            }

            Move(goal, speed, dt);
            if (_role == Role.Sentry && CurrentMode == Mode.Patrol) TurnAtPost(dt);
            else if (_lingering && CurrentMode == Mode.Patrol) transform.Rotate(0f, 40f * dt, 0f, Space.World);   // looks round the chamber
        }

        private void StartChase(PlayerController player)
        {
            if (_den >= 0) EndDenTrip();
            SetMode(Mode.Chase);
            _scent.Clear();
            _home.Clear();
            _home.Add(transform.position);
            _lastSeen = player.transform.position;
            Spotted?.Invoke(this);
        }

        private void SetMode(Mode mode)
        {
            CurrentMode = mode;
            _modeStarted = Time.time;
            if (_animator != null) _animator.SetBool(ChasingId, mode == Mode.Chase);
        }

        /// <summary>
        /// A catch is a bite (user, 2026-11-27): it costs HP (the Bubble Barrier takes one), shoves her away and
        /// it holds still for a moment, then it keeps hunting her: she has to get away fast (break its line of
        /// sight, hide with the Pearl out, or outswim it). No more sending her back to a checkpoint; only running
        /// out of HP does that, through the usual death and respawn.
        /// </summary>
        private void Bite(PlayerController player)
        {
            _grabbedAt = Time.time;
            _velocity = Vector3.zero;
            _biteReadyAt = Time.time + _biteCooldown;
            _holdUntil = Time.time + _holdAfterBite;
            Lalim.Abilities.PlayerHealth health = Lalim.Abilities.PlayerHealth.Instance;
            bool harmed = false;
            if (health != null && !health.IsInvulnerable)
            {
                float before = health.Current;
                health.TakeDamage(_biteDamage, Lalim.Core.DamageKind.Contact);
                harmed = health.Current < before;
            }
            Vector3 away = player.transform.position - transform.position;
            away.y *= 0.3f;
            if (away.sqrMagnitude < 0.01f) away = transform.forward;
            player.Knockback(away, harmed ? 3.5f : 2f, 0.3f);
            LastBiteHarmed = harmed;
            Caught?.Invoke(this);
        }

        /// <summary>The last bite took HP (false: the bubble took it).</summary>
        public bool LastBiteHarmed { get; private set; }

        private static void Lay(List<Vector3> trail, Vector3 p, float spacing)
        {
            if (trail.Count == 0 || Vector3.Distance(trail[trail.Count - 1], p) >= spacing) trail.Add(p);
            if (trail.Count > 120) trail.RemoveAt(0);
        }

        /// <summary>The furthest point of the trail it can swim straight to (so corners are taken, not cut through rock).</summary>
        private Vector3 FollowTrail(List<Vector3> trail, Vector3 pos, Vector3 fallback)
        {
            if (ClearLine(pos, fallback)) return fallback;
            for (int i = trail.Count - 1; i >= 0; i--)
                if (ClearLine(pos, trail[i])) { if (i > 0) trail.RemoveRange(0, i); return trail[0]; }
            return trail.Count > 0 ? trail[0] : fallback;
        }

        // ───────────────────────── Route ─────────────────────────

        private void StartPatrol()
        {
            switch (_role)
            {
                case Role.Sentry:
                    _look = 0;
                    _lookUntil = Time.time + _lookHoldSeconds;
                    break;
                case Role.Wanderer:
                    BuildRoamGraph();
                    EndDenTrip();
                    _roamFrom = -1;
                    _roamTo = _roamNodes.Count > 0 ? NearestRoamNode() : -1;
                    break;
                default:
                    _target = NearestRoutePoint();
                    break;
            }
        }

        private Vector3 PatrolGoal(Vector3 pos)
        {
            switch (_role)
            {
                case Role.Sentry: return _route.Count > 0 ? _route[0] : pos;
                case Role.Wanderer: return RoamGoal(pos);
                default: return RouteGoal(pos);
            }
        }

        /// <summary>At its post, the sentry turns to look down each branch in turn.</summary>
        private void TurnAtPost(float dt)
        {
            if (_lookAt.Count == 0 || _route.Count == 0 || Vector3.Distance(transform.position, _route[0]) > 2.5f) return;
            if (Time.time >= _lookUntil)
            {
                _look = (_look + 1) % _lookAt.Count;
                _lookUntil = Time.time + _lookHoldSeconds + TurnSeconds();
            }
            Vector3 dir = _lookAt[_look] - transform.position;
            dir.y *= 0.4f;
            if (dir.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), _turnDegreesPerSecond * dt);
        }

        private float TurnSeconds()
        {
            Vector3 dir = _lookAt[_look] - transform.position;
            dir.y = 0f;
            return dir.sqrMagnitude < 0.01f ? 0f : Vector3.Angle(transform.forward, dir) / _turnDegreesPerSecond;
        }

        private void BuildRoamGraph()
        {
            if (_roamAdj != null && _roamAdj.Length == _roamNodes.Count) return;
            _roamAdj = new List<int>[_roamNodes.Count];
            for (int i = 0; i < _roamAdj.Length; i++) _roamAdj[i] = new List<int>();
            for (int e = 0; e + 1 < _roamLinks.Count; e += 2)
            {
                int a = _roamLinks[e], b = _roamLinks[e + 1];
                if (a < 0 || b < 0 || a >= _roamAdj.Length || b >= _roamAdj.Length) continue;
                _roamAdj[a].Add(b);
                _roamAdj[b].Add(a);
            }
        }

        /// <summary>From node to node like a Pac-Man ghost: at a junction any way but back, at a dead end it looks
        /// around and turns; now and then a trip to a chamber, where it lingers.</summary>
        private Vector3 RoamGoal(Vector3 pos)
        {
            if (_roamTo < 0) return pos;
            if (Time.time < _pauseUntil) return pos;
            if (_den < 0 && _dens.Count > 0 && Time.time >= _nextDenAt) StartDenTrip();
            if (_den >= 0 && Time.time > _denGiveUpAt) EndDenTrip();   // stuck on the way: back to roaming
            if (Vector3.Distance(pos, _roamNodes[_roamTo]) < 2.5f)
            {
                if (_den >= 0)
                {
                    if (_roamTo == _den)
                    {
                        if (!_lingering)
                        {
                            _lingering = true;
                            _pauseUntil = Time.time + UnityEngine.Random.Range(_denStay.x, _denStay.y);
                            return pos;
                        }
                        EndDenTrip();   // done waiting: roam on from here
                    }
                    else if (_denPath != null && _denPathAt < _denPath.Count)
                    {
                        _roamFrom = _roamTo;
                        _roamTo = _denPath[_denPathAt++];
                        return _roamNodes[_roamTo];
                    }
                    else EndDenTrip();
                }
                List<int> next = _roamAdj[_roamTo];
                int pick = -1;
                if (next.Count == 1 && next[0] == _roamFrom)
                {
                    pick = _roamFrom;                                   // a dead end: look around, then back
                    _pauseUntil = Time.time + _deadEndPause;
                }
                else if (next.Count > 0)
                {
                    int tries = 0;
                    do { pick = next[UnityEngine.Random.Range(0, next.Count)]; } while (pick == _roamFrom && next.Count > 1 && ++tries < 8);
                }
                if (pick >= 0) { _roamFrom = _roamTo; _roamTo = pick; }
            }
            return _roamNodes[_roamTo];
        }

        private void StartDenTrip()
        {
            _nextDenAt = Time.time + 3f;   // nothing free or no way there: try again shortly
            var free = new List<int>();
            foreach (int d in _dens)
            {
                if (d < 0 || d >= _roamNodes.Count || d == _lastDen || d == _roamTo) continue;
                bool taken = false;
                foreach (Vector3 c in _claimedDens) if ((c - _roamNodes[d]).sqrMagnitude < 9f) { taken = true; break; }
                if (!taken) free.Add(d);
            }
            if (free.Count == 0) return;
            int den = free[UnityEngine.Random.Range(0, free.Count)];
            List<int> path = RoamPath(_roamTo, den);
            if (path == null) return;
            _den = den;
            _denPath = path;
            _denPathAt = 1;   // path[0] is the node it's heading for now
            _lingering = false;
            _denGiveUpAt = Time.time + 20f + path.Count * 6f / Mathf.Max(0.5f, _patrolSpeed);
            _claim = _roamNodes[den];
            _claimedDens.Add(_claim);
            _claimed = true;
        }

        private void EndDenTrip()
        {
            if (_claimed) { _claimedDens.Remove(_claim); _claimed = false; }
            if (_den >= 0) _lastDen = _den;
            _den = -1;
            _denPath = null;
            _lingering = false;
            _nextDenAt = Time.time + UnityEngine.Random.Range(_denEvery.x, _denEvery.y);
        }

        /// <summary>Roam nodes from a to b, fewest links first (breadth first; the tunnels are evenly sampled).</summary>
        private List<int> RoamPath(int a, int b)
        {
            if (a < 0 || b < 0 || _roamAdj == null) return null;
            var prev = new int[_roamNodes.Count];
            for (int i = 0; i < prev.Length; i++) prev[i] = -2;
            var queue = new Queue<int>();
            queue.Enqueue(a);
            prev[a] = -1;
            while (queue.Count > 0)
            {
                int u = queue.Dequeue();
                if (u == b) break;
                foreach (int v in _roamAdj[u]) if (prev[v] == -2) { prev[v] = u; queue.Enqueue(v); }
            }
            if (prev[b] == -2) return null;
            var path = new List<int>();
            for (int c = b; c >= 0; c = prev[c]) path.Add(c);
            path.Reverse();
            return path;
        }

        private void OnDestroy() { if (_claimed) _claimedDens.Remove(_claim); }

        private int NearestRoamNode()
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < _roamNodes.Count; i++)
            {
                float d = (_roamNodes[i] - transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        private Vector3 RouteGoal(Vector3 pos)
        {
            if (_route.Count == 0) return pos;
            if (_route.Count == 1) return _route[0];
            if (Vector3.Distance(pos, _route[_target]) < 2f)
            {
                if (_target + _step < 0 || _target + _step >= _route.Count) _step = -_step;   // turn at the ends
                _target += _step;
            }
            return _route[_target];
        }

        private int NearestRoutePoint()
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < _route.Count; i++)
            {
                float d = (_route[i] - transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        // ───────────────────────── Movement ─────────────────────────

        private void Move(Vector3 goal, float speed, float dt)
        {
            Vector3 pos = transform.position;
            Vector3 desired = Vector3.ClampMagnitude(goal - pos, 1f) * speed;
            desired += Avoid(pos) * speed;
            _velocity = Vector3.MoveTowards(_velocity, desired, dt * Mathf.Max(3f, speed * 1.4f));
            Vector3 next = pos + _velocity * dt;

            // Between the floor and the ceiling.
            if (Physics.Raycast(next + Vector3.up * 0.5f, Vector3.down, out RaycastHit floor, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                next.y = Mathf.Max(next.y, floor.point.y + 1.1f);
            if (Physics.Raycast(next, Vector3.up, out RaycastHit ceil, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                next.y = Mathf.Min(next.y, ceil.point.y - 1.3f);
            transform.position = next;

            if (_velocity.sqrMagnitude > 0.05f)
            {
                Vector3 look = _velocity; look.y *= 0.4f;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look.normalized, Vector3.up), dt * 4f);
            }
        }

        private Vector3 Avoid(Vector3 pos)
        {
            if (_velocity.sqrMagnitude < 0.01f) return Vector3.zero;
            Vector3 dir = _velocity.normalized;
            float look = 2.5f + _velocity.magnitude * 0.5f;
            if (Physics.SphereCast(pos, _bodyRadius, dir, out RaycastHit hit, look, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<PlayerController>() == null)
            {
                Vector3 away = Vector3.ProjectOnPlane(hit.normal, dir).normalized;
                return away * (1f - hit.distance / look) * 1.5f;
            }
            return Vector3.zero;
        }

#if UNITY_EDITOR
        public void EditorSetup(List<Vector3> route, Animator animator)
        {
            _route = route;
            _animator = animator;
        }

        /// <summary>The maze rebuild: a role, its route / post and branches / roam graph, and its senses and speeds.</summary>
        public void EditorSetup(Role role, List<Vector3> route, List<Vector3> lookAt, List<Vector3> roamNodes, List<int> roamLinks,
            Animator animator, float patrolSpeed, float chaseSpeed, float sightRange, float sightHalfAngle, List<int> dens = null)
        {
            _dens = dens ?? new List<int>();
            _role = role;
            _route = route ?? new List<Vector3>();
            _lookAt = lookAt ?? new List<Vector3>();
            _roamNodes = roamNodes ?? new List<Vector3>();
            _roamLinks = roamLinks ?? new List<int>();
            _animator = animator;
            _patrolSpeed = patrolSpeed;
            _chaseSpeed = chaseSpeed;
            _sightRange = sightRange;
            _sightHalfAngle = sightHalfAngle;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.35f, 0.3f);
            for (int i = 0; i < _route.Count - 1; i++) Gizmos.DrawLine(_route[i], _route[i + 1]);
            for (int e = 0; e + 1 < _roamLinks.Count; e += 2)
                if (_roamLinks[e] < _roamNodes.Count && _roamLinks[e + 1] < _roamNodes.Count)
                    Gizmos.DrawLine(_roamNodes[_roamLinks[e]], _roamNodes[_roamLinks[e + 1]]);
            if (_route.Count > 0) foreach (Vector3 l in _lookAt) Gizmos.DrawLine(_route[0], l);
            Gizmos.color = new Color(1f, 0.5f, 0.2f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, _sightRange);
        }
#endif
    }
}
