using UnityEngine;
using Lalim.Core;

namespace Lalim.Mechanics
{
    /// <summary>
    /// A guardian that swims laps round its place (Bulalakaw round the Tubod, Level 3 Zone 1).
    ///
    /// Two ways of coming to talk:
    ///  - <see cref="_stopWhereItIs"/> off: when the diver comes near its rest pose (its pose in the editor,
    ///    at the talk spot) it swims there and floats, turned to her.
    ///  - On: when the diver comes near the guardian itself, wherever it is on its lap, it stops there and
    ///    floats, turned to her. With <see cref="_router"/> and the talk rig set, the talk trigger (the
    ///    statue's collider, so the Talk button shows by the guardian) and the conversation's framing (where
    ///    the diver floats, the camera, the dugong's spot) travel with it, keeping the layout they have round
    ///    the rest pose in the editor. If the camera would sit in rock there, the last clear framing is kept.
    /// While a conversation is open it stays put and nothing moves the framing. It plays the Swim clip on
    /// the lap and the Float clip at rest.
    /// </summary>
    public class GuardianCircling : MonoBehaviour
    {
        [Header("The lap")]
        [SerializeField] private Transform _center;
        [SerializeField, Min(2f)] private float _radius = 13f;
        [Tooltip("Height of the lap above the centre's pivot.")]
        [SerializeField] private float _height = 9f;
        [SerializeField, Min(0.2f)] private float _speed = 2.4f;
        [SerializeField, Min(0f)] private float _bob = 1.2f;
        [Tooltip("Counter-clockwise seen from above when on.")]
        [SerializeField] private bool _counterClockwise = true;

        [Header("Coming to talk")]
        [Tooltip("Stop where it is when the diver comes near (instead of swimming to its rest pose).")]
        [SerializeField] private bool _stopWhereItIs;
        [Tooltip("The diver within this distance (of the guardian, or of its rest pose) brings it to rest.")]
        [SerializeField, Min(2f)] private float _noticeRange = 18f;
        [SerializeField, Min(0f)] private float _leaveMargin = 6f;

        [Header("Talk rig that travels with it (stop-where-it-is)")]
        [SerializeField] private StatueDialogueRouter _router;
        [SerializeField] private Transform _talkPoint;
        [SerializeField] private Transform _talkCamera;
        [SerializeField] private Transform _talkDugong;

        [Header("Look")]
        [SerializeField] private Animator _animator;
        [SerializeField] private string _swimState = "Bulalakaw_Swim";
        [SerializeField] private string _floatState = "Bulalakaw_Float";
        [Tooltip("Extra yaw if the model's nose isn't along +Z.")]
        [SerializeField] private float _yawOffset;

        private Vector3 _restPos;
        private Quaternion _restRot;
        private Vector3 _homeLocalPos;
        private Quaternion _homeLocalRot;
        private float _angle;
        private bool _resting;
        private bool _talking;
        private bool _swimPlaying;
        private Vector3 _velocity;
        private Vector3 _stopAt;

        // The talk rig round the rest pose, in its yaw frame (position and yaw only).
        private bool _rigKnown;
        private Vector3 _offStatue, _offTalk, _offCamera, _offDugong;
        private Quaternion _rotTalk, _rotCamera, _rotDugong;

        private void Awake()
        {
            _restPos = transform.position;
            _restRot = transform.rotation;
            _homeLocalPos = transform.localPosition;
            _homeLocalRot = transform.localRotation;
            if (_animator == null) _animator = GetComponentInChildren<Animator>();
            if (_center != null)
            {
                Vector3 d = _restPos - _center.position;
                _angle = Mathf.Atan2(d.z, d.x);
            }
            RememberRig();
        }

        private void RememberRig()
        {
            if (!_stopWhereItIs || _router == null || _talkPoint == null || _talkCamera == null) return;
            Quaternion inv = Quaternion.Inverse(Yaw(_restRot));
            _offStatue = inv * (_router.transform.position - _restPos);
            _offTalk = inv * (_talkPoint.position - _restPos); _rotTalk = inv * _talkPoint.rotation;
            _offCamera = inv * (_talkCamera.position - _restPos); _rotCamera = inv * _talkCamera.rotation;
            if (_talkDugong != null) { _offDugong = inv * (_talkDugong.position - _restPos); _rotDugong = inv * _talkDugong.rotation; }
            _rigKnown = true;
        }

        private static Quaternion Yaw(Quaternion q) => Quaternion.Euler(0f, q.eulerAngles.y, 0f);

        private void OnEnable()
        {
            // A talk can end while this is switched off (River Mouth Run turns it off in the wake talk's
            // callback, before the "ended" event): never come back on believing a talk is still open.
            _talking = DialogueOpen;
            EventBus.Subscribe<DialogueStartedEvent>(OnTalkStart);
            EventBus.Subscribe<DialogueEndedEvent>(OnTalkEnd);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<DialogueStartedEvent>(OnTalkStart);
            EventBus.Unsubscribe<DialogueEndedEvent>(OnTalkEnd);
        }

