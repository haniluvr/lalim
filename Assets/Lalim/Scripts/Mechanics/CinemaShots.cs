using System.Collections;
using UnityEngine;
using Lalim.UI;

namespace Lalim.Mechanics
{
    /// <summary>
    /// The game's cutscene cinematography (the Waterline's branch scenes, Maguayan's temple talk and offerings): fixed shots held on the main
    /// camera through <see cref="CameraController.SetShot"/>, with a lens given in millimetres (a full-frame
    /// camera: 24 mm sensor height), and the HUD hidden while a shot is up.
    ///  - <see cref="Cut"/> jumps straight to a shot; <see cref="Move"/> cuts, then drifts slowly (a dolly).
    ///  - <see cref="End"/> gives the camera back to the player (behind her) at its own lens.
    ///  - <see cref="Stage"/> and <see cref="TwoShot"/>: two people talking, side by side and facing each other,
    ///    filmed side-on as a medium shot with a background (the reef's arch, the Heart of the Sea) behind them.
    ///  - The static helpers compose the shots: a subject framed from a direction, and a pull-in so no rock
    ///    stands between the camera and what it films.
    /// </summary>
    public class CinemaShots
    {
        public const float SensorHeight = 24f;

        private readonly Transform _rig;
        private readonly object _hudKey = new object();
        private Camera _cam;
        private float _fov0;
        private static int s_open;          // shots up right now (any instance)
        private static float s_baseFov = 60f;
        private static Camera s_baseCam;
        private bool _active;
        private Light _fill;

        public CinemaShots(Transform parent)
        {
            _rig = new GameObject("[Shot]").transform;
            _rig.SetParent(parent, false);
        }

        public bool Active => _active;

        /// <summary>The transform the camera is held on while a shot is up.</summary>
        public Transform Rig => _rig;

        /// <summary>Cuts to an authored camera (its position, rotation and the camera's own lens).</summary>
        public void CutTo(Transform shot)
        {
            Begin();
            _rig.SetPositionAndRotation(shot.position, shot.rotation);
            if (_cam != null) _cam.fieldOfView = _fov0;
            Fill(0f);
            if (CameraController.Instance != null) CameraController.Instance.SetShot(_rig, true);
        }

        /// <summary>
        /// A soft light from the camera onto whoever it films (0 = none), for places lit from behind (the temple,
        /// lit by the Heart behind the two talking). It moves with the shot and goes out with <see cref="End"/>.
        /// </summary>
        public void Fill(float intensity, float range = 12f)
        {
            if (intensity <= 0f) { if (_fill != null) _fill.enabled = false; return; }
            if (_fill == null)
            {
                _fill = new GameObject("[Fill]").AddComponent<Light>();
                _fill.transform.SetParent(_rig, false);
                _fill.type = LightType.Spot;
                _fill.spotAngle = 60f;
                _fill.shadows = LightShadows.None;
                _fill.color = new Color(0.85f, 0.95f, 1f);
            }
            _fill.intensity = intensity;
            _fill.range = range;
            _fill.enabled = true;
        }

        /// <summary>Cuts to the camera at <paramref name="pos"/> looking at <paramref name="target"/> through a <paramref name="mm"/> lens.</summary>
        public void Cut(Vector3 pos, Vector3 target, float mm)
        {
            Begin();
            Place(pos, target);
            if (_cam != null) _cam.fieldOfView = Fov(mm);
            if (CameraController.Instance != null) CameraController.Instance.SetShot(_rig, true);
            else if (_cam != null) _cam.transform.SetPositionAndRotation(_rig.position, _rig.rotation);
        }

        /// <summary>Cuts to the first pose, then drifts to the second over <paramref name="seconds"/> (the camera eases after it).</summary>
        public IEnumerator Move(Vector3 fromPos, Vector3 toPos, Vector3 fromTarget, Vector3 toTarget, float mm, float seconds)
        {
            Cut(fromPos, fromTarget, mm);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                Place(Vector3.Lerp(fromPos, toPos, k), Vector3.Lerp(fromTarget, toTarget, k));
                yield return null;
            }
            Place(toPos, toTarget);
        }

        /// <summary>Back to following the player, at the camera's own lens, with the HUD back.</summary>
        public void End()
        {
            if (!_active) return;
            _active = false;
            s_open = Mathf.Max(0, s_open - 1);
            if (_cam != null) _cam.fieldOfView = _fov0;
            if (_fill != null) _fill.enabled = false;
            if (CameraController.Instance != null) CameraController.Instance.ClearShot(true);
            if (HUDController.Instance != null) HUDController.Instance.SetSuppressed(_hudKey, false);
        }

