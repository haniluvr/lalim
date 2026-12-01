using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Lalim.Core;
using Lalim.UI;

namespace Lalim.Mechanics.Branch
{
    /// <summary>
    /// Runs the Waterline (Ang Hangganan), the scene after each island group where she makes a
    /// branch choice (Story/plot-outline.md).
    ///
    /// Flow: pick the pending branch → light the scene for it (dusk / full moon / dawn) → the
    /// opening lines, filmed as a medium two-shot of her and the Sirena with the reef's arch behind them →
    /// three stone circles wake on the sand (a faint fourth in Branch 3 for the secret ending) and the
    /// camera visits each one (its pedestal, its mutya and its words) → the card shows the branch's
    /// question until she chooses → she swims into one and holds still until its rim fills → the others
    /// fade, the choice is saved, the world answers (the circle's "Reaction" object) → the Sirena swims over
    /// and the closing lines play in the two-shot → a cutscene: the teleport light (as in Maguayan's vortex)
    /// rises round the chosen <i>mutya</i> over its circle, and it settles into her hands → the mutya's lines,
    /// in the two-shot → a cutscene: the exit portal's stones rise into the ring and its swirl opens → she is
    /// free to swim, and the portal (it calls <see cref="Leave"/>) takes her to the Realm of Maguayan, where she
    /// lays it in the temple. After Branch 3 the ending plays once the third mutya is offered there.
    /// The shots are composed at run time from where everyone is (<see cref="CinemaShots"/>).
    ///
    /// Over each circle floats the mutya that choice would leave (its colour), and when she swims near
    /// a circle its words appear above it: what she would do. Nothing says whether it is right: the
    /// leanings (sea / shore / take) stay hidden.
    /// </summary>
    public class BranchSceneDirector : MonoBehaviour
    {
        [Serializable]
        public class BranchSet
        {
            public BranchId branch;
            [Tooltip("Everything that belongs to this branch only (symbols, lights, the Sirena's place). Only the playing branch's root is active.")]
            public GameObject root;
            [Tooltip("Where she starts.")]
            public Transform spawn;
            [Tooltip("One marker per circle, in choice order (see BranchChoices). A child named \"Reaction\" under a marker is switched on when that circle is chosen.")]
            public Transform[] circles = new Transform[3];
            [Tooltip("Branch 3 only: the faint fourth circle, shown when BranchChoices.SecretAvailable.")]
            public Transform secretCircle;

            [Header("Light")]
            public Color sunColor = Color.white;
            [Min(0f)] public float sunIntensity = 1f;
            public Vector3 sunEuler = new Vector3(50f, -30f, 0f);
            public Color ambient = new Color(0.2f, 0.3f, 0.4f);
            [Tooltip("The water's own colour (RenderSettings.fogColor, which the underwater depth fog tints with).")]
            public Color waterColor = new Color(0.35f, 0.42f, 0.48f);
            [Tooltip("Post exposure on top of the levels' underwater grade (night is darker).")]
            public float exposure;
            [Tooltip("Colour filter on top of the levels' underwater grade (warm dusk, blue moonlight, pink dawn).")]
            public Color colorFilter = Color.white;
            [Tooltip("Colour of the circles' rims and light. The same for every circle in the branch.")]
            public Color circleLight = new Color(0.8f, 0.92f, 1f);

            [Header("Sky (seen from below only through the surface's window)")]
            public Color skyLow = new Color(0.02f, 0.05f, 0.14f);
            public Color skyMid = new Color(0.06f, 0.22f, 0.45f);
            public Color skyHigh = new Color(0.17f, 0.45f, 0.72f);

            [Header("Water (the sky changes it: violet-blue at dusk, near black at night, teal at dawn)")]
            [Tooltip("Just under the surface, and the far water all round (the sphere and the surface fade to it).")]
            public Color waterShallow = new Color(0.07f, 0.27f, 0.5f);
            [Tooltip("At the bottom of the sphere.")]
            public Color waterDeep = new Color(0.01f, 0.04f, 0.12f);
            [Tooltip("How much of the sky's colour comes through the surface's window (the rest is brightened water).")]
            [Range(0f, 1f)] public float skyThroughSurface = 0.35f;

            [Header("Light rays")]
            public Color rayColor = new Color(0.75f, 0.9f, 1f);
            [Tooltip("0: no rays (a dark night).")]
            [Min(0f)] public float rayIntensity = 0.6f;
        }

        [SerializeField] private BranchSet[] _branches = new BranchSet[3];
        [SerializeField] private Light _sun;
        [SerializeField] private Material _stoneMaterial;
        [SerializeField] private Material _glowMaterial;
        [Tooltip("The reef's sky sphere: its part above the water's surface is tinted for each branch (dusk, full moon, dawn).")]
        [SerializeField] private Renderer _sky;
        [Tooltip("The water's surface seen from below: the sky through it (its Snell's window) takes the branch's sky.")]
        [SerializeField] private Renderer _surface;
        [Tooltip("The reef's light rays: tinted by the branch's light, faint or gone at night.")]
        [SerializeField] private Renderer _rays;
        [Tooltip("The water's depth fog in this scene (1 = as in the levels): low, so the reef keeps its colours.")]
        [SerializeField, Range(0f, 1f)] private float _fogScale = 0.3f;
        [Tooltip("Font of the words hovering over a circle.")]
        [SerializeField] private TMPro.TMP_FontAsset _labelFont;
        [Tooltip("How close (metres, across the sand) she must be for a circle's words to show.")]
        [SerializeField, Min(1f)] private float _labelDistance = 6f;

