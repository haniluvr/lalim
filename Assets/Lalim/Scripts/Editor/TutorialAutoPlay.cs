using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Lalim.Abilities;
using Lalim.Core;
using Lalim.Mechanics;
using Lalim.Tutorial;
using Lalim.UI;

namespace Lalim.EditorTools
{
    /// <summary>
    /// Plays the tutorial from its first beat to TeleportScene like an unhurried player on a phone,
    /// and times every beat (TUTORIAL_IMPLEMENTATION_PLAN P6: "full play-through in about 4 minutes").
    /// It presses what the HUD's touch controls press (joystick, Surge button down/up, ability
    /// buttons, the bag), reads each line before tapping on (0.5 s + 20 characters a second, after
    /// the line has typed) and reacts to each instruction after 0.8 s.
    ///
    /// Use: enter play mode in 01_Tutorial on a save without "tutorial_done", then
    /// Tools ▸ Lalim ▸ Tutorial ▸ Auto Play-Through. The timings go to the Console and to <see cref="Report"/>.
    /// </summary>
    public static class TutorialAutoPlay
    {
        private const float Reaction = 0.8f;
        private const float ReadBase = 0.5f;
        private const float ReadCharsPerSecond = 20f;
        private const float RideRiptideSeconds = 2f;
        private const float BrowseInventorySeconds = 3f;
        private const float GiveUpSeconds = 600f;

        public static bool Running { get; private set; }
        public static string Report => string.Join("\n", _log);

        private static readonly List<string> _log = new List<string>();
        private static readonly List<KeyValuePair<float, Action>> _queue = new List<KeyValuePair<float, Action>>();
        private static float _start, _beatStart, _readyAt;
        private static string _beat;
        private static object _actedOn;      // the coach's lines array + index already handled
        private static int _actedIndex = -1;
        private static string _dialogueLine;
        private static Vector3? _swimTo;
        private static float _inventoryOpenedAt = -1f;

        [MenuItem("Tools/Lalim/Tutorial/Auto Play-Through")]
        private static void Start()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[AutoPlay] Enter play mode in 01_Tutorial first."); return; }
            if (Running) return;
            _log.Clear();
            _queue.Clear();
            _start = _beatStart = Time.realtimeSinceStartup;
            _readyAt = 0f;
            _beat = null;
            _actedOn = null;
            _actedIndex = -1;
            _dialogueLine = null;
            _swimTo = null;
            _inventoryOpenedAt = -1f;
            _trail.Clear();
            Running = true;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayMode;
            SceneManager.activeSceneChanged += OnSceneChanged;
            Note("start in " + SceneManager.GetActiveScene().name);
        }

        [MenuItem("Tools/Lalim/Tutorial/Auto Play-Through", true)]
        private static bool CanStart() => EditorApplication.isPlaying && !Running;

        public static void Stop(string why)
        {
            if (!Running) return;
            Note("stop: " + why);
            Running = false;
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= OnPlayMode;
            SceneManager.activeSceneChanged -= OnSceneChanged;
            if (InputManager.Instance != null)
            {
                InputManager.Instance.SetMoveInput(Vector2.zero);
                InputManager.Instance.SetVerticalMoveInput(0f);
                InputManager.Instance.TriggerSurgeRiptideUp();
            }
            Debug.Log("[AutoPlay] Report\n" + Report);
        }

