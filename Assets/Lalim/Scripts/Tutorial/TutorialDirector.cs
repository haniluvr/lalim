using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Lalim.Core;
using Lalim.Abilities;
using Lalim.Mechanics;
using Lalim.UI;

namespace Lalim.Tutorial
{
    /// <summary>
    /// Runs the tutorial (01_Tutorial; TUTORIAL_IMPLEMENTATION_PLAN): the beats in TutorialScript, in
    /// order, and the rules that hold for all of them:
    ///  - the HUD starts with only the pause button; lessons reveal the rest (HUDController parts);
    ///  - swimming, skills and the inventory stay locked until taught (TutorialGate);
    ///  - the water is toxic: a fixed drain, paused during conversations and spotlights, that can't
    ///    take the player below the HP floor, so nobody dies in the tutorial.
    /// A finished tutorial (tutorial_done) goes straight on to the teleport scene.
    /// </summary>
    public class TutorialDirector : MonoBehaviour
    {
        public const string DoneFlag = "tutorial_done";
        /// <summary>The tutorial's one pollution zone (PollutionDirector) — cleared at the end.</summary>
        public const string ZoneId = "tutorial_reef";

        public static TutorialDirector Instance { get; private set; }

        [SerializeField] private TutorialSirena _sirena;
        [Tooltip("The cave in the north cliff the ending leaves through (built by the scene builder).")]
        [SerializeField] private TutorialCave _cave;
        [Tooltip("The Sirena's lost kit (HiddenObject + TutorialKitPickup): Spirit Sense's light leads to it, then it is picked up.")]
        [SerializeField] private HiddenObject _spiritTarget;
        [Tooltip("PF_Dugong: spawned for the Tidebond lesson, then it swims away.")]
        [SerializeField] private GameObject _dugongPrefab;

        /// <summary>The relic the Sirena gives in the inventory lesson (plan §2.9).</summary>
        public const string KitId = "07_watersamplekit";
        public const string KitName = "Water Sampling Kit";

        [Header("Toxic water")]
        [Tooltip("HP per second while in the water and nothing is being shown (Level 1's rate).")]
        [SerializeField, Min(0f)] private float _levelDps = 0.5f;
        [Tooltip("Share of max HP the drain never goes below.")]
        [SerializeField, Range(0f, 1f)] private float _hpFloor = 0.35f;

        [Header("Ambient light (clean = the HDRP demo's: skybox at 1.5)")]
        [Tooltip("Skybox ambient while the water is polluted: dim.")]
        [SerializeField, Min(0f)] private float _pollutedAmbient = 0.25f;
        [SerializeField, Min(0f)] private float _cleanAmbient = 1.5f;
        [Tooltip("Seconds for the ambient to rise as the water clears (the pollution look takes about 8).")]
        [SerializeField, Min(0f)] private float _ambientFadeSeconds = 6f;

        [Header("Opening")]
        [SerializeField, Min(0f)] private float _fadeInSeconds = 2f;
        [Tooltip("Seconds of quiet floating after the fade, before the player speaks.")]
        [SerializeField, Min(0f)] private float _openingHold = 0.8f;
        [Tooltip("Shot 22's bubbles as the player wakes (INTRO_CUTSCENE_SHOT_LIST.md), played as the screen fades in.")]
        [SerializeField] private AudioClip _wakeBubbles;
        [SerializeField, Range(0f, 1f)] private float _wakeBubblesVolume = 0.6f;

        /// <summary>The beat running now (debugging and tests).</summary>
        public string CurrentBeat { get; private set; }

        public TutorialSirena Sirena => _sirena;

        /// <summary>True while a lesson lets the player swim about and try what they just learned.</summary>
        public bool FreeSwimming { get; set; }

        /// <summary>The cave the ending leaves through.</summary>
        public TutorialCave Cave => _cave;

        public HiddenObject SpiritTarget => _spiritTarget;

        /// <summary>The Sirena's lost kit: Spirit Sense's hidden target and the inventory lesson's pickup.</summary>
        public TutorialKitPickup Kit => _spiritTarget != null ? _spiritTarget.GetComponent<TutorialKitPickup>() : null;

        private readonly Dictionary<AbilityId, int> _uses = new Dictionary<AbilityId, int>();

        /// <summary>How many times <paramref name="ability"/> has been used since the tutorial began.</summary>
        public int Uses(AbilityId ability) => _uses.TryGetValue(ability, out int n) ? n : 0;