        private void Begin()
        {
            if (_active) return;
            _active = true;
            _cam = Camera.main;
            // the camera's own lens, from before the first shot (another shot may already have changed it)
            if (_cam != null && (s_open == 0 || s_baseCam != _cam)) { s_baseFov = _cam.fieldOfView; s_baseCam = _cam; }
            s_open++;
            _fov0 = s_baseFov;
            if (HUDController.Instance != null) HUDController.Instance.SetSuppressed(_hudKey, true);
        }

        private void Place(Vector3 pos, Vector3 target)
        {
            _rig.position = pos;
            Vector3 d = target - pos;
            if (d.sqrMagnitude > 1e-6f) _rig.rotation = Quaternion.LookRotation(d, Vector3.up);
        }

        // ───────────────────────── two people talking ─────────────────────────

        /// <summary>
        /// Where <paramref name="other"/> goes to talk to <paramref name="anchor"/>: beside them, side-on to a camera
        /// that looks past both at <paramref name="backdrop"/>, <paramref name="drop"/> metres higher or lower. The two
        /// face each other, turned 25° toward the camera.
        /// </summary>
        public static void Stage(Vector3 anchor, Vector3 backdrop, float gap, float drop, bool otherOnRight,
                                 out Vector3 otherAt, out Quaternion otherFacing, out Quaternion anchorFacing)
        {
            Vector3 dir = Flat(backdrop - anchor);
            Vector3 side = Vector3.Cross(Vector3.up, dir) * (otherOnRight ? 1f : -1f);
            otherAt = anchor + side * gap + Vector3.up * drop;
            const float face = 0.906f, cheat = 0.423f;
            otherFacing = Quaternion.LookRotation(-side * face - dir * cheat);
            anchorFacing = Quaternion.LookRotation(side * face - dir * cheat);
        }

        /// <summary>
        /// Cuts to a medium two-shot of two bodies with <paramref name="backdrop"/> behind them: only the top
        /// <paramref name="height"/> metres of the pair, with room for the dialogue box below.
        /// </summary>
        public void TwoShot(Bounds a, Bounds b, Vector3 backdrop, float mm, float height, float fill = 0f)
        {
            TwoShotPose(a, b, backdrop, mm, height, out Vector3 pos, out Vector3 target);
            Cut(pos, target, mm);
            Fill(fill);
        }

        /// <summary>
        /// As <see cref="TwoShot"/>, but if meshes stand in the way (rocks without colliders), the view turns round
        /// the pair a little (20°, then 40°, either way) and keeps the clearest angle. <paramref name="who"/> are the
        /// two characters (they don't count as being in the way).
        /// </summary>
        public void ClearTwoShot(Bounds a, Bounds b, Vector3 backdrop, float mm, float height, float fill, params Transform[] who)
        {
            Vector3 mid = (a.center + b.center) * 0.5f;
            Vector3 back = backdrop - mid;
            Vector3 bestPos = default, bestTarget = default;
            int fewest = int.MaxValue;
            foreach (float turn in new[] { 0f, 20f, -20f, 40f, -40f })
            {
                TwoShotPose(a, b, mid + Quaternion.Euler(0f, turn, 0f) * back, mm, height, out Vector3 pos, out Vector3 target);
                int blockers = Blockers(pos, target, mm, who);
                if (blockers < fewest) { fewest = blockers; bestPos = pos; bestTarget = target; }
                if (blockers == 0) break;
            }
            Cut(bestPos, bestTarget, mm);
            Fill(fill);
        }

        /// <summary>Where <see cref="TwoShot"/> puts the camera (cleared of colliders), without cutting.</summary>
        public static void TwoShotPose(Bounds a, Bounds b, Vector3 backdrop, float mm, float height, out Vector3 pos, out Vector3 target)
        {
            Bounds box = a;
            box.Encapsulate(b);
            if (box.size.y > height) box.SetMinMax(new Vector3(box.min.x, box.max.y - height, box.min.z), box.max);
            Frame(box, backdrop - box.center, mm, 1.15f, 0.35f, -0.3f, out pos, out target);
            pos = Clear(box.center, pos);
        }

        /// <summary>
        /// A medium two-shot of two characters where they are now (nobody is moved), side-on to the line between
        /// them: of the two sides, the one with fewer meshes in the way; on a tie, the one looking toward
        /// <paramref name="prefer"/> (a backdrop worth seeing), if given.
        /// </summary>
        public void SideTwoShot(Transform a, Transform b, float mm, float height, float fill = 0f, Vector3? prefer = null)
        {
            Bounds ba = Body(a), bb = Body(b);
            Vector3 mid = (ba.center + bb.center) * 0.5f;
            Vector3 perp = Vector3.Cross(Vector3.up, Flat(bb.center - ba.center));
            Vector3 bestPos = default, bestTarget = default;
            int fewest = int.MaxValue;
            float bestPrefer = float.MaxValue;
            foreach (float side in new[] { 1f, -1f })
            {
                Vector3 backdrop = mid + perp * side * 10f;
                TwoShotPose(ba, bb, backdrop, mm, height, out Vector3 pos, out Vector3 target);
                int blockers = Blockers(pos, target, mm, a, b);
                float toPrefer = prefer.HasValue ? (backdrop - prefer.Value).sqrMagnitude : 0f;
                if (blockers < fewest || (blockers == fewest && toPrefer < bestPrefer))
                {
                    fewest = blockers; bestPrefer = toPrefer; bestPos = pos; bestTarget = target;
                }
            }
            Cut(bestPos, bestTarget, mm);
            Fill(fill);
        }