        private void OnTalkStart(DialogueStartedEvent e)
        {
            if (!DiverNear(_noticeRange + _leaveMargin + 12f)) return;
            _talking = true;
            if (!_resting) { _resting = true; _stopAt = transform.position; }
        }

        private void OnTalkEnd(DialogueEndedEvent e) => _talking = false;

        private Vector3 NoticeFrom => _stopWhereItIs ? transform.position : _restPos;

        private bool DiverNear(float range)
        {
            PlayerController p = PlayerController.Instance;
            return p != null && Vector3.Distance(p.transform.position, NoticeFrom) <= range;
        }

        private static bool DialogueOpen => Lalim.UI.DialogueManager.Instance != null && Lalim.UI.DialogueManager.Instance.IsOpen;

        private void Update()
        {
            if (_center == null && !_resting) { FollowRig(); return; }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Come to rest when she is close; back to the lap once she has gone (and nobody is talking).
            if (!_resting && (DiverNear(_noticeRange) || _talking)) { _resting = true; _stopAt = transform.position; }
            else if (_resting && !_talking && !DialogueOpen && !DiverNear(_noticeRange + _leaveMargin) && _center != null) _resting = false;

            Vector3 pos = transform.position;
            Vector3 goal;
            float speed = _speed;
            if (_resting)
            {
                goal = _stopWhereItIs ? _stopAt : _restPos;
                speed = _speed * 1.6f;
            }
            else
            {
                _angle += (_counterClockwise ? 1f : -1f) * _speed / _radius * dt;
                goal = _center.position + new Vector3(Mathf.Cos(_angle) * _radius, _height + Mathf.Sin(Time.time * 0.6f) * _bob, Mathf.Sin(_angle) * _radius);
            }

            Vector3 desired = Vector3.ClampMagnitude(goal - pos, 3f) / 3f * speed;
            _velocity = Vector3.MoveTowards(_velocity, desired, dt * 4f);
            transform.position = pos + _velocity * dt;

            bool settled = _resting && (goal - pos).sqrMagnitude < 0.6f;
            if (settled || (_resting && _stopWhereItIs && _velocity.magnitude < 0.5f))
            {
                // At rest: turn to the diver (level), or back to the rest pose if she isn't there.
                PlayerController p = PlayerController.Instance;
                Quaternion face = _stopWhereItIs ? Yaw(transform.rotation) : _restRot;
                if (p != null && !DialogueOpen)
                {
                    Vector3 to = p.transform.position - transform.position; to.y = 0f;
                    if (to.sqrMagnitude > 0.5f) face = Quaternion.LookRotation(to.normalized) * Quaternion.Euler(0f, _yawOffset, 0f);
                }
                else if (DialogueOpen) face = transform.rotation;
                transform.rotation = Quaternion.Slerp(transform.rotation, face, dt * 3f);
                settled = true;
            }
            else if (_velocity.sqrMagnitude > 0.05f)
            {
                Vector3 look = _velocity; look.y *= 0.3f;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look.normalized) * Quaternion.Euler(0f, _yawOffset, 0f), dt * 3f);
            }