        [Header("Choosing")]
        [SerializeField, Min(0.5f)] private float _circleRadius = 2.2f;
        [Tooltip("How high above a stone still counts as resting on it.")]
        [SerializeField, Min(1f)] private float _columnHeight = 6f;
        [Tooltip("Seconds of holding still before the choice is made (the rim fills like a slow breath).")]
        [SerializeField, Min(0.5f)] private float _holdSeconds = 2.5f;
        [Tooltip("Above this speed, being in a circle doesn't count (swimming through isn't choosing).")]
        [SerializeField, Min(0.1f)] private float _stillSpeed = 2.5f;

        [Header("After")]
        [SerializeField, Min(0f)] private float _pauseAfterChoice = 1.5f;
        [Tooltip("Where she goes after every branch: the Realm of Maguayan, to offer the mutya.")]
        [SerializeField] private string _hubScene = GameConstants.Scenes.MAGUAYAN;
        [Tooltip("The mutya she receives (PF_Mutya: the orb, tinted with the mutya's colour).")]
        [SerializeField] private Mutya.MutyaOrb _mutyaPrefab;
        [Tooltip("The way out to Maguayan, opened once the mutya is in her hands (it calls Leave()). A WaterlinePortal lies dormant (scattered stones) until then and is opened; anything else is kept off and switched on.")]
        [SerializeField] private GameObject _exitPortal;
        [SerializeField, Min(0.05f)] private float _mutyaSize = 0.45f;
        [Tooltip("Size of the mutya floating over each platform before the choice.")]
        [SerializeField, Min(0.05f)] private float _platformMutyaSize = 0.8f;
        [Tooltip("The teleport light (PF_TeleportBeam, as in Maguayan's vortex): it rises round the chosen mutya.")]
        [SerializeField] private TeleportBeamVfx _teleportPrefab;
        [Tooltip("Seconds of the light in which the mutya swells and spins, before it goes to her hands.")]
        [SerializeField, Min(0f)] private float _vanishAt = 2.4f;

        [Header("Shots (lenses in mm, full frame)")]
        [Tooltip("The talking two-shot (her and the Sirena, medium, the arch behind them).")]
        [SerializeField, Range(18f, 135f)] private float _talkLens = 55f;
        [Tooltip("Each choice's pedestal, mutya and words.")]
        [SerializeField, Range(18f, 135f)] private float _choiceLens = 50f;
        [SerializeField, Min(0.5f)] private float _choiceShotSeconds = 2.8f;
        [Tooltip("The light on the chosen mutya, and the exit portal opening.")]
        [SerializeField, Range(18f, 135f)] private float _wideLens = 35f;
        [Tooltip("Seconds of the wide shot of the reef before the opening lines begin.")]
        [SerializeField, Min(0f)] private float _establishSeconds = 3f;
        [Tooltip("Metres between her and the Sirena when they talk.")]
        [SerializeField, Min(0.5f)] private float _sirenaGap = 1.7f;
        [Tooltip("How much lower than her the Sirena floats when they talk.")]
        [SerializeField] private float _sirenaDrop = -0.6f;
        [Tooltip("Metres of the pair the two-shot frames, from the top (a medium shot).")]
        [SerializeField, Min(0.5f)] private float _talkHeight = 1.8f;
        [Tooltip("Seconds the mutya takes to float into her hands.")]
        [SerializeField, Min(0.2f)] private float _receiveSeconds = 1.6f;

        [Header("Testing")]
        [Tooltip("-1 = the save decides. 0–2 = always play that branch (editor testing only).")]
        [SerializeField, Range(-1, 2)] private int _debugBranch = -1;
        [Tooltip("Branch 3 testing: show the secret circle even if the save doesn't allow it.")]
        [SerializeField] private bool _debugShowSecret;

        private enum Phase { Starting, Opening, Choosing, After, Free, Leaving }

        private Phase _phase = Phase.Starting;
        private BranchSet _set;
        private readonly List<ChoiceCircle> _circles = new List<ChoiceCircle>();
        private ChoiceCircle _inside;
        private float _held;

        // What floats over each circle: the mutya that choice would leave, and the words for it.
        private class Offer { public ChoiceCircle circle; public Transform mutya; public TMPro.TextMeshPro label; public float shown, words; }
        private readonly List<Offer> _offers = new List<Offer>();
        private Transform _receiving;
        private Offer _featured;   // the choice the camera is showing: its words show wherever she is

