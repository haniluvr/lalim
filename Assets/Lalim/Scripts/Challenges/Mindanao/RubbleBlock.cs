using System;
using UnityEngine;
using Lalim.Mechanics;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// One block of the rubble piled over a buried spring vent (Spring Unblocker, Level 3). Loose
    /// blocks tumble away from a Surge dash. Heavy blocks and the pile's keystone are only loosened by
    /// a dash; then they have to be hooked to the dugong (Tidebond) and towed to the dump hollow.
    /// A sheltered block has crabs and cave shrimp living under it, marked by a faint glow; it must be
    /// left where it is. The step decides what a dash or a hook does; this moves and shows the block.
    /// </summary>
    public class RubbleBlock : MonoBehaviour, IInteractable, IInteractionIcon, IInteractionAnchor
    {
        public enum Kind { Loose, Heavy, Keystone }
        public enum State { InPile, Loosened, Towed, Moving, Cleared }

        [SerializeField] private Renderer _body;
        [Tooltip("The little lights of the animals sheltering under it (shown when sheltered).")]
        [SerializeField] private GameObject _critters;
        [SerializeField, Min(0.3f)] private float _radius = 1.2f;

        /// <summary>Set by the step: the diver pressed interact on this block (hook it to the dugong).</summary>
        public Action<RubbleBlock> HookRequested;
        /// <summary>Set by the step: whether the diver is riding the dugong (changes the prompt).</summary>
        public Func<bool> Riding;
        public event Action<RubbleBlock> ClearedNow;

        public Kind BlockKind { get; private set; }
        public bool Sheltered { get; private set; }
        public State Current { get; private set; } = State.InPile;
        public float Radius => _radius;
        public bool Gone => Current == State.Cleared || Current == State.Moving;
        public Vector3 HomePosition => _homePos;

        private Vector3 _homePos;
        private Quaternion _homeRot;
        private bool _homeSet;
        private Vector3 _moveFrom, _moveTo, _spin;
        private float _moveT = -1f, _moveSeconds, _sinkFrom;
        private bool _sinking;
        private float _wobbleUntil;
        private Collider _collider;
        private MaterialPropertyBlock _block;
        private Color _glow;
        private bool _glowOn;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            _block = new MaterialPropertyBlock();
            SetHome();
        }

        private void SetHome()
        {
            if (_homeSet) return;
            _homeSet = true;
            _homePos = transform.position;
            _homeRot = transform.rotation;
        }

        public void Configure(Kind kind, bool sheltered)
        {
            SetHome();
            BlockKind = kind;
            Sheltered = sheltered;
            if (_critters != null) _critters.SetActive(sheltered);
            ResetHome(false);
        }

        /// <summary>Back in the pile. <paramref name="keepLoosened"/>: a heavy block that slid back stays loose.</summary>
        public void ResetHome(bool keepLoosened)
        {
            SetHome();
            gameObject.SetActive(true);
            transform.SetPositionAndRotation(_homePos, _homeRot);
            transform.localScale = Vector3.one;
            _moveT = -1f;
            _sinking = false;
            Current = keepLoosened && Current != State.Cleared && BlockKind != Kind.Loose ? State.Loosened : State.InPile;
            if (_collider != null) _collider.enabled = true;
            Refresh();
        }

        public void Loosen()
        {
            if (Current != State.InPile) return;
            Current = State.Loosened;
            Wobble();
            Refresh();
        }

        public void Wobble() => _wobbleUntil = Time.time + 0.5f;

        /// <summary>Tumbles away along <paramref name="dir"/> and settles out of the way (cleared).</summary>
        public void Shove(Vector3 dir, float metres)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            Begin(transform.position + dir.normalized * metres + Vector3.down * 0.6f, 0.9f, false);
            _spin = Vector3.Cross(Vector3.up, dir.normalized) * 420f;
        }

        /// <summary>Into the dump hollow (cleared).</summary>
        public void SinkInto(Vector3 hollow)
        {
            Begin(hollow + Vector3.down * 1.5f, 1.4f, true);
            _spin = new Vector3(30f, 60f, 0f);
        }

        public void StartTow()
        {
            Current = State.Towed;
            if (_collider != null) _collider.enabled = false;
            Refresh();
        }

        /// <summary>Clears it at once (a restored save or the debug skip).</summary>
        public void SetCleared()
        {
            Current = State.Cleared;
            _moveT = -1f;
            gameObject.SetActive(false);
        }

        private void Begin(Vector3 to, float seconds, bool sink)
        {
            Current = State.Moving;
            if (_collider != null) _collider.enabled = false;
            _moveFrom = transform.position;
            _moveTo = to;
            _moveSeconds = seconds;
            _moveT = 0f;
            _sinking = sink;
            Refresh();
        }

        public void Glow(Color c) { _glow = c; _glowOn = true; Refresh(); }
        public void ClearGlow() { _glowOn = false; Refresh(); }

        private void Refresh()
        {
            if (_body == null) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            Color e = Color.black;
            if (Current == State.Loosened || Current == State.Towed) e = new Color(0.9f, 0.55f, 0.15f) * 0.8f;   // cracked loose
            if (_glowOn) e = _glow;
            _body.GetPropertyBlock(_block);
            _block.SetColor(EmissionId, e);
            _body.SetPropertyBlock(_block);
        }

        private void Update()
        {
            if (_moveT >= 0f)
            {
                _moveT += Time.deltaTime / _moveSeconds;
                float t = Mathf.Clamp01(_moveT);
                float ease = 1f - (1f - t) * (1f - t);
                transform.position = Vector3.Lerp(_moveFrom, _moveTo, ease) + Vector3.up * Mathf.Sin(t * Mathf.PI) * (_sinking ? 0.5f : 1.2f);
                transform.Rotate(_spin * Time.deltaTime * (1f - t), Space.World);
                if (_sinking) transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, t);
                if (t >= 1f)
                {
                    _moveT = -1f;
                    Current = State.Cleared;
                    if (_sinking) gameObject.SetActive(false);
                    ClearedNow?.Invoke(this);
                }
                return;
            }
            if (Time.time < _wobbleUntil && Current != State.Towed)
            {
                float w = (_wobbleUntil - Time.time) * 2f;
                transform.position = _homePos + new Vector3(Mathf.Sin(Time.time * 60f), 0f, Mathf.Cos(Time.time * 53f)) * 0.12f * w;
            }
            else if (Current == State.InPile || Current == State.Loosened) transform.position = _homePos;
        }

        // ───────────────────────── Interaction ─────────────────────────

        public void Interact()
        {
            if (Current == State.Loosened && BlockKind != Kind.Loose) HookRequested?.Invoke(this);
        }

        public string GetInteractionPrompt()
        {
            if (Current != State.Loosened || BlockKind == Kind.Loose) return null;
            return Riding != null && Riding() ? "Hook it to the dugong" : "Too heavy: call the dugong (Tidebond) to tow it";
        }

        public InteractionIcon Icon => InteractionIcon.Interact;
        public Vector3 PromptAnchor => transform.position + Vector3.up * (_radius + 0.6f);

#if UNITY_EDITOR
        public void EditorSetup(Renderer body, GameObject critters, float radius)
        {
            _body = body;
            _critters = critters;
            _radius = radius;
        }
#endif
    }
}
