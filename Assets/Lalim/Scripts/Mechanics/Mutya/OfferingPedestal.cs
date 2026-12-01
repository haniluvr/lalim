using System.Collections;
using Lalim.Core;
using Lalim.Mechanics.Branch;
using Lalim.UI;
using UnityEngine;

namespace Lalim.Mechanics.Mutya
{
    /// <summary>
    /// One of the three offering bowls of Maguayan's temple (Story/plot-outline.md, "The mutya"):
    /// left of the doors after Luzon, right of the doors after the Visayas, inside the doorway after
    /// Mindanao. When the <i>mutya</i> of its branch is waiting, the Offer prompt lays it in the bowl:
    /// the lines play, the mutya appears floating and turning over the bowl, the bowl's light (and its water, if it
    /// has a pool) glows in its colour, and the Heart of the Sea (Laot) brightens. The third offering then plays the ending.
    /// It is filmed: the first line on the bowl and her as the mutya settles into it, then (as the Heart answers)
    /// the Heart of the Sea (<see cref="TempleShots.Heart"/>), which brightens only then.
    /// Put it on the pedestal root, with a trigger collider so the player can reach it.
    /// </summary>
    public class OfferingPedestal : MonoBehaviour, IInteractable, IInteractionIcon
    {
        [SerializeField] private BranchId _branch = BranchId.FirstCatch;
        [Tooltip("Where the mutya floats, just above the bowl's water.")]
        [SerializeField] private Transform _socket;
        [Tooltip("The water surface inside the bowl: glows once the mutya is laid in it.")]
        [SerializeField] private Renderer _pool;
        [SerializeField] private Light _light;
        [SerializeField, Min(0f)] private float _poolEmission = 1.4f;
        [SerializeField, Min(0f)] private float _lightIntensity = 2.5f;
        [SerializeField, Min(0.1f)] private float _glowSeconds = 2.5f;
        [Tooltip("The mutya model (PF_Mutya: the orb with MutyaOrb), tinted with the mutya's colour.")]
        [SerializeField] private MutyaOrb _mutyaPrefab;
        [SerializeField, Min(0f)] private float _mutyaSize = 0.4f;
        [Tooltip("Seconds between the last offering line and the ending (Branch 3 only).")]
        [SerializeField, Min(0f)] private float _endingDelay = 2.5f;

        [Header("Shots (lenses in mm, full frame)")]
        [SerializeField, Range(18f, 135f)] private float _bowlLens = 50f;
        [SerializeField, Range(18f, 135f)] private float _heartLens = 28f;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private Material _poolMaterial;
        private MutyaOrb _mutya;
        private Color _colour;
        private float _glow, _glowTarget;
        private bool _busy;

        public BranchId Branch => _branch;
        public InteractionIcon Icon => InteractionIcon.Interact;

        private static SaveData Save => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
        private static bool DialogueOpen => DialogueManager.Instance != null && DialogueManager.Instance.IsOpen;

        private void Awake()
        {
            if (_pool != null) { _poolMaterial = _pool.material; _poolMaterial.EnableKeyword("_EMISSION"); }
            SetGlow(0f);
        }

        private void OnDestroy()
        {
            if (_poolMaterial != null) Destroy(_poolMaterial);
        }

        private IEnumerator Start()
        {
            yield return null;   // the save is restored during the first frame
            if (MutyaOfferings.IsOffered(Save, _branch)) ShowMutya(true);
        }

        private bool CanOffer => !_busy && MutyaOfferings.Waiting(Save) == _branch;

        public string GetInteractionPrompt() => !DialogueOpen && CanOffer ? "Offer" : "";

        public void Interact()
        {
            if (DialogueOpen || !CanOffer) return;
            StartCoroutine(OfferRoutine());
        }

        private IEnumerator OfferRoutine()
        {
            _busy = true;
            SaveData save = Save;
            int circle = BranchChoices.Get(save, _branch);
            int before = MutyaOfferings.OfferedCount(save);

            PlayerController.Instance?.SetMovementEnabled(false);
            MutyaOfferings.MarkOffered(save, _branch);
            var shots = new CinemaShots(null);
            Coroutine dolly = BowlShot(shots);
            ShowMutya(false);
            SaveManager.Instance?.AutoSave();

            // The first line is on the bowl; from the next (the Heart answering) the camera is on the Heart,
            // which brightens then.
            bool heartShown = false;
            void ShowHeart()
            {
                if (heartShown) return;
                heartShown = true;
                if (HeartOfTheSea.Instance != null) HeartOfTheSea.Instance.Refresh(true);
                if (dolly != null) StopCoroutine(dolly);
                dolly = StartCoroutine(TempleShots.Heart(shots, _heartLens, 0f, 7f));
            }
            void OnLine(int index) { if (index >= 1) ShowHeart(); }

            DialogueManager dm = DialogueManager.Instance;
            bool done = dm == null;
            if (!done)
            {
                dm.LineStarted += OnLine;
                dm.StartDialogue(MutyaDialogueScripts.Offering(_branch, circle, before), () => done = true);
            }
            while (!done) yield return null;
            if (dm != null) dm.LineStarted -= OnLine;
            ShowHeart();   // no dialogue: it still answers

            if (_branch == BranchId.SunRise)
            {
                yield return new WaitForSeconds(_endingDelay);   // still on the Heart, blazing
                EndingFlow.Play(GameConstants.Scenes.MAGUAYAN);
                yield break;
            }
            yield return new WaitForSeconds(1.2f);   // a breath on the Heart before the camera goes back to her
            if (dolly != null) StopCoroutine(dolly);
            shots.End();
            PlayerController.Instance?.SetMovementEnabled(true);
            _busy = false;
        }