        // Who is filmed: the Sirena (where she waits, and her body's box), and her body's box.
        private CinemaShots _shots;
        private Coroutine _dolly;
        private Transform _sirena;
        private Vector3 _sirenaHome;
        private Quaternion _sirenaHomeRot;
        private Bounds _sirenaBody, _playerBody;   // relative to their pivots

        public BranchId Branch => _set != null ? _set.branch : BranchId.FirstCatch;

        private IEnumerator Start()
        {
            yield return null;   // let the managers and the save load first

            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            BranchId branch = PickBranch(save);
            _set = Find(branch);
            if (_set == null) { Debug.LogError($"[Waterline] No set for {branch}."); yield break; }

            foreach (BranchSet s in _branches) if (s != null && s.root != null) s.root.SetActive(s == _set);
            ApplyLight(_set);

            PlayerController player = PlayerController.Instance;
            _shots = new CinemaShots(transform);
            _sirena = _set.root != null ? _set.root.transform.Find("Sirena") : null;
            if (_sirena != null)
            {
                _sirenaHome = _sirena.position;
                _sirenaHomeRot = _sirena.rotation;
                _sirenaBody = Relative(_sirena);
            }
            if (player != null) _playerBody = Relative(player.transform);
            if (player != null && _set.spawn != null)
            {
                player.SetPosition(_set.spawn.position);
                player.transform.rotation = _set.spawn.rotation;
                player.SyncFacingToTransform();
            }

            bool secret = branch == BranchId.SunRise && (_debugShowSecret || BranchChoices.SecretAvailable(save));
            BuildCircles(secret);

            // The Sirena is already beside her when the scene opens, and they talk in a two-shot.
            if (_sirena != null && player != null)
            {
                StageTalk(out Vector3 at, out Quaternion facing, out Quaternion herFacing);
                _sirena.SetPositionAndRotation(at, facing);
                TurnPlayer(herFacing);
            }
            _phase = Phase.Opening;
            StartCoroutine(OpeningRoutine(branch, secret));
        }

        /// <summary>
        /// The opening: a few seconds of a wide shot (the reef, its arch and light rays, the surface above), which
        /// stays on the narration before anyone speaks; then the two-shot for the talk. Each shot holds a few
        /// seconds at least (<see cref="LineDirector"/>).
        /// </summary>
        private IEnumerator OpeningRoutine(BranchId branch, bool secret)
        {
            PlayerController.Instance?.SetMovementEnabled(false);
            List<DialogueLine> opening = BranchSceneScripts.Opening(branch, secret);
            int firstSpoken = opening.FindIndex(l => !l.isNarration);
            if (firstSpoken < 0) firstSpoken = opening.Count;
            var lines = new LineDirector(this, _shots, i => i < firstSpoken ? "wide" : "pair",
                                         kind => kind == "wide" ? WideShot() : CinemaShots.Once(TalkShot)) { MinHold = 3.5f };
            lines.Show("wide");
            yield return new WaitForSeconds(_establishSeconds);
            lines.Begin(DialogueManager.Instance);
            Say(opening, () =>
            {
                lines.End(false);   // the camera goes on to the choices
                PlayerController.Instance?.SetMovementEnabled(false);
                StartCoroutine(ShowChoices());
            });
        }

        /// <summary>The reef from behind and above the two of them: its arch and light rays, the surface above, drifting in.</summary>
        private IEnumerator WideShot()
        {
            PlayerController player = PlayerController.Instance;
            Vector3 pair = player != null ? player.transform.position : transform.position;
            if (_sirena != null) pair = (pair + _sirena.position) * 0.5f;
            Vector3 dir = CinemaShots.Flat(Backdrop - pair);
            Vector3 from = CinemaShots.Clear(pair, pair - dir * 12f + Vector3.up * 7f);
            Vector3 look = Backdrop + Vector3.up * 6f;
            yield return _shots.Move(from, from + dir * 3f, look, look, _wideLens * 0.7f, 10f);
        }

        /// <summary>
        /// The circles wake and the camera visits each in turn: its pedestal, the mutya floating over it and
        /// the words of the choice. Then the camera comes back to her and the card asks the question.
        /// </summary>
        private IEnumerator ShowChoices()
        {
            foreach (ChoiceCircle c in _circles) c.Show(ChoiceCircle.Look.Ready);
            // the Sirena goes back to where she waits (Branch 3: beside her own circle)
            if (_sirena != null) StartCoroutine(Glide(_sirena, _sirenaHome, _sirenaHomeRot, 3f));
            for (int i = 0; i < _offers.Count; i++)
            {
                Offer o = _offers[i];
                _featured = o;
                Transform marker = o.circle.transform.parent != null ? o.circle.transform.parent : o.circle.transform;
                // the pedestal, the mutya over it (1.5 m) and the words above (2.6 m, about 6 m across, facing the camera)
                Vector3 centre = marker.position + Vector3.up * 1.6f;
                // from the open sand outside, looking in toward the arch; a little to one side, then the other
                Vector3 dir = Quaternion.Euler(0f, i % 2 == 0 ? -12f : 12f, 0f) * CinemaShots.Flat(Backdrop - marker.position);
                CinemaShots.Frame(centre, 6.4f, 3.6f, dir, _choiceLens, 1.1f, 0f, -0.6f, out Vector3 pos, out Vector3 target);
                pos = CinemaShots.Clear(centre, pos);
                Vector3 closer = Vector3.Lerp(pos, centre, 0.12f);
                yield return Dolly(_shots.Move(pos, closer, target, target, _choiceLens, _choiceShotSeconds));
            }
            _featured = null;
            _shots.End();
            _phase = Phase.Choosing;
            PlayerController.Instance?.SetMovementEnabled(true);
            // The card comes when the choice does: a little of what's at stake, and the question, up until she chooses.
            Lalim.UI.ActToastUI.ShowUntilDismissed("", BranchSceneScripts.ActQuestion(_set.branch));
        }