        private void OnAbilityActivated(AbilityActivatedEvent evt) => _uses[evt.Ability] = Uses(evt.Ability) + 1;

        /// <summary>Spawns the dugong behind the camera, out of sight; it follows the player as their companion.</summary>
        public DugongCompanion SpawnDugong()
        {
            if (DugongCompanion.Instance != null) return DugongCompanion.Instance;
            if (_dugongPrefab == null || PlayerController.Instance == null) return null;
            Transform player = PlayerController.Instance.transform;
            Vector3 back = Camera.main != null ? -Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized : -player.forward;
            Vector3 at = player.position + back * 8f + Vector3.down * 1f;
            GameObject go = Instantiate(_dugongPrefab, at, Quaternion.LookRotation(-back));
            return go.GetComponent<DugongCompanion>();
        }

        /// <summary>Gives the Water Sampling Kit (a relic) if the player doesn't have it yet. Returns true if it was given now.</summary>
        public static bool HasKit() =>
            Lalim.Inventory.InventoryManager.Instance != null && Lalim.Inventory.InventoryManager.Instance.HasItem(KitId);

        public static bool GrantKit()
        {
            Lalim.Inventory.InventoryManager inventory = Lalim.Inventory.InventoryManager.Instance;
            if (inventory == null || inventory.HasItem(KitId)) return false;
            return inventory.AddItem(KitId);
        }

        /// <summary>Marks the tutorial finished in the save (its flag; the kit is granted too).</summary>
        public static void MarkDone()
        {
            GrantKit();
            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null && !save.tutorialFlags.Contains(DoneFlag)) save.tutorialFlags.Add(DoneFlag);
        }

