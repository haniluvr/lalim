using UnityEngine;

namespace Lalim.Challenges.Mindanao
{
    /// <summary>
    /// A giant clam holding one of the lost gongs (Sunken Gongs, Level 3, Zone 2). Silt has settled over its shell
    /// and it stays shut. A Surge dash beside it (<see cref="Blast"/>) blows the silt away; then, left alone, it
    /// opens by itself after a moment and lets the gong slide out in front of it. Living thing: it is never forced.
    /// </summary>
    public class GiantClam : MonoBehaviour
    {
        public enum State { Silted, Opening, Open }

        [SerializeField] private Transform _shell;          // tilts back on its hinge to open
        [SerializeField] private GameObject _silt;          // the mound over it
        [SerializeField] private ParticleSystem _puff;      // the silt blown off
        [SerializeField] private SunkenGong _gong;
        [SerializeField, Min(0f)] private float _openDelay = 2.5f;
        [SerializeField, Min(0.1f)] private float _openSeconds = 1.6f;
        [SerializeField, Range(0f, 60f)] private float _openDegrees = 28f;
        [SerializeField, Min(1f)] private float _blastReach = 6f;

        public State Current { get; private set; } = State.Silted;

        private MaterialPropertyBlock _mpb;
        private float _glowUntil;

        /// <summary>Spirit Sense (2026-11-28): the silt over a shut clam glows, so it reads as where a gong is hidden.</summary>
        public void Glow(Color emission, float seconds)
        {
            if (_silt == null || Current != State.Silted) return;
            SetGlow(emission);
            _glowUntil = Time.time + seconds;
        }

        private void KeepEmissionOn()
        {
            var r = _silt != null ? _silt.GetComponent<Renderer>() : null;
            if (r != null && r.sharedMaterial != null && !r.sharedMaterial.IsKeywordEnabled("_EMISSION")) r.sharedMaterial.EnableKeyword("_EMISSION");
        }

        private void SetGlow(Color emission)
        {
            if (_silt == null) return;
            var r = _silt.GetComponent<Renderer>();
            if (r == null) return;
            if (emission.maxColorComponent > 0f && r.sharedMaterial != null && !r.sharedMaterial.IsKeywordEnabled("_EMISSION")) r.sharedMaterial.EnableKeyword("_EMISSION");
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(_mpb);
            _mpb.SetColor("_EmissionColor", emission);
            r.SetPropertyBlock(_mpb);
        }
        public SunkenGong Gong => _gong;
        public float BlastReach => _blastReach;

        private float _openAt = -1f, _openT = -1f;
        private Quaternion _shellShut;

        private void Awake()
        {
            if (_shell != null) _shellShut = _shell.localRotation;
        }

        /// <summary>Shut, silted over, its gong inside (a game start).</summary>
        public void ResetShut()
        {
            Current = State.Silted;
            _openAt = _openT = -1f;
            if (_shell != null) _shell.localRotation = _shellShut;
            if (_silt != null) _silt.SetActive(true);
            if (_gong != null && _gong.Current != SunkenGong.State.Hung) _gong.Hide();
        }

        /// <summary>A Surge dash beside it: the silt blows off, and it opens by itself a moment later.</summary>
        public bool Blast()
        {
            if (Current != State.Silted) return false;
            Current = State.Opening;
            if (_silt != null) _silt.SetActive(false);
            if (_puff != null) _puff.Play();
            _openAt = Time.time + _openDelay;
            return true;
        }

        /// <summary>Already open, its gong out (a restored save).</summary>
        public void SetOpen()
        {
            Current = State.Open;
            _openAt = _openT = -1f;
            if (_silt != null) _silt.SetActive(false);
            if (_shell != null) _shell.localRotation = _shellShut * Quaternion.Euler(-_openDegrees, 0f, 0f);
        }

        private void Update()
        {
            if (_glowUntil > 0f && Time.time > _glowUntil) { _glowUntil = 0f; SetGlow(Color.black); }
            else if (_glowUntil > 0f) KeepEmissionOn();
            if (_openAt > 0f && Time.time >= _openAt)
            {
                _openAt = -1f;
                _openT = 0f;
                if (_gong != null && _gong.Current == SunkenGong.State.Hidden)
                    _gong.Reveal(transform.position + transform.forward * 3.2f + Vector3.up * 0.7f, Quaternion.LookRotation(transform.forward) * Quaternion.Euler(-70f, 0f, 0f));   // face up, boss showing
            }
            if (_openT >= 0f)
            {
                _openT += Time.deltaTime / _openSeconds;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_openT));
                if (_shell != null) _shell.localRotation = _shellShut * Quaternion.Euler(-_openDegrees * k, 0f, 0f);
                if (_openT >= 1f) { _openT = -1f; Current = State.Open; }
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(Transform shell, GameObject silt, ParticleSystem puff, SunkenGong gong)
        {
            _shell = shell; _silt = silt; _puff = puff; _gong = gong;
        }
#endif
    }
}