        // ───────────────────────── staging and shots ─────────────────────────

        /// <summary>What the camera looks toward behind the people it films: the reef's arch, over the exit portal.</summary>
        private Vector3 Backdrop =>
            _exitPortal != null ? _exitPortal.transform.position + Vector3.up * 4f
            : _set != null && _set.spawn != null ? _set.spawn.position - _set.spawn.forward * 15f : transform.position;

        private static Bounds Relative(Transform t) => CinemaShots.Relative(t);
        private static Bounds At(Transform t, Bounds relative) => CinemaShots.At(t, relative);
        private static void TurnPlayer(Quaternion facing) => CinemaShots.TurnPlayer(facing);

        /// <summary>
        /// Where the Sirena comes to talk: beside her, side-on to a camera that looks past them at the arch, a
        /// little lower than her (the Sirena is twice her height, so their faces come closer together).
        /// </summary>
        private void StageTalk(out Vector3 sirenaAt, out Quaternion sirenaFacing, out Quaternion playerFacing) =>
            CinemaShots.Stage(PlayerController.Instance.transform.position, Backdrop, _sirenaGap, _sirenaDrop, true,
                              out sirenaAt, out sirenaFacing, out playerFacing);

        /// <summary>A medium two-shot of her and the Sirena, the arch behind them, room for the dialogue box below.</summary>
        private void TalkShot()
        {
            PlayerController player = PlayerController.Instance;
            if (player == null || _sirena == null || _shots == null) return;
            StopDolly();
            _shots.TwoShot(At(player.transform, _playerBody), At(_sirena, _sirenaBody), Backdrop, _talkLens, _talkHeight);
        }

        /// <summary>Runs a camera move, stopping any still running.</summary>
        private Coroutine Dolly(IEnumerator move)
        {
            StopDolly();
            _dolly = StartCoroutine(move);
            return _dolly;
        }

        private void StopDolly()
        {
            if (_dolly != null) StopCoroutine(_dolly);
            _dolly = null;
        }

        private void EndShots()
        {
            StopDolly();
            _shots?.End();
        }