        /// <summary>A shot that only cuts, as a routine (for <see cref="LineDirector"/>).</summary>
        public static IEnumerator Once(System.Action cut)
        {
            cut();
            yield break;
        }

        /// <summary>A character's body box relative to its pivot (measure once, standing still).</summary>
        public static Bounds Relative(Transform t)
        {
            Bounds b = Body(t);
            return new Bounds(b.center - t.position, b.size);
        }

        /// <summary>The body box from <see cref="Relative"/>, where the character is now.</summary>
        public static Bounds At(Transform t, Bounds relative) => new Bounds(t.position + relative.center, relative.size);

        /// <summary>Turns the player (and her swimming heading) to face a way.</summary>
        public static void TurnPlayer(Quaternion facing)
        {
            PlayerController player = PlayerController.Instance;
            if (player == null) return;
            player.transform.rotation = facing;
            player.SyncFacingToTransform();
        }

        // ───────────────────────── composing ─────────────────────────

        /// <summary>Vertical field of view of a lens on a full-frame camera.</summary>
        public static float Fov(float mm) => Camera.FocalLengthToFieldOfView(Mathf.Max(1f, mm), SensorHeight);

        public static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        /// <summary>
        /// How far back a <paramref name="mm"/> lens must stand to fit a box <paramref name="width"/> by
        /// <paramref name="height"/> (metres), on the screen's own shape.
        /// </summary>
        public static float Distance(float mm, float width, float height)
        {
            float tanV = Mathf.Tan(Fov(mm) * 0.5f * Mathf.Deg2Rad);
            float aspect = Camera.main != null ? Camera.main.aspect : 16f / 9f;
            return Mathf.Max(height * 0.5f / tanV, width * 0.5f / (tanV * aspect));
        }

        /// <summary>
        /// Frames <paramref name="box"/> from <paramref name="direction"/> (the way the camera looks), through a
        /// <paramref name="mm"/> lens, with <paramref name="margin"/> round it. <paramref name="lift"/> moves the
        /// subject up the frame (a fraction of its height: room for the dialogue box below). The camera stays
        /// <paramref name="eye"/> metres off the subject's centre height (below: looking up a little).
        /// </summary>
        public static void Frame(Bounds box, Vector3 direction, float mm, float margin, float lift, float eye, out Vector3 pos, out Vector3 target)
        {
            Vector3 side = Vector3.Cross(Vector3.up, Flat(direction));
            float width = box.size.x * Mathf.Abs(side.x) + box.size.z * Mathf.Abs(side.z) + box.size.y * 0.1f;
            Frame(box.center, width, box.size.y, direction, mm, margin, lift, eye, out pos, out target);
        }

        /// <summary>As above, for something <paramref name="width"/> across as the camera sees it (words that face the camera).</summary>
        public static void Frame(Vector3 centre, float width, float height, Vector3 direction, float mm, float margin, float lift, float eye, out Vector3 pos, out Vector3 target)
        {
            Vector3 dir = Flat(direction);
            float dist = Distance(mm, width * margin, height * margin * (1f + lift));
            target = centre - Vector3.up * (height * margin * lift * 0.5f);
            pos = centre - dir * dist + Vector3.up * eye;
        }

        /// <summary>Pulls the camera in front of anything solid between it and the subject.</summary>
        public static Vector3 Clear(Vector3 subject, Vector3 camera, float radius = 0.35f)
        {
            Vector3 d = camera - subject;
            float len = d.magnitude;
            if (len < 0.01f) return camera;
            RaycastHit[] hits = Physics.SphereCastAll(subject, radius, d / len, len, ~0, QueryTriggerInteraction.Ignore);
            float nearest = len;
            foreach (RaycastHit h in hits)
            {
                if (h.distance <= 0.01f) continue;   // started inside it (the subject's own pedestal)
                if (h.collider.GetComponentInParent<PlayerController>() != null) continue;
                if (h.collider.attachedRigidbody != null && !h.collider.attachedRigidbody.isKinematic) continue;
                nearest = Mathf.Min(nearest, h.distance);
            }
            return nearest < len ? subject + d / len * Mathf.Max(1f, nearest - 0.4f) : camera;
        }

