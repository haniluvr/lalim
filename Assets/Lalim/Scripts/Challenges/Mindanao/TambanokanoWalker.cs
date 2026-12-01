using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// Tambanokano walking (Level 3, Zone 2; Sunken Gongs, 2026-11-27). The crab only has an idle clip, so the walk
    /// is scripted on his rig: his six legs step in two tripods (front and back on one side with the middle on the
    /// other), swinging and lifting on top of the idle, and his body bobs with each step. He walks a loop round the
    /// Oracle on the basin floor, and when he hears a gong ring (<see cref="Hear"/>) he turns and walks over to look,
    /// then goes back to his loop. Every foot that comes down fires <see cref="Footfall"/> (the step shakes the
    /// floor and hurts the diver if she is under it). <see cref="GoHome"/> walks him back to where he rests.
    /// The walk itself uses no physics: he follows the floor with a ray and stops short of rock (his body's colliders,
    /// TamCollider, ride on his bones and ride along). <see cref="Summon"/> calls him to a gong from anywhere.
    /// </summary>
    public class TambanokanoWalker : MonoBehaviour
    {
        public enum Mode { Home, Loop, ToSound, Looking, GoingHome, Held }

        [Header("Route")]
        [Tooltip("The loop round the Oracle, on the floor (world points, walked in order and back to the first).")]
        [SerializeField] private List<Vector3> _loop = new List<Vector3>();
        [SerializeField, Min(0.2f)] private float _speed = 1.9f;
        [SerializeField, Min(5f)] private float _turnDegreesPerSecond = 22f;
        [Tooltip("He never walks closer than this to the Oracle's centre (the ring of columns).")]
        [SerializeField] private Vector3 _keepOutCentre = new Vector3(1700f, -80f, 400.5f);
        [SerializeField, Min(0f)] private float _keepOutRadius = 45f;
        [Tooltip("Things he walks through rather than stopping at: the Oracle's strewn broken pillars (names starting so).")]
        [SerializeField] private List<string> _walkThrough = new List<string> { "Z2_Oracle" };

        [Header("Hearing")]
        [SerializeField, Min(0f)] private float _hearRange = 60f;
        [Tooltip("How far from a sound he stops to look, in body widths (his legs reach about half a width).")]
        [SerializeField, Min(0.5f)] private float _stopShortWidths = 1.4f;
        [SerializeField, Min(0f)] private float _lookSeconds = 4f;

        [Header("Gait (2026-11-28: paced to his speed so the feet don't slide)")]
        [Tooltip("Metres he covers per full step cycle, in body widths.")]
        [SerializeField, Min(0.05f)] private float _strideWidths = 0.32f;
        [Tooltip("Step cycles per second while he turns on the spot.")]
        [SerializeField, Min(0.05f)] private float _turnCadence = 0.22f;
        [SerializeField, Range(0f, 45f)] private float _swingDegrees = 22f;
        [SerializeField, Range(0f, 45f)] private float _liftDegrees = 26f;
        [Tooltip("Body bob per step, as a share of his height.")]
        [SerializeField, Range(0f, 0.2f)] private float _bobShare = 0.045f;
        [SerializeField, Range(0f, 10f)] private float _rollDegrees = 2.5f;
        [Tooltip("Step cycles per second while something else holds him (The Eclipse: climbing, turning to a side).")]
        [SerializeField, Min(0.05f)] private float _heldCadence = 0.45f;

        /// <summary>A foot came down (world position of its tip).</summary>
        public event Action<Vector3> Footfall;

        public Mode Current { get; private set; } = Mode.Home;
        public float HearRange { get => _hearRange; set => _hearRange = value; }
        public float Speed { get => _speed; set => _speed = Mathf.Max(0.2f, value); }
        public IReadOnlyList<Vector3> Loop => _loop;
        public int LoopTarget => _target;

        private Vector3 _homePos;
        private Quaternion _homeRot;
        private bool _homeKnown;
        private int _target;
        private Vector3 _soundAt;
        private float _lookUntil;
        private float _lookFor;          // seconds he looks once he gets there
        private bool _homeAfterLook;     // back to his rest afterwards (not his loop)
        private float _walkUntil;        // he gives up walking and just looks from here after this (0 = no limit)
        private float _blocked;          // seconds rock has stopped him on the way
        private float _phase;
        private float _moving;          // 0..1, eases the gait in and out
        private float _lastCosA = 1f, _lastCosB = 1f;
        private Transform _root;        // the rig's Root bone (bobs)
        private Vector3 _rootLocal;
        private Quaternion _rootRot;
        private float _width = 12f, _height = 6f;   // his body in metres (from the mesh, with his scale)
        private bool _translating;
        private float _heldStep;

        // The idle clip doesn't key the leg bones, so what the gait adds would pile up frame after frame: each
        // frame the bone goes back to what it was before the gait touched it, unless the Animator wrote it anew.
        private class Leg { public Transform hip, tip; public bool groupA; public Quaternion before, after; }
        private readonly List<Leg> _legs = new List<Leg>();

        private float BodyRadius => _width * 0.45f;
        private float StopShort => _width * _stopShortWidths;
        public float Width => _width;

        private void Awake()
        {
            RememberHome();
            FindRig();
            MeasureBody();
        }

        private void MeasureBody()
        {
            var smr = GetComponentInChildren<SkinnedMeshRenderer>();
            if (smr == null || smr.sharedMesh == null) return;
            Vector3 size = smr.localBounds.size;
            Vector3 s = smr.transform.lossyScale;
            _width = Mathf.Max(size.x * s.x, size.z * s.z);
            _height = Mathf.Max(1f, size.y * s.y);
        }

        private void RememberHome()
        {
            if (_homeKnown) return;
            _homeKnown = true;
            _homePos = transform.position;
            _homeRot = transform.rotation;
        }

        private void FindRig()
        {
            _legs.Clear();
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Root" && _root == null) { _root = t; _rootLocal = t.localPosition; _rootRot = t.localRotation; }
                // LegFront1_L … LegBack1_R: tripod A = front and back on the left with the middle on the right.
                if (!t.name.StartsWith("Leg") || !t.name.Contains("1_")) continue;
                if (t.name.Contains("IK") || t.name.Contains("Pole")) continue;
                bool left = t.name.EndsWith("_L");
                bool mid = t.name.Contains("Mid");
                Transform tip = t;
                while (tip.childCount > 0) tip = tip.GetChild(0);
                _legs.Add(new Leg { hip = t, tip = tip, groupA = left != mid, before = t.localRotation, after = t.localRotation });
            }
        }

        // ───────────────────────── Orders ─────────────────────────

        /// <summary>Starts (or resumes) the loop from the nearest point ahead.</summary>
        public void StartLoop()
        {
            if (_loop.Count == 0) return;
            _target = NearestLoopPoint(transform.position);
            Current = Mode.Loop;
        }

        /// <summary>A gong rang at <paramref name="at"/>: if he can hear it, he turns and walks over to look. True if he heard.</summary>
        public bool Hear(Vector3 at)
        {
            if (Current == Mode.Home || Current == Mode.GoingHome) return false;
            if (Flat(at - transform.position).magnitude > _hearRange) return false;
            GoTo(at, _lookSeconds, false, 0f);
            return true;
        }

        /// <summary>
        /// A gong he can't help answering, wherever he is (2026-12-01): one rung on the Oracle's chains (the lure in
        /// Sunken Gongs), or the gong the aftershock rings as the diver first looks into the bowl. He walks over and
        /// looks for <paramref name="lookSeconds"/>, then goes back to his loop, or to his rest if
        /// <paramref name="thenHome"/>. <paramref name="walkSeconds"/> &gt; 0: he only walks that long, then looks from
        /// where he is. Not while something else holds him.
        /// </summary>
        public void Summon(Vector3 at, float lookSeconds, bool thenHome = false, float walkSeconds = 0f)
        {
            if (Current == Mode.Held) return;
            GoTo(at, lookSeconds, thenHome, walkSeconds);
        }

        private void GoTo(Vector3 at, float lookSeconds, bool thenHome, float walkSeconds)
        {
            _soundAt = at;
            _lookFor = Mathf.Max(0f, lookSeconds);
            _homeAfterLook = thenHome;
            _walkUntil = walkSeconds > 0f ? Time.time + walkSeconds : 0f;
            _blocked = 0f;
            Current = Mode.ToSound;
        }

        /// <summary>
        /// Where he walks to for a sound: the sound itself, or, for one inside the ring of columns he keeps out of
        /// (a gong on the Oracle's chains), the edge of that ring nearest to it. (He stops at the edge wherever he
        /// meets it, though: see <see cref="InsideRing"/>.)
        /// </summary>
        private Vector3 Approach(Vector3 sound)
        {
            Vector3 fromCentre = Flat(sound - _keepOutCentre);
            if (fromCentre.magnitude >= _keepOutRadius + 1f) return sound;
            if (fromCentre.sqrMagnitude < 0.01f) fromCentre = Flat(transform.position - _keepOutCentre);
            Vector3 edge = new Vector3(_keepOutCentre.x, sound.y, _keepOutCentre.z) + fromCentre.normalized * (_keepOutRadius + 1f);
            return edge;
        }

        /// <summary>The sound is inside the ring of columns and he has reached the ring's edge: he looks across from here.</summary>
        private bool AtRingFor(Vector3 sound) =>
            InsideRing(sound) && Flat(transform.position - _keepOutCentre).magnitude < _keepOutRadius + 3f;

        private bool InsideRing(Vector3 p) => Flat(p - _keepOutCentre).magnitude < _keepOutRadius + 1f;

        private void StartLooking()
        {
            Current = Mode.Looking;
            _lookUntil = Time.time + _lookFor;
        }

        public void GoHome() => Current = Mode.GoingHome;

        /// <summary>
        /// Something else moves him (The Eclipse sets his pose every frame: climbing the moonlight, turning to a side,
        /// sweeping his claws). He only steps his legs, as hard as <see cref="HeldStepping"/> (0 still … 1 stepping).
        /// <see cref="PlaceHome"/> lets him go again.
        /// </summary>
        public void Hold() { Current = Mode.Held; _heldStep = 0f; }

        public float HeldStepping { get => _heldStep; set => _heldStep = Mathf.Clamp01(value); }

        /// <summary>Back at his rest at once (a restored save, or after The Eclipse).</summary>
        public void PlaceHome()
        {
            RememberHome();
            transform.SetPositionAndRotation(_homePos, _homeRot);
            Current = Mode.Home;
            _moving = 0f;
        }

        // ───────────────────────── Walking ─────────────────────────

        private void Update()
        {
            float dt = Time.deltaTime;
            Vector3 goal;
            bool walk = true;
            switch (Current)
            {
                case Mode.Loop:
                    if (_loop.Count == 0) { walk = false; goal = transform.position; break; }
                    goal = _loop[_target];
                    if (Flat(goal - transform.position).magnitude < 6f) { _target = (_target + 1) % _loop.Count; goal = _loop[_target]; }
                    break;
                case Mode.ToSound:
                    goal = Approach(_soundAt);
                    // There: close enough to the sound, at the ring's edge for one inside it, or out of time.
                    if (Flat(_soundAt - transform.position).magnitude < StopShort || Flat(goal - transform.position).magnitude < 4f
                        || AtRingFor(_soundAt) || (_walkUntil > 0f && Time.time >= _walkUntil))
                    { StartLooking(); walk = false; Face(_soundAt - transform.position, dt); }
                    break;
                case Mode.Looking:
                    goal = _soundAt;
                    walk = false;
                    Face(goal - transform.position, dt);
                    if (Time.time >= _lookUntil) { if (_homeAfterLook) GoHome(); else StartLoop(); }
                    break;
                case Mode.Held:
                    goal = transform.position;
                    _translating = false;
                    _moving = Mathf.MoveTowards(_moving, _heldStep, dt * 1.5f);
                    return;
                case Mode.GoingHome:
                    goal = _homePos;
                    if (Flat(goal - transform.position).magnitude < 2f) { Current = Mode.Home; walk = false; }
                    break;
                default:
                    goal = _homePos;
                    walk = false;
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, _homeRot, _turnDegreesPerSecond * dt);
                    break;
            }

            float want = 0f;
            _translating = false;
            if (walk)
            {
                bool going = Step(goal, dt);
                want = going ? 1f : 0f;
                // Rock between him and a sound (the bowl's wall under a gong up on the cave floor): he looks from here.
                if (Current == Mode.ToSound) { _blocked = going ? 0f : _blocked + dt; if (_blocked > 1f) StartLooking(); }
            }
            _moving = Mathf.MoveTowards(_moving, want, dt * 0.8f);
        }

        /// <summary>One frame of walking toward <paramref name="goal"/>; false when rock (or the Oracle) stops him.</summary>
        private bool Step(Vector3 goal, float dt)
        {
            Vector3 to = Flat(goal - transform.position);
            if (to.sqrMagnitude < 0.01f) return false;
            Face(to, dt);
            // Turn first, then go: he only walks once he is roughly facing the way.
            float off = Vector3.Angle(Flat(transform.forward), to);
            if (off > 50f) return true;   // turning on the spot still moves the legs
            _translating = true;
            Vector3 dir = Flat(transform.forward).normalized;
            Vector3 next = transform.position + dir * (_speed * _moving * dt + 0.0001f);

            // Keep out of the ring of columns.
            Vector3 fromCentre = Flat(next - _keepOutCentre);
            if (fromCentre.magnitude < _keepOutRadius)
                next = new Vector3(_keepOutCentre.x, next.y, _keepOutCentre.z) + fromCentre.normalized * _keepOutRadius;

            // Stop short of rock in front of him (the sphere rides above his feet, so the floor's slope doesn't stop him).
            Vector3 chest = transform.position + Vector3.up * Mathf.Max(5f, _height * 0.85f);
            foreach (RaycastHit hit in Physics.SphereCastAll(chest, Mathf.Clamp(_height * 0.35f, 2.5f, 6f), dir, BodyRadius + 1f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance <= 0f || hit.collider.transform.IsChildOf(transform) || hit.collider.attachedRigidbody != null) continue;
                if (Ignored(hit.collider)) continue;
                if (hit.collider.GetComponentInParent<Lalim.Mechanics.PlayerController>() != null) continue;
                if (hit.collider.GetComponentInParent<Lalim.Abilities.DugongCompanion>() != null) continue;
                return false;
            }

            next.y = FloorAt(next, transform.position.y);
            transform.position = next;
            return true;
        }

        private void Face(Vector3 to, float dt)
        {
            to = Flat(to);
            if (to.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to.normalized, Vector3.up), _turnDegreesPerSecond * dt);
        }

        private float FloorAt(Vector3 p, float fallback)
        {
            float best = float.NegativeInfinity;
            foreach (RaycastHit h in Physics.RaycastAll(new Vector3(p.x, fallback + 25f, p.z), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(transform) || h.collider.attachedRigidbody != null) continue;
                if (h.collider.GetComponentInParent<Lalim.Mechanics.PlayerController>() != null) continue;
                if (h.point.y > fallback + 6f) continue;   // something above him (an arch), not floor
                if (h.point.y > best) best = h.point.y;
            }
            if (float.IsNegativeInfinity(best)) return fallback;
            return Mathf.MoveTowards(fallback, best, 6f * Time.deltaTime + 0.02f);
        }

        // ───────────────────────── The gait (on top of the idle) ─────────────────────────

        private void LateUpdate()
        {
            if (_legs.Count == 0) return;
            // Paced to the ground he covers, so the feet plant instead of sliding; turning on the spot still steps.
            float stride = Mathf.Max(0.5f, _width * _strideWidths);
            float cadence = Current == Mode.Held ? _heldCadence : _translating ? _speed / stride : _turnCadence;
            _phase += Time.deltaTime * cadence * Mathf.PI * 2f * _moving;
            Vector3 up = transform.up;
            foreach (Leg leg in _legs)
            {
                if (leg.hip == null) continue;
                // Back to the pose before last frame's step, unless the Animator wrote this bone since.
                if (Quaternion.Angle(leg.hip.localRotation, leg.after) < 0.01f) leg.hip.localRotation = leg.before;
                leg.before = leg.hip.localRotation;
                float ph = _phase + (leg.groupA ? 0f : Mathf.PI);
                float swing = Mathf.Sin(ph) * _swingDegrees * _moving;
                float lift = Mathf.Max(0f, Mathf.Cos(ph)) * _liftDegrees * _moving;
                Vector3 legDir = leg.tip != null ? Vector3.ProjectOnPlane(leg.tip.position - leg.hip.position, up) : transform.right;
                if (legDir.sqrMagnitude < 0.0001f) legDir = transform.right;
                Vector3 liftAxis = Vector3.Cross(up, legDir.normalized);
                leg.hip.rotation = Quaternion.AngleAxis(swing, up) * Quaternion.AngleAxis(-lift, liftAxis) * leg.hip.rotation;
                leg.after = leg.hip.localRotation;
            }
            if (_root != null)
            {
                // The body rises a little as each tripod pushes and rolls toward the side that is planted.
                float bob = Mathf.Abs(Mathf.Sin(_phase)) * _bobShare * _height * _moving;   // metres, in the world
                _root.localPosition = _rootLocal + (_root.parent != null ? _root.parent.InverseTransformVector(Vector3.up * bob) : Vector3.up * bob);
                Vector3 rollAxis = _root.parent != null ? _root.parent.InverseTransformDirection(transform.forward) : Vector3.forward;
                _root.localRotation = Quaternion.AngleAxis(Mathf.Sin(_phase) * _rollDegrees * _moving, rollAxis) * _rootRot;
            }

            // A tripod comes down where its lift ends (cos crossing zero going negative).
            float cosA = Mathf.Cos(_phase), cosB = Mathf.Cos(_phase + Mathf.PI);
            if (_moving > 0.5f)
            {
                if (_lastCosA > 0f && cosA <= 0f) FireFootfalls(true);
                if (_lastCosB > 0f && cosB <= 0f) FireFootfalls(false);
            }
            _lastCosA = cosA; _lastCosB = cosB;
        }

        private void FireFootfalls(bool groupA)
        {
            if (Footfall == null) return;
            foreach (Leg leg in _legs)
                if (leg.groupA == groupA && leg.tip != null) Footfall(leg.tip.position);
        }

        // ───────────────────────── Helpers ─────────────────────────

        private int NearestLoopPoint(Vector3 p)
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < _loop.Count; i++)
            {
                float d = Flat(_loop[i] - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            // The one after the nearest, so he heads on round rather than back.
            return (best + 1) % _loop.Count;
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>His own talk spot (siblings under the Guardian) and the debris he walks through.</summary>
        private bool Ignored(Collider c)
        {
            if (transform.parent != null && c.transform.IsChildOf(transform.parent)) return true;
            foreach (string prefix in _walkThrough) if (!string.IsNullOrEmpty(prefix) && c.name.StartsWith(prefix)) return true;
            return false;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f);
            for (int i = 0; i < _loop.Count; i++) Gizmos.DrawLine(_loop[i], _loop[(i + 1) % _loop.Count]);
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.25f);
            Gizmos.DrawWireSphere(transform.position, _hearRange);
        }

#if UNITY_EDITOR
        public void EditorSetup(List<Vector3> loop, Vector3 keepOutCentre, float keepOutRadius)
        {
            _loop = loop;
            _keepOutCentre = keepOutCentre;
            _keepOutRadius = keepOutRadius;
        }
#endif
    }
}