        /// <summary>The Sirena swims to a place (turned along the way, then to <paramref name="facing"/>).</summary>
        private static IEnumerator Glide(Transform t, Vector3 to, Quaternion facing, float seconds)
        {
            Animator anim = t.GetComponentInChildren<Animator>();
            SetSwimming(anim, true);
            Vector3 from = t.position;
            Quaternion start = t.rotation;
            Quaternion along = (to - from).sqrMagnitude > 0.04f ? Quaternion.LookRotation(CinemaShots.Flat(to - from)) : facing;
            for (float k = 0f; k < 1f && t != null; k += Time.deltaTime / seconds)
            {
                t.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, k));
                t.rotation = k < 0.75f ? Quaternion.Slerp(start, along, Mathf.Clamp01(k * 4f)) : Quaternion.Slerp(along, facing, (k - 0.75f) / 0.25f);
                yield return null;
            }
            if (t != null) t.SetPositionAndRotation(to, facing);
            SetSwimming(anim, false);
        }

        private static void SetSwimming(Animator anim, bool on)
        {
            if (anim == null || anim.runtimeAnimatorController == null) return;
            foreach (AnimatorControllerParameter p in anim.parameters)
                if (p.name == "Swimming" && p.type == AnimatorControllerParameterType.Bool) { anim.SetBool(p.nameHash, on); return; }
        }

        private BranchId PickBranch(SaveData save)
        {
            if (_debugBranch >= 0 && Application.isEditor) return (BranchId)_debugBranch;
            BranchId? requested = BranchChoices.Requested;
            BranchChoices.Requested = null;
            if (requested.HasValue && !BranchChoices.IsChosen(save, requested.Value)) return requested.Value;
            BranchId? pending = BranchChoices.Pending(save);
            if (pending.HasValue) return pending.Value;
            Debug.LogWarning("[Waterline] No branch is pending in the save; playing the first one.");
            return BranchId.FirstCatch;
        }

        private BranchSet Find(BranchId branch)
        {
            foreach (BranchSet s in _branches) if (s != null && s.branch == branch) return s;
            return null;
        }

        private void ApplyLight(BranchSet set)
        {
            if (_sun != null)
            {
                _sun.color = set.sunColor;
                _sun.intensity = set.sunIntensity;
                _sun.transform.rotation = Quaternion.Euler(set.sunEuler);
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = set.ambient;
            RenderSettings.fogColor = set.waterColor;
            UnderwaterDepthFog.ZoneDensityScale = _fogScale;
            // From underwater the sky only shows through the surface's window; everything else is water,
            // and the water itself takes the sky's colour (set per branch).
            if (_sky != null)
            {
                var mpb = new MaterialPropertyBlock();
                _sky.GetPropertyBlock(mpb);
                mpb.SetColor("_WaterDeep", set.waterDeep);
                mpb.SetColor("_WaterShallow", set.waterShallow);
                // above the waterline the sphere is only glimpsed past the surface's edge: far water, like the surface's own fade
                mpb.SetColor("_Low", set.waterShallow);
                mpb.SetColor("_Mid", set.waterShallow);
                mpb.SetColor("_High", set.waterShallow);
                _sky.SetPropertyBlock(mpb);
            }
            if (_surface != null)
            {
                var mpb = new MaterialPropertyBlock();
                _surface.GetPropertyBlock(mpb);
                Color bright = set.waterShallow * 1.8f; bright.a = 1f;
                mpb.SetColor("_SkyColor", Color.Lerp(bright, set.skyMid, set.skyThroughSurface));   // the sky, softened by the water
                mpb.SetColor("_FadeColor", set.waterShallow);
                _surface.SetPropertyBlock(mpb);
            }
            if (_rays != null)
            {
                var mpb = new MaterialPropertyBlock();
                _rays.GetPropertyBlock(mpb);
                mpb.SetColor("_Color", set.rayColor);
                mpb.SetFloat("_Intensity", set.rayIntensity);
                _rays.SetPropertyBlock(mpb);
                _rays.enabled = set.rayIntensity > 0.001f;
            }

            // The branch's mood on top of the shared underwater grade: a runtime volume with its own
            // profile, so the levels' profile asset is never changed.
            var go = new GameObject("BranchGrade (runtime)");
            go.transform.SetParent(transform, false);
            var volume = go.AddComponent<UnityEngine.Rendering.Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            _grade = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
            var adjust = _grade.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true);
            adjust.postExposure.Override(set.exposure);
            adjust.colorFilter.Override(set.colorFilter);
            volume.sharedProfile = _grade;
        }

        private UnityEngine.Rendering.VolumeProfile _grade;

        private void OnDestroy()
        {
            if (_grade != null) Destroy(_grade);
            UnderwaterDepthFog.ZoneDensityScale = 1f;
        }

        private void BuildCircles(bool secret)
        {
            for (int i = 0; i < _set.circles.Length; i++)
            {
                Transform marker = _set.circles[i];
                if (marker == null) continue;
                SetReaction(marker, false);
                ChoiceCircle circle = ChoiceCircle.Create(marker, i, _circleRadius, _stoneMaterial, _glowMaterial, _set.circleLight);
                _circles.Add(circle);
                AddOffer(circle, marker, i);
            }
            if (_set.secretCircle != null)
            {
                SetReaction(_set.secretCircle, false);
                _set.secretCircle.gameObject.SetActive(secret);
                if (secret)
                {
                    ChoiceCircle c = ChoiceCircle.Create(_set.secretCircle, BranchChoices.Secret, _circleRadius, _stoneMaterial, _glowMaterial, _set.circleLight);
                    c.Faint = true;
                    _circles.Add(c);
                    AddOffer(c, _set.secretCircle, BranchChoices.Secret);
                }
            }
        }

        /// <summary>The mutya floating over a circle, and the choice's words above it (hidden until she is near).</summary>
        private void AddOffer(ChoiceCircle circle, Transform marker, int index)
        {
            var offer = new Offer { circle = circle };
            if (_mutyaPrefab != null)
            {
                offer.mutya = new GameObject("[Mutya]").transform;
                offer.mutya.SetParent(marker, false);
                offer.mutya.localPosition = Vector3.up * 1.5f;
                offer.mutya.localScale = Vector3.zero;
                Mutya.MutyaOrb orb = Instantiate(_mutyaPrefab, offer.mutya);
                orb.transform.localPosition = Vector3.zero;
                Mutya.MutyaOfferings.Info info = Mutya.MutyaOfferings.Of(_set.branch, index);
                orb.SetColour(info.colour, info.strength >= 0.99f ? 1f : 0.55f);
            }
            var words = new GameObject("ChoiceWords");
            words.transform.SetParent(marker, false);
            words.transform.localPosition = Vector3.up * 2.6f;
            var tmp = words.AddComponent<TMPro.TextMeshPro>();
            if (_labelFont != null) tmp.font = _labelFont;
            tmp.text = BranchSceneScripts.ChoiceLabel(_set.branch, index);
            tmp.fontSize = 4f;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.textWrappingMode = TMPro.TextWrappingModes.Normal;
            tmp.rectTransform.sizeDelta = new Vector2(6f, 2f);
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(10, 25, 45, 255);
            tmp.color = new Color(1f, 1f, 1f, 0f);
            offer.label = tmp;
            _offers.Add(offer);
        }

        private void TickOffers()
        {
            PlayerController player = PlayerController.Instance;
            bool talking = DialogueManager.Instance != null && DialogueManager.Instance.IsOpen;
            float dt = Time.deltaTime;
            foreach (Offer o in _offers)
            {
                if (o.mutya != null && o.mutya != _receiving)
                {
                    bool up = o.circle.Current == ChoiceCircle.Look.Ready || o.circle.Current == ChoiceCircle.Look.Chosen;
                    o.shown = Mathf.MoveTowards(o.shown, up ? 1f : 0f, dt * (up ? 0.8f : 0.6f));
                    float faint = o.circle.Faint && o.circle.Current == ChoiceCircle.Look.Ready ? 0.7f : 1f;
                    o.mutya.localScale = Vector3.one * (_platformMutyaSize * Mathf.SmoothStep(0f, 1f, o.shown) * faint);
                }
                bool near = false;
                if (player != null && _phase == Phase.Choosing && !talking && o.circle.Current == ChoiceCircle.Look.Ready)
                {
                    Vector3 d = player.transform.position - o.circle.transform.position; d.y = 0f;
                    near = d.magnitude <= _labelDistance;
                }
                if (o == _featured) near = true;   // the camera is showing this choice
                o.words = Mathf.MoveTowards(o.words, near ? 1f : 0f, dt * 2.5f);
                if (o.label != null)
                {
                    o.label.alpha = o.words;
                    o.label.enabled = o.words > 0.001f;
                    // Turned with the camera (like FaceCamera), so it always reads the right way round.
                    Camera cam = Camera.main;
                    if (o.label.enabled && cam != null) o.label.transform.rotation = cam.transform.rotation;
                }
            }
        }

        private static void SetReaction(Transform marker, bool on)
        {
            Transform reaction = marker.Find("Reaction");
            if (reaction != null) reaction.gameObject.SetActive(on);
        }

        private void Update()
        {
            TickOffers();
            if (_phase != Phase.Choosing) return;
            PlayerController player = PlayerController.Instance;
            if (player == null) return;
            if (DialogueManager.Instance != null && DialogueManager.Instance.IsOpen) return;

            Vector3 diver = player.transform.position;
            ChoiceCircle inside = null;
            foreach (ChoiceCircle c in _circles) if (c.Contains(diver, _columnHeight)) { inside = c; break; }
            if (inside != _inside) { _inside = inside; _held = 0f; }

            foreach (ChoiceCircle c in _circles) c.Hold = 0f;
            if (inside == null) return;

            // Resting fills the rim; swimming on through drains it again.
            bool still = player.Velocity.magnitude < _stillSpeed;
            _held = still ? _held + Time.deltaTime : Mathf.Max(0f, _held - Time.deltaTime * 2f);
            inside.Hold = Mathf.Clamp01(_held / _holdSeconds);
            if (_held >= _holdSeconds) Choose(inside);
        }

        private void Choose(ChoiceCircle chosen)
        {
            _phase = Phase.After;
            Lalim.UI.ActToastUI.Dismiss();   // the question is answered
            foreach (ChoiceCircle c in _circles)
            {
                c.Hold = 0f;
                c.Show(c == chosen ? ChoiceCircle.Look.Chosen : ChoiceCircle.Look.Gone);
            }
            SetReaction(chosen.transform.parent, true);

            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            BranchChoices.Set(save, _set.branch, chosen.Index);
            SaveManager.Instance?.AutoSave();   // a quit from here on doesn't ask again

            StartCoroutine(AfterRoutine(chosen.Index));
        }

        private IEnumerator AfterRoutine(int circle)
        {
            PlayerController.Instance?.SetMovementEnabled(false);
            // The Sirena swims over to her while the circle settles; they talk in the two-shot again.
            if (_sirena != null && PlayerController.Instance != null)
            {
                StageTalk(out Vector3 at, out Quaternion facing, out Quaternion herFacing);
                yield return Glide(_sirena, at, facing, Mathf.Max(1f, _pauseAfterChoice));
                TurnPlayer(herFacing);
            }
            else yield return new WaitForSeconds(_pauseAfterChoice);
            TalkShot();
            bool done = false;
            Say(BranchSceneScripts.After(_set.branch, circle), () => done = true);
            while (!done) yield return null;

            // Cutscene: the choice hardens into the mutya over her circle (or, without one, it rises before
            // her): the light of the deep road (the teleport light) rises round it...
            Transform holder = null;
            foreach (Offer o in _offers) if (o.circle.Index == circle && o.mutya != null) holder = o.mutya;
            if (holder == null) holder = ShowMutya(circle);
            if (holder != null)
            {
                LightShot(holder);
                yield return LightOnMutya(holder);
                // ...and it settles into her hands ("When the water settled, something ... lay in her palm").
                HandShot(holder);
                yield return Receive(holder);
                yield return new WaitForSeconds(0.5f);
            }
            TalkShot();
            done = false;
            Say(Mutya.MutyaDialogueScripts.Formed(_set.branch, circle), () => done = true);
            while (!done) yield return null;

            // She carries it to Maguayan herself, through the way out (the exit portal). From here a reload
            // starts in Maguayan, with the mutya waiting to be offered.
            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null) { save.lastSceneName = _hubScene; save.lastCheckpointId = null; }
            SaveManager.Instance?.AutoSave();
            if (_exitPortal != null)
            {
                _exitPortal.SetActive(true);
                // Cutscene: the Waterline's own portal; its scattered stones rise into the ring and the swirl opens.
                if (_exitPortal.TryGetComponent(out WaterlinePortal portal)) yield return PortalCutscene(portal);
            }
            else Debug.LogWarning("[Waterline] No exit portal assigned: nothing takes her to Maguayan yet (call Leave() from the portal).");
            EndShots();
            _phase = Phase.Free;
            ReadyToLeave = true;
            PlayerController.Instance?.SetMovementEnabled(true);
        }

        /// <summary>A wide shot of the chosen circle as the light rises round its mutya (she is in it too), pushing in.</summary>
        private void LightShot(Transform holder)
        {
            Vector3 foot = holder.parent != null ? holder.parent.position : holder.position + Vector3.down * 1.5f;
            var box = new Bounds(foot + Vector3.up * 2.8f, new Vector3(3.6f, 5.8f, 3.6f));
            if (PlayerController.Instance != null) box.Encapsulate(At(PlayerController.Instance.transform, _playerBody));
            CinemaShots.Frame(box, Backdrop - foot, _wideLens, 1.15f, 0f, -1.2f, out Vector3 pos, out Vector3 target);
            pos = CinemaShots.Clear(box.center, pos);
            // a slow push toward the mutya (never into the light)
            Dolly(_shots.Move(pos, Vector3.Lerp(pos, holder.position, 0.12f), target, Vector3.Lerp(target, holder.position, 0.5f), _wideLens, Mathf.Max(1f, _vanishAt)));
        }

        /// <summary>A medium shot of her and the mutya, side-on to the way it floats to her hands.</summary>
        private void HandShot(Transform holder)
        {
            PlayerController player = PlayerController.Instance;
            if (player == null) return;
            Bounds box = At(player.transform, _playerBody);
            box.Encapsulate(new Bounds(holder.position, Vector3.one * 0.8f));
            Vector3 toArch = CinemaShots.Flat(Backdrop - box.center);
            Vector3 travel = player.transform.position - holder.position; travel.y = 0f;
            Vector3 dir = toArch;
            if (travel.sqrMagnitude > 0.25f)
            {
                Vector3 across = Vector3.Cross(Vector3.up, travel.normalized);
                dir = Vector3.Dot(across, toArch) >= 0f ? across : -across;
                dir = Vector3.Slerp(dir, toArch, 0.3f);
            }
            CinemaShots.Frame(box, dir, _talkLens, 1.5f, 0f, -0.25f, out Vector3 pos, out Vector3 target);
            pos = CinemaShots.Clear(box.center, pos);
            StopDolly();
            _shots.Cut(pos, target, _talkLens);
        }

        /// <summary>
        /// The exit portal's whole opening, from in front of it: the scattered stones rise and close into the ring,
        /// and the swirl opens and turns, with the camera drifting in. Then the camera goes back to her.
        /// </summary>
        private IEnumerator PortalCutscene(WaterlinePortal portal)
        {
            Transform p = portal.transform;
            var box = new Bounds(p.position + Vector3.up * 2.1f, new Vector3(8f, 4.6f, 8f));
            // a little above the ring's middle, over the grass in front of it
            CinemaShots.Frame(box, -p.forward, _wideLens, 1.15f, 0f, 0.5f, out Vector3 pos, out Vector3 target);
            pos = CinemaShots.Clear(box.center, pos);
            Dolly(_shots.Move(pos, Vector3.Lerp(pos, box.center, 0.15f), target, target + Vector3.up * 0.3f, _wideLens, 9f));
            yield return new WaitForSeconds(0.6f);   // a breath on the still stones first
            portal.Open();
            while (!portal.IsOpen) yield return null;
            yield return new WaitForSeconds(2f);     // the swirl turning
        }

        /// <summary>
        /// The teleport light (as in Maguayan's vortex) rises round the chosen mutya over its circle; it swells and
        /// brightens inside the light, then the light plays out.
        /// </summary>
        private IEnumerator LightOnMutya(Transform holder)
        {
            if (_teleportPrefab == null) yield break;
            Vector3 foot = holder.parent != null ? holder.parent.position : holder.position + Vector3.down * 1.5f;
            TeleportBeamVfx beam = Instantiate(_teleportPrefab, foot, Quaternion.identity);
            beam.Play();
            Sfx.PlayAt(SfxCue.Teleport, holder.position);
            _receiving = holder;   // the offers no longer size it: the light does
            float size = holder.localScale.x > 0.01f ? holder.localScale.x : _platformMutyaSize;
            float swellUntil = Mathf.Min(_vanishAt, beam.Duration * 0.6f);
            for (float t = 0f; t < swellUntil && holder != null; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / swellUntil);
                holder.localScale = Vector3.one * size * Mathf.Lerp(1f, 1.35f, k);
                holder.Rotate(0f, Time.deltaTime * Mathf.Lerp(30f, 240f, k), 0f, Space.World);
                yield return null;
            }
            Destroy(beam.gameObject, Mathf.Max(0.1f, beam.Duration - swellUntil + 0.5f));
        }

        private Transform ShowMutya(int circle)
        {
            PlayerController player = PlayerController.Instance;
            if (_mutyaPrefab == null || player == null) return null;
            Transform diver = player.transform;
            Vector3 ahead = Vector3.ProjectOnPlane(diver.forward, Vector3.up).normalized;
            var holder = new GameObject("[Mutya]").transform;
            holder.position = diver.position + ahead * 1.4f + Vector3.up * 0.4f;
            Mutya.MutyaOrb orb = Instantiate(_mutyaPrefab, holder);
            orb.transform.localPosition = Vector3.zero;
            Mutya.MutyaOfferings.Info info = Mutya.MutyaOfferings.Of(_set.branch, circle);
            orb.SetColour(info.colour, info.strength >= 0.99f ? 1f : 0.55f);
            StartCoroutine(Grow(holder, 1.2f));
            return holder;
        }

        private IEnumerator Grow(Transform holder, float seconds)
        {
            for (float t = 0f; t < seconds && holder != null; t += Time.deltaTime)
            {
                holder.localScale = Vector3.one * (_mutyaSize * Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            if (holder != null) holder.localScale = Vector3.one * _mutyaSize;
        }

        private IEnumerator Receive(Transform holder)
        {
            _receiving = holder;
            holder.SetParent(null, true);
            PlayerController player = PlayerController.Instance;
            Vector3 from = holder.position;
            float size0 = holder.localScale.x;
            for (float t = 0f; t < 1f && holder != null; t += Time.deltaTime / _receiveSeconds)
            {
                Vector3 hands = player != null ? player.transform.position + Vector3.up * 0.1f : from;
                float k = Mathf.SmoothStep(0f, 1f, t);
                holder.position = Vector3.Lerp(from, hands, k);
                holder.localScale = Vector3.one * Mathf.Lerp(size0, _mutyaSize * 0.25f, k);
                yield return null;
            }
            if (holder != null) Destroy(holder.gameObject);
        }

        /// <summary>True once the mutya is in her hands: the exit portal may take her to Maguayan.</summary>
        public bool ReadyToLeave { get; private set; }

        /// <summary>Loads Maguayan (the exit portal calls this once <see cref="ReadyToLeave"/>; it plays its own light).</summary>
        public void Leave()
        {
            if (_phase == Phase.Leaving) return;
            _phase = Phase.Leaving;
            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            // Every branch goes back to Maguayan; the ending plays there after the third mutya (EndingFlow).
            string next = _hubScene;
            if (save != null)
            {
                save.lastSceneName = next;
                save.lastCheckpointId = null;
            }
            SaveManager.Instance?.AutoSave();
            SceneLoader.Ensure().LoadScene(next, true, true);
        }

        /// <summary>Plays lines with the player held still, then hands control back.</summary>
        private void Say(List<DialogueLine> lines, Action done)
        {
            PlayerController player = PlayerController.Instance;
            player?.SetMovementEnabled(false);
            if (DialogueManager.Instance == null) { player?.SetMovementEnabled(true); done?.Invoke(); return; }
            DialogueManager.Instance.StartDialogue(lines, () =>
            {
                if (_phase != Phase.After && _phase != Phase.Leaving) PlayerController.Instance?.SetMovementEnabled(true);
                done?.Invoke();
            });
        }

#if UNITY_EDITOR
        public void EditorSetup(BranchSet[] branches, Light sun, Material stone, Material glow, Mutya.MutyaOrb mutya = null, TeleportBeamVfx teleport = null,
                                Renderer sky = null, TMPro.TMP_FontAsset labelFont = null, float circleRadius = 0f, Renderer surface = null, Renderer rays = null,
                                GameObject exitPortal = null)
        {
            if (exitPortal != null) _exitPortal = exitPortal;
            if (sky != null) _sky = sky;
            if (surface != null) _surface = surface;
            if (rays != null) _rays = rays;
            if (labelFont != null) _labelFont = labelFont;
            if (circleRadius > 0f) _circleRadius = circleRadius;
            if (mutya != null) _mutyaPrefab = mutya;
            if (teleport != null) _teleportPrefab = teleport;
            _branches = branches;
            _sun = sun;
            _stoneMaterial = stone;
            _glowMaterial = glow;
        }

        /// <summary>Editor/testing: rest in a circle without swimming there.</summary>
        public bool DebugChoose(int circle)
        {
            if (_phase != Phase.Choosing) return false;
            foreach (ChoiceCircle c in _circles) if (c.Index == circle) { Choose(c); return true; }
            return false;
        }
#endif
    }
}