        /// <summary>
        /// How many visible meshes stand in the near part of a shot (statues, columns: things without a collider
        /// that <see cref="Clear"/> can't see), along rays spread over the frame. Huge meshes (the building, the
        /// floor: their boxes are mostly empty), meshes round the camera and anything under
        /// <paramref name="ignore"/> don't count.
        /// </summary>
        public static int Blockers(Vector3 camera, Vector3 target, float mm, params Transform[] ignore)
        {
            Vector3 d = target - camera;
            float len = d.magnitude;
            if (len < 0.5f) return 0;
            Quaternion rot = Quaternion.LookRotation(d / len, Vector3.up);
            float tanV = Mathf.Tan(Fov(mm) * 0.5f * Mathf.Deg2Rad);
            float tanH = tanV * (Camera.main != null ? Camera.main.aspect : 16f / 9f);
            MeshRenderer[] all = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            var counted = new System.Collections.Generic.HashSet<MeshRenderer>();
            for (int u = -1; u <= 1; u++)
            for (int v = -1; v <= 1; v++)
            {
                var ray = new Ray(camera, rot * new Vector3(tanH * 0.8f * u, tanV * 0.7f * v, 1f).normalized);
                foreach (MeshRenderer r in all)
                {
                    if (counted.Contains(r) || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                    Bounds b = r.bounds;
                    float big = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    if (big < 0.5f || big > 10f || b.Contains(camera)) continue;
                    if (!b.IntersectRay(ray, out float at) || at > len * 0.8f) continue;
                    bool skip = false;
                    foreach (Transform t in ignore) if (t != null && r.transform.IsChildOf(t)) { skip = true; break; }
                    if (!skip) counted.Add(r);
                }
            }
            return counted.Count;
        }

        /// <summary>The renderers' box of a character (particles left out).</summary>
        public static Bounds Body(Transform t)
        {
            bool any = false;
            var b = new Bounds(t.position, Vector3.zero);
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer || !r.enabled) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }
    }

    /// <summary>
    /// Films a conversation line by line: <c>kind</c> says which shot each line wants ("heart", "pair", ...),
    /// <c>play</c> plays a shot of that kind (a cut or a slow move). A shot holds at least <see cref="MinHold"/>
    /// seconds: a line that wants another shot sooner waits until then, so the cuts never flick back and forth
    /// (a line about the Heart stays on the Heart a moment even once the Sirena is talking again).
    /// </summary>
    public class LineDirector
    {
        private readonly MonoBehaviour _host;
        private readonly CinemaShots _shots;
        private readonly System.Func<int, string> _kind;
        private readonly System.Func<string, IEnumerator> _play;
        private DialogueManager _dm;
        private string _current, _wanted;
        private float _cutAt;
        private Coroutine _run, _wait;

        /// <summary>Seconds a shot stays up at least.</summary>
        public float MinHold = 3.5f;

        public string Current => _current;

        public LineDirector(MonoBehaviour host, CinemaShots shots, System.Func<int, string> kind, System.Func<string, IEnumerator> play)
        {
            _host = host; _shots = shots; _kind = kind; _play = play;
        }

        /// <summary>Follows the dialogue's lines from now on.</summary>
        public void Begin(DialogueManager dm)
        {
            _dm = dm;
            if (_dm != null) _dm.LineStarted += OnLine;
        }

        /// <summary>Plays a shot now (before the first line, say), counting toward its hold.</summary>
        public void Show(string kind)
        {
            _wanted = kind;
            Switch();
        }

        /// <summary>Stops following, and gives the camera back to the player.</summary>
        public void End(bool giveBack = true)
        {
            if (_dm != null) _dm.LineStarted -= OnLine;
            _dm = null;
            if (_wait != null) _host.StopCoroutine(_wait);
            if (_run != null) _host.StopCoroutine(_run);
            _wait = _run = null;
            _current = _wanted = null;
            if (giveBack) _shots.End();
        }

        private void OnLine(int index)
        {
            string kind = _kind(index);
            if (kind == null) return;
            _wanted = kind;
            if (_wanted == _current || _wait != null) return;
            if (_current == null || Time.unscaledTime - _cutAt >= MinHold) Switch();
            else _wait = _host.StartCoroutine(SwitchWhenHeld());
        }

        private IEnumerator SwitchWhenHeld()
        {
            while (Time.unscaledTime - _cutAt < MinHold) yield return null;
            _wait = null;
            if (_wanted != _current) Switch();
        }

        private void Switch()
        {
            _current = _wanted;
            _cutAt = Time.unscaledTime;
            if (_run != null) _host.StopCoroutine(_run);
            _run = _host.StartCoroutine(_play(_current));
        }
    }
}