        /// <summary>A point <paramref name="height"/> m above the seabed under <paramref name="around"/> (cast from just above it, under the rock arches).</summary>
        public static Vector3 AboveSeabed(Vector3 around, float height)
        {
            var from = new Vector3(around.x, around.y + 3f, around.z);
            float y = Physics.Raycast(from, Vector3.down, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : around.y - height;
            return new Vector3(around.x, y + height, around.z);
        }

        private const float EdgeMargin = 6f;        // metres kept clear of the map's walls
        private const float MaxFromMiddle = 40f;    // lesson goals stay in the open middle of the reef
        private const float SwimClearance = 1.5f;   // the goal is checked at this height above the seabed (where the player swims)
        private static readonly float[] Turns = { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 120f, -120f, 150f, -150f, 180f };

        /// <summary>
        /// A goal about <paramref name="distance"/> m from <paramref name="from"/>, <paramref name="height"/> m above
        /// the seabed, as close to <paramref name="direction"/> as the reef allows: inside the map with a margin,
        /// near its middle, with seabed under it and open water on the way. If the direction is blocked, it turns
        /// towards the middle in 30° steps, so a lesson near an edge never hides its goal in the rocks.
        /// </summary>
        public static Vector3 OpenPointAhead(Vector3 from, Vector3 direction, float distance, float height, float maxFromMiddle = MaxFromMiddle)
        {
            Vector3 dir = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            dir.Normalize();
            UnderwaterBounds bounds = UnderwaterBounds.Instance;
            Vector3 middle = bounds != null ? bounds.Center : from;
            Vector3 toMiddle = Vector3.ProjectOnPlane(middle - from, Vector3.up);
            float towardsMiddle = Vector3.SignedAngle(dir, toMiddle, Vector3.up) >= 0f ? 1f : -1f;

            foreach (float turn in Turns)
            {
                Vector3 d = Quaternion.AngleAxis(turn * towardsMiddle, Vector3.up) * dir;
                if (TryOpenPoint(from, from + d * distance, height, bounds, middle, out Vector3 point, maxFromMiddle)) return point;
            }
            Vector3 fallback = toMiddle.sqrMagnitude > 0.01f ? toMiddle.normalized : dir;
            return AboveSeabed(from + fallback * distance, height);
        }

        /// <summary>
        /// A goal at a random spot <paramref name="minDistance"/>–<paramref name="maxDistance"/> m from
        /// <paramref name="from"/> that passes the same checks as <see cref="OpenPointAhead"/> (inside the
        /// map, near its middle, seabed under it, open water on the way). Falls back to a point ahead.
        /// </summary>
        public static Vector3 RandomOpenPoint(Vector3 from, float minDistance, float maxDistance, float height)
        {
            UnderwaterBounds bounds = UnderwaterBounds.Instance;
            Vector3 middle = bounds != null ? bounds.Center : from;
            for (int i = 0; i < 48; i++)
            {
                float angle = Random.Range(0f, 360f);
                float distance = Random.Range(minDistance, maxDistance);
                Vector3 d = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward;
                if (TryOpenPoint(from, from + d * distance, height, bounds, middle, out Vector3 point)) return point;
            }
            Vector3 toMiddle = Vector3.ProjectOnPlane(middle - from, Vector3.up);
            return OpenPointAhead(from, toMiddle.sqrMagnitude > 0.01f ? toMiddle : Vector3.forward, minDistance, height);
        }

        private static bool TryOpenPoint(Vector3 from, Vector3 around, float height, UnderwaterBounds bounds, Vector3 middle, out Vector3 point, float maxFromMiddle = MaxFromMiddle)
        {
            point = around;
            if (bounds != null)
            {
                Vector3 min = bounds.Min, max = bounds.Max;
                if (around.x < min.x + EdgeMargin || around.x > max.x - EdgeMargin ||
                    around.z < min.z + EdgeMargin || around.z > max.z - EdgeMargin) return false;
            }
            if (Vector3.ProjectOnPlane(around - middle, Vector3.up).magnitude > maxFromMiddle) return false;

            // Seabed under it (none means it's inside or beyond the rocks).
            if (!SolidHit(new Vector3(around.x, around.y + 3f, around.z), Vector3.down, 40f, 0f, out RaycastHit floor)) return false;
            point = floor.point + Vector3.up * height;

            // Open water from the player to where they'll swim.
            Vector3 swimTo = floor.point + Vector3.up * Mathf.Max(height, SwimClearance);
            Vector3 way = swimTo - from;
            return !SolidHit(from, way.normalized, Mathf.Max(0f, way.magnitude - 0.5f), 0.4f, out _);
        }

        /// <summary>The nearest solid hit along a ray (or sphere sweep), ignoring the player, the Sirena, the dugong and triggers.</summary>
        private static bool SolidHit(Vector3 origin, Vector3 dir, float distance, float radius, out RaycastHit nearest)
        {
            nearest = default;
            RaycastHit[] hits = radius > 0f
                ? Physics.SphereCastAll(origin, radius, dir, distance, ~0, QueryTriggerInteraction.Ignore)
                : Physics.RaycastAll(origin, dir, distance, ~0, QueryTriggerInteraction.Ignore);
            bool found = false;
            foreach (RaycastHit h in hits)
            {
                if (h.collider.GetComponentInParent<PlayerController>() != null ||
                    h.collider.GetComponentInParent<TutorialSirena>() != null ||
                    h.collider.GetComponentInParent<DugongCompanion>() != null) continue;
                if (h.distance <= 0f && radius > 0f) continue;   // already touching at the start (the seabed under the player)
                if (!found || h.distance < nearest.distance) { nearest = h; found = true; }
            }
            return found;
        }

        private void Awake() => Instance = this;

        private void OnEnable()
        {
            EventBus.Subscribe<DialogueStartedEvent>(OnDialogueStarted);
            EventBus.Subscribe<DialogueEndedEvent>(OnDialogueEnded);
            EventBus.Subscribe<AbilityActivatedEvent>(OnAbilityActivated);
            SceneSkipKey.Skipping += MarkDone;   // P skips the tutorial: it counts as done (§2.1)
            EventBus.Subscribe<PlayerRespawnedEvent>(OnPlayerRespawned);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<DialogueStartedEvent>(OnDialogueStarted);
            EventBus.Unsubscribe<DialogueEndedEvent>(OnDialogueEnded);
            EventBus.Unsubscribe<AbilityActivatedEvent>(OnAbilityActivated);
            SceneSkipKey.Skipping -= MarkDone;
            EventBus.Unsubscribe<PlayerRespawnedEvent>(OnPlayerRespawned);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            LevelToxicity.ReleaseAll();
            LevelToxicity.ClearLevelDps();
        }

        private List<TutorialBeat> _beats;
        private int _sectionStart;      // where the current checkpoint's section begins (a death restarts it)
        private Coroutine _running;

        private IEnumerator Start()
        {
            // Hide the HUD before the first frame shows it, then let every singleton (save,
            // inventory, checkpoints) finish its own Start, as LevelFlowDirector does.
            TutorialGate.Begin(gameObject.scene);
            if (HUDController.Instance != null) HUDController.Instance.ShowOnly(true, HudPart.Pause);
            SetAmbient(_pollutedAmbient);
            yield return null;

            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null && save.tutorialFlags.Contains(DoneFlag))
            {
                SceneLoader.Ensure().LoadScene(save.tutorialFlags.Contains(MaguayanArrival.ArrivalFlag)
                    ? GameConstants.Scenes.TELEPORT : GameConstants.Scenes.MAGUAYAN);
                yield break;
            }

            LevelToxicity.ReleaseAll();
            LevelToxicity.SetLevelDps(_levelDps);
            _beats = TutorialScript.Beats();

            int start = ResumeIndex(save);
            CheckpointManager.Instance?.SettleResume(start > 0);
            if (start > 0) yield return ResumeAt(start);
            _running = StartCoroutine(RunFrom(start));
        }

