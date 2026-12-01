# Tutorial — Implementation Plan

**Target scene:** `Assets/Lalim/Scenes/Tutorial/01_Tutorial.unity`
**Comes from:** `01_Cutscene` (`IntroCutsceneDirector._nextScene`) or the name input (`NameInputUI`)
**Exit scene:** `Assets/Lalim/Scenes/Others/TeleportScene/TeleportScene.unity` (the scene `[SceneSkipKey]` already points to)
**Status:** P0 done (2026-10-30): `TutorialGate`, the `AbilityBase` gate, the inventory gate and per-part HUD visibility (`HudPart`, `HudPartVisibility`, `HUDController.SetPartVisible / ShowOnly / RevealAll / GetPartRect`). **P1 done (2026-10-30):** `TutorialSpotlightUI`, `SirenaCoachUI`, `PF_SirenaCoachBox` (built by Tools ▸ Lalim ▸ Tutorial ▸ Build Sirena Box Prefab) placed in the tutorial scene, and `GlassSprites.Glow / GlowRounded`. **P2 done (2026-10-30):** `TutorialDirector`, `TutorialBeat` (Talk / Coach / Spotlight / WaitFor / Reveal / Do / Run), `TutorialScript` (opening beats and draft lines), `TutorialSirena`, the movement gate (`TutorialGate.MovementUnlocked`, read in `PlayerController`), and `TutorialSceneBuilder` (Tools ▸ Lalim ▸ Tutorial ▸ Build Tutorial Scene: `[Tutorial]` + opening shot, `Sirena_Tutorial` 26 m west, `ToxicWater` over the map, `[Pollution]` with Luzon's look, the player and `cp_spawn` 2.4 m above the seabed at the map's middle). Drain also pauses while the Sirena swims in (the player can't act yet). **P3 done (2026-10-30):** lessons 1–5 in `TutorialScript` (HP, movement, Surge, Riptide + swim bar, Spirit Sense + shells), each ending on the player's action by touch or keyboard, with a reminder every 12 s; skill toasts via `ActToastUI.Post(…, hold)` (1.5 s); `TutorialSpotlightUI.ShowUndimmed` for steps where the player is steering (4b, 4c); the Sirena follows the player between lessons; the Sirena box also advances with E / Enter; the Spirit Sense target (`SpiritSense_Target`, a shell) is placed 12 m ahead of the player at run time. **P4 done (2026-10-30):** lessons 6–9 (Tidebond with the dugong spawned behind the camera and swimming off afterwards via `TutorialDugongExit`; Seagrass Mend; Bubble Barrier; the Sirena's kit gift, a "RELIC RECEIVED" toast and the inventory), and §2.9: the kit is a Relic, Level 1's `04_WaterKit` step is gone from `Level1SceneBuilder` and `02_Luzon`, Amansinaya's and Haik's lines are rewritten, old saves re-sort their items by type, `LevelFlowDirector` quietly grants a missing kit, and P (`SceneSkipKey.Skipping`) marks the tutorial done and grants the kit. Changed from the plan: the kit's use goes in its **description** (the inventory shows `RelicLoadout.UseHint` only for equippable relics), and the **Sirena box steps aside while a full-screen window is open** (dialogue box, inventory, pause menu), so the inventory lesson gives its instruction before the inventory opens. **P5 done (2026-10-30):** checkpoints `cp_tut_0`–`cp_tut_6` (built by the scene builder from `TutorialScript.CheckpointSections`, triggers off, recorded by the director; `cp_spawn` and the two leftover Luzon checkpoints were renamed into the set), resume with each lesson's `Restores` (HUD parts, unlocks, the Sirena beside the player), a section restart if the player dies, the ending (`ClearWater`: toxic volume off, `PollutionDirector.MarkCleared`, every lock lifted, the full HUD back; then the farewell in the regular dialogue box and `LeaveTogether`), and the TeleportScene first visit carrying on from the tutorial (new `SirenaDialogueScripts.Greeting` / `DugongIntro`, copied into the scene's Sirena; greet delay 0.5 s). Changed from the plan: the water clears through `PollutionDirector.MarkCleared`, not a `ZoneCompletedEvent` (the progress tracker would warn about an unknown zone), and leaving **doesn't fade to black**: like every exit from a game scene, `SceneLoader` dissolves into the loading screen while the player is still swimming (a black fade first left TeleportScene black). Not exercised: the death restart (the HP floor keeps the player alive). **P6 done (2026-10-31):** distant whale calls (`[Tutorial]/WhaleCalls`, the Visayas clip and settings, via the scene builder); a fit check of all 45 Sirena box lines in the real box (three long lines shortened to fit two lines at 28–32 pt; reminders now say "the lit button"). BGM and ambience already come from the music library. Shot 22's wake bubbles: `SFX_Tutorial_WakeBubbles` ("Bubbles from the Deep" by SoundReality, Pixabay; 6 s) plays as the opening fades in (`TutorialDirector._wakeBubbles`, 0.6, wired by the scene builder). **Play-through:** `Tools ▸ Lalim ▸ Tutorial ▸ Auto Play-Through` plays the tutorial in play mode like an unhurried phone player (touch-button presses; reads each line at 0.5 s + 20 characters a second; reacts to each instruction after 0.8 s) and times every beat. First run to TeleportScene, no errors: **3:38** (opening and meeting 0:57, HP 5 s, movement 5 s, Surge 5 s, Riptide 28 s, Spirit Sense 15 s, Tidebond 23 s, Seagrass Mend 12 s, Bubble Barrier 15 s, kit gift 17 s, inventory 9 s, ending 31 s, loading 5 s). It found one bug, now fixed: lesson goals were placed straight ahead whatever lay there, and the lessons drift west (towards where the Sirena came from), so the Spirit Sense shell landed inside the west cliffs, unreachable. `TutorialDirector.OpenPointAhead` now places the Sirena's lead point and the shell only where there is seabed, open water on the way, 6 m inside the walls and within 40 m of the middle, turning towards the middle in 30° steps when blocked. Seen once, not reproduced: in one run the Sirena's arrival took 0.9 s instead of about 8 s. **Environment (2026-10-30):** the tutorial's environment is the Davis3D pack's own layout (identical to `Demo_HDPR`, `Demo_Standard` and the downloaded pack), a diorama open on most sides. The scene builder now closes it with `EdgeRocks` (32 cliffs ×2/×2.6 in a ring 8 m outside the playable area, plus boulders where a scan of 2,520 outward rays still found a gap; the last scan finds none), restores the water surface the pack lost (`WaterSurface`: a plane at y 18.7, facing down, the same flat downward quad as the pack's own `WaterPlane` in its FBX; the map's ceiling lowered to 17.5). It also uses the HDRP demo's clean water: fog (0.05, 0.70, 1.0) as the clean colour, and skybox ambient that the director keeps at 0.25 while polluted and raises to 1.5 as the water clears. The surface's material `M_TutorialWaterSurface` uses a new URP shader, `Lalim/Water Surface Underside`, matching the pack's Unreal trailer from below: the pack's `T_Water_N` ripples in three drifting layers (as its built-in-only "Water Pro" shader did), a bright Snell's window overhead fading to mirrored water at shallow angles, a ripple-broken sun, every colour taken from the live fog, so it is murky green while polluted and bright blue once clear. **Caustics (2026-10-31):** the moving light lines on the seabed. The pack's caustics live in its built-in-only shaders, so URP materials lost them; now `SeabedCaustics` (on the sun, added by the scene builder's `BuildCaustics`) draws the pack's `T_Caustics` + `T_CausticFlowMap` each frame with `Hidden/Lalim/Caustics Cookie` (three warped, drifting layers, the pack's (a + b) × c recipe) into a 512² half-float texture that the sun wears as its light cookie, tiled every 20 m. Between the lines the sunlight is ×0.65 and the lines reach about ×2.5, so the average stays the same. It lands on everything the sun lights (sand, rocks, bones, the diver), shadows stay dark, and it fades out over 1.5 s while the camera is inside the cave's shell. Runtime only: in edit mode the sun has no cookie. The water surface and caustics setup now lives in `UnderwaterSurfaceBuilder` (shared with Level 1); the tutorial builder calls it. **Fixes (2026-11-01):** the Sirena swims at 5.5 m/s (was 3; the diver swims at 5), here and in TeleportScene (`SirenaGuide` on `PF_Sirena`). At the cave's far end, a player who swam past the glow before the exit started was turned round towards it and carried about 10 m back down the tunnel while the scene dissolved; `LeaveTogether` now takes the tunnel's own direction (its last two route points) and keeps them swimming on.

**Changes 2026-10-31 (after play-testing):** no top-view opening (it fades in on the gameplay camera); new lesson order HP → Movement → Surge → Riptide → **Spirit Sense, which leads to the Sirena's lost Water Sampling Kit** (hidden at a random reachable spot 22–35 m away; `TutorialKitPickup` on `SpiritSense_Target`) → **Inventory** ("Tap to pickup" floats over the kit, RELIC RECEIVED, her gift talk, then the bag) → Tidebond → Seagrass Mend → Bubble Barrier → ending; checkpoints re-keyed (cp_tut_3 Spirit Sense, cp_tut_4 Tidebond, cp_tut_5 Seagrass Mend, cp_tut_6 Bubble Barrier). The dugong ("it", never she/he) stays through Seagrass Mend and leaves after it. Sirena lines name no keys (mobile); "stamina bar" for the swim bar and "stamina orbs" for the shells. The Sirena eases in and out of her swim (crossfades 0.8 / 1.2 s, gradual speed, banking, a 100°/s turn cap). The reef's 301 rocks, cliffs, arches, whale bones, chest and clams have MeshColliders (`BuildRockColliders`; checkpoints are moved clear of them). Sirena box drawn at 80%. Auto play-through of this order: 3:51, no errors. **Ending through a cave:** after Bubble Barrier the water clears and, after the farewell, a short version of Level 2's exit cave opens in the foot of the north cliff (`TutorialCave`, built by the scene builder): Level 2's entrance arch, its cave shell cut to the first ~70 m (`Models/Environment/Tutorial/TutorialCaveShell.asset`), the mouth rocks and the stalactites, crystals, coral and fish inside, all at 40% (about 27 m deep) and tilted up 15° to climb with the reef's ground. A boulder seals the mouth until the ending, then sinks into the sand (the Visayas rock-collapse rumble, bubbles, a shake), seen in a short camera shot; the deep road's glow lights the far end. The Sirena leads through open water to the mouth, then along a route down the middle of the bending passage, waiting whenever the player falls behind; reaching the far end saves the tutorial as done and goes on to TeleportScene. Reef rocks standing in the tunnel are switched off (remembered by the cave, put back on a rebuild) and the map's bounds reach its far end. Ending from cp_tut_5 tested: about 75 s. Leaving the tutorial also clears TeleportScene's `sirena_intro` flag, so the first visit (greeting, the dugong arriving at the arches) always plays, even on a reused save. Tidebond and Seagrass Mend share one act toast, "Dugong", as Tidebond starts; each still gets its own SKILL UNLOCKED. Layout checks are at 16:9 only (a mobile game). **Trying things out (2026-10-31):** SKILL UNLOCKED no longer follows straight on: after Movement the player swims about (20 m or 30 s), after Riptide they try Surge and Riptide (25 m or 30 s), they ride the dugong until they let go (a reminder after 20 s; it tires at 45 s), and they swim with the bubble until it pops (20 s). The pickup toast says "RELIC"; Seagrass Mend is the dugong's support ("tap the support card"). Sea life: `[MarineLife]` with Level 1's fish schools (reef fish, blue tang, clownfish, tuna) and a turtle and a stingray, and Level 2's cave fish swim (AmbientSwimmers). Full auto play-through from the start: 5:33, no errors. **Rock collision fixed (2026-10-31):** the diver could slip into rocks (open, often mirrored meshes with hollow insides) and sink through the sand from there. Rounded rocks (boulders, piles, flat and tall rocks, Level 2's massive rocks and stalactites; 647 pieces) now have solid convex colliders; cliffs, arches and the cave shell keep exact ones (103). `TutorialDirector.KeepAboveSand` lifts the diver back on top if they ever end up under the sand (not inside the cave). Tested: 16 rocks × swim and Surge, no overlap; dropped 3 m under the sand, back on top within a second.
**Scene prep (2026-10-30):** the tutorial scene now has `PF_DialogueSystem` and `PF_ToastSystem` (with Luzon's tweaks); the managers `PF_SaveManager`, `PF_InventoryManager`, `PF_RegionProgressTracker`, `PF_DDAManager` and `PF_AudioNavigationManager`; `PF_PlanktonParticles` and `PF_UnderwaterEffectsVolume`; `PF_MapBounds` fitted to this map (centre (-48.04, -6.81, -28.87), size 120 × 100 × 120); and `PF_GameCamera` in place of the old unlinked camera. The GameHUD is reset to the same changes Luzon has. §5 step 1 only has `PF_SirenaCoachBox` left to add.

### Scene state before this plan (2026-10-30)

The tutorial scene was stripped down to environment + player + HUD:

- **Removed:** `WasteSegregation_Zone`, `WaterSampling_Zone_01`, `WaterSampling_Zone_02`, `PF_Dugong`, `Checkpoints/cp_WasteSegregation`.
- **Kept:** `GameManager`, `ChallengeManager`, `InputManager`, `Main Camera`, `Player_final_final`, the environment (`Ground`, `Rocks`, `Plant`, `Clam`, `Rock`, `Funnel`, `GodRays`, `Lighting`, `Caustics`, `PostProcessing`, `Global Volume`, `Reflection Probe`), `EventSystem`, `GameHUD`, `[AbilitySystems]`, `Checkpoints` (`cp_spawn`, `cp_luzon_zone_b`, `cp_luzon_zone_b_2`), `[SceneSkipKey]`.
- **Not in the scene yet:** `PF_DialogueSystem`, `PF_QuestObjectiveUI`, `PollutionDirector`, any `ToxicWaterVolume`, any Sirena.

### Decisions (from the request, 2026-10-30)

| # | Decision |
|---|---|
| 1 | The player **starts floating in the middle of the map** and the scene fades in on them. |
| 2 | **Before the tutorial starts, the HUD is hidden** except the **pause button** (top right). No joystick, HP, stamina or quest box. |
| 3 | The **Sirena teaches the mechanics**. While she is teaching, her lines go in a **small Sirena box at the top left** (the "coach box"), in the quest box's place, not in the long dialogue box. Design: the reference image from 2026-10-30, see §3.3. |
| 4 | The **water is toxic for the whole tutorial** and looks like Luzon before it is cleansed. |
| 5 | **Each HUD element is taught on its own:** dark layer, the element lit and glowing above it, and a "Tap to use …" label beside it (see the two reference screenshots). |
| 6 | **Teaching order:** HP → movement → Surge → Riptide + swim stamina → Spirit Sense + shells → Tidebond (the dugong appears, then swims away) → Seagrass Mend → Bubble Barrier → Inventory. |
| 7 | **When the tutorial ends, the water clears** and the Sirena and player talk in the **regular dialogue box** (`DialogueManager`). |

### Answers to questions in the request

- **"They can also stop Riptide by what?"** Hold the Surge button again (0.6 s), or hold Shift on desktop (`AbilityController`, `SurgeRiptideButton`). The swim bar keeps whatever Riptide hadn't used yet.
- **Swim bar numbers, checked against the code:** 6 segments, starts full, never refills on its own. 1 surge = ⅓ segment, a 2-surge combo = ½, a 3-surge combo = 1 whole segment (`SwimStaminaPool`). Each whole segment pays for 10 s of Riptide. Your numbers match.
- **Shells (stamina orbs) are a different meter.** `PlayerStamina` has **4 shells**. A new game starts with 2, and a shell refills every 15 s. **Spirit Sense costs 1 shell** and **Tidebond costs 2**. Surge and Riptide never cost shells. The tutorial text has to keep the two apart: the **swim bar** (the line under HP) and the **shells** (the row under it).
- **Seagrass Mend** starts every level empty and fills over 40 s. It is unusable while both the player and the dugong are at full HP. Bubble Barrier starts half-charged and charges from swimming and from using other skills. **The tutorial will fill both itself** so the player isn't left waiting.

### Questions (all answered, 2026-10-30)

| # | Question | Default |
|---|---|---|
| Q1 | ~~Lying-down / getting-up animation~~ | **Answered: no lying down.** The player starts **floating** (the existing `Float` clip). |
| Q2 | Something to show in the inventory step | **Answered: the Sirena gives the Water Sampling Kit** right before the inventory step, and the player keeps it. See Q7. |
| Q3 | ~~"We meet again" in TeleportScene~~ | **Answered: the Sirena and the player travel to TeleportScene together.** Her first TeleportScene talk carries on from the tutorial, with no greeting (§2.8). |
| Q4 | Quitting mid-tutorial | **Answered: checkpoints** (§2.7). Quitting resumes at the last tutorial checkpoint. |
| Q5 | The one button visible at the start | **Answered: it is the pause button** (`Btn_Pause`, top right), not a settings button. It opens the pause menu as usual, and **Save works** (checkpoints, Q4). |
| Q6 | Sirena box frame art | **Answered: provided** and added as `Sprites/UI/Dialogue Boxes/Short Dialogue Box.png` (imported as a Sprite like `quest-textbox.png`; replaced 2026-10-31 by a narrower version, 1115 × 425). Its shell ornaments sit at the centre of the top and bottom edges, so it is **not** 9-sliced: the box keeps the art's 2.62 : 1 proportions (§3.3). |
| Q7 | Water Sampling Kit in Level 1 | **Answered: it moves to the tutorial and becomes a Relic.** The Sirena gives it in the tutorial and the player keeps it. Level 1 no longer gives it, and Amansinaya's and Haik's lines change to match (§2.9). |

---

## 0. The pattern

**One director, one script, many small beats.** A single `TutorialDirector` runs a list of beats in order. A beat is one of:

- **Talk**: a conversation in the full dialogue box (`DialogueManager.StartDialogue`).
- **Coach**: Sirena lines in the small Sirena box (§3.3). Play continues underneath.
- **Spotlight**: dark layer + one HUD element lit + "Tap to use X". The beat waits until the player does it.
- **Wait for**: a game condition, e.g. "swam 6 m", "3-surge combo done", "Riptide ended".
- **Reveal**: one more HUD element becomes visible and stays visible.
- **World**: fade, spawn or dismiss the dugong, clear the water.

Every beat ends on something the player does or on a condition in the game. Nothing ends on a timer, except the closing camera moves. The Level 1 quest framework (`LevelFlowDirector` / `ZoneQuest` / `QuestStep`) is **not** reused: the tutorial has no zones or quest box, and it is linear. It does reuse the systems those build on: `DialogueManager`, `LevelToxicity`, `PollutionDirector`, `EventBus`, `AbilityController` and `SaveManager.tutorialFlags`.

---

## 1. What already exists (reuse) vs. what's new

| Need | Reuse | New |
|---|---|---|
| Fade in / out | `ScreenFader.FadeIn/FadeOut` | — |
| Full conversations | `PF_DialogueSystem` → `DialogueManager.StartDialogue(lines, onComplete)`, `DialogueHUD` | add the prefab to the scene |
| Sirena model | `PF_Sirena` (has `Animator`, `SirenaGuide`) | `TutorialSirena` mover (swim-to, hover beside player, swim away). **Strip or disable `SirenaGuide`** on this instance, because it runs the TeleportScene arch logic. |
| Dugong | `PF_Dugong` (`DugongCompanion`, `DugongHealth`) | spawn for step 6, then `TutorialDugongExit` (swim away + destroy) |
| Hide HUD except the pause button | `HUDController` root `CanvasGroup`, vitals canvas | **`HUDController` reveal mask** (§2.3): per-element visibility |
| Toxic look | `PollutionDirector` (fog, grading, lights, reef tint), `ToxicWaterVolume`, `LevelToxicity`, `ToxicScreenEffect` | one `ZoneLook` (`tutorial_reef`) + one map-wide `ToxicWaterVolume` (Light) |
| Clearing the water | `PollutionDirector` tween on `ZoneCompletedEvent` | publish it with a tutorial zone ID that `RegionProgressTracker` ignores (§2.6) |
| Lock abilities until taught | `AbilityBase.CheckGameContext` → `NotAllowedHere` (lock icon) | `TutorialGate` static: `IsAllowed(AbilityId)` checked in `CheckGameContext` |
| Movement lock | `InputManager.SetInputEnabled` | — |
| Stamina / charge control | `PlayerStamina.RefillToFull`, `AbilityBase.RestoreFromSave(cooldown, charge)` | — |
| Spotlight overlay | glass look from `GlassSprites` + `HudPalette` | **`TutorialSpotlightUI`** (§3) |
| Small Sirena box | `Short Dialogue Box.png` frame; `PF_QuestObjectiveUI`'s slot, text styles and fonts; `sirena.png` portrait; the dialogue box's ▼ and typing | **`PF_SirenaCoachBox`** + **`SirenaCoachUI`** (§3.3) |
| Progress + resume | `SaveData.tutorialFlags`, `CheckpointManager` / `Checkpoint` (`lastCheckpointId`, `lastSceneName`) | `"tutorial_done"`; one checkpoint per tutorial section (§2.7) |

### New files

```
Scripts/Tutorial/TutorialDirector.cs        // runs the beats in order; owns the flow
Scripts/Tutorial/TutorialBeat.cs            // beat types (Talk, Coach, Spotlight, WaitFor, Reveal, World)
Scripts/Tutorial/TutorialScript.cs          // the lines + beat list (like SirenaDialogueScripts)
Scripts/Tutorial/TutorialGate.cs            // static: which abilities / HUD parts are unlocked
Scripts/Tutorial/TutorialSirena.cs          // Sirena movement: approach, hover beside player, leave
Scripts/Tutorial/TutorialDugongExit.cs      // dugong swims off and despawns
Scripts/UI/TutorialSpotlightUI.cs           // dark layer + lit element + glow + label
Scripts/UI/SirenaCoachUI.cs                 // the small Sirena box, top left
Prefabs/LevelFlow/PF_SirenaCoachBox.prefab  // its art + layout (edit the prefab, like PF_QuestObjectiveUI)
Sprites/UI/Dialogue Boxes/Short Dialogue Box.png // frame art (added 2026-10-30)
Scripts/Editor/TutorialSceneBuilder.cs      // one menu item that wires the scene (like IntroCutsceneBuilder)
```

---

## 2. Framework

### 2.1 `TutorialDirector` (new)

- `Start()`: if `tutorial_done` is set, skip straight to the exit. This handles a replay from save-slot selection.
- Otherwise run `TutorialScript.Beats` in order, as a coroutine.
- `GameManager` state stays `Exploring` the whole time, so abilities' own rules still apply. Locks come from `TutorialGate`.
- **HP floor:** while the tutorial runs, toxic drain can never take the player below **35% HP** (`PlayerHealth` clamp, or `LevelToxicity.Suppress(this)` once HP reaches the floor). The player cannot die in the tutorial.
- **Death/respawn fallback:** if the player dies anyway (e.g. a debug kill), `CheckpointManager` respawns them at the current tutorial checkpoint, and the section restarts from its first beat (§2.7).
- `[SceneSkipKey]` (P) still works. It sets `tutorial_done` before loading TeleportScene.

### 2.2 Opening (beats 0–3)

1. Scene loads on black. Player is at the map centre (around `(-48, seabed, -29)`; the ground bounds' centre). `cp_spawn` (checkpoint 0, §2.7) moves there too. The player is **floating** (`Float`), facing where the Sirena will come from.
2. Input is off (`InputManager.SetInputEnabled(false)`). The HUD reveal mask is **the pause button only**. The camera starts on a high-angle shot looking down at the player, then cranes back to the gameplay camera (shot 22 in `INTRO_CUTSCENE_SHOT_LIST.md`).
3. `ScreenFader.FadeIn` (about 2 s) on the floating player. There is no lying down and no getting up.
4. **Talk:** the player wonders what happened → the Sirena swims in from off-screen (`TutorialSirena.Approach`) → back-and-forth → she offers to teach. This uses the full dialogue box, because it is a conversation and not a lesson.

### 2.3 HUD reveal mask (change to `HUDController`)

Today `HUDController` shows or hides the **whole** HUD through one `CanvasGroup`, and vitals through their own groups. Add:

```csharp
public enum HudPart { Pause, Joystick, Health, SwimBar, Shells, Surge, SpiritSense, Tidebond, SeagrassMend, BubbleBarrier, Inventory, Relic, ActionButton }
public void SetPartVisible(HudPart part, bool visible);   // persists until changed
public void RevealAll();                                     // tutorial over / normal levels
public RectTransform GetPartRect(HudPart part);              // for the spotlight to frame
```

- Each part gets a `CanvasGroup`, like the vitals do. A hidden part has alpha 0 and doesn't block raycasts. A newly revealed part fades in (0.3 s).
- **Default is "all visible"**, so no other scene changes. Only `TutorialDirector` hides parts.
- `Btn_Pause` is a `HudPart` too, so it can stay visible on its own.
- `TouchLookArea` (camera drag) follows `Joystick`: no look-dragging before movement is taught.
- `GetPartRect` returns the element's **live** rect, so the spotlight follows Right-Handed Mode (`HudHandedness`) without any extra work.

### 2.4 Ability gate (`TutorialGate`, new)

- `static bool Active`; `static HashSet<AbilityId> Unlocked`; `static bool InventoryUnlocked`.
- `AbilityBase.CheckGameContext` gets one line: `if (TutorialGate.Active && !TutorialGate.Unlocked.Contains(Id)) return AbilityBlockReason.NotAllowedHere;`
- `InputManager`'s inventory trigger and the I key check `TutorialGate.InventoryUnlocked`.
- Cleared on scene unload (`RuntimeInitializeOnLoadMethod` reset, like `CalloutUI`), so later scenes are never locked.

### 2.5 Toxic water (Luzon look)

- Add a `PollutionDirector` with **one** `ZoneLook` (`tutorial_reef`) covering the map. Copy Luzon's polluted fog, grading, light and reef-tint values from `02_Luzon`'s `PollutionDirector`. Put the same `Lighting` lights in its `_lights`.
- Add **one `PF_ToxicWaterVolume`** (Severity **Light**) sized to the ground bounds (126 × 16 × 126 m). It drives HP drain, `ToxicScreenEffect` (the green vignette), the stamina regen penalty and the polluted music.
- `LevelToxicity.SetLevelDps(0.5f)`: the same rate as Level 1, fixed. DDA doesn't run here.
- Drain pauses while a Talk or Spotlight beat is up. Dialogue already does this. Spotlights call `LevelToxicity.Suppress(spotlight)`. Drain runs during the "now you try" parts, so HP visibly drops, which sets up Seagrass Mend.

### 2.6 Ending: the water clears (beat 10)

- Publish `ZoneCompletedEvent("tutorial_reef")`. `PollutionDirector` tweens the look from murky to clear. **Check first** that `RegionProgressTracker` doesn't record that ID into Luzon's progress. If it does, give `PollutionDirector` a public `ForceClear()` instead of publishing.
- Disable the `ToxicWaterVolume`. `ToxicScreenEffect` fades on its own when exposure ends.
- `TutorialGate.Active = false`; `HUDController.RevealAll()`; `SirenaCoachUI.Hide()`.
- **Talk** (regular dialogue box): the player reacts to the clear water. The Sirena says she will take them to the arches herself, then "Stay close."
- Set `tutorial_done`, clear the tutorial checkpoint (so a resume lands in TeleportScene), and save.
- **They leave together:** the Sirena swims off toward the map edge (`TutorialSirena.Lead`) with the player auto-swimming behind her (input off, `PlayerController` steered toward her) for about 3 s → `ScreenFader.FadeOut` → `SceneLoader.LoadScene(TeleportScene)`.

### 2.7 Checkpoints and resuming (Q4)

The tutorial uses the existing `Checkpoint` / `CheckpointManager`. Recording a checkpoint saves `lastCheckpointId` + `lastSceneName` and auto-saves, so quitting and loading the slot reopens `01_Tutorial` at that checkpoint. The checkpoints are **recorded by the director at section boundaries**, not by swimming into triggers, because the tutorial is a sequence rather than a route. Each one sits at the Sirena's spot for the section that starts there, so the player resumes beside her.

| Checkpoint | Recorded when | A resume starts at |
|---|---|---|
| `cp_tut_0` (was `cp_spawn`) | Scene start | The opening (§2.2), replayed in full |
| `cp_tut_1` | Opening talk ends | Beat 1, HP |
| `cp_tut_2` | Movement done (beat 2) | Beat 3, Surge |
| `cp_tut_3` | Riptide recharge done (beat 4c) | Beat 5, Spirit Sense |
| `cp_tut_4` | Spirit Sense done | Beat 6, Tidebond (the dugong is spawned again) |
| `cp_tut_5` | Dugong has left | Beat 7, Seagrass Mend |
| `cp_tut_6` | Bubble Barrier done | Beat 9, Inventory |

- **The checkpoint's `SectionId` is the beat to resume at.** On load, `TutorialDirector` does the job `LevelFlowDirector` does in the levels: `PlaceAtCheckpoint(save.lastCheckpointId)`, then `SettleResume(true)`, then rebuild the state for that section before the first beat runs:
  - HUD parts taught so far are revealed (`SetPartVisible`), with no fade;
  - `TutorialGate.Unlocked` holds every ability taught so far;
  - the Sirena is placed beside the checkpoint, and her box repeats the section's first line;
  - the water stays polluted. HP, shells, cooldowns and charges come back from the save (`PlayerVitals`), as in the levels.
- **Death** respawns at the current checkpoint (HP and shells full) and restarts that section.
- **On completion** the director clears `lastCheckpointId` and sets `lastSceneName = TeleportScene` before saving, so the slot never reopens a finished tutorial.

### 2.8 Arriving in TeleportScene together (Q3)

The Sirena and the player arrive together, so TeleportScene's first visit **carries on from the tutorial** instead of greeting:

- `SirenaGuide`'s first-visit branch (`sirena_intro` not set): the Sirena **starts beside the player at the arrival point** instead of floating in front of them to say hello. She leads to her place at the arches as she does now.
- `SirenaDialogueScripts`' first-visit lines: drop the greeting. Open with the arches ("These are the arches. Each one opens to a part of the sea."). Since the player met the dugong in the tutorial, it **comes back** rather than being introduced ("Remember her? She'll swim with you from now on."). It then follows as the companion, as it does now.
- Nothing changes for later visits (`sirena_cleared_{region}`).

### 2.9 The Water Sampling Kit moves to the tutorial (Q7)

**In the tutorial (beat 9):** the Sirena gives the kit in a short Talk, then a "Relic Received" toast plays (`ActToastUI`, the same toast `GrantItemStep` posts), then the inventory spotlight. Draft lines, moved from Amansinaya's:

- Sirena: "Before you go, take this. It reads the water's hidden moods: its sourness, its salt, its warmth."
- Player: "A water sampling kit… I'll keep it safe."
- Sirena: "The guardians' waters will need it. Let's put it somewhere safe."

**Data:**

- `Data/Items/07_WaterSampleKit.asset`: `itemType` **Relic** (was Tool). `description` becomes "Reads the water's pH, salinity and temperature. A gift from the Sirena." `regionOrigin` (Luzon) and `isKeyItem` (false) stay.
- It **isn't equippable**: `RelicLoadout.IsEquippable` stays a whitelist (Radiant Conch, Woven Net Fragment, Compass), so the inventory shows no Equip button and no HUD button appears. The detail panel only shows `RelicLoadout.UseHint` for equippable relics, so what it's for goes in its description: "…at the water stations. A gift from the Sirena." (done).
- **The water stations keep working unchanged**: `AreaStation`, `SamplePoint` and `ZoneTrigger` check `InventoryManager.HasItem(id)`, and that ignores the item type.

**Level 1 (`02_Luzon`):**

- Remove step `04_WaterKit` (`luzon_z1_kit`, the `GrantItemStep`) from zone 1, both in `Level1SceneBuilder` (z1Steps) and in the scene. The zone 1 "Quest Complete" toast lists rewards from its grant steps, so it drops the kit by itself.
- `Level1DialogueScripts`:
  - `AmansinayaTrashDone`: cut the three kit lines ("Take this…", "A water sampling kit…", "Waters beyond mine will need it…"). Bridge with: Amansinaya, "But first, finish what you started."
  - `AmansinayaClosing`: "That is what the kit is for. Let it see for you." becomes "The Sirena's kit can see what the eye cannot. Let it see for you."
  - `HaikQuest`: "Amansinaya gave me this kit…" becomes "The Sirena gave me this kit. Amansinaya said your waters are sick in ways I can't see."
  - Update the comments that say Amansinaya gives the kit: `Level1DialogueScripts`, `SegregationStep`, `CleanseZoneStep`, and `GrantItemStep`'s defaults.
- `LoadingFacts`: the kit fact moves from the Tool category to Relic.

**Saves and tests:**

- **Old saves keep the kit in the Tools list.** `InventoryManager.RestoreFromSave` re-sorts every saved ID into the bucket of its current `ItemData.itemType`, so the kit moves to Relics on load.
- **A Luzon safety grant:** if a player reaches Luzon without the kit (a save from before this change, or a debug path), `LevelFlowDirector` grants it silently on level load: no toast, no dialogue. `[SceneSkipKey]` in the tutorial grants it too.
- `Editor/Tests/RelicRewardTests`: "only the three Level 1 relics" now counts **Luzon key relics** (3). It was already failing before this change: the Visayas relics made the plain relic count 6. All 109 project edit-mode tests pass.
- `Editor/Level1SaveTools.Level1Tools`: remove the kit; the debug saves give it as a relic.

---

## 3. Tutorial UI (two new pieces)

Each piece is a singleton with its own `ScreenSpaceOverlay` canvas and a 1920×1080 `CanvasScaler`: the spotlight matches `GameHUD` (match 0.5) because it frames HUD elements; the Sirena box matches the long dialogue box and the act toast (match 0, width), so it keeps its distance from the toast at every aspect. Colours are `private static readonly Color` constants at the top of the file. Text goes through `DialogueManager.ResolveTokens` so `{player}` works. The two are built differently because they follow different families:

- **The spotlight has no art**, so it is **built at runtime**, like `CalloutUI`, `InventoryModalUI`, `ZoneBannerUI` and the minigame panels. It uses `GlassSprites` and `HudPalette` (the shared pieces 11 and 7 files use) and fonts from `HUDController.TitleFont` and `BodyFont`.
- **The Sirena box is sprite art**, like the quest box and the long dialogue box, so it is a **prefab** (`PF_SirenaCoachBox`) that the scene builder places. Art and layout changes then happen in the prefab, as with `PF_QuestObjectiveUI`.

### 3.1 Sorting order (fits the existing ladder)

```
GameHUD 0 · quest 5 · dialogue 10 · callout 40 · minigames 35–60 · HUD vitals / inventory 70
→ Spotlight dim 74 · lit element 75 · spotlight label 76 · Sirena box 77 · act toast 78 (tutorial only, §3.4)
· zone banner 80 · pause 100 · world prompt 500 · fader 32767
```

The pause menu (100) stays above the tutorial, so the pause button always works.

### 3.2 `TutorialSpotlightUI`

What it looks like (matches the two reference screenshots):

- **Dim:** full-screen `Image`, `new Color(0.01f, 0.05f, 0.08f, 0.6f)` (the same dim as `InventoryModalUI`), fading in over 0.25 s. It **blocks raycasts**, so only the lit element can be tapped.
- **Lit element:** the real HUD element is lifted above the dim by adding a nested `Canvas` (`overrideSorting = true`, `sortingOrder = 75`) and a `GraphicRaycaster`. Both are removed when the beat ends. The element doesn't move and stays the real, working button. The vitals already live on their own canvas (`[HUDVitals]`), and the same trick works there.
- **Glow:** a soft halo, `GlassSprites.Glow` (round buttons, 1.8× the button) or `GlassSprites.GlowRounded` (bars, 16 px around the bar so it doesn't wash over the bar beside it), tinted `HudPalette.ShellReady` at 75% alpha, pulsing 0.9 ↔ 1.08 scale over 1.2 s. It is drawn on the dim's canvas, so it sits over the dim and under the lit element. (A hard `Circle` read as a solid disc in testing, so the soft sprites were added to `GlassSprites`.)
- **Label:** `"Tap to use Tides"`-style text, BodyFont, 40 px, plain white (the dim gives the contrast, as in the reference; the project has no text-shadow piece), **beside** the element on the side facing the screen centre, or **above** an element in the middle of the screen (HP bar, swim bar, shells). It follows Right-Handed Mode by itself.
- **The pause button** is lifted above the dim too (no glow), so pause always works during a spotlight.
- **Several targets at once:** the swim bar and the Surge button for Riptide, the shells and the Spirit Sense button for its cost. All targets are lit and glow, but only one carries the label.
- API:
  ```csharp
  TutorialSpotlightUI.Show(HudPart target, string label, params HudPart[] alsoLight);
  TutorialSpotlightUI.Hide();
  ```
- **Two spotlights in a row** (same frame) are safe: the lifted canvas is removed immediately, not at the end of the frame.

### 3.3 `SirenaCoachUI` + `PF_SirenaCoachBox` (the small Sirena box)

**Design:** the reference image from 2026-10-30. It is **not** the long dialogue box: it is smaller, it sits in a corner, and play goes on under it.

Layout, top to bottom then left to right:

```
SirenaCoachBox            top-left, in QuestWidget's slot: anchor (0,1), pivot (0,1), at (40, -35); 640 × 244 at 1920 wide (the art's 2.62 : 1)
  Frame                   Image, Short Dialogue Box.png, Simple + preserveAspect (not sliced: the shell ornaments are centred on the top and bottom edges)
  Portrait                Image, Sprites/Characters/sirena.png, preserveAspect. Anchored to the frame's left edge,
                          taller than the frame and spilling out of its top-left (like the mock-up), so it is NOT inside a mask
  Name                    TMP "SIRENA": PlusJakartaSans-ExtraBold SDF Padded, 30, (0.204, 0.275, 0.431) — the quest box's Title style
  Line                    TMP: PlusJakartaSans-Medium SDF Padded, auto-size max 32, (0.086, 0.11, 0.165) — the quest box's Objective style; 2 lines max
  NextArrow (▼)           Image, the long dialogue box's ▼ (DialogueManager.TriangleSprite), (0.16, 0.32, 0.5, 0.9), 26 × 19.5, fades in 0.3 s and floats 5 px — bottom-right inside the frame
```

- **Position:** the top left is free in gameplay. The HP bar, swim bar and shells are bottom-centre, and the pause button is top-right. This is the slot the quest box uses in the levels; the quest box isn't in this scene. **With Right Handed Mode off** `HudHandedness` mirrors the whole HUD, the pause button included, to the top left, so the box **mirrors too**, to the top right (and slides in from the right). Found in testing: the plan first assumed only the bottom clusters mirror.
- **Text styles copy the quest box's** (name colour, body colour, both fonts, sizes), so the box reads as part of the same family as the quest box and the long dialogue box. The mock-up's typeface looks like Lato. The project uses Plus Jakarta Sans everywhere, so the box does too.
- **Text area:** the portrait covers the frame's left quarter, so the name and line start at about 30% of the width and stop before the right edge's curve, clear of the bottom shell ornament and the ▼.
- **Behaviour** (it borrows the long dialogue box's rules, but never pauses the game):
  - A line **types in** at the dialogue speed (1×). Tapping the box while it is typing finishes the line.
  - **▼ shows when a line has finished and another Sirena line follows in the same beat.** Tapping the box moves to the next line, like the dialogue box's ▼.
  - **The last line of a beat is the instruction** (e.g. "Hold it down to ride a Riptide."). It shows **no ▼** and stays until the player does the action. The beat ends it, not a tap.
  - **It steps aside while a full-screen window is open** (the dialogue box, the inventory, the pause menu), fading out in real time because those windows pause the game clock, and comes back when they close.
  - **Only the box takes taps.** The rest of the screen plays normally: no dim unless a Spotlight is up. While a Spotlight is up the box sits above the dim (77), so the instruction and the lit button are read together.
  - It slides in from the left and fades in (0.25 s) when the tutorial starts, and fades out at the end (§2.6).
- **API:** `SirenaCoachUI.Say(params string[] lines)` (shows the lines in order; the last one waits), `SirenaCoachUI.Hide()`, and the event `LineAdvanced` so beats can wait on "player read it".
- **No voice and no dialogue HUD** (Review / Auto / Speed / Pause): those buttons belong to the long dialogue box only.

### 3.4 Skill toasts (the act toast)

Each **skill** lesson is bracketed by the act toast (`PF_ToastSystem` / `ActToastUI`, top centre, the same toast as "ACT I" and "Quest Complete"). Design: the two reference images from 2026-10-30.

| When | Title line (bold caps) | Name line | Toast kind (sound) |
|---|---|---|---|
| The lesson starts, as its spotlight comes up | *(empty)* | the skill's name | `Act` (the act-title sting) |
| The lesson's last "Done when" is met | `SKILL UNLOCKED` | the skill's name | `Reward` (the reward sound) |

- **Which lessons:** only the skills, using these names:
  - **"Surge and Riptide"** (one toast pair for beats 3–4c, because they share a button). The name toast plays at the start of beat 3, and "SKILL UNLOCKED" plays after 4c.
  - **"Spirit Sense"** (beat 5), **"Tidebond"** (6), **"Seagrass Mend"** (7), **"Bubble Barrier"** (8).
  - HP, movement and the inventory aren't skills, so they get no toast. "Seagrass Mend" is still a placeholder name in the code (`SeagrassMendAbility`): when it's renamed, change it in `TutorialScript` too.
- **No new layout.** The toast already has a bold caps title above the name. The name-only toast passes an **empty** title (`""`): `ActToastUI` keeps the scene's text only when the title is `null`, so `""` really empties the line, and the name stays where it is in the "SKILL UNLOCKED" version (as in both images).
- **Shorter hold for skill toasts:** the act toast holds 3 s, plus 0.6 s panel fade-in, 1 s text fade-in and 1.2 s fade-out, about 5.8 s in all. Two back to back between lessons would be about 12 s. Add an optional hold to `ActToastUI.Enqueue / Post` (`float? hold = null`, null = the serialized 3 s), and give skill toasts **1.5 s** (about 4.3 s each). Levels keep 3 s.
- **Order:** the director waits until the "SKILL UNLOCKED" toast has finished (`ActToastUI.IsBusy` is false) before starting the next lesson, so its name toast never queues behind it. Toasts already wait while a dialogue is open, so a Talk beat never covers one.
- **The tutorial's toast copy** (done 2026-10-30): `_playOnStart` is **off**, so the Luzon act title ("ACT I / The Anomaly in the Shallows") the prefab carries never plays here. The canvas sorting is **78**, so the toast draws above the spotlight's dark layer (74–77) and below the zone banner (80) and pause (100). Both are tutorial-scene changes only; levels keep sorting 20.
- **Resume:** a checkpoint resume (§2.7) never replays the toasts of lessons already finished.

---

## 4. The beats

The Sirena line column goes in the small Sirena box (§3.3). It is placeholder copy, for a person to rewrite. A beat with two sentences shows them as two lines: the first gets ▼ (tap to continue) and the second is the instruction that waits. **Done when** = what advances the beat.

| # | Reveal (stays on) | Spotlight | Sirena coach line (draft) | Done when |
|---|---|---|---|---|
| 1 HP | Health | Health bar | "This is your life. The water here is sick, and it slowly hurts you." | Player taps the Sirena box (its ▼ is shown for this one) or the bar. Drain then runs, so HP visibly ticks down. |
| 2 Movement | Joystick (+ look area) | Joystick, label **"Drag to swim"** | "Drag here to swim. Follow me!" | Player swims 6 m. The Sirena moves to a spot ahead, and the beat ends on reaching her. |
| 3 Surge | Surge button | Surge, **"Tap to use Surge"** | "Tap for a quick burst of speed." | 1 surge. Then the coach says "Again, three times in a row!", and the beat ends on a 3-surge combo. |
| 4a Riptide | Swim bar | Surge + swim bar, **"Hold Surge for Riptide"** | "Hold it down to ride a Riptide. See the line under your life? Riptide drinks from it." | Riptide starts. |
| 4b Stop Riptide | — | Surge, **"Hold again to stop"** | "Hold again to let go." | Riptide ends (cancelled or ran out). |
| 4c Recharge | — | Swim bar (no dim, just the glow) | "Surges fill it back up: one surge, a third of a piece. Two in a row, half. Three in a row, a whole piece." | Player fills at least 1 whole segment. Before this beat, drain the bar to 4 segments so the fill is visible. |
| 5 Spirit Sense | Shells, Spirit Sense | Spirit Sense + shells, **"Tap to use Spirit Sense"** | "Spirit Sense shows you what's hidden. It costs one shell. Shells refill on their own." | Spirit Sense activates. The guiding light leads to a hidden object placed for this beat (a `HiddenObject` near the Sirena). |
| 6 Tidebond | Tidebond | Tidebond + shells, **"Tap to use Tidebond"** | "Call a friend! Tidebond costs two shells." | Player rides for 5 s, then a "Tap again to let go" spotlight, then dismount. **Before the beat:** spawn `PF_Dugong` out of view and `RefillToFull()` the shells. **After:** Talk-free coach line "She'll be back when you need her", and `TutorialDugongExit` swims the dugong off and despawns it. |
| 7 Seagrass Mend | Seagrass Mend card | Card, **"Tap to use Seagrass Mend"** | "When the card turns gold, it heals you." | Heal starts. **Before:** set the charge to full (`RestoreFromSave(0, 1)`) and make sure HP is below max (drain has done this; otherwise drop it to 70%). |
| 8 Bubble Barrier | Bubble Barrier | Barrier, **"Tap to use Bubble Barrier"** | "When it's full, a bubble keeps the sick water off you." | Barrier is up. Then the coach line "The water can't hurt you inside", and the beat waits 4 s with no dim so the vignette softening is visible. **Before:** fill the charge to 1. |
| 9 Inventory | Inventory | Inventory, **"Tap to open Inventory"** | "Your relics are kept here. Open it and take a look." | Inventory opens. The spotlight hides while it is open (the inventory is at 70, under the dim). Coach line: "Tap a card to read it. Tap × to close." Done when it closes. **Before:** a short Talk in which the Sirena gives the Water Sampling Kit, then a "Relic Received" toast (§2.9). The player keeps it. |
| 10 End | Everything (`RevealAll`) | — | — | The water clears (§2.6), then the regular-dialogue Talk, then TeleportScene. |

Rules for every beat:

- **No softlocks.** Each "Done when" also accepts the keyboard path (Shift / Q / F / R / G / I), and every forced state (charge, shells, bar) is set by the director right before it is needed.
- **Skill lessons (3–8) open and close with the act toast** (§3.4): the skill's name as the lesson starts, then "SKILL UNLOCKED" + name when it's done.
- **The spotlight hides the moment the action happens**, then the coach line confirms ("Nice!"), then a 0.8 s pause before the next beat.
- **Interrupted actions:** if the player wanders off or takes a long time, nothing fails. After 12 s the coach line repeats and the glow pulses harder.

---

## 5. Scene wiring (`TutorialSceneBuilder`, one menu item)

`Lalim/Setup/Build Tutorial Scene` does all of this, idempotently (it can run more than once):

1. Add `PF_DialogueSystem` and `PF_SirenaCoachBox` (if missing). Add `[Tutorial]` with `TutorialDirector`.
2. Add `PF_Sirena` as `Sirena_Tutorial`, off-screen behind the rocks. Disable its `SirenaGuide` and add `TutorialSirena`.
3. Add the `PollutionDirector` (§2.5) and one `PF_ToxicWaterVolume`.
4. Move the player and `cp_spawn` to the map centre. Rename `cp_spawn` to `cp_tut_0` and reuse `cp_luzon_zone_b` / `_b_2` as `cp_tut_2` / `cp_tut_4`. Add the others (§2.7) at each section's Sirena spot, with trigger colliders **off**: the director records them, not swimming through them.
5. Add the Spirit Sense target (`HiddenObject`), placed beside the Sirena's beat-5 spot.
6. Reference `PF_Dugong` from the director (as a prefab, not a scene instance).

Afterwards, run `graphify update .` and save the scene.

## 6. Order of work

| Phase | Work | Check |
|---|---|---|
| P0 | `HUDController` reveal mask + `TutorialGate` + `AbilityBase` hook | Normal levels unchanged: Luzon play-through, HUD and abilities as before |
| P1 | `TutorialSpotlightUI` + `SirenaCoachUI` + `PF_SirenaCoachBox` | Test scene: spotlight every `HudPart` in both hand modes, at 16:9 and 4:3; the Sirena box matches the mock-up, ▼ only when a line follows, and the portrait isn't clipped |
| P2 | `TutorialDirector`, beat types, opening (§2.2), toxic setup (§2.5) | Fade in on the floating player → first Talk plays; HUD shows only the pause button; HP drains |
| P3 | Beats 1–5; skill toasts (§3.4: optional hold on `ActToastUI.Enqueue / Post`) | Each beat can be completed by touch and by keyboard; "Surge and Riptide" and "Spirit Sense" toasts play name-only at the start and "SKILL UNLOCKED" at the end, never overlapping; the levels' toasts are unchanged |
| P4 | Beat 6 (dugong in and out), 7, 8, 9; the kit becomes a Relic and leaves Level 1 (§2.9) | Dugong despawns cleanly; Seagrass Mend card handles a missing dugong; kit shows under Relics with no Equip button; Luzon zone 1 plays without the kit step, and zone 2 stations accept the tutorial's kit; an old save's kit moves to Relics; tests pass |
| P5 | Checkpoints + resume (§2.7), ending (§2.6), save flag, scene skip, TeleportScene arrival (§2.8) | Quit and reload at every checkpoint: HUD, locks, shells and Sirena are restored. Water clears; they leave together; TeleportScene's Sirena carries on without a greeting |
| P6 | Copy pass on every Sirena line, SFX (shot-list Act 4 cues) | Full play-through in about 4 minutes |

Play-tests follow the usual routine: back up the save, compare it with `cmp` afterwards, and restore it. Run `AssetDatabase.Refresh` before entering play mode, and make no script edits during play.

## 7. Risks

- **Resuming mid-section:** the save can land between "checkpoint recorded" and "next beat started". Rebuild the state from the checkpoint's section only, never from whatever was on screen. Re-spawn the dugong if the resume lands at `cp_tut_4`. If the resume lands at `cp_tut_6` and the player doesn't own the kit yet, the kit Talk plays again.
- **`CheckpointManager.OnCheckpointReached` waits for `SettleResume`** only when a `LevelFlowDirector` exists. The tutorial has none, so `TutorialDirector` must call `SettleResume` itself on every load, fresh or resumed.
- **`RegionProgressTracker` and `tutorial_reef`:** a tutorial zone ID must never count toward Luzon's progress (§2.6).
- **`DugongHealth.Instance` going null mid-scene:** the Seagrass Mend card, `PlayerVitals` and `SeagrassMendAbility` are all null-guarded already. Check the card's HP bar hides rather than showing full.
- **Spotlight on a button inside `BottomRight_Cluster`:** the nested override canvas must not break the cluster's layout or `HudHandedness`'s saved positions. Add and remove the canvas; never reparent the button.
- **Pause during a spotlight:** the pause menu (100) draws over everything. On resume, the spotlight should still be up and the timer paused (use `PauseClock`).
- **Riptide beat 4c:** draining the swim bar to 4 segments needs a setter on `SwimStaminaPool`, or a short scripted Riptide. Add a small `SetSegments(float)` for the tutorial.

---

## UI checklist (for the two new pieces)

| Position | Line | Settled by |
|---|---|---|
| How the spotlight is built | Runtime singleton with its own overlay `Canvas` + `CanvasScaler` matching GameHUD; no prefab | Matches `CalloutUI`, `InventoryModalUI`, `ZoneBannerUI`, minigame panels (pieces without art) |
| How the Sirena box is built | Prefab `PF_SirenaCoachBox` with sprite art, `SirenaCoachUI` on its root | Matches `PF_QuestObjectiveUI` and `PF_DialogueSystem` (pieces with art); the design is sprite art |
| Sirena box frame | `Short Dialogue Box.png`, Simple + preserveAspect, 640 × 244; layout hand-tuned 2026-10-31 (text from x 216.5, portrait ×1.07). The line is a fixed 32 pt and shows at most 3 lines; a longer one scrolls vertically (drag or wheel) and follows the typing, like the long dialogue box. All 46 current lines fit in 3 | The provided art; its centred ornaments rule out slicing |
| Sirena box slot | Top-left, `QuestWidget`'s anchor/pivot/offset (0,1) / (0,1) / (40, -35); top-right when Right Handed Mode is off | The design (top left), the quest box's slot; `HudHandedness` moves pause to the top left |
| Sirena box scaling | `CanvasScaler` match 0 (width), like `PF_DialogueSystem` and `PF_ToastSystem` | At 0.5 (the quest box's) the box reached 41% of a 4:3 screen and touched the toast's name; at 0 it ends at 35.4% at every aspect |
| Sirena box text | Name: ExtraBold SDF Padded 30, (0.204, 0.275, 0.431). Line: Medium SDF Padded, auto-size ≤ 32, (0.086, 0.11, 0.165) | Quest box's Title and Objective; same colours as the design |
| Sirena portrait | `Sprites/Characters/sirena.png`, spilling out of the frame's top-left | The design; the existing dialogue portrait |
| ▼ | The long dialogue box's ▼: its sprite, colour, fade and float; only when another line follows; tap to advance | `DialogueManager`'s next indicator |
| Act toast | `PF_ToastSystem` as it is: empty title + name at a lesson's start, "SKILL UNLOCKED" + name when it's done; 1.5 s hold; sorting 78 in the tutorial | The design (two images, 2026-10-30); the existing toast's own title/name layout |
| Sorting | Dim 74 / lit 75 / label 76 / Sirena box 77 / toast 78: above vitals & inventory (70), below banner (80) & pause (100) | The existing order ladder (§3.1) |
| Spotlight glow surface | `GlassSprites.Glow` / `GlowRounded` (added to the shared piece) | Shared piece, used in 11 files; `Circle` read as a hard disc |
| Accent / glow colour | `HudPalette.ShellReady` | Shared palette, used in 7 files. Its colours are never copied as literals |
| Dim colour | `(0.01, 0.05, 0.08, 0.6)` as a named constant | Same value as the inventory's `Dim` |
| Spotlight label font | `HUDController.BodyFont` | How `CalloutUI` and the inventory get fonts |
| Text tokens | Every string through `DialogueManager.ResolveTokens` | `CalloutUI.Say` |
| Hide/show | `CanvasGroup` alpha, never `SetActive` on HUD elements | `HUDController` note (event subscriptions) |
| Handedness | Positions from the element's live rect, never hard-coded | `HudHandedness` |
| Lit element | The real button on a temporary override canvas; it is never duplicated or moved | Request: "focus button" |
| New copy | Every "Tap to use …" label and every Sirena line is draft copy for a person to rewrite | New copy |
