using System.Collections;
using UnityEngine;
using Lalim.Core;
using Lalim.Mechanics;

namespace Lalim.Tutorial
{
    /// <summary>
    /// The way out of the tutorial reef: a cave mouth in the north cliff, sealed by a boulder until the
    /// ending. <see cref="Open"/> sinks the boulder into the sand with a rumble, a burst of bubbles and a
    /// shake, and lights the blue glow deep inside; once open, swimming into the mouth sets
    /// <see cref="Entered"/> (the director then takes the player and the Sirena to TeleportScene).
    ///
    /// Built by the tutorial scene builder (TutorialCave root: the arch, the dark interior, the seal,
    /// the glow, the bubbles, the trigger and a camera shot that frames the mouth).
    /// </summary>
    public class TutorialCave : MonoBehaviour
    {
        [SerializeField] private Transform _seal;
        [SerializeField] private Light _glow;
        [Tooltip("The soft blue glow deep in the dark; fades in with the light.")]
        [SerializeField] private Renderer _glowSprite;
        [SerializeField, Range(0f, 1f)] private float _glowSpriteAlpha = 0.7f;
        [SerializeField] private ParticleSystem _bubbles;
        [SerializeField] private Collider _mouthTrigger;
        [Tooltip("Camera shot that frames the mouth while it opens.")]
        [SerializeField] private Transform _shot;
        [Tooltip("Where the Sirena waits at the mouth, and where she swims to inside.")]
        [SerializeField] private Transform _mouthPoint;
        [SerializeField] private Transform _insidePoint;
        [Tooltip("The way through the tunnel, mouth to far end, down the middle of the passage (it bends).")]
        [SerializeField] private Transform[] _route = new Transform[0];
        [SerializeField] private AudioClip _rumble;
        [SerializeField, Range(0f, 1f)] private float _rumbleVolume = 0.8f;
        [SerializeField, Min(0.1f)] private float _openSeconds = 3.5f;
        [SerializeField, Min(0f)] private float _sinkDepth = 12f;
        [SerializeField, Min(0f)] private float _glowIntensity = 6f;
        [Tooltip("Reef rocks and plants the scene builder switched off because they stood inside the tunnel.")]
        [SerializeField] private System.Collections.Generic.List<GameObject> _cleared = new System.Collections.Generic.List<GameObject>();

        public System.Collections.Generic.List<GameObject> Cleared => _cleared;

        public bool IsOpen { get; private set; }
        public bool Entered { get; private set; }
        public Transform Shot => _shot;
        public Vector3 MouthPoint => _mouthPoint != null ? _mouthPoint.position : transform.position;
        public Vector3 InsidePoint => _insidePoint != null ? _insidePoint.position : transform.position;

        /// <summary>The way through, mouth to far end (empty: straight to <see cref="InsidePoint"/>).</summary>
        public System.Collections.Generic.IEnumerable<Vector3> Route
        {
            get
            {
                bool any = false;
                foreach (Transform t in _route) if (t != null) { any = true; yield return t.position; }
                if (!any) yield return InsidePoint;
            }
        }

        private Vector3 _sealHome;

        private void Awake()
        {
            if (_seal != null) _sealHome = _seal.position;
            if (_glow != null) _glow.intensity = 0f;
            SetGlowSprite(0f);
            if (_mouthTrigger != null) _mouthTrigger.enabled = false;
        }

        private MaterialPropertyBlock _block;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private void SetGlowSprite(float amount)
        {
            if (_glowSprite == null) return;
            if (_block == null) _block = new MaterialPropertyBlock();
            Color c = _glowSprite.sharedMaterial != null ? _glowSprite.sharedMaterial.GetColor(BaseColor) : Color.cyan;
            c.a = _glowSpriteAlpha * amount;
            _block.SetColor(BaseColor, c);
            _glowSprite.SetPropertyBlock(_block);
        }

        /// <summary>The boulder sinks into the sand (rumble, bubbles, a shake) and the light inside wakes.</summary>
        public IEnumerator Open()
        {
            if (IsOpen) yield break;
            if (_rumble != null) GameAudio.PlayAt(_rumble, _sealHome, _rumbleVolume);
            if (_bubbles != null) _bubbles.Play();
            CameraController.Instance?.Shake(0.25f, _openSeconds * 0.8f);

            Collider[] sealColliders = _seal != null ? _seal.GetComponentsInChildren<Collider>() : new Collider[0];
            for (float t = 0f; t < 1f; t += PauseClock.DeltaTime / _openSeconds)
            {
                float eased = t * t * (3f - 2f * t);
                if (_seal != null)
                {
                    // Sinks with a slight shudder, as if the sand were giving way under it.
                    float shudder = Mathf.Sin(t * 60f) * 0.08f * (1f - t);
                    _seal.position = _sealHome + Vector3.down * (_sinkDepth * eased) + _seal.right * shudder;
                }
                if (_glow != null) _glow.intensity = _glowIntensity * eased;
                SetGlowSprite(eased);
                yield return null;
            }
            if (_seal != null) _seal.gameObject.SetActive(false);
            foreach (Collider c in sealColliders) c.enabled = false;
            if (_glow != null) _glow.intensity = _glowIntensity;
            SetGlowSprite(1f);
            if (_mouthTrigger != null) _mouthTrigger.enabled = true;
            IsOpen = true;
        }

        /// <summary>Opened at once (a resume past the ending's start never happens, but keeps the scene sane).</summary>
        public void OpenNow()
        {
            if (_seal != null) _seal.gameObject.SetActive(false);
            if (_glow != null) _glow.intensity = _glowIntensity;
            SetGlowSprite(1f);
            if (_mouthTrigger != null) _mouthTrigger.enabled = true;
            IsOpen = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsOpen || Entered) return;
            if (other.GetComponentInParent<PlayerController>() != null) Entered = true;
        }

        // Also by position, in case the trigger message is missed (a fast Riptide straight through it).
        private void Update()
        {
            if (!IsOpen || Entered || _mouthTrigger == null || PlayerController.Instance == null) return;
            if (_mouthTrigger.bounds.Contains(PlayerController.Instance.transform.position + Vector3.up * 0.8f)) Entered = true;
        }

#if UNITY_EDITOR
        public void EditorSetup(Transform seal, Light glow, Renderer glowSprite, ParticleSystem bubbles, Collider mouthTrigger, Transform shot,
                                Transform mouthPoint, Transform insidePoint, AudioClip rumble, Transform[] route)
        {
            _route = route;
            _seal = seal;
            _glow = glow;
            _glowSprite = glowSprite;
            _bubbles = bubbles;
            _mouthTrigger = mouthTrigger;
            _shot = shot;
            _mouthPoint = mouthPoint;
            _insidePoint = insidePoint;
            _rumble = rumble;
        }
#endif
    }
}