        private static void OnPlayMode(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.ExitingPlayMode) Stop("play mode ended");
        }

        private static void OnSceneChanged(Scene from, Scene to)
        {
            Note("scene → " + to.name);
            if (to.name == GameConstants.Scenes.TELEPORT) Stop("reached " + to.name);
        }

        private static void Note(string what)
        {
            float t = Time.realtimeSinceStartup - _start;
            string line = string.Format("{0,6:0.0}s  {1}", t, what);
            _log.Add(line);
            Debug.Log("[AutoPlay] " + line);
        }

        private static void Later(float delay, Action a) => _queue.Add(new KeyValuePair<float, Action>(Time.realtimeSinceStartup + delay, a));

        private static void Tick()
        {
            if (!Running) return;
            float now = Time.realtimeSinceStartup;
            if (now - _start > GiveUpSeconds) { Stop("gave up after " + GiveUpSeconds + " s"); return; }

            for (int i = _queue.Count - 1; i >= 0; i--)
            {
                if (_queue[i].Key > now) continue;
                Action a = _queue[i].Value;
                _queue.RemoveAt(i);
                try { a(); } catch (Exception e) { Note("action failed: " + e.Message); }
            }

            TutorialDirector director = UnityEngine.Object.FindFirstObjectByType<TutorialDirector>();
            if (director == null) return;   // loading out
            if (director.CurrentBeat != _beat)
            {
                if (_beat != null) Note(string.Format("  {0} took {1:0.0} s", _beat, now - _beatStart));
                _beat = director.CurrentBeat;
                _beatStart = now;
                if (_beat != null) Note("beat: " + _beat);
            }

            Swim(director);
            TapKitPrompt(director, now);
            if (now < _readyAt) return;

            if (Dialogue()) return;
            if (Inventory(now)) return;
            Coach(director, now);
        }

        // ── The long dialogue box: read, then tap on ──
        private static bool Dialogue()
        {
            DialogueManager dm = DialogueManager.Instance;
            if (dm == null || !dm.IsOpen) { _dialogueLine = null; return false; }
            if ((bool)Field(dm, "_isTyping")) return true;
            string text = CurrentDialogueText(dm);
            if (_dialogueLine != text)
            {
                _dialogueLine = text;
                _readyAt = Time.realtimeSinceStartup + ReadBase + (text?.Length ?? 0) / ReadCharsPerSecond;
                return true;
            }
            _dialogueLine = null;
            dm.DisplayNextSentence();
            _readyAt = Time.realtimeSinceStartup + 0.2f;
            return true;
        }

        private static string CurrentDialogueText(DialogueManager dm)
        {
            foreach (TMPro.TMP_Text t in dm.GetComponentsInChildren<TMPro.TMP_Text>())
                if (t.isActiveAndEnabled && t.text != null && t.text.Length > 12) return t.text;
            return "";
        }

        // ── The inventory lesson: look at the card a moment, then close ──
        private static bool Inventory(float now)
        {
            InventoryModalUI inv = InventoryModalUI.Instance;
            if (inv == null || !inv.IsOpen) { _inventoryOpenedAt = -1f; return false; }
            if (_inventoryOpenedAt < 0f) _inventoryOpenedAt = now;
            if (now - _inventoryOpenedAt >= BrowseInventorySeconds) { inv.Close(); Note("closed the inventory"); }
            return true;
        }

        // ── The Sirena box: read and tap on, or do what the last line asks ──
        private static void Coach(TutorialDirector director, float now)
        {
            SirenaCoachUI coach = SirenaCoachUI.Instance;
            if (coach == null) return;
            var lines = Field(coach, "_lines") as string[];
            int index = (int)Field(coach, "_index");
            if (lines == null || index < 0 || index >= lines.Length || coach.IsTyping) return;
            if (ReferenceEquals(lines, _actedOn) && index == _actedIndex) return;

            string line = lines[index];
            if (_actedOn == null || !ReferenceEquals(lines, _actedOn) || index != _actedIndex)
            {
                // First time this line has finished typing: read it (or react to it) first.
                if (!ReferenceEquals(_pending, lines) || _pendingIndex != index)
                {
                    _pending = lines;
                    _pendingIndex = index;
                    bool instruction = index == lines.Length - 1;
                    _readyAt = now + (instruction ? Reaction : ReadBase + line.Length / ReadCharsPerSecond);
                    return;
                }
            }
            _actedOn = lines;
            _actedIndex = index;

            if (index < lines.Length - 1) { coach.OnPointerClick(null); return; }
            Act(director, line);
        }

        private static object _pending;
        private static int _pendingIndex = -1;

        private static void Act(TutorialDirector director, string line)
        {
            string l = line.ToLowerInvariant();
            string beat = _beat ?? "";
            if (l.Contains("follow the light") || l.Contains("still there"))
            {
                if (l.Contains("still there")) Use(AbilityId.SpiritSense);
                return;   // Swim() heads for the shell
            }
            // The lines name no keys (a mobile game), so the lesson says which button "the lit button" is.
            if (beat.Contains("Surge"))
            {
                if (l.Contains("three")) { Tap(0f); Tap(0.4f); Tap(0.8f); Note("three Surges"); }
                else if (l.Contains("quick burst") || l.Contains("lit button")) { Tap(0f); Note("tap Surge"); }
                return;
            }
            if (beat.Contains("Riptide"))
            {
                if (l.Contains("ride a riptide") || l.Contains("hold the lit button down")) { Hold(0f); Note("hold for Riptide"); }
                else if (l.Contains("hold it again") || l.Contains("hold the button again")) { Hold(RideRiptideSeconds); Note("ride, then hold to stop"); }
                else if (l.Contains("three")) { Tap(0f); Tap(0.4f); Tap(0.8f); Note("three Surges"); }
                return;
            }
            if (beat.Contains("Spirit Sense") && (l.Contains("try it now") || l.Contains("lit button"))) { Use(AbilityId.SpiritSense); return; }
            if (beat.Contains("Tidebond") && l.Contains("ride it around"))
            {
                // Ride about for a while, then let go (as a player would, before she has to remind them).
                Later(8f, () => { AbilityBase t = AbilityController.Instance != null ? AbilityController.Instance.Get(AbilityId.Tidebond) : null; if (t != null && t.IsActive) Use(AbilityId.Tidebond); });
                return;
            }
            if (beat.Contains("Tidebond") && (l.Contains("try it") || l.Contains("lit button") || l.Contains("let go")))
            {
                AbilityBase t = AbilityController.Instance != null ? AbilityController.Instance.Get(AbilityId.Tidebond) : null;
                bool letGo = l.Contains("let go");
                if (t != null && t.IsActive != letGo) return;   // already in the state asked for
                Use(AbilityId.Tidebond);
                return;
            }
            if (beat.Contains("Seagrass Mend") && (l.Contains("support card") || l.Contains("tap it to heal"))) { Use(AbilityId.SeagrassMend); return; }
            if (beat.Contains("Bubble Barrier") && (l.Contains("try it") || l.Contains("lit button"))) { Use(AbilityId.BubbleBarrier); return; }
            if (beat.Contains("Inventory") && (l.Contains("close it with") || l.Contains("lit button")))
            {
                MethodInfo open = typeof(HUDController).GetMethod("OnInventoryButtonPressed", BindingFlags.Instance | BindingFlags.NonPublic);
                if (HUDController.Instance != null && open != null) { open.Invoke(HUDController.Instance, null); Note("open the inventory"); }
            }
            // Anything else ("Drag here to swim", "Nice!", "Like a fish!"): nothing to press; Swim() handles moving.
        }

        private static float _kitPromptSince = -1f;

        // The floating "Tap to pickup" prompt: tapped after the reaction delay once it is over the kit.
        private static void TapKitPrompt(TutorialDirector director, float now)
        {
            TutorialKitPickup kit = director.Kit;
            PlayerController player = PlayerController.Instance;
            bool shown = kit != null && kit.Offering && player != null && ReferenceEquals(player.CurrentInteractable, kit);
            if (!shown) { _kitPromptSince = -1f; return; }
            if (_kitPromptSince < 0f) { _kitPromptSince = now; return; }
            if (now - _kitPromptSince < Reaction) return;
            player.CurrentInteractable.Interact();
            Note("tap " + TutorialKitPickup.Prompt);
            _kitPromptSince = -1f;
        }

        private static void Use(AbilityId id)
        {
            if (AbilityController.Instance == null) return;
            AbilityController.Instance.RequestActivate(id);
            Note("press " + id);
        }

        private static void Tap(float delay)
        {
            Later(delay, () => InputManager.Instance.TriggerSurgeRiptideDown());
            Later(delay + 0.1f, () => InputManager.Instance.TriggerSurgeRiptideUp());
        }

        private static void Hold(float delay)
        {
            Later(delay, () => InputManager.Instance.TriggerSurgeRiptideDown());
            Later(delay + 0.85f, () => InputManager.Instance.TriggerSurgeRiptideUp());
        }

        // ── Swimming: towards the Sirena while she leads (lesson 2), towards the shell (lesson 5) ──
        private static void Swim(TutorialDirector director)
        {
            InputManager input = InputManager.Instance;
            PlayerController player = PlayerController.Instance;
            if (input == null || player == null) return;

            Vector3? target = null;
            float stopAt = 0f;
            if (_beat == "2 Movement" && director.Sirena != null)
            {
                target = director.Sirena.transform.position;
                stopAt = TutorialSpotlightUI.IsShowing ? 0f : 3f;
            }
            else if (_beat != null && _beat.Contains("End") && director.Cave != null && director.Cave.IsOpen && director.Sirena != null
                     && (DialogueManager.Instance == null || !DialogueManager.Instance.IsOpen))
            {
                // Follow her along the way she swam (open water), not straight at her; into the cave at the end.
                Vector3 her = director.Sirena.transform.position;
                if (_trail.Count == 0 || Vector3.Distance(_trail[_trail.Count - 1], her) > 1.5f) _trail.Add(her);
                while (_trail.Count > 1 && Vector3.Distance(player.transform.position, _trail[0]) < 2.5f) _trail.RemoveAt(0);
                bool inside = Vector3.Distance(her, director.Cave.InsidePoint) < 6f;
                target = inside && _trail.Count <= 2 ? director.Cave.InsidePoint : _trail[0];
                stopAt = 0f;
                if (!inside && _trail.Count <= 1 && Vector3.Distance(player.transform.position, her) < 4f) target = null;   // caught up: wait with her
            }
            else if (director.FreeSwimming)
            {
                // Trying it out: swim from one open spot to another, as a player exploring would.
                float now = Time.realtimeSinceStartup;
                if (_wander == null || Vector3.Distance(player.transform.position, _wander.Value) < 2.5f || now - _wanderSince > 8f)
                {
                    _wander = TutorialDirector.RandomOpenPoint(player.transform.position, 8f, 14f, 2.5f);
                    _wanderSince = now;
                }
                target = _wander;
                stopAt = 0f;
            }
            else if (_beat != null && _beat.Contains("Inventory") && director.Kit != null && director.Kit.Offering)
            {
                target = director.Kit.transform.position;
                stopAt = 1.2f;
            }
            else if (_beat != null && _beat.Contains("Spirit Sense") && director.SpiritTarget != null && IsSenseUsed())
            {
                target = director.SpiritTarget.transform.position;
                stopAt = 1.5f;
            }

            Vector3 to = target.HasValue ? target.Value - player.transform.position : Vector3.zero;
            Vector3 flat = Vector3.ProjectOnPlane(to, Vector3.up);
            bool go = target.HasValue && (flat.magnitude > stopAt || stopAt <= 0f);
            if (!go)
            {
                if (_swimTo.HasValue) { input.SetMoveInput(Vector2.zero); input.SetVerticalMoveInput(0f); _swimTo = null; }
                return;
            }
            _swimTo = target;
            input.SetTouchActive(true);
            if (flat.sqrMagnitude > 0.01f)
            {
                player.transform.rotation = Quaternion.LookRotation(flat.normalized);
                player.SyncFacingToTransform();
                if (CameraController.Instance != null) CameraController.Instance.SyncHeadingToPlayer();
            }
            input.SetMoveInput(new Vector2(0f, 1f));
            // Something solid just ahead? Swim up and over it, as a player would.
            bool blocked = false;
            Vector3 eye = player.transform.position + Vector3.up * 0.8f;
            foreach (RaycastHit h in Physics.SphereCastAll(eye, 0.5f, flat.sqrMagnitude > 0.01f ? flat.normalized : player.transform.forward, 2.5f, ~0, QueryTriggerInteraction.Ignore))
                if (h.transform.root != player.transform.root && h.transform.root.name != "Sirena_Tutorial") { blocked = true; break; }
            input.SetVerticalMoveInput(blocked ? 1f : Mathf.Clamp(to.y * 0.5f, -1f, 1f));
        }

        private static readonly List<Vector3> _trail = new List<Vector3>();
        private static Vector3? _wander;
        private static float _wanderSince;

        private static bool IsSenseUsed()
        {
            SirenaCoachUI coach = SirenaCoachUI.Instance;
            var lines = coach != null ? Field(coach, "_lines") as string[] : null;
            int index = coach != null ? (int)Field(coach, "_index") : -1;
            if (lines == null || index < 0 || index >= lines.Length) return false;
            string l = lines[index].ToLowerInvariant();
            return l.Contains("follow the light") || l.Contains("still there");
        }

        private static object Field(object o, string name)
        {
            for (Type t = o.GetType(); t != null; t = t.BaseType)
            {
                FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (f != null) return f.GetValue(o);
            }
            throw new MissingFieldException(o.GetType().Name, name);
        }
    }
}
