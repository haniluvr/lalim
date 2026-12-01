using System.Collections;
using UnityEngine;
using Lalim.Core;
using Lalim.Mechanics.Quest;

namespace Lalim.Mechanics
{
    /// <summary>
    /// Yúmud (Level 3, Hinatuan) starts dark and wingless. When her zone is cleansed she turns white
    /// and her wings grow out from her shoulders over 2.5 s, as Yumud_Transformation does in
    /// yumud.blend: the colour is the Lalim/SpiritTransform shader's _Transform value on every
    /// renderer, the wings are the Wings_Folded blend shape (100 = folded) with the wing renderer off
    /// until they start to grow. A save made after the cleanse loads her white with full wings, without
    /// replaying the change.
    /// </summary>
    public class YumudTransformation : MonoBehaviour
    {
        [Tooltip("Her zone; the change plays when it is cleansed. Empty = the ZoneQuest above this object.")]
        [SerializeField] private ZoneQuest _zone;
        [SerializeField] private SkinnedMeshRenderer _wings;
        [SerializeField] private string _foldShape = "Wings_Folded";
        [SerializeField, Min(0.1f)] private float _seconds = 2.5f;
        [Tooltip("The wings start a beat after the colour (12 frames at 25 fps in the Blender file).")]
        [SerializeField, Min(0f)] private float _wingDelay = 0.48f;
        [Header("Dialogue bust")]
        [Tooltip("Her dialogue bust once she is white (her waters clean). Her dark bust is the dialogue system's usual one for her name.")]
        [SerializeField] private Sprite _whitePortrait;
        [SerializeField] private string _speaker = "Yúmud";

        private static readonly int TransformId = Shader.PropertyToID("_Transform");
        private Renderer[] _renderers;
        private MaterialPropertyBlock _block;
        private int _foldIndex = -1;
        private bool _white;
        private Coroutine _running;

        public bool IsWhite => _white;

        private void Awake()
        {
            if (_zone == null) _zone = GetComponentInParent<ZoneQuest>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _block = new MaterialPropertyBlock();
            if (_wings != null && _wings.sharedMesh != null) _foldIndex = _wings.sharedMesh.GetBlendShapeIndex(_foldShape);
        }

        private void OnEnable() => EventBus.Subscribe<ZoneCompletedEvent>(OnZoneCompleted);
        private void OnDisable() => EventBus.Unsubscribe<ZoneCompletedEvent>(OnZoneCompleted);

        private IEnumerator Start()
        {
            SetDark();
            yield return null;   // let the save load and the level flow restore its steps first
            if (_zone != null && _zone.IsCleansed) SetWhite();
        }

        private void OnZoneCompleted(ZoneCompletedEvent e)
        {
            if (_white || _zone == null || e.ZoneId != _zone.ZoneId) return;
            Play();
        }

        /// <summary>Dark and wingless to white with full wings, once.</summary>
        public void Play()
        {
            if (_white) return;
            _white = true;
            ShowPortrait(true);
            _running = StartCoroutine(Change());
        }

        public void SetDark()
        {
            Stop();
            _white = false;
            ShowWings(false);
            Apply(0f, 0f);
            ShowPortrait(false);
        }

        public void SetWhite()
        {
            Stop();
            _white = true;
            ShowWings(true);
            Apply(1f, 1f);
            ShowPortrait(true);
        }

        // Her dialogue bust follows her look: dark while her waters are polluted, white once clean.
        private void ShowPortrait(bool white)
        {
            if (Lalim.UI.DialogueManager.Instance == null) return;
            Lalim.UI.DialogueManager.Instance.SetPortraitOverride(_speaker, white ? _whitePortrait : null);
        }

        private IEnumerator Change()
        {
            float t = 0f;
            bool wingsShown = false;
            while (t < _seconds)
            {
                t += Time.deltaTime;
                if (!wingsShown && t >= _wingDelay) { ShowWings(true); wingsShown = true; }
                float colour = Mathf.SmoothStep(0f, 1f, t / _seconds);
                float wings = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_wingDelay, _seconds, t));
                Apply(colour, wings);
                yield return null;
            }
            ShowWings(true);
            Apply(1f, 1f);
            _running = null;
        }

        private void Stop()
        {
            if (_running != null) StopCoroutine(_running);
            _running = null;
        }

        private void Apply(float colour, float wings)
        {
            foreach (Renderer r in _renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetFloat(TransformId, colour);
                r.SetPropertyBlock(_block);
            }
            if (_wings != null && _foldIndex >= 0) _wings.SetBlendShapeWeight(_foldIndex, (1f - wings) * 100f);
        }

        private void ShowWings(bool on)
        {
            if (_wings != null) _wings.enabled = on;
        }
    }
}