        private IEnumerator RunFrom(int index)
        {
            for (int i = index; i < _beats.Count; i++)
            {
                TutorialBeat beat = _beats[i];
                CurrentBeat = beat.Name;
                if (beat.CheckpointId != null)
                {
                    RecordCheckpoint(beat.CheckpointId);
                    _sectionStart = i + 1;
                    continue;
                }
                yield return beat.Play(this);
            }
            CurrentBeat = null;
        }

        // ─────────────────────────────────────────────
        // Checkpoints and resuming (plan §2.7)
        // ─────────────────────────────────────────────

        /// <summary>The beat to start at: after the saved tutorial checkpoint, or 0 for a fresh start.</summary>
        private int ResumeIndex(SaveData save)
        {
            if (save == null || save.lastSceneName != gameObject.scene.name || string.IsNullOrEmpty(save.lastCheckpointId)) return 0;
            for (int i = 0; i < _beats.Count; i++)
            {
                if (_beats[i].CheckpointId != save.lastCheckpointId) continue;
                if (CheckpointManager.Instance == null || !CheckpointManager.Instance.PlaceAtCheckpoint(save.lastCheckpointId)) return 0;
                return i + 1;
            }
            return 0;
        }

        /// <summary>
        /// Rebuilds what the lessons before <paramref name="index"/> left behind (unlocks, HUD parts,
        /// the Sirena at the player's side), then fades in. HP, shells, cooldowns and charges come
        /// back from the save on their own (PlayerVitals), as in the levels.
        /// </summary>
        private IEnumerator ResumeAt(int index)
        {
            _sectionStart = index;
            ScreenFader fader = ScreenFader.Instance;
            if (fader != null) yield return fader.FadeOut(0f);
            for (int i = 0; i < index; i++) _beats[i].ApplyRestore(this);
            if (_sirena != null) _sirena.PlaceBesidePlayer();
            if (CameraController.Instance != null) CameraController.Instance.SyncHeadingToPlayer();
            if (fader != null) yield return fader.FadeIn(_fadeInSeconds);
        }

        private void RecordCheckpoint(string id)
        {
            CheckpointManager manager = CheckpointManager.Instance;
            if (manager == null) return;
            foreach (Checkpoint cp in FindObjectsByType<Checkpoint>(FindObjectsInactive.Include))
                if (cp.CheckpointId == id) { manager.OnCheckpointReached(cp); return; }
            Debug.LogWarning($"[Tutorial] No checkpoint '{id}' in the scene (run Build Tutorial Scene).");
        }

        /// <summary>A death (it shouldn't happen: the HP floor) sends the player back to the checkpoint; the section starts again.</summary>
        private void OnPlayerRespawned(PlayerRespawnedEvent evt)
        {
            if (evt.IsResume || _beats == null || _running == null) return;
            StopCoroutine(_running);
            TutorialSpotlightUI.Hide();
            ReleaseAllDrainHolds();
            if (_sirena != null) _sirena.PlaceBesidePlayer();
            _running = StartCoroutine(RunFrom(_sectionStart));
        }

        private void ReleaseAllDrainHolds()
        {
            foreach (string reason in new[] { "spotlight", "arrival", "opening", "dialogue" }) SuppressDrain(reason, false);
        }

        // ─────────────────────────────────────────────
        // Ending (plan §2.6)
        // ─────────────────────────────────────────────