        /// <summary>
        /// A medium shot of her and the bowl as the mutya settles into it: over her shoulder from the way she came
        /// (open water: the bowls stand among statues), turned 25° toward the temple's side, pushing slowly in.
        /// </summary>
        private Coroutine BowlShot(CinemaShots shots)
        {
            Vector3 bowl = _socket != null ? _socket.position : transform.position + Vector3.up * 1.6f;
            var box = new Bounds(bowl - Vector3.up * 0.7f, new Vector3(2f, 2.2f, 2f));
            PlayerController player = PlayerController.Instance;
            if (player != null)
            {
                box.Encapsulate(CinemaShots.Body(player.transform));
                // her whole height from where she is (a body box can lag a frame behind a move)
                box.Encapsulate(player.transform.position);
                box.Encapsulate(player.transform.position + Vector3.up * 1.2f);
            }
            Vector3 back = player != null ? CinemaShots.Flat(bowl - player.transform.position) : -transform.forward;
            // try a few turns round her shoulder; keep the one with the fewest statues and columns in the way
            // (a little off her shoulder, so she doesn't hide the bowl, along the open water she came through;
            // first toward the temple's middle, then away, then further round)
            float toMiddle = 1f;
            if (TempleShots.Backdrop.HasValue)
            {
                Vector3 heart = TempleShots.Backdrop.Value; heart.y = box.center.y;
                Vector3 a = Quaternion.Euler(0f, 25f, 0f) * back, b = Quaternion.Euler(0f, -25f, 0f) * back;
                toMiddle = (box.center - a * 6f - heart).sqrMagnitude <= (box.center - b * 6f - heart).sqrMagnitude ? 1f : -1f;
            }
            Vector3 pos = default, target = default;
            int fewest = int.MaxValue;
            foreach (float turn in new[] { 15f, -15f, 30f, -30f, 0f, 45f, -45f })
            {
                Vector3 dir = Quaternion.Euler(0f, turn * toMiddle, 0f) * back;
                // well above her, looking down past her shoulder at the bowl as the mutya lights it
                CinemaShots.Frame(box, dir, _bowlLens, 1.1f, 0.15f, 1.8f, out Vector3 p, out Vector3 t);
                p = CinemaShots.Clear(box.center, p);
                int blockers = CinemaShots.Blockers(p, t, _bowlLens, transform, player != null ? player.transform : null);
                if (blockers < fewest) { fewest = blockers; pos = p; target = t; }
                if (blockers == 0) break;
            }
            return StartCoroutine(shots.Move(pos, Vector3.Lerp(pos, bowl, 0.1f), target, Vector3.Lerp(target, bowl, 0.3f), _bowlLens, 4f));
        }

        /// <summary>The mutya floats over the bowl; <paramref name="instant"/> skips the slow glow-up.</summary>
        private void ShowMutya(bool instant)
        {
            MutyaOfferings.Info info = MutyaOfferings.Of(Save, _branch);
            _colour = info.colour;
            if (_mutya == null && _socket != null && _mutyaPrefab != null)
            {
                _mutya = Instantiate(_mutyaPrefab, _socket, false);
                _mutya.name = "Mutya";
                _mutya.transform.localScale = Vector3.one * _mutyaSize;
            }
            if (_mutya != null) _mutya.SetColour(_colour, info.strength >= 0.99f ? 1f : 0.55f);
            _glowTarget = 1f;
            if (instant) SetGlow(1f);
        }

        private void Update()
        {
            if (!Mathf.Approximately(_glow, _glowTarget)) SetGlow(Mathf.MoveTowards(_glow, _glowTarget, Time.deltaTime / _glowSeconds));
        }

        private void SetGlow(float g)
        {
            _glow = g;
            float shimmer = 0.85f + 0.15f * Mathf.Sin(Time.time * 2.3f + (int)_branch);
            if (_poolMaterial != null) _poolMaterial.SetColor(EmissionId, _colour * (_poolEmission * g * shimmer));
            if (_light != null)
            {
                _light.enabled = g > 0.001f;
                _light.color = _colour;
                _light.intensity = _lightIntensity * g * shimmer;
            }
        }

        private void LateUpdate()
        {
            if (_glow > 0.001f && Mathf.Approximately(_glow, _glowTarget)) SetGlow(_glow);   // keep the shimmer moving
        }

#if UNITY_EDITOR
        public void EditorSetup(BranchId branch, Transform socket, Renderer pool, Light light, MutyaOrb mutya)
        {
            _mutyaPrefab = mutya;
            _branch = branch;
            _socket = socket;
            _pool = pool;
            _light = light;
        }
#endif
    }
}