            bool swim = !settled && _velocity.magnitude > 0.4f;
            if (_animator != null && swim != _swimPlaying)
            {
                _swimPlaying = swim;
                _animator.CrossFadeInFixedTime(swim ? _swimState : _floatState, 0.4f);
            }
            FollowRig();
        }

        /// <summary>
        /// The talk trigger and the framing ride along with it (not while a conversation is open). The framing
        /// keeps its layout round the guardian; if the camera there would be in rock, or rock stands between
        /// the camera and the guardian or the diver, it tries the same layout turned round the guardian (a few
        /// angles each way, then the far side) and keeps the last clear one if none is. The dugong waits beside
        /// the diver, on the side away from the camera, so it never fills the foreground.
        /// </summary>
        private void FollowRig()
        {
            if (!_rigKnown || DialogueOpen || _talking) return;
            Vector3 p = transform.position;
            _router.transform.position = p + Yaw(transform.rotation) * _offStatue;
            float baseYaw = transform.eulerAngles.y;
            foreach (float turn in Turns)
            {
                Quaternion yaw = Quaternion.Euler(0f, baseYaw + turn, 0f);
                Vector3 cam = p + yaw * _offCamera;
                Vector3 diver = p + yaw * _offTalk;
                if (!FramingClear(cam, diver, p)) continue;
                Vector3 speaker = p - diver; speaker.y = 0f;
                Vector3 side = Vector3.Cross(Vector3.up, speaker.sqrMagnitude > 0.01f ? speaker.normalized : yaw * Vector3.forward);
                if (Vector3.Dot(side, cam - diver) > 0f) side = -side;
                Vector3 dugong = diver + side * 3f - Vector3.up * 0.4f;
                if (InRock(dugong, 1.2f)) dugong = diver - side * 3f - Vector3.up * 0.4f;
                _router.FrameTalkAt(diver, yaw * _rotTalk, cam, yaw * _rotCamera, dugong);
                return;
            }
        }

        private static readonly float[] Turns = { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 135f, -135f, 180f };

        private bool FramingClear(Vector3 cam, Vector3 diver, Vector3 speaker)
        {
            if (InRock(cam, 0.6f) || InRock(diver, 0.8f)) return false;
            return Sees(cam, speaker + Vector3.up) && Sees(cam, diver);
        }

        private bool Sees(Vector3 from, Vector3 to)
        {
            if (!Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)) return true;
            if (transform.parent != null && hit.collider.transform.IsChildOf(transform.parent)) return true;   // its own talk collider
            return hit.collider.GetComponentInParent<PlayerController>() != null;
        }

        private bool InRock(Vector3 at, float r)
        {
            foreach (Collider c in Physics.OverlapSphere(at, r, ~0, QueryTriggerInteraction.Ignore))
            {
                if (transform.parent != null && c.transform.IsChildOf(transform.parent)) continue;   // its own talk collider
                if (c.GetComponentInParent<PlayerController>() != null) continue;
                return true;
            }
            return false;
        }

        /// <summary>
        /// A new home (Bulalakaw waiting at the maze mouth after River Mouth Run): its pose now is the rest
        /// pose, and it laps round <paramref name="center"/> (null: it just floats there).
        /// </summary>
        /// <summary>
        /// A framed conversation is opening (called under the fade to black): stop dead where it is, no drift, and
        /// turn level to face <paramref name="faceToward"/> (the diver), so the shots picked next stay true for the
        /// whole talk. It goes back to its lap after the talk, as usual.
        /// </summary>
        public void HoldStill(Vector3 faceToward)
        {
            _resting = true;
            _talking = true;
            _stopAt = transform.position;
            _velocity = Vector3.zero;
            Vector3 to = faceToward - transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.5f) transform.rotation = Quaternion.LookRotation(to.normalized) * Quaternion.Euler(0f, _yawOffset, 0f);
            // Straight into the float pose (upright), posed now: the talk's staging measures where its head is,
            // and a swim pose easing into float lifted the head ~2 m after it was measured (2026-11-26).
            if (_animator != null)
            {
                _swimPlaying = false;
                _animator.Play(_floatState, 0, 0f);
                _animator.Update(0f);
            }
        }

        /// <summary>
        /// Its home pose for a talk: where it stands in the scene relative to its Guardian (the Tubod for the wake,
        /// the maze mouth once the Guardian has moved there), not wherever its lap had taken it.
        /// </summary>
        public void GoHomeForTalk()
        {
            Transform p = transform.parent;
            if (p == null) { PlaceAt(_restPos, _restRot); return; }
            PlaceAt(p.TransformPoint(_homeLocalPos), p.rotation * _homeLocalRot);
        }

        /// <summary>Stage it for a conversation: put it exactly here, facing this way, and keep it there (no drift) until the talk ends.</summary>
        public void PlaceAt(Vector3 position, Quaternion rotation)
        {
            _resting = true;
            _talking = true;
            _velocity = Vector3.zero;
            transform.SetPositionAndRotation(position, rotation);
            _stopAt = position;
        }

        public void Rehome(Transform center, float radius)
        {
            _restPos = transform.position;
            _restRot = transform.rotation;
            _stopAt = _restPos;
            _center = center;
            _radius = Mathf.Max(2f, radius);
            _velocity = Vector3.zero;
            _resting = true;
            _talking = DialogueOpen;
            if (_center != null) { Vector3 d = _restPos - _center.position; _angle = Mathf.Atan2(d.z, d.x); }
            FollowRig();   // the talk trigger and framing come along at once (the closing talk may open this frame)
        }

#if UNITY_EDITOR
        public void EditorSetup(Transform center, float radius, float height, Animator animator)
        {
            _center = center; _radius = radius; _height = height; _animator = animator;
        }

        public void EditorSetupTalk(bool stopWhereItIs, float noticeRange, StatueDialogueRouter router, Transform talkPoint, Transform talkCamera, Transform talkDugong)
        {
            _stopWhereItIs = stopWhereItIs; _noticeRange = noticeRange;
            _router = router; _talkPoint = talkPoint; _talkCamera = talkCamera; _talkDugong = talkDugong;
        }

        private void OnDrawGizmosSelected()
        {
            if (_center == null) return;
            Gizmos.color = new Color(0.4f, 0.9f, 1f, 0.6f);
            Vector3 c = _center.position + Vector3.up * _height, prev = c + Vector3.right * _radius;
            for (int i = 1; i <= 32; i++)
            {
                float a = i / 32f * Mathf.PI * 2f;
                Vector3 p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * _radius;
                Gizmos.DrawLine(prev, p);
                prev = p;
            }
        }
#endif
    }
}