        /// <summary>
        /// The lessons are learned and the water clears: no more toxic volume or drain, the polluted
        /// look tweens to clean, every lock lifts and the whole HUD comes back.
        /// </summary>
        public void ClearWater()
        {
            Sfx.Play(SfxCue.ZoneCleansed);
            foreach (ToxicWaterVolume volume in FindObjectsByType<ToxicWaterVolume>(FindObjectsInactive.Exclude))
                if (volume.gameObject.scene == gameObject.scene) volume.gameObject.SetActive(false);
            LevelToxicity.ClearLevelDps();
            if (PollutionDirector.Instance != null) PollutionDirector.Instance.MarkCleared(ZoneId);
            StartCoroutine(FadeAmbient(_cleanAmbient, _ambientFadeSeconds));
            TutorialGate.End();
            SirenaCoachUI.Hide();
            if (HUDController.Instance != null) HUDController.Instance.RevealAll();
        }

        /// <summary>Lit by the sky, like the HDRP demo; the intensity is what changes between sick and clean water.</summary>
        private static void SetAmbient(float intensity)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            RenderSettings.ambientIntensity = intensity;
            DynamicGI.UpdateEnvironment();
        }

        private IEnumerator FadeAmbient(float to, float seconds)
        {
            // Ten steps a second: each one recomputes the ambient probe from the sky.
            const float step = 0.1f;
            float from = RenderSettings.ambientIntensity;
            for (float t = 0f; t < 1f; t += step / Mathf.Max(0.01f, seconds))
            {
                SetAmbient(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)));
                yield return new WaitForSeconds(step);
            }
            SetAmbient(to);
        }

        /// <summary>
        /// The way out (plan §2.6): the cave in the north cliff opens, seen in a short shot; the Sirena
        /// leads the player to it, waiting whenever they fall behind; once the player swims into the
        /// mouth, both go on to TeleportScene (<see cref="LeaveTogether"/>).
        /// </summary>
        public IEnumerator LeaveThroughCave(System.Func<List<DialogueLine>> afterOpening)
        {
            if (_cave == null || _sirena == null)
            {
                yield return LeaveTogether(Vector3.zero);
                yield break;
            }

            // The cave opens. The player watches; no input until the shot is over.
            CameraController cam = CameraController.Instance;
            InputManager.Instance?.SetInputEnabled(false);
            if (cam != null && _cave.Shot != null) cam.SetShot(_cave.Shot, snap: false);
            yield return PauseClock.Wait(CaveShotLead);
            yield return _cave.Open();
            yield return PauseClock.Wait(CaveShotHold);
            if (cam != null && cam.Shot == _cave.Shot) cam.ClearShot(snap: false);
            InputManager.Instance?.SetInputEnabled(true);
            yield return PauseClock.Wait(0.8f);
            if (afterOpening != null) yield return TutorialBeat.Talk("Follow me", afterOpening).Play(this);

            // She leads in short legs and waits for the player; at the mouth she waits for them to come close.
            _sirena.Following = false;
            PlayerController player = PlayerController.Instance;
            Vector3 mouth = _cave.MouthPoint;
            while (player != null && Flat(_sirena.transform.position - mouth) > 1f)
            {
                // Each leg through open water (round or over the rocks), so the player can swim it after her.
                Vector3 leg = mouth - _sirena.transform.position;
                Vector3 next = Flat(leg) > LeadLeg ? OpenPointAhead(_sirena.transform.position, leg, LeadLeg, LeadHeight, 60f) : mouth;
                yield return _sirena.SwimToRoutine(next);
                while (player != null && !_cave.Entered && Vector3.Distance(player.transform.position, _sirena.transform.position) > WaitForPlayer
                       && Flat(player.transform.position - mouth) > Flat(_sirena.transform.position - mouth))
                    yield return null;   // the player is behind her: she waits, turned to them
                if (_cave.Entered) break;
            }
            while (player != null && !_cave.Entered && Vector3.Distance(player.transform.position, mouth) > WaitForPlayer) yield return null;

            // Through the tunnel along its route (it bends), waiting for the player at each point.
            foreach (Vector3 point in _cave.Route)
            {
                if (_cave.Entered) break;
                yield return _sirena.SwimToRoutine(point);
                while (player != null && !_cave.Entered && Vector3.Distance(player.transform.position, _sirena.transform.position) > WaitForPlayer)
                    yield return null;
            }
            while (!_cave.Entered) yield return null;

            yield return LeaveTogether(_cave.InsidePoint, CaveOnward());
        }

        private const float CaveShotLead = 1.2f;    // seconds on the cave before it starts to open
        private const float CaveShotHold = 1.2f;    // seconds on the open cave before the camera returns
        private const float LeadLeg = 10f;          // metres she swims before checking the player is with her
        private const float LeadHeight = 2.5f;
        private const float WaitForPlayer = 8f;

        private static float Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up).magnitude;

        /// <summary>The way on into the tunnel: along its last stretch (the last two route points), flat.</summary>
        private Vector3 CaveOnward()
        {
            Vector3 previous = _cave.MouthPoint, last = _cave.MouthPoint;
            foreach (Vector3 point in _cave.Route) { previous = last; last = point; }
            Vector3 way = Vector3.ProjectOnPlane(last - previous, Vector3.up);
            return way.sqrMagnitude > 0.01f ? way.normalized : Vector3.zero;
        }

        /// <summary>
        /// Saves the tutorial as done (resuming that slot goes to the teleport scene), then the Sirena
        /// leads on and the player swims after her (into the cave, when <paramref name="towards"/> is set),
        /// still swimming as the scene dissolves into the loading screen (SceneLoader crossfades out of
        /// game scenes; never through black).
        /// </summary>
        /// <param name="onward">The way to keep swimming (the tunnel's own direction). When set, it is used
        /// instead of the way to <paramref name="towards"/>, which is behind a player who swam past it: turning
        /// them round there carried them back down the tunnel as the scene dissolved.</param>
        public IEnumerator LeaveTogether(Vector3 towards, Vector3 onward = default)
        {
            MarkDone();
            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null)
            {
                save.lastCheckpointId = null;
                save.lastSceneName = GameConstants.Scenes.MAGUAYAN;
                // Coming from the tutorial is always the first visit: the Realm of Maguayan's arrival talk, then
                // TeleportScene's greeting and the dugong arriving at the arches. A reused save may still carry the flags.
                save.tutorialFlags.Remove(MaguayanArrival.ArrivalFlag);
                save.tutorialFlags.Remove(SirenaGuide.IntroFlag);
                SaveManager.Instance.AutoSave();
            }

            PlayerController player = PlayerController.Instance;
            InputManager.Instance?.SetInputEnabled(false);
            if (HUDController.Instance != null) HUDController.Instance.SetSuppressed(this, true);
            Vector3 target = towards != Vector3.zero ? towards : (_sirena != null ? _sirena.transform.position : Vector3.zero);
            Vector3 way = player != null && target != Vector3.zero
                ? Vector3.ProjectOnPlane(target - player.transform.position, Vector3.up).normalized
                : Vector3.forward;
            if (onward.sqrMagnitude > 0.01f) way = Vector3.ProjectOnPlane(onward, Vector3.up).normalized;
            if (way.sqrMagnitude < 0.01f && player != null) way = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized;
            if (_sirena != null) _sirena.SwimTo(_sirena.transform.position + way * LeadOffDistance);
            if (player != null)
            {
                player.transform.rotation = Quaternion.LookRotation(way);
                player.SyncFacingToTransform();
                CameraController.Instance?.SyncHeadingToPlayer();
                player.SetFlow(this, way * FollowSpeed);   // carried along behind her
            }

            yield return PauseClock.Wait(LeaveSeconds);
            SceneLoader.Ensure().LoadScene(GameConstants.Scenes.MAGUAYAN);   // the flow keeps carrying them until the scene unloads
        }

        private const float LeadOffDistance = 25f;
        private const float FollowSpeed = 3.5f;
        private const float LeaveSeconds = 2.5f;

        private void Update()
        {
            // The HP floor: drain stops at it, so the tutorial can't kill the player.
            PlayerHealth health = PlayerHealth.Instance;
            SuppressDrain("hp floor", health != null && health.Current <= health.Max * _hpFloor);
            KeepAboveSand();
        }

        private const float SandCheckInterval = 0.2f;
        private const float BelowSandTolerance = 0.4f;
        private float _sandCheckAt;
        private Bounds? _caveBounds;

        /// <summary>
        /// A safety net: if the diver ever ends up under the reef's sand (slipped into a rock and sank
        /// through), lift them straight back on top. Not inside the cave, where the sand rises above
        /// the tunnel's path.
        /// </summary>
        private void KeepAboveSand()
        {
            if (Time.time < _sandCheckAt) return;
            _sandCheckAt = Time.time + SandCheckInterval;
            PlayerController player = PlayerController.Instance;
            if (player == null) return;
            var cc = player.GetComponent<CharacterController>();
            if (cc == null || !cc.enabled) return;

            Vector3 pos = player.transform.position;
            if (_cave != null)
            {
                if (_caveBounds == null)
                {
                    var b = new Bounds(_cave.transform.position, Vector3.zero);
                    foreach (Renderer r in _cave.GetComponentsInChildren<Renderer>(true)) b.Encapsulate(r.bounds);
                    _caveBounds = b;
                }
                if (_caveBounds.Value.Contains(pos)) return;
            }

            float sand = float.NaN;
            foreach (RaycastHit h in Physics.RaycastAll(new Vector3(pos.x, pos.y + 60f, pos.z), Vector3.down, 200f, ~0, QueryTriggerInteraction.Ignore))
                if (h.transform.root.name == "Ground" && (float.IsNaN(sand) || h.point.y > sand)) sand = h.point.y;
            if (float.IsNaN(sand)) return;

            float feet = pos.y + cc.center.y - cc.height * 0.5f;
            if (feet < sand - BelowSandTolerance)
            {
                player.SetPosition(new Vector3(pos.x, sand + 0.6f - (cc.center.y - cc.height * 0.5f), pos.z));
                Debug.Log($"[Tutorial] The diver was {sand - feet:0.0} m under the sand: lifted back on top.");
            }
        }

        /// <summary>Pauses (or resumes) the toxic drain for one reason; it runs only when no reason holds it.</summary>
        public void SuppressDrain(string reason, bool on)
        {
            string key = "tutorial:" + reason;
            if (on) LevelToxicity.Suppress(key);
            else LevelToxicity.Release(key);
        }

        /// <summary>Runs <paramref name="routine"/> with the drain paused: for moments the player only watches.</summary>
        public IEnumerator WithoutDrain(string reason, IEnumerator routine)
        {
            SuppressDrain(reason, true);
            try { if (routine != null) yield return routine; }
            finally { SuppressDrain(reason, false); }
        }

        private void OnDialogueStarted(DialogueStartedEvent evt) => SuppressDrain("dialogue", true);
        private void OnDialogueEnded(DialogueEndedEvent evt) => SuppressDrain("dialogue", false);

        // ─────────────────────────────────────────────
        // Opening (plan §2.2)
        // ─────────────────────────────────────────────

        /// <summary>
        /// Black, then a fade in on the player floating in the middle of the reef, in the gameplay
        /// camera behind them. The player faces where the Sirena will come from.
        /// </summary>
        public IEnumerator Opening()
        {
            SuppressDrain("opening", true);
            ScreenFader fader = ScreenFader.Instance;
            if (fader != null) yield return fader.FadeOut(0f);
            yield return null;   // after the player and camera have set their own starting heading

            CameraController cam = CameraController.Instance;
            PlayerController player = PlayerController.Instance;
            if (player != null && _sirena != null)
            {
                Vector3 toSirena = Vector3.ProjectOnPlane(_sirena.transform.position - player.transform.position, Vector3.up);
                if (toSirena.sqrMagnitude > 0.01f)
                {
                    player.transform.rotation = Quaternion.LookRotation(toSirena.normalized);
                    player.SyncFacingToTransform();
                    // Behind-the-back camera: the body copies the camera's heading, so turn that too.
                    if (cam != null) cam.SyncHeadingToPlayer();
                }
            }

            if (_wakeBubbles != null) GameAudio.PlayFlat(_wakeBubbles, _wakeBubblesVolume);
            if (fader != null) yield return fader.FadeIn(_fadeInSeconds);
            yield return PauseClock.Wait(_openingHold);
            SuppressDrain("opening", false);
        }

#if UNITY_EDITOR
        public void EditorSetup(TutorialSirena sirena, HiddenObject spiritTarget, GameObject dugongPrefab, AudioClip wakeBubbles)
        {
            _wakeBubbles = wakeBubbles;
            _sirena = sirena;
            _spiritTarget = spiritTarget;
            _dugongPrefab = dugongPrefab;
        }
#endif
    }
}
