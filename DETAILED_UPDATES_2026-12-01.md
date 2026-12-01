# DETAILED UPDATES — 2026-12-01

**Branch:** `hym-test`
**Last commit (baseline):** `5422903` "docs: update commit references, links, and gitignore guidance" (2026-10-22), on top of `372643b` / `372d601` (the work covered by [DETAILED_UPDATES_2026-10-22.md](DETAILED_UPDATES_2026-10-22.md)).
**Covers:** every uncommitted change in the working tree from 2026-10-22 to 2026-12-01, in the order the work happened.
**Size (not counting `.meta` files), after the 2026-12-01 clean-up (§4.16):** 1,414 files added · 119 modified (115 project files plus `README.md`, `CHANGELOG.md`, `CONTRIBUTING.md` and `.gitignore`; 67 scripts: 2,799 insertions, 681 deletions) · 70 deleted (14 Bakunawa files, 56 removed in the clean-up). New code: 165 files, about 41,000 lines. Before the clean-up git listed 2,295 new entries: 1,426 project files and 869 AI-tool entries (`.claude/skills/` 598, `skills/` 269, `skills-lock.json`, and `blender-skills/`, a cloned repository that git counts as one), now git-ignored.

This file is for teammates and for AI assistants working on Lalim. It explains **what changed, why, where it lives, and how to work with it safely**. Read §1 and §2 before touching anything.

> **Status of Level 3 (Mindanao) as of 2026-12-01:** Zone 1 (Laguindingan) is built (reworked 2026-11-22 → 11-26). **Zone 2 (Hinatuan) is in testing.** **Zone 3 (City of Mati) is in revision:** it still runs the first-pass Quiet Dive and Tidegate Steering, and its exit tunnel and relics aren't built.

---

## Table of contents

1. [TL;DR](#1-tldr)
2. [⚠️ Read before you pull / commit](#2-️-read-before-you-pull--commit)
3. [Quick start](#3-quick-start)
4. [Timeline — earliest to latest](#4-timeline--earliest-to-latest)
5. [System guide (how the pieces fit)](#5-system-guide)
6. [Editor tools (Tools ▸ Lalim menu)](#6-editor-tools)
7. [Tests](#7-tests)
8. [File inventory — added / modified / deleted](#8-file-inventory)
9. [Rules & conventions for AI assistants and teammates](#9-rules--conventions)
10. [Known issues & open questions](#10-known-issues--open-questions)
11. [Footnotes](#11-footnotes)

---

## 1. TL;DR

- **New game opening — intro cutscene (`01_Cutscene`):**
  - A full Timeline cutscene: the prologue in the Realm of Maguayan (Lola's narration), the old vessel at golden hour, the cabin at night, the storm, and the player dragged under. About 163 s, 30+ Cinemachine cameras.
  - Every line goes through the game's dialogue box (Story Review, Auto, Speed, Pause), with a new **narration look** for Lola (`DialogueLine.isNarration`). A tap-driven Timeline waits on unread lines. A gear opens Settings mid-cutscene.
  - The player names herself in a **name modal over shot 4** (`CutsceneNameModal`), replacing `03_NameInput` in the New Game path.
  - Real assets: the vessel from `cutscene.blend` (scaled 1.8×, furnished cabin), Booty Bay islands, fishermen's bancas, birds, a stylized water shader, colour grades per act, lightning, rain, foam, CC0 storm audio. Rigged player (Mixamo) and rigged crew: Kian, Jazon and Kapitan Ariston (rigged in Blender).
- **Tutorial rebuilt (`01_Tutorial`):** the Sirena teaches every mechanic beat by beat (`TutorialDirector` + `TutorialScript`): HP → movement → Surge → Riptide → Spirit Sense (which finds her lost Water Sampling Kit) → inventory → Tidebond → Seagrass Mend → Bubble Barrier. A small **Sirena coach box** at the top left, **HUD spotlights** ("Tap to use Surge"), per-part HUD reveal, ability gates, toxic water that clears at the end, checkpoints, and an exit cave. An auto play-through tool times it (5:33 for the full run).
- **Water Sampling Kit is now a relic**, the Sirena's gift in the tutorial (Level 1 no longer gives it). Old saves re-sort their items. The **Compass is renamed Paraluman** (display name only).
- **The Realm of Maguayan (new hub scene, `Maguayan`):** the drowned city after the tutorial. Arrival talk, a guided swim into Maguayan's temple, the temple talk, the **Heart of the Sea (Laot)**, three **mutya offering bowls**, a swirling **portal** to the arches with a teleport-beam effect, swimming **residents** (sirena, syokoy), and a city that opens up on later visits.
- **The Waterline (new branch scene, `Waterline`):** after each island group she chooses by swimming into one of three identical **stone circles** (a fourth, secret one in Branch 3). The choice hardens into a **mutya** she offers in Maguayan. **8 endings** are resolved from the three choices (`EndingResolver`). The ending scene isn't built yet, so the game goes to the credits.
- **End credits scene (`Credits`):** an ABZÛ-style camera glide through a copy of Maguayan with timed cards and a roll. Also opened from the main menu.
- **Level 3 (Mindanao) built from scratch, then reworked twice:**
  - First pass (2026-11-02/03): six minigames, two dark syokoy mazes, the Pearl of Luminescence as a light, clean springs, spirit models (Yúmud, Tambanokano, Syokoy), and a dev auto-playthrough.
  - Look and sets (2026-11-19/21): Maguayan's light per zone, god-ray shafts, a re-exported environment with kit materials and colliders, and maze tunnels rescanned from the real meshes.
  - **Rework (2026-11-21):** Tambanokano moves to Zone 2 and Yúmud to Zone 3. **Zone 1** gets **Light the Tubod** and **River Mouth Run** (Bulalakaw guides and offers a Pull). **Zone 2** gets **Sunken Gongs** and **The Eclipse** (Tambanokano walks, hears gongs and climbs for the Moon). Syokoys roam like Pac-Man ghosts and bite.
  - Six of the minigames from the earlier passes are retired but still in the code.
- **Level 1/2 spirit models:** Manunubo (glowing glass tendrils), Bulalakaw, a new Bakunawa model with its own animations (the v1 and v2 Bakunawa models are **deleted**), and the Sirena. The Spirit Sense guide is now a sea-angel model.
- **Cinematography:** `CinemaShots` + `LineDirector` (lens in mm, held shots, cuts per line) for the Waterline, the temple, statue talks and the zone cleanse. `StatueDialogueRouter` grows by about 600 lines: giant framing, talks wherever a roaming spirit is, and a reach check.
- **Story bible (`Story/`):** plot outline, narration style, lore research, continuity check, and one file per character. Level 1 and 2 lines were rewritten with Lola's narration. Kataw teachers renamed (Camila, Roderick, Nanay Emcy, Enriko; the elder is Tatay Jose).
- **Graphics settings and phone performance:** device-based presets (`DeviceProfile`), Anti-Aliasing, Depth of Field, Low Power Mode (30 fps), Ultimate Quality, distance culling of far scenery, shadow trimming on phones, phone texture limits, lower URP render scales, and the depth-fog pass off unless used.
- **Shared 3-slot save modal** (Load from the menu, Save from the pause menu) with rename and delete. Saves gain `branchChoices` and `endingId`.
- **Water overhead and caustics** shared by the tutorial, Level 1, Maguayan and the main menu (`UnderwaterSurfaceBuilder`, `SeabedCaustics`).
- **13 new shaders** (plus the water's Shader Graph nodes) and **30 new test methods** (5 new test files). Cinemachine 3.1.7 was added. Three new scenes are in the build list: Maguayan, Waterline and Credits.

---

## 2. ⚠️ Read before you pull / commit

| # | Issue | What to do |
|---|---|---|
| 1 | **Nothing since 2026-10-22 is committed.** 1,414 new files, 119 modified, 70 deleted (after the clean-up). | Commit in reviewable pieces (cutscene, tutorial, Maguayan + Waterline, Level 3, settings/performance, docs), not one `git add .`. |
| 2 | **Very large binaries.** `Models/Environment/Mindanao/` 1.0 GB, `Models/Environment/Maguayan/` 669 MB, `Models/Cutscene/` 216 MB, `Models/Environment/Waterline/` 97 MB, `Audio/Cutscene/` 60 MB. | `.gitattributes` routes FBX, PNG, WAV and MP3 through Git LFS. Check your LFS storage quota before pushing. Generated mesh `.asset` files (86 in `Waterline/Dressing`, 11 in Mindanao) aren't LFS-routed. |
| 3 | **AI-tool folders at the repo root:** `.claude/skills/` (598 files), `skills/` (269), `blender-skills/` (592, a clone of `github.com/arjun988/blender-skills`), `skills-lock.json`. | Kept on disk (`.claude/skills/` supplies this project's Claude Code skills) and **git-ignored** since the 2026-12-01 clean-up. |
| 4 | **Personal and academic files at the root:** `Group67_ProjectAccomplishmentReport_LALIM.docx`, `MARQUEZ_CONTRIBUTION.docx`, `Reference/` (cabin and ship reference images), `MixamoUpload/Player_Mixamo_Upload.fbx`. | Kept on disk and **git-ignored** (`/*.docx`, `/Reference/`, `/MixamoUpload/`) since the clean-up. |
| 5 | **The Bakunawa v1 and v2 models are deleted** (`Models/Bakunawa/Bakunawa.fbx` with its materials and textures, all of `Models/Bakunawa_v2/`, and `PF_Bakunawa_v2_Model.prefab`). | The Oct 22 rule 26 ("keep v1 for reference") no longer applies. The new model is `Models/Bakunawa/Bakunawa_Scaled.fbx` with `AC_Bakunawa`; `PF_Bakunawa_Model.prefab` uses it. Nothing in the project still references the deleted files. |
| 6 | **`Assets/Davis3D/.../Demo_Standard.unity` had been heavily modified** (+96,936 / −15,689 lines, plus its lighting data and reflection probes), probably as a side effect of the tutorial environment work. | **Reverted** in the 2026-12-01 clean-up (scene, lighting data, probes and their `.meta` files restored; the new `Demo_StandardSettings.lighting` moved to the Trash). |
| 7 | **`Packages/manifest.json`** still has the local `com.coplaydev.unity-mcp` path, and now also `com.unity.cinemachine` 3.1.7 (with Splines). | Cinemachine is needed by the cutscene. Remove the MCP line before sharing, as before. |
| 8 | **The depth-fog Full Screen Pass is saved switched off** on both URP renderers. | By design: `UnderwaterDepthFog` switches it on only while an instance is enabled, so menus and the cutscene don't pay for it. Don't switch it back on in the asset. |
| 9 | **URP quality assets now render below full resolution:** Very Low 0.7, Low 0.75, Medium 0.85. | Part of the phone performance pass (§4.8). |
| 10 | **Line lists in scenes are only filled when empty** (`EditorFillIfEmpty`). | Rewritten lines in `Level1/2/3DialogueScripts`, `SirenaDialogueScripts` or `TutorialScript` won't show until the scene's list is cleared or refilled. |
| 11 | **Retired Level 3 games are still in the code and data:** Outfall Tracker, Silt Wake, Spring Unblocker and Blink Run (steps, pieces and DDA assets). | Leave them until Zones 2 and 3 are fully rebuilt (Spring Unblocker still ran in Zone 2 until its rebuild). Don't wire them into new content. |
| 12 | **Level 3's new relics aren't items yet:** the Agung of the Eclipse and Yúmud's Stillness. The Kataw Tangkal is a proposal. The Talawahig Stone was removed (2026-11-25). | Don't build features that assume they exist in the inventory. |
| 13 | **`03_NameInput` is no longer in the New Game path** (the cutscene's name modal replaced it) but is still in the build list. | Leave it until someone decides to remove it. |
| 14 | All baseline warnings from the earlier docs still apply. | See [Oct 4](DETAILED_UPDATES_2026-10-04.md) §2, [Oct 8](DETAILED_UPDATES_2026-10-08.md) §2 and [Oct 22](DETAILED_UPDATES_2026-10-22.md) §2. |

---

## 3. Quick start

**Full flow:** `Scenes/00_BootSequence/00_BootSequence.unity` → Play.
- Boot → Splash → Main Menu → New Game → **Intro cutscene** (name prompt at shot 4) → **Tutorial** → **Realm of Maguayan** → portal → Teleport arches → Level.
- **P** skips the cutscene, and in the tutorial marks it done (granting the kit).

**Jump to a zone safely:** **Tools ▸ Lalim ▸ Play From ▸ Level 1–3 · Zone 1–3**. Level 3 starts with the Visayas done and Moontide, the Kataw gift and the Pearl of Luminescence granted. **Restore My Save** after a crash.[^playfromzone]

**Play a scene directly:** `Scenes/Cutscene/01_Cutscene.unity`, `Scenes/Tutorial/01_Tutorial.unity`, `Scenes/Others/Maguayan/Maguayan.unity`, `Scenes/Others/Waterline/Waterline.unity`, `Scenes/Others/Credits/Credits.unity`.

**Watch the tutorial play itself:** **Tools ▸ Lalim ▸ Tutorial ▸ Auto Play-Through** (play mode).

**Run tests:** Window ▸ General ▸ Test Runner ▸ EditMode, filter `Lalim.Tests`.[^tests]

**Dev hotkeys:**

| Key | Action |
|---|---|
| P | Skip the cutscene / tutorial |
| F9 | Ability / vitals debug |
| F10 | Infinite stamina |
| F11 | Cycle difficulty |
| I | Inventory modal (ignored while typing in a text box) |
| 1 | Equipped relic (in the mazes: light or dim the Pearl) |

---

## 4. Timeline — earliest to latest

> Dates are approximate (from file dates and the plan documents). File paths are under `Assets/Lalim/` unless noted.

### 4.1 Mindanao groundwork and the Sirena at the arches (2026-10-23 → 10-24)

- **Mindanao world imported:** `Models/Environment/Mindanao/` (zone FBXs for Laguindingan, Hinatuan and City of Mati, the cave terrain, and labyrinth tunnels A and B) with `Materials/Mindanao/`.
- **`CaveDarkness`** (new): while rock is between the diver and the surface (a ray straight up hits a collider), the sun dims, the ambient drops and the water darkens. Under a skylight it comes back.
- **`Zone1GlowStones`** (new, **Tools ▸ Lalim ▸ Level 3 ▸ Build Zone 1 Glow Stones**): fluorescent pebble clusters along Laguindingan's sealed cavern walls.
- **The Sirena in TeleportScene:** `Models/Sirena/Sirena.fbx` + `AC_Sirena`, `PF_Sirena`, and **`SirenaSetupUtility`** (**Tools ▸ Lalim ▸ Teleport Scene ▸ Add Sirena And Dugong**). It places her, the dugong (inactive until she introduces it), her spots round the arches, a talk camera and the dialogue system. **`SirenaGuide`** runs the first visit (she carries on talking from the tutorial, swims to her place, and calls the dugong back) and later visits. `TeleportArchGate.EntryHeld` keeps open arches inert until her talk ends.
- **`DugongCompanion`** (+145): `SwimInAround` is the entrance when the Sirena calls it (it spirals in, circles the diver twice and settles at her side). `CircleAround` / `StopCircling` let a step send it to circle a spot.

### 4.2 Save slots and the intro cutscene blockout (2026-10-28 → 10-29)

- **Shared 3-slot save modal** (`SaveSlotsModalUI`, built by **`SaveSlotsModalBuilder`**, **Tools ▸ Lalim ▸ Abilities ▸ 8. Build Save Slots Modal**): one prefab, `Prefabs/UI/SaveSlotsModal.prefab`, in the Settings modal's look.
  - **Load mode** (main menu's Load Game) and **Save mode** (pause menu): each card shows name, region, zones and last-saved time, with **rename** (✎) and **delete** (🗑). New icons: `icon_rename`, `icon_delete`, `icon_close`.
  - Overwriting asks first. Deleting the last save leaves the modal open with every slot "Empty".
  - `SaveManager` gains `SanitizeName`, `FirstEmptySlot` and `RenameSlot`. A new game only claims a slot when the player saves.
  - `PauseModalUI` (−66) and `MainMenuUI` now use it. The pause menu's old picker is gone.
- **Intro cutscene blockout** (`IntroCutsceneBuilder`, **Tools ▸ Lalim ▸ Cutscene ▸ Build Intro Blockout**): placeholder sets, one CinemachineCamera per shot, `Timelines/Intro/IntroCutscene_Blockout.playable` (163 s), and the `IntroCutsceneDirector` that runs lines, holds, the title card and the end. Details in §4.5.
- **`CutsceneNameModal`:** the name prompt over shot 4. Confirm stays disabled until something is typed. It replaces `03_NameInput` in the New Game path: `MainMenuUI.OnNewGame` → `01_Cutscene` → `01_Tutorial`.
- **Dialogue system additions** (`DialogueManager` +212): `DialogueLine.isNarration` (no box or name, a soft shadow band, large white text, a white ▼), `BeginSession` / `EndSession` (one conversation across many calls, with Review, Auto and Speed kept), `SetBlocked`, and visible-letter counting that ignores rich-text tags (for *italic* Filipino words).

### 4.3 Tutorial rebuilt (2026-10-30 → 11-01)

Plan: `TUTORIAL_IMPLEMENTATION_PLAN.md` (phases P0–P6, all done).

- **Framework** (`Scripts/Tutorial/`):
  - **`TutorialDirector`**: runs the beats in order, with an HP floor so the player can't die, checkpoints `cp_tut_0`–`cp_tut_6`, resume, and a section restart.
  - **`TutorialBeat`**: the beat types (Talk, Coach, Spotlight, WaitFor, Reveal, Do, Run).
  - **`TutorialScript`**: the beat list and lines.
  - **`TutorialGate`**: swimming, abilities and the inventory work only once taught. Locked abilities show the lock icon. It switches itself off when the scene unloads.
  - **`TutorialSirena`**: eased swimming at 5.5 m/s, a float pose, eyes level with the player's.
  - **`TutorialDugongExit`**, **`TutorialKitPickup`**, and **`TutorialCave`** (the exit cave).
- **HUD in parts:** `HUDController` (+109) gains `SetPartVisible`, `ShowOnly`, `RevealAll` and `GetPartRect`, with **`HudPartVisibility`** on each part. Only the pause button shows at the start. `AbilityButtonUI`, `InteractActionButton` and `RiptideTimerUI` fade with their part.
- **Tutorial UI:**
  - **`TutorialSpotlightUI`**: the screen dims, one real HUD element stays lit and glowing, with a "Tap to use …" label. Only the lit element takes taps.
  - **`SirenaCoachUI`** + `PF_SirenaCoachBox` (built by **`SirenaCoachBoxBuilder`**, art `Short Dialogue Box.png`): the Sirena's teaching lines at the top left while play goes on. It steps aside while a full-screen window is open.
  - **`ActToastUI.Post(…, hold)`** gives the shorter skill toasts.
  - **`GlassSprites.Glow` / `GlowRounded`**.
- **Lesson order** (changed 2026-10-31 after play-testing): HP → Movement → Surge → Riptide → **Spirit Sense, which finds the Sirena's lost Water Sampling Kit** (hidden 22–35 m away) → Inventory → Tidebond → Seagrass Mend → Bubble Barrier → ending. The player gets time to try each skill before SKILL UNLOCKED shows.
- **The kit moves to the tutorial:** `07_WaterSampleKit` becomes a Relic (`itemType` 0, "A gift from the Sirena"). Level 1's `04_WaterKit` step is removed. `InventoryManager.Rebucket` moves an old save's kit into Relics. `LevelFlowDirector` quietly grants a missing kit.
- **Scene** (built by **`TutorialSceneBuilder`**, **Tools ▸ Lalim ▸ Tutorial ▸ Build Tutorial Scene**):
  - The Davis3D reef closed with 32 edge cliffs plus boulders.
  - Toxic water with Luzon's polluted look, which clears at the end (`PollutionDirector.MarkCleared`, new, for zones outside region progress).
  - Fish schools, a turtle, a stingray and distant whale calls.
  - Convex colliders on 647 rocks, plus `KeepAboveSand`.
  - The **exit cave** in the north cliff: a cut-down copy of Level 2's cave, sealed by a boulder that sinks at the ending.
  - Wake bubbles at the opening (`SFX_Tutorial_WakeBubbles`).
- **Water overhead** (2026-11-01, `UnderwaterSurfaceBuilder`, shared with Level 1 as **Tools ▸ Lalim ▸ Level 1 ▸ Water Surface And Caustics**):
  - A downward-facing `WaterSurface` plane with the new **`Lalim/Water Surface Underside`** shader: drifting ripples, Snell's window and sun glints, with colours from the live fog.
  - **`SeabedCaustics`**: the sun wears a moving caustics cookie drawn each frame by `Hidden/Lalim/Caustics Cookie`.
  - Level 1 gets the same: the surface at 18.5 m, caustics fading from y −8 to −30.
- **`TutorialAutoPlay`** (**Tools ▸ Lalim ▸ Tutorial ▸ Auto Play-Through**): plays like an unhurried phone player and times every beat. The full run took 5:33 with no errors.
- **The tutorial now leaves for the Realm of Maguayan** (first visit) instead of TeleportScene, and clears the arrival flags so the first-visit talks always play.

### 4.4 Level 3, first pass (2026-11-02 → 11-03)

All six minigames from the Oct 28 design, the mazes and the support systems:

- **Games:**
  - Laguindingan: **Outfall Tracker** (`Outfall`, `TrailPlume`) and **Silt Wake** (`SiltCloud`, `SiltPit`, `SiltCoralHead`).
  - Hinatuan: **Quiet Dive** (`StakeSocket`, `FragileCrust`, silt meter) and **Spring Unblocker** (`RubbleBlock`).
  - City of Mati: **Tidegate Steering** (`TideGate`) and **Blink Run** (lightning blinks, a stun on touching rock via `PlayerController.TouchingRock`).
  - Six DDA profiles were created by **`Level3DifficultyProfiles`** (**Tools ▸ Lalim ▸ Level 3 ▸ Create Difficulty Profiles**).
- **Mazes:**
  - **`Syokoy`** and **`SyokoyMaze`**: guards that see along a cone, hear fast swimming, chase and catch.
  - **`MindanaoMazeBuilder`**: reads the maze from a 5 m terrain grid, finds the main route, and places guards, crevices and checkpoints.
  - **`PearlLight`**: equip the Pearl of Luminescence and tap to light or dim it. Lit, it shows the tunnels and also shows the diver to syokoys from twice as far.
  - **`CleanWaterSpring`**: no toxic drain halfway through each maze.
  - **`ToxicClearsWithZone`**: tunnel water clears with the zone it leads into.
- **Hunters, generalised:** the **`IHunter` / `Hunters`** registry. `PredatorAlertUI` now reads every hunter (Caluya's sharks and the syokoys), so both get the red screen edge, the arrows and the "Hidden" tag.
- **`TideCurrent`** (+63): `SetPath` (re-route at runtime), `Sample`, `Locate`, `FlowAt` (what drifting things feel) and `SetSpeedScale`.
- **Spirit models:**
  - `Models/Yumud/` (`PF_Yumud`). The **`Lalim/SpiritTransform`** shader goes from dark to white.
  - `Models/Tambanokano/` (`PF_Tambanokano`) and `Models/Syokoy/` (`PF_Syokoy`, Patrol/Chase clips).
  - `Models/SpiritSeaAngel/` (`PF_SpiritSeaAngel`) with the **`Lalim/SpiritGlow`** shader. The player prefab now uses it as the Spirit Sense guide, and `SpiritWisp` faces its movement.
- **Dev play-test helpers** (not in release builds): **`Level3Playthrough`** (plays the quest flow and logs it) and **`MazeRouteRunner`** (swims a maze's route with real collisions).

### 4.5 Intro cutscene, finishing rounds (2026-10-28 → 11-20)

Full record in `INTRO_CUTSCENE_SHOT_LIST.md` (Decisions Log and Implementation Status). In short:

- **Director and motion** (`Scripts/Cutscene/`, 23 files): `IntroCutsceneDirector` (line cues with `holdAt`, the title card, cross-dissolves at 36.45 s and 88 s, and clearing the save's checkpoint so the tutorial starts at its opening), `CutsceneKeyframes` (Catmull-Rom moves on the director's clock), `CutsceneAnimCues`, `BoatBob` (rides the wave height), `PendulumSwing`, `PathSwimmer`, `StandInPose`, `GullFlight`, `CutsceneSpin` (the ship's wheel in step with the captain's steer clip), `CutsceneDimmer` (the Heart of the Sea dimming) and `CutsceneHide`.
- **Look:**
  - `CutsceneEnvironment`: sky, fog and decay over time.
  - `CutsceneGrade`: eight grades in `Settings/Cutscene/` (Myth, Golden Hour, Close-Up Focus, Night, Storm, Underwater, Fade-Out, Murk).
  - `CutsceneLightning`: 16 strikes with Cinemachine impulses.
  - Particle effects: rain, wake, bow spray, silt, murk, foam churn and splash.
  - The **`Lalim/Stylized Water`** shader for the sea, with its maths as Shader Graph nodes in `StylizedWaterNodes.hlsl`.
  - `WaveCachePlayer` plays the provided point-cache wave.
  - `NetDrag` with the **`Lalim/Net Drag`** shader for the towed net.
- **Sets:**
  - The vessel from the user's `cutscene.blend` (`Models/Cutscene/Vessel/`, 27 materials by **`VesselMaterialSetup`**), placed at `BoatScale` 1.8, with its own furnished deckhouse cabin and its own lifeboat on the davit.
  - Booty Bay islands, fishermen's bancas, birds (`bird.fbx`), the cabin set, the dinghy and the wave.
  - **The prologue (0A–0D) plays in a stripped copy of the Realm of Maguayan** (`IntroCutsceneBuilder.Prologue.cs`), decaying through 0C.
- **Characters:**
  - The player is the new Mixamo-rigged model (`Models/MC/PlayerRigged/`, clips: Standing Idle, Walk, Run, Laying Sleeping, Open Door In/Out, Stand To Sit, Sit To Stand, Waking, Standing Up, Box Idle, Nervous Look, Looking Around, Falling Into Pool, Treading Water), through `AC_PlayerCutscene`.
  - **Kian** (`Crew/Jun`) and **Jazon** (`Crew/Tonyo`) are rigged on Mixamo. **Kapitan Ariston** (`Crew/Ramon`, rigged in Blender, Generic, with cape bones) uses `AC_RamonCutscene`. Set up by **`CrewRiggedSetup`**.
  - Dialogue cameras frame head anchors through Cinemachine target groups.
- **Audio** (`CutsceneAudio`, `CutsceneAudioBaker` → **Tools ▸ Lalim ▸ Cutscene ▸ Bake Cutscene Audio**):
  - Music cues through `MusicDirector`, ambience beds on the Ambient channel, and one-shots on SFX.
  - The storm, sea, wind, thunder, splash, door, rope and hull-creak sounds are **CC0 recordings from OpenGameArt** in `Audio/Cutscene/Source`, credited in `Audio/Cutscene/CREDITS.md`.
- **Title:** the water-drop LALIM logo (`Sprites/Logos/T_LalimLogo_Water.png`) with `TitleSplashes` drops (`T_TitleDrop.png`). The main menu uses the same logo through `LalimTitleAnimator._logo`. `MenuCanvas` is now Screen Space Overlay, so Depth of Field doesn't blur it.
- **Portraits:** `unknown.png`, `kian.png`, `jazon.png` and `kapitan-ariston.png`, matched by speaker name. The voice once shown as "???" is now **Unknown**.

### 4.6 Capstone document review (2026-11-06)

- **`CAPSTONE_DOC_REVIEW_2026-11-06.md`** (new): the June capstone paper checked against the build, item by item (Keep / Modify / Remove / Add, with paste-ready text). It opens with the key decision: the paper calls Lalim "audio-first", but the build is a visual 3D game supported by spatial audio cues (there's no HRTF; the spatializer plugin is empty).
- `Group67_ProjectAccomplishmentReport_LALIM.docx` (2026-11-06) and `MARQUEZ_CONTRIBUTION.docx` (2026-11-07) were added to the repo root.

### 4.7 Spirit models: Manunubo, Bulalakaw, the new Bakunawa (2026-11-07 → 11-11)

- **Manunubo** (`Models/Manunubo/`, `AC_Manunubo`) with glassy tendrils (the **`Lalim/SpiritGlowGlass`** shader, 2026-11-11). `ManunuboWisp` (+92) copies the body's glow materials per instance, glows weakly in polluted water and brighter as it clears (`PollutionDirector.LookAt`, new), and faces the player when near.
- **Bulalakaw** (`Models/Bulalakaw/`, `AC_Bulalakaw`, `PF_Bulalakaw`), Level 3 Zone 1's spirit.
- **New Bakunawa:** `Models/Bakunawa/Bakunawa_Scaled.fbx` + `AC_Bakunawa` + `MAT_Bakunawa` (D/E/N textures). The v1 and v2 models and their prefab are **deleted** (§2 row 5). `BakunawaBody` (+42) plays the model's own Animator (head, jaw, flippers) while its spine is still laid along the swim path (`PlayClip`, `JawFromClip`). `Bakunawa` (+21) uses attack 4 for the roar, the swim while chasing, and attack 1 for each strike.

### 4.8 Graphics settings and phone performance (2026-11-07)

- **`DeviceProfile`** (new): reads the device's RAM, CPU cores and GPU memory once and picks the preset that should run smoothly. A fresh install starts on it, and Reset Settings returns to it.
- **Settings** (`GameSettings` +43, `SettingsManager` +92, `SettingsModalUI` +41, `SettingsModalBuilder`, `SettingsModal.prefab`):
  - Presets are now Smooth · Medium · High · Ultra · Customize.
  - New rows: **Anti-Aliasing** (OFF / 2× / 4× MSAA), **Post-Processing** quality (C/B/A glow), **Depth of Field**, **Low Power Mode** (30 fps cap; an old "30 fps" setting carries over) and **Ultimate Quality** (past Ultra: full resolution, 4× MSAA, longest draw distance).
  - A settings Volume applies them.
- **`DistanceCuller`** (new): sorts 40–55k static props into grid cells and switches whole cells off by distance through a CullingGroup.
- **`PhoneShadowTrim`** (new): small props and plants stop casting shadows on phones and lower tiers.
- **`MobileTextureLimits`** (new, **Tools ▸ Lalim ▸ Performance ▸ Apply / Report Phone Texture Limits**): ASTC and a maximum size per texture kind on Android and iOS only.
- **Light kelp meshes** in `Models/Optimized/Kelp/` (17). The two Davis3D kelp variant prefabs point at them.
- URP render scales lowered (§2 row 9). The depth-fog pass is switched on only while used (§2 row 8).

### 4.9 Story direction, branches and endings (2026-11-12)

- **The plot is approved** (`Story/plot-outline.md`): the pact *Kasumpâ akó*, the player as a marine biology student, the Sirena's secret (she was human once), the narrator Lola as the player's future self, three branch scenes and eight endings.
- **`Scripts/Mechanics/Branch/`** (new):
  - **`BranchChoices`** stores the three choices in the save (`SaveData.branchChoices`) as plain circle indices. What a choice means is known only in code and the story bible.
  - **`EndingResolver`** resolves the 8 endings: harmony (how many of Branches 1–2 kept the pact) × Branch 3's destination, plus Silt and Silence and the secret ending.
  - **`EndingFlow`** stores `endingId` and loads the ending scene, falling back to the credits or the main menu while that scene isn't built.
  - **`ChoiceCircle`**: identical stone circles; the rim fills as she holds still inside.
- **`YumudTransformation`** (new): at her zone's cleanse she turns white (`_Transform`) and her wings grow (the `Wings_Folded` blend shape) over 2.5 s. A save made after the cleanse loads her white.
- **Level 1 and 2 lines rewritten** with Lola's narration (`L()` lines, third person, past tense) in `Level1DialogueScripts` (+88/−60) and `Level2DialogueScripts` (+102/−74). Level 2's Kataw teachers are renamed in `03_Visayas` and `Level2Currents`: **Camila** (throw), **Roderick** (sense), **Nanay Emcy** (patience), **Enriko** (the test). The elder is **Tatay Jose**.

### 4.10 The Realm of Maguayan and the Waterline (2026-11-13 → 11-15)

- **`Maguayan` scene** (`Scenes/Others/Maguayan/`, with its own volume profile; environment `Models/Environment/Maguayan/`, slimmed from `maguayan.blend`):
  - **`MaguayanArrival`**: the first visit after the tutorial. The arrival talk, the Sirena leading her down the avenue into the temple, then the temple talk (the pact, the nine guardians).
  - **`MaguayanExploration`**: on the first visit only the avenue and the temple can be roamed. After any island group the walls drop and the bounds widen (`UnderwaterBounds.Resize` and cylinder bounds, new).
  - **`MaguayanPortal`** + **`MaguayanVortex`** (the **`Lalim/Vortex Swirl`** shader): the way to the arches is the vortex in the temple's central bowl. It opens after the temple talk, stays closed while a mutya waits, and stays shut after Branch 3. Floating in it starts **`TeleportBeamVfx`** (`PF_TeleportBeam`, **`Lalim/Additive Beam`**).
  - **Mutya** (`Scripts/Mechanics/Mutya/`): `MutyaOfferings` (each circle's mutya and colour), **`OfferingPedestal`** (three bowls: left of the doors after Luzon, right after the Visayas, inside the doorway after Mindanao), `MutyaOrb` (`PF_Mutya`, `Models/Mutya/`), **`HeartOfTheSea`** (*Laot*, brighter with each offering; `Models/HeartOfTheSea/`), `MutyaDialogueScripts` and `TempleShots`.
  - **Residents:** sirena and male sirena (`Models/Sirena/Sirena_Resident.fbx`, `Models/MaleSirena/`, float/swim prefabs) and syokoys on **`ResidentSwimmer`** routes (bridges, house doors, temple visits), built by **`MaguayanResidentsBuilder`** (2026-11-21). Jellyfish and stingray wanderers (`Models/Jellyfish/`, `Models/Stingray/`, `Models/Residents/` controllers). **`AnimatorRandomStart`** keeps crowds out of step.
  - Look: crystals (`Models/Crystals/`, `M_Crystal_*`), a panorama sky (the **`Lalim/Underwater Panorama Sky`** shader, `T_MaguayanCoralPanorama.jpg`), temple god rays and seabed caustics.
- **`Waterline` scene** (`Scenes/Others/Waterline/`, **Tools ▸ Lalim ▸ Waterline ▸ Build Waterline Scene**):
  - The user's reef (`Waterline_Reef.fbx`) inside a blue sphere (the **`Lalim/Gradient Dome`** shader), with light rays (the **`Lalim/Light Ray`** shader) and floating motes (`FloatingMotes`).
  - **`WaterlineDressing`** dresses it with Maguayan's kit, merged per material and sector for phones.
  - **`BranchSceneDirector`** + **`BranchSceneScripts`**: dusk, full moon or dawn; the opening two-shot; the circles shown in turn; a question card (`ActToastUI.ShowUntilDismissed`); the choice; the mutya rising into her hands; and the portal.
  - **`WaterlinePortal`** (`PF_WaterlinePortal`, from `teleport_2.blend`): scattered stones rise into a ring and the swirl opens.
  - **`HudJoystickOnly`**: only the joystick shows in this quiet scene.
  - Level exit: `LevelExitStep.NextScene` goes to the Waterline while that region's choice is open, otherwise back to Maguayan.
- **`CinemaShots` + `LineDirector`** (2026-11-15): fixed shots on the main camera with a lens in mm (full-frame), the HUD hidden, Cut / Move / End, and every shot held about 4 s before a cut.
- **`SirenaDialogueScripts`**: arrival, temple and arches lines.

### 4.11 Rigged player in gameplay, Mindanao look (2026-11-17 → 11-19)

- **The gameplay player is the Mixamo-rigged model** (`Models/MC/PlayerRigged/Player_rigged.fbx`, `M_PlayerRigged`, `AC_PlayerRigged`). Float and Swim are retargeted through Humanoid from a copy of the old FBX. Set up by **`PlayerRiggedSetup`** (**Tools ▸ Lalim ▸ Player ▸ Setup Rigged Player**). The old `Player_final_final.fbx` stays for the menu and the cutscene stand-ins.
- **`MINDANAO_FIX_PLAN.md`** (new, 2026-11-19): an audit of `04_Mindanao` against Maguayan and the Waterline, with five proposed rounds (look, sets, cinematography, story, games).
- **Round 1, the look** (**`MindanaoLookBuilder`**, **Tools ▸ Lalim ▸ Level 3 ▸ Build Look**):
  - Each zone's water: Laguindingan jade, Hinatuan blue, Mati navy, the tunnels dark teal. Polluted water is olive silt.
  - Maguayan's sun with caustics fading by depth, and Mindanao's copy of Maguayan's profile.
  - 25 solid cyan columns replaced by soft additive shafts (`M_MindanaoGodRay`).
  - The far plane follows exp² fog (903 renderers in view at the river mouth instead of 7,279), with a cave sky dome (`M_UnderwaterSky_Cave`).
  - Compared with **`MindanaoContactSheet`** (nine fixed shots).

### 4.12 Story bible, credits, Level 3 rework and sets (2026-11-20 → 11-21)

- **`Story/`** (new, 23 files): `README.md` (where every line lives), `plot-outline.md`, `style/narration.md` (Lola's voice and how the twist stays hidden), `world/lore-research.md`, `continuity-check.md`, and `characters/` (one file per named character: the crew, the Kataw, the Sirena, the nine guardians, the syokoy).
- **End credits** (**`CreditsSceneBuilder`**, **Tools ▸ Lalim ▸ Credits ▸ Build Credits Scene** → `Scenes/Others/Credits/Credits.unity`): a copy of Maguayan with the gameplay removed. **`CreditsCameraPath`** glides the camera (ABZÛ-style) and **`CreditsRoll`** shows cards, then the roll. The font is `UI/Credits/PlusJakartaSans-Regular Credits SDF`, with inverted logos for the black background. `MusicDirector.Stop` hands back to the menu. The main menu's Credits plays this scene. Text source: `CREDITS.md` (new, 2026-11-22).
- **Level 3 rework** (design doc revised 2026-11-21): **Tambanokano moves to Zone 2 (Hinatuan) and roams it; Yúmud moves to Zone 3 (City of Mati)** and transforms at the act's end. Both talk spots and cameras are reframed, Quiet Dive moves to the Mati trench floor, Blink Run is removed, and `Level3DialogueScripts` is rewritten.
- **Round 2, sets:** a re-exported environment with **`MindanaoKitMaterials`** (URP materials from `mindanao_materials.json`), **`MindanaoSetColliders`** (cave walls, tubes, the Oracle shrine, Mati's houses), and **`MazeTunnelScan`** (rereads both labyrinths from the real tunnel meshes into `maze_network.json`, because the old file placed syokoys outside the rebuilt tunnels).
- **`Level2LineTests`** (2026-11-20) checks Level 2's rewritten lines.

### 4.13 Level 3 Zone 1 rework: Laguindingan (2026-11-22 → 11-26)

Built by **`Zone1GamesBuilder`** (**Tools ▸ Lalim ▸ Level 3 ▸ Build Zone 1 Games**). Outfall Tracker and Silt Wake are retired.

- **Light the Tubod** (`LightTheTubodStep`, `TubodTile`, `TubodStone`):
  - Find the six glyph tiles (one wedged in junk, one in silt, two in bad water) and set each at its standing stone. A heavy tile needs the dugong (Tidebond), and the dugong circles it.
  - Then turn the stones as mirrors to carry the sunlight KA → SU → M → PA → A → KO into the crystal. The crystal fills with light (the **`Lalim/Fill Glow`** shader, `Hover`).
  - The glyphs are Baybayin, *Kasumpâ akó* (**`TubodGlyphBuilder`**, **Tools ▸ Lalim ▸ Level 3 ▸ Tubod Baybayin Glyphs**).
  - The zone's water clears early (`PollutionDirector.MarkCleared(zone, instant)`).
- **The quake** (`RiverQuake`): the Tubod wakes too fast. The camera trembles, the ground jolts and silt boils up, all through the next game.
- **River Mouth Run** (`RiverMouthRunStep`, `RiverGeyser`, `JunkDam`):
  - Ride the woken river (a `TideCurrent`, about 1.4 km, splitting round two islands) behind Bulalakaw.
  - Geysers warn for about 1.5 s, then erupt for about 2 s. There are 45 more across the cave floor.
  - Break three floor-to-ceiling junk dams with a mid-dash Surge (the collapse spreads from the hole).
  - **Bulalakaw's Pull** (`GuidePullButton`): when she falls 18 m behind, a 3-second offer on Bulalakaw's body draws her to 1.5 m behind its tail.
- **`GuardianCircling`**: Bulalakaw swims laps round the Tubod and stops where it is to talk.
- **`StatueDialogueRouter`** (+592) frames talks wherever a roaming spirit stopped (staged face to face, eye level), checks real reach (`DiverClose`), plays run-time lines (`PlayLines`) and films with `CinemaShots`. **`ShotProbe`** checks that a shot really sees its subjects despite meshes without colliders.
- **Mindanao-wide (2026-11-26):**
  - **`MindanaoToxicWater`** (**Fit Toxic Water (Zones + Tunnels)**): zone-wide drain at 0.5 HP/s.
  - Pitch-black mazes.
  - **Syokoys roam like Pac-Man ghosts** with random chamber visits (**Rebuild Maze Syokoys Only (A and B)**).
  - **Hiding** in weed, on the dugong or in the Bubble Barrier works only with the Pearl out.
  - The predator arrows ride an unseen oval round the screen centre (no ring).
  - **The level's ~760 sea animals swim** (`AmbientSwimmers` +116, built by **`AmbientSwimmersBuilder`**, **Build Ambient Swimmers (sea life)**).
  - The Zone 1 ceiling was lowered 10 m.

### 4.14 Level 3 Zone 2 rework: Hinatuan (2026-11-27 → 12-01) — *in testing*

Built by **`Zone2GamesBuilder`** (**Tools ▸ Lalim ▸ Level 3 ▸ Build Zone 2 Games**). Spring Unblocker is replaced.

- **Sunken Gongs** (`SunkenGongsStep`, `SunkenGong`, `GongChain`, `GiantClam`, `TambanokanoWalker`):
  - Find six lost gongs (two in whale skeletons, two in giant clams that open after a Surge clears their silt, two in side caves) and hang them on the Oracle's six rope chains.
  - A carried gong **sings when knocked**, and **Tambanokano**, walking a loop round the Oracle on a scripted six-leg tripod gait, turns toward the sound.
  - His footfall hurts and shoves.
  - Procedural gong mesh (`Models/Generated/Mesh_Agung`), rope LODs from `Models/Rope/`, a radial aura on free hooks (`T_RadialAura`), and colliders on his shell and legs.
- **The Eclipse** (`TheEclipseStep`, `EclipseSky`, `ClimbMeter`):
  - Night falls, the full Moon fills the skylight over the Oracle, and he climbs for her.
  - Ring the gong he faces to sink him. His claws sweep (warned by red water), and tide surges push.
  - Three stages. If he reaches the Moon, that stage restarts.
- **The bowl's edge** (`HinatuanArrival`, 2026-12-01): a once-per-save scene at the rim. An aftershock rings a gong on the floor, he walks over to look, and she decides to ask him.
- **The lure** (2026-12-01): a gong already hung can be rung on purpose. He walks to the ring's edge and looks for 12 / 10 / 8 s, which clears his loop for the next carry.
- **The Eclipse call-back:** Lola remembers what she did in Branch 2 (`EclipseCallback`).
- **`Level3DifficultyKnobs`** (2026-12-01) and the `SunkenGongs` / `TheEclipse` profiles.
- **Camera** (`CameraController` +76, 2026-11-27): the arm starts from the body and probes as wide as the near plane, so it never leaves the map. Pressed against rock, it pulls in and hides her body, first-person style.

### 4.15 Level 3 Zone 3: City of Mati — *in revision*

- Still the first-pass build: **Quiet Dive** and **Tidegate Steering** (`Zone3GamesBuilder`, 2026-11-21), Yúmud's lines, and her transformation listening for the zone's cleanse.
- Not built: the redressed still deep, the secret-ending keepsake (her name, Lucresia), Yúmud's Stillness as an item, and the exit tunnel with predators.

### 4.16 Repository clean-up (2026-12-01)

Each item was checked for references from scenes, prefabs, materials, controllers and scripts before removal. Everything removed went to the macOS Trash (Finder's **Put Back** restores it).

- **Moved to the Trash:**
  - `Assets/_Recovery/` (85 MB of Unity crash-recovery scenes, 2026-09-19 → 11-26)
  - `Assets/_AxisTest/` (unused axis-test FBXs)
  - `Assets/Lalim/Scripts/Core/graphify-out/` (a stale graph dump inside Assets; the root `graphify-out/` is kept for `CLAUDE.md`)
  - `tba/` (a duplicate trial font)
  - `GeneratedAssets/` (empty `_deleted` stubs)
  - `Models/Cutscene/RedBoat/` (the unused old red tug)
  - the demo scene's new `Demo_StandardSettings.lighting`
  - 22 `.DS_Store` files
- **Reverted:** the Davis3D `Demo_Standard` scene, its lighting data, its reflection probes and their `.meta` files.
- **Git-ignored, kept on disk:** `.claude/skills/`, `/skills/`, `/blender-skills/`, `/skills-lock.json`, `/*.docx`, `/Reference/`, `/MixamoUpload/`.
- **Kept on purpose:**
  - `Captures/` and `Assets/Screenshots/` (already ignored; the user chose to keep them).
  - The old cutscene dinghy, islands and Level 1 castle (`IntroCutsceneBuilder` loads them by path).
  - The retired Level 3 games (other scripts still reference them).

---

## 5. System guide

### 5.1 Scene flow

```
00_BootSequence → 01_Splash → 02_MainMenu
02_MainMenu ─New Game→ 01_Cutscene (name modal at shot 4) ─loading→ 01_Tutorial
01_Tutorial (exit cave) → Maguayan (first visit: arrival, temple talk)
Maguayan ─portal (vortex + beam)→ TeleportScene → level
level exit ─first time→ Waterline (branch choice → mutya → portal) → Maguayan (offer the mutya)
Maguayan → TeleportScene → next level …
after Branch 3: third mutya offered in Maguayan → EndingFlow → Ending (not built) → Credits → 02_MainMenu
02_MainMenu ─Credits→ Credits → 02_MainMenu
```

- Scene names are in `GameConstants.Scenes`: `MAGUAYAN`, `WATERLINE`, `ENDING`, `CREDITS` (new).
- Build list (in order): Boot, Splash, MainMenu, Loading, NameInput, Cutscene, Tutorial, **Maguayan**, TeleportScene, Luzon, Visayas, Mindanao, **Waterline**, **Credits**.

### 5.2 Tutorial beats

```
TutorialDirector ── TutorialScript.Beats (in order)
  Talk      → DialogueManager (long box)        Coach → SirenaCoachUI (top-left box)
  Spotlight → TutorialSpotlightUI (dim + lit)   Reveal → HUDController.SetPartVisible
  WaitFor   → a game condition                  Do / Run → world actions
TutorialGate      → what's unlocked (AbilityBase / PlayerController / inventory)
Checkpoints       → cp_tut_0 … cp_tut_6; each lesson's Restores rebuild HUD + unlocks
End               → ClearWater → farewell → TutorialCave opens → Maguayan
```

### 5.3 Maguayan, mutya and the Heart of the Sea

```
MaguayanArrival (first visit) → temple talk → MaguayanPortal opens
Level exit → Waterline → mutya formed (BranchChoices) → back to Maguayan
  MaguayanPortal closed while a mutya waits
  OfferingPedestal (bowl for that branch) → Offer → MutyaOrb floats, bowl glows
  HeartOfTheSea brightens (less for a taken mutya) → portal reopens
After Branch 3: portal stays shut → EndingFlow
MaguayanExploration: first visit = avenue + temple; later = whole city
```

### 5.4 Waterline and the endings

- **Flow** (`BranchSceneDirector`): light for the branch (dusk, moon or dawn) → opening two-shot → circles wake (a faint fourth in Branch 3 when the secret is earned) → question card until she chooses → hold still in a circle to fill its rim (swimming out cancels) → closing lines → the mutya rises into her hands → the portal opens.
- **Endings** (`EndingResolver`): harmony = how many of Branches 1–2 kept the pact (sea or shore). Branch 3 picks guardian, shore or deep. Took both times → **7. Silt and Silence**. The secret **8. What the Sea Gives Back** needs the three keepsakes (only the Lucresia name is designed so far).

### 5.5 Level 3 flow

| Zone | Status | Steps |
|---|---|---|
| 1. Laguindingan (Bulalakaw) | Built | Talk (on its lap) → Light the Tubod → wake talk + quake → River Mouth Run (Pull) → closing at Maze A → cleanse → gate |
| Maze A | Built | Pitch black, Pearl as light, roaming syokoys that bite (15 HP), clean spring halfway |
| 2. Hinatuan (Tambanokano) | **In testing** | Bowl's edge scene → talk (the lure) → Sunken Gongs → The Eclipse → report → relic (Agung, not an item yet) → closing → cleanse → gate |
| Maze B | Built | As Maze A (the Agung is meant to scatter syokoys here) |
| 3. City of Mati (Yúmud) | **In revision** | Talk → Quiet Dive → Tidegate Steering → report → relic → closing → cleanse (Yúmud turns white) → tunnel → exit |

Full design: `Lalim Level 3 Mindanao Zones, Spirits and Minigames.md` (revised 2026-11-21 and 2026-11-27).

### 5.6 Talk filming

```
StatueDialogueRouter (levels)    → base 3/4 shot, low close-up on first/last line,
                                    her shot on her lines, relic shot; giant framing
                                    (Tambanokano); talks wherever a roaming spirit stopped
CinemaShots + LineDirector       → Waterline, Maguayan temple, offerings, tutorial talks
CleanseZoneStep (+33)            → a wide shot rising over the zone as the colour returns
ShotProbe                        → checks a shot actually sees its subjects
```

### 5.7 Graphics settings

`DeviceProfile` picks the starting preset. The player's saved settings win once they press Save. Per-row overrides: Texture, Mapping, Shadow, Ambient, SFX, Post-Processing, Resolution (C/B/A), Anti-Aliasing (OFF/B/A), Depth of Field, Low Power Mode, SSS, plus the Ultimate switch. Runtime cost cuts: `DistanceCuller`, `PhoneShadowTrim`, and `UnderwaterDepthFog` toggling its pass.

### 5.8 Save data additions

- `SaveData.branchChoices` (int[3], circle indices) and `SaveData.endingId`.
- `tutorialFlags`: `intro_cutscene_seen`, `tutorial_done`, Maguayan's arrival flag, TeleportScene's `sirena_intro`.
- Names go through `SaveManager.SanitizeName` (empty → "Player"). `RenameSlot` changes only the name.

---

## 6. Editor tools

New or changed tools (run in the scene noted):

| Menu | What it does |
|---|---|
| **Tools ▸ Lalim ▸ Cutscene ▸ Build Intro Blockout** | Rebuilds `[IntroCutscene]` and the Timeline in `01_Cutscene`. Hand edits under it are replaced. |
| **Tools ▸ Lalim ▸ Cutscene ▸ Setup Vessel Materials / Setup Rigged Crew / Bake Cutscene Audio** | Vessel materials; crew import; ambience loops from the CC0 sources. |
| **Tools ▸ Lalim ▸ Player ▸ Setup Rigged Player** | Puts the Mixamo-rigged model into the player prefab with Float/Swim retargeted. |
| **Tools ▸ Lalim ▸ Tutorial ▸ Build Tutorial Scene / Build Sirena Box Prefab / Auto Play-Through** | Wires `01_Tutorial` (safe to rerun); builds `PF_SirenaCoachBox` (overwrites); plays and times the tutorial. |
| **Tools ▸ Lalim ▸ Teleport Scene ▸ Add Sirena And Dugong** | The Sirena, dugong and their spots in TeleportScene (keeps hand-moved spots). |
| **Lalim ▸ Maguayan ▸ Build Residents** | The Realm's swimming residents. ⚠️ A top-level `Lalim` menu, not under `Tools`. |
| **Tools ▸ Lalim ▸ Waterline ▸ Build Waterline Scene / Build Portal Prefab** | The branch-scene set and its portal. |
| **Tools ▸ Lalim ▸ Credits ▸ Build Credits Scene** | The end credits scene from a copy of Maguayan. |
| **Tools ▸ Lalim ▸ Abilities ▸ 8. Build Save Slots Modal** | The shared save modal, installed in the main menu and the pause menu. |
| **Tools ▸ Lalim ▸ Level 1 ▸ Water Surface And Caustics** | Level 1's water overhead and caustics. |
| **Tools ▸ Lalim ▸ Level 3 ▸ Build Look** | Round 1 look for `04_Mindanao`. |
| **Tools ▸ Lalim ▸ Level 3 ▸ Build Kit Materials / Set Colliders / Scan Maze Tunnels** | Round 2 sets: materials, colliders, maze graphs. |
| **Tools ▸ Lalim ▸ Level 3 ▸ Build Maze A Syokoys / Build Maze B Syokoys / Rebuild Maze Syokoys Only (A and B)** | Maze guards, crevices and checkpoints. |
| **Tools ▸ Lalim ▸ Level 3 ▸ Build Zone 1 Games / Build Zone 2 Games / Build Zone 3 Games** | Each zone's games and spirit lines. |
| **Tools ▸ Lalim ▸ Level 3 ▸ Build Zone 1 Glow Stones / Tubod Baybayin Glyphs** | Cavern glow stones; the Tubod's glyph textures. |
| **Tools ▸ Lalim ▸ Level 3 ▸ Fit Toxic Water (Zones + Tunnels)** | Zone-wide and tunnel toxic volumes. |
| **Tools ▸ Lalim ▸ Level 3 ▸ Build Ambient Swimmers (sea life)** | Makes the level model's sea animals swim. Rerun after reimporting the level. |
| **Tools ▸ Lalim ▸ Level 3 ▸ Create Difficulty Profiles** | Creates or tops up the Level 3 DDA assets (keeps tuned values). |
| **Tools ▸ Lalim ▸ Performance ▸ Apply / Report Phone Texture Limits** | Android and iOS texture overrides. |
| **Tools ▸ Lalim ▸ Play From ▸ Level 3 · Zone 1–3** | New: Level 3 entries (Visayas done, Moontide, Kataw gift and Pearl granted). |

Builders without a menu item: `UnderwaterSurfaceBuilder` (called by the tutorial and Level 1 builders), `WaterlineDressing` (called by the Waterline builder), `MindanaoContactSheet` (contact sheets), and the `IntroCutsceneBuilder.*` partial files.

All tools from the Oct 4, Oct 8 and Oct 22 docs remain.

---

## 7. Tests

Run: **Window ▸ General ▸ Test Runner ▸ EditMode**, filter to `Lalim.Tests`.[^tests]

Counted by attribute (the suite was **not run** for this document): **119 `[Test]` methods** (89 at `5422903`, so +30) and **20 `[TestCase]` rows** (16 before), in 14 files.

**New test files:**
- `BranchEndingTests` (7): the eight endings from the branch choices.
- `MutyaOfferingTests` (7): offerings, the portal, the revisit exploration.
- `MaguayanRealmLineTests` (4): the Realm and arches lines.
- `Level2LineTests` (3): the rewritten Level 2 lines.
- `Level3LineTests` (6): Level 3 lines.

**Changed:**
- `SettingsTests` (+4 methods): the agreed preset table, old 30 fps → Low Power Mode, Ultimate uses 4× MSAA, the device recommendation follows memory.
- `RelicRewardTests`: Level 1's key relics only (the kit is now the Sirena's).

**Still untested pure-math classes:** `MoonPhases`, `WaterBrightness.Contrast`, `PlanktonByZone`, `SchoolReleaseSwirl` (from Oct 22), plus `EndingResolver` edge cases beyond the table, `DeviceProfile` tiers beyond memory, and the gong/climb timing in The Eclipse.

---

## 8. File inventory

> `.meta` files are omitted. Paths are relative to `Assets/Lalim/` unless they start with `Assets/` or the repo root.

### 8.1 Added — scripts (new)

**Abilities/:** `CleanWaterSpring`

**Challenges/Gathering/:** `Hunters` (`IHunter` registry)

**Challenges/Mindanao/** (24):
- **Zone 1:** `TubodTile`, `TubodStone`, `RiverGeyser`, `RiverQuake`, `JunkDam`
- **Zone 2:** `SunkenGong`, `GongChain`, `GiantClam`, `TambanokanoWalker`, `HinatuanArrival`, `EclipseSky`, `ClimbMeter`
- **Zone 3:** `StakeSocket`, `FragileCrust`, `TideGate`
- **Mazes:** `Syokoy`, `SyokoyMaze`, `MazeRouteRunner` (dev)
- **Retired games:** `Outfall`, `TrailPlume`, `SiltCloud`, `SiltPit`, `SiltCoralHead`, `RubbleBlock`

**Core/:** `DeviceProfile`, `DistanceCuller`, `PhoneShadowTrim`

**Cutscene/** (23):
- **Director and UI:** `IntroCutsceneDirector`, `CutsceneNameModal`, `CutsceneCaptionUI`
- **Clock-driven motion:** `CutsceneKeyframes`, `CutsceneAnimCues`, `CutsceneSpin`, `CutsceneDimmer`, `CutsceneHide`
- **Look and sound:** `CutsceneEnvironment`, `CutsceneGrade`, `CutsceneLightning`, `CutsceneAudio`
- **Props and characters:** `BoatBob`, `PendulumSwing`, `PathSwimmer`, `StandInPose`, `GullFlight`, `NetDrag`, `WaveCachePlayer`
- **Title:** `TextArc`, `TitleSplashes`
- **Credits:** `CreditsCameraPath`, `CreditsRoll`

**DDA/:** `Level3DifficultyKnobs`

**Editor/** (35, plus 5 in `Tests/`):
- **Cutscene:** `IntroCutsceneBuilder`, `IntroCutsceneBuilder.Effects`, `IntroCutsceneBuilder.Prologue`, `IntroCutsceneBuilder.Rigged`, `IntroCutsceneBuilder.Sets`, `CutsceneAudioBaker`, `CrewRiggedSetup`, `VesselMaterialSetup`, `PlayerRiggedSetup`
- **Tutorial:** `TutorialSceneBuilder`, `TutorialAutoPlay`, `SirenaCoachBoxBuilder`, `UnderwaterSurfaceBuilder`
- **Hub and branches:** `SirenaSetupUtility`, `MaguayanResidentsBuilder`, `WaterlineSceneBuilder`, `WaterlineDressing`, `WaterlinePortalBuilder`, `CreditsSceneBuilder`
- **Level 3:** `Zone1GamesBuilder`, `Zone2GamesBuilder`, `Zone3GamesBuilder`, `Zone1GlowStones`, `TubodGlyphBuilder`, `MindanaoLookBuilder`, `MindanaoContactSheet`, `MindanaoKitMaterials`, `MindanaoSetColliders`, `MindanaoMazeBuilder`, `MazeTunnelScan`, `MindanaoToxicWater`, `AmbientSwimmersBuilder`, `Level3DifficultyProfiles`
- **UI and performance:** `SaveSlotsModalBuilder`, `MobileTextureLimits`
- **Tests/:** `BranchEndingTests`, `Level2LineTests`, `Level3LineTests`, `MaguayanRealmLineTests`, `MutyaOfferingTests`

**Mechanics/** (18, plus 6 in `Branch/` and 6 in `Mutya/`):
- **Cave and water:** `CaveDarkness`, `SeabedCaustics`, `FloatingMotes`
- **Filming:** `CinemaShots` (+ `LineDirector`), `ShotProbe`
- **Spirits:** `GuardianCircling`, `Hover`, `PearlLight`, `YumudTransformation`, `SirenaGuide`
- **Realm of Maguayan:** `MaguayanArrival`, `MaguayanExploration`, `MaguayanPortal`, `MaguayanVortex`, `ResidentSwimmer`, `AnimatorRandomStart`
- **Teleport and Waterline:** `TeleportBeamVfx`, `WaterlinePortal`
- **Branch/:** `BranchChoices`, `BranchSceneDirector`, `BranchSceneScripts`, `ChoiceCircle`, `EndingFlow`, `EndingResolver`
- **Mutya/:** `Mutya` (`MutyaOfferings`), `MutyaDialogueScripts`, `MutyaOrb`, `OfferingPedestal`, `HeartOfTheSea`, `TempleShots`

**Mechanics/Quest/:** `Level3DialogueScripts`, `SirenaDialogueScripts`, `Level3Playthrough` (dev), `ToxicClearsWithZone`

**Mechanics/Quest/Steps/** (10):
- **Current:** `LightTheTubodStep`, `RiverMouthRunStep`, `SunkenGongsStep`, `TheEclipseStep`, `QuietDiveStep`, `TidegateSteeringStep`
- **Retired:** `OutfallTrackerStep`, `SiltWakeStep`, `SpringUnblockerStep`, `BlinkRunStep`

**Tutorial/** (8): `TutorialDirector`, `TutorialBeat`, `TutorialScript`, `TutorialGate`, `TutorialSirena`, `TutorialDugongExit`, `TutorialKitPickup`, `TutorialCave`

**UI/:** `SaveSlotsModalUI`, `SirenaCoachUI`, `TutorialSpotlightUI`, `HudPartVisibility`, `HudJoystickOnly`, `GuidePullButton`

**Shaders/** (13 shaders + 1 HLSL file): `AdditiveBeam`, `CausticsCookie`, `FillGlow`, `GradientDome`, `LightRay`, `NetDrag`, `SpiritGlow`, `SpiritGlowGlass`, `SpiritTransform`, `StylizedWater` (+ `StylizedWaterNodes.hlsl`), `UnderwaterPanoramaSky`, `VortexSwirl`, `WaterSurfaceUnderside`

### 8.2 Added — assets (new)

| Group | Contents |
|---|---|
| **Scenes** | `Scenes/Others/Maguayan/Maguayan.unity` (+ `Maguayan Volume Profile`), `Scenes/Others/Waterline/Waterline.unity`, `Scenes/Others/Credits/Credits.unity`, `Scenes/Levels/03_Mindanao/Mindanao Volume Profile.asset` |
| **Timelines / Settings** | `Timelines/Intro/IntroCutscene_Blockout.playable`; `Settings/Cutscene/Grade_*.asset` ×8 |
| **Animations** | `AC_PlayerCutscene`, `AC_PlayerRigged`, `AC_JunCutscene`, `AC_TonyoCutscene`, `AC_RamonCutscene` |
| **Audio** | `Audio/Cutscene/` (16 baked WAVs + 13 CC0 OGG sources + `CREDITS.md`); `Audio/SFX/Tutorial/SFX_Tutorial_WakeBubbles.mp3` |
| **Data** | `Data/Difficulty/`: `LightTheTubod`, `RiverMouthRun`, `SunkenGongs`, `TheEclipse`, `QuietDive`, `TidegateSteering`; retired: `OutfallTracker`, `SiltWake`, `SpringUnblocker`, `BlinkRun` |
| **Models: characters** | `MC/PlayerRigged/` (model, 15 clip FBXs, Float/Swim source); `Sirena/` (+ `Sirena_Resident`), `MaleSirena/`, `Manunubo/`, `Bulalakaw/`, `Yumud/`, `Tambanokano/`, `Syokoy/`, `SpiritSeaAngel/`; `Bakunawa/Bakunawa_Scaled.fbx` + `AC_Bakunawa` + `MAT_Bakunawa` + D/E/N textures |
| **Models: creatures and props** | `Jellyfish/`, `Stingray/`, `Residents/` (controllers and overrides), `Mutya/`, `HeartOfTheSea/`, `Crystals/`, `Rope/`, `Generated/` (`Mesh_Agung`, gong rope LODs, Tambanokano shell collider, `T_RadialAura`), `Optimized/Kelp/` ×17 |
| **Models: environments** | `Environment/Mindanao/` (6 FBXs, 323 materials, textures, `maze_network.json`, `mindanao_materials.json`); `Environment/Maguayan/` (city, temple floor, vortex, offering pedestal, bowl meshes); `Environment/Waterline/` (reef, portal, 86 dressing meshes); `Environment/Tutorial/TutorialCaveShell.asset`; `Cutscene/` (vessel, cabin, islands, Booty Bay island, fishermen, birds, dinghy, water wave, crew `Jun`/`Tonyo`/`Ramon`) |
| **Materials** | `Materials/Cutscene/` (97: crew, sky, title, water, FX, vessel); `Materials/Mindanao/` (79: game pieces, kit); `Materials/Environment/Waterline/` (20); `Materials/VFX/` (7: teleport beam/disc/sleeve/sparkle, temple and Mindanao god rays, heart halo); `Materials/Environment/` (`M_Crystal_*` ×5, Maguayan sky/sand/skybox/vortex/panorama, offering and heart pools, tutorial cave and water surface, Waterline deep/glow/sand/stone, `T_TutorialCaveGradient`); `M_PlayerRigged`, `M_UnderwaterSky_Cave` |
| **Prefabs** | `Characters/`: `PF_Sirena`, `PF_Bulalakaw`, `PF_Tambanokano`, `PF_Yumud`, `PF_Syokoy`, `PF_SpiritSeaAngel`; `Creatures/`: `PF_Resident_Sirena_Float/Swim`, `PF_Resident_MaleSirena_Float/Swim`, `PF_Wanderer_JellyfishBlue/Stem`, `PF_Wanderer_StingraySwim`; `Environment/PF_WaterlinePortal`; `LevelFlow/PF_SirenaCoachBox`; `Props/PF_Mutya`; `UI/SaveSlotsModal`; `VFX/PF_TeleportBeam` |
| **Sprites** | `Characters/`: `bulalakaw`, `jazon`, `kapitan-ariston`, `kian`, `sirena`, `tambanokano`, `unknown`, `yumud`, `yumud-white`; `Logos/`: `T_LalimLogo_Water`, `T_TitleDrop`, `black_cat_inverted`, `unity_logo_inverted`; `UI/Icons/`: `icon_close`, `icon_delete`, `icon_rename`; `UI/Dialogue Boxes/Short Dialogue Box.png`; `UI/Cutscene/TitleGlow.png` |
| **Textures / Fonts / UI** | `Textures/Cutscene/Sky/sky_water_landscape.jpg`, `Textures/Environment/T_MaguayanCoralPanorama.jpg`; `Fonts/PlusJakartaSans-Light SDF Padded.asset`; `UI/Credits/PlusJakartaSans-Regular Credits SDF.asset` |
| **Docs (repo root)** | `Story/` (23 files), `TUTORIAL_IMPLEMENTATION_PLAN.md`, `INTRO_CUTSCENE_SHOT_LIST.md`, `MINDANAO_FIX_PLAN.md`, `Lalim Level 3 Mindanao Zones, Spirits and Minigames.md`, `CAPSTONE_DOC_REVIEW_2026-11-06.md`, `CREDITS.md`, `DETAILED_UPDATES_2026-12-01.md` |
| **Other (repo root; kept on disk, git-ignored since the clean-up)** | `Group67_ProjectAccomplishmentReport_LALIM.docx`, `MARQUEZ_CONTRIBUTION.docx`, `Reference/` (8 images), `MixamoUpload/` (1 FBX), `.claude/skills/` (598), `skills/` (269), `blender-skills/` (592), `skills-lock.json` |

### 8.3 Modified (selected notes)

| File(s) | Change |
|---|---|
| `Scripts/Mechanics/StatueDialogueRouter.cs` | +592/−8: talks wherever a roaming spirit stopped, real reach check, run-time lines (`PlayLines`), giant framing, `CinemaShots` / `LineDirector` cutting per line, relic shot |
| `Scripts/UI/DialogueManager.cs` | +212/−20: narration look (`isNarration`), dialogue sessions, `SetBlocked`, visible-letter counting, shared ▼ sprite |
| `Scripts/Abilities/DugongCompanion.cs` | +145/−2: Sirena-called entrance (`SwimInAround`), circling a spot (`CircleAround`) |
| `Scripts/Mechanics/AmbientSwimmers.cs` | +116/−59: schools on loops checked against rock, crabs shuffle, Level 3's sea life |
| `Scripts/UI/HUDController.cs` | +109/−1: HUD parts (`SetPartVisible`, `ShowOnly`, `RevealAll`, `GetPartRect`) |
| `Scripts/Mechanics/Quest/Level1DialogueScripts.cs`, `Level2DialogueScripts.cs` | +88/−60 and +102/−74: Lola's narration; kit lines moved; Kataw renames |
| `Scripts/Core/SettingsManager.cs`, `GameSettings.cs`, `Scripts/UI/SettingsModalUI.cs`, `Scripts/Editor/SettingsModalBuilder.cs` | Device preset, Anti-Aliasing, Post-Processing quality, Depth of Field, Low Power Mode, Ultimate Quality, settings Volume |
| `Scripts/Mechanics/ManunuboWisp.cs` | +92/−2: per-instance body glow following how clean the water is; faces movement or the player |
| `Scripts/Core/SaveManager.cs` | +76/−2: `SanitizeName`, `FirstEmptySlot`, `RenameSlot`; `branchChoices`, `endingId` |
| `Scripts/Mechanics/CameraController.cs` | +76/−11: wall-safe arm, near-plane-wide probe, body hidden when pressed against rock |
| `Scripts/Mechanics/UnderwaterBounds.cs` | +66/−2: `Resize` at runtime, cylinder bounds |
| `Scripts/UI/WorldInteractPrompt.cs` | +64/−48: drawn on a screen overlay after the grade, so fog never washes it out; outlined verb |
| `Scripts/UI/MainMenuUI.cs` | +63/−80: save-slot modal for Load, New Game → cutscene, Credits plays the scene, Escape/back closes modals |
| `Scripts/Mechanics/TideCurrent.cs` | +63/−13: `SetPath`, `Sample`, `Locate`, `FlowAt`, `SetSpeedScale` |
| `Scripts/UI/ActToastUI.cs` | +57/−9: `Post(…, hold)`, `ShowUntilDismissed` / `Dismiss` (question cards), body-only layout |
| `Scripts/Mechanics/PollutionDirector.cs` | +45/−11: `MarkCleared` (with `instant`), `CleanseSeconds`, `LookAt(point)` |
| `Scripts/Editor/LevelTemplateBuilder.cs` | +43/−32: `InstallCore` (managers, player, camera, dugong, HUD, water look), also used by the Waterline builder |
| `Scripts/Challenges/Relocation/BakunawaBody.cs`, `Bakunawa.cs` | +42/−1, +21/−1: the new model's own animations (roar, swim, strike) on top of the procedural spine |
| `Scripts/Mechanics/UnderwaterDepthFog.cs` | +41/−1: switches the Full Screen Pass on only while used |
| `Scripts/Challenges/Gathering/PredatorAlertUI.cs`, `Predator.cs` | Reads every `IHunter`; arrows on an unseen oval; bite flash; predators register as hunters |
| `Scripts/Mechanics/Quest/Steps/CleanseZoneStep.cs` | +33/−1: the filmed restoration shot |
| `Scripts/Editor/Level1SceneBuilder.cs` | +28/−2: kit step removed; `EnsureWaterSurface` |
| `Scripts/UI/PauseModalUI.cs`, `Scripts/Editor/PauseModalBuilder.cs` | −66 / −22: the shared save-slot modal replaces the old picker |
| `Scripts/Inventory/InventoryManager.cs` | +23: `Rebucket` (items move to their current type's list) |
| `UnderwaterMenu/LalimTitleAnimator.cs` | +24: optional logo image |
| `Scripts/UI/RelicIcons.cs` | +20: procedural pearl icon |
| `Scripts/Abilities/SpiritWisp.cs` | +19: faces its movement, looks back when hovering |
| `Scripts/Mechanics/PlayerController.cs`, `Scripts/Abilities/AbilityBase.cs` | Tutorial movement and ability gates; `TouchingRock` |
| `Scripts/Mechanics/Quest/Steps/LevelExitStep.cs` | +18/−3: `NextScene` (Waterline or Maguayan) |
| `Scripts/Editor/PlayFromZone.cs` | +16/−3: Level 3 entries |
| `Scripts/Core/GameEvents.cs`, `GameConstants.cs` | Ten Level 3 `ChallengeType` values; scene names `MAGUAYAN`, `WATERLINE`, `ENDING`, `CREDITS` |
| `Scripts/Mechanics/InputManager.cs` | +11/−1: keyboard shortcuts ignored while typing (slot rename) |
| `Scripts/Mechanics/TeleportArchGate.cs` | `EntryHeld` |
| `Scripts/Core/MusicDirector.cs`, `SceneSkipKey.cs`, `SceneLoader.cs` | `Stop()`; a skip event; one line |
| `Scripts/Abilities/ToxicWaterTracker.cs` | No exposure inside a `CleanWaterSpring` |
| Other small edits | `GlassSprites` (glows), `AbilityButtonUI`, `InteractActionButton`, `RiptideTimerUI` (HUD part fade), `GrantItemStep`, `RelicRewardStep`, `SegregationStep`, `SelectiveCatchingStep`, `SchoolRelocationStep` (one-line comment and text edits), `KatawVillager`, `LoadingFacts`, `NameInputUI`, `RelicLoadout`, `Level1SaveTools`, `Level2Currents` (teacher renames), `LevelUIPrefabs`, `RelicAssetBuilder`, `EnvironmentPrefabsBuilder`, `Tests/RelicRewardTests`, `Tests/SettingsTests` |
| `Data/Items/07_WaterSampleKit.asset` | Now a Relic (`itemType` 0), "A gift from the Sirena" |
| `Data/Items/01_Compass.asset` | Display name **Paraluman**, new description |
| `Prefabs/UI/GameHUD.prefab` | +968/−2,091: HUD parts, save-slot modal in the pause menu |
| `Prefabs/UI/SettingsModal.prefab` | +13,366/−9,820: new rows and the Ultimate section |
| `Prefabs/Player_final_final.prefab` | +102/−4: rigged body; Spirit Sense guide = `PF_SpiritSeaAngel` |
| `Prefabs/Creatures/PF_Bakunawa_Model.prefab` | Uses `Bakunawa_Scaled.fbx` |
| `Prefabs/LevelFlow/PF_DialogueSystem.prefab` | +58/−26: new portraits and the narration look |
| `Prefabs/LevelFlow/PF_QuestObjectiveUI`, `PF_ToastSystem`, `Prefabs/LevelTemplate/PF_MapBounds`, `Prefabs/UI/PF_LoadingScreen` | Small layout and field updates |
| `Scenes/Cutscene/01_Cutscene.unity` | +431,363: the built cutscene |
| `Scenes/Levels/03_Mindanao/04_Mindanao.unity` | +441,420/−150: the whole Level 3 build |
| `Scenes/Tutorial/01_Tutorial.unity` | +245,904/−149,719: the rebuilt tutorial |
| `Scenes/Levels/02_Visayas/03_Visayas.unity` | +4,901/−229: Kataw teachers renamed (Camila, Roderick, Nanay Emcy, Enriko) with their currents and lanterns; new Bakunawa |
| `Scenes/Others/TeleportScene/TeleportScene.unity` | +731: the Sirena, the dugong and their spots, talk camera |
| `Scenes/Levels/01_Luzon/02_Luzon.unity` | +684/−150: water surface, kit step removed, talk filming |
| `Scenes/02_MainMenu/02_MainMenu.unity` | +385/−8: water-drop logo, `SaveSlotsCanvas`, seabed caustics |
| `Scenes/00_BootSequence`, `01_Splash` | 3 lines each |
| `Sprites/Characters/` (9 portraits: amansinaya, bakunawa, haik, kataw-female/male, manunubo, neguno, old-kataw-female/male) | Re-exported images |
| `Models/sea god statues/luzon/` (amansinaya, haik, neguno), `Models/tools/` (coral seed, water sampling kit) | Re-exported FBXs |
| `Fonts/` (ExtraBold, Medium Padded, Spicy Sale) | Atlas updates (Medium grew by about 9,000 lines) |
| `Assets/Davis3D/LowpolyOceanPack/Prefabs/Foliage/SM_Plant_Kelp_1/2 Variant.prefab` | Kelp variants use the light kelp meshes (the demo scene's changes were reverted, §4.16) |
| `.gitignore` | AI-tool folders and root personal files ignored (§4.16) |
| `Settings/Lalim_URP_Renderer.asset`, `Assets/URPDefaultResources/Default_Forward_Renderer.asset` | Depth-fog pass saved off |
| `Assets/URPDefaultResources/Very Low`, `Low`, `Medium.asset` | Render scale 0.7 / 0.75 / 0.85 |
| `Packages/manifest.json`, `packages-lock.json` | Cinemachine 3.1.7 (+ Splines, Settings Manager) |
| `ProjectSettings/EditorBuildSettings.asset` | + Maguayan, Waterline, Credits |
| `LEVEL1_IMPLEMENTATION_PLAN.md` | One row: water overhead (2026-11-01) |

### 8.4 Deleted

| File | Why |
|---|---|
| `Models/Bakunawa/Bakunawa.fbx`, `Materials/MAT_Bakunawa_Body/Glow1/Glow2.mat`, `Textures/Bakunawa_Body.jpg`, `Bakunawa_Glow1(.jpg, _Alpha.png)`, `Bakunawa_Glow2(.jpg, _Alpha.png)` | Replaced by `Bakunawa_Scaled.fbx` with its own animations and `MAT_Bakunawa`. |
| `Models/Bakunawa_v2/Bakunawa_v2.fbx`, `Materials/MAT_Bakunawa_v2.mat`, `Textures/Bakunawa_BaseColor.png`, `Bakunawa_Normal.png` | Same; the v2 model is retired. |
| `Prefabs/Creatures/PF_Bakunawa_v2_Model.prefab` | `PF_Bakunawa_Model` uses the new model. Nothing still references the deleted files. |
| `Assets/_Recovery/` (4 tracked scenes + newer untracked copies), `Assets/_AxisTest/` (4 FBXs), `Assets/Lalim/Scripts/Core/graphify-out/` (47 files), `tba/la-rezolt-trial.regular.ttf` | Clean-up (§4.16): crash copies, test files, a stale graph dump and a duplicate font, all unreferenced. In the macOS Trash. |
| Untracked, never committed: `Models/Cutscene/RedBoat/`, `GeneratedAssets/`, `Demo_StandardSettings.lighting`, `.DS_Store` ×22 | Clean-up (§4.16). In the macOS Trash. |

---

## 9. Rules & conventions

All rules from the Oct 4 (1–12), Oct 8 (13–20) and Oct 22 (21–29) documents apply, **except rule 26** (Bakunawa v1 is deleted; see §2 row 5). Additions:

30. **Story bible first.** Read `Story/` (plot outline, narration style, character file) before writing any line. Flag contradictions; don't change established facts without approval.
31. **Narration is Lola's**, third person ("she"), past tense, through `L()` lines with `isNarration`. Filipino words go in *italics*. Never reveal that Lola is the player.
32. **Branch choices never show their meaning.** All circles look the same; no text, colour, score or "are you sure?". Leanings live only in `BranchChoices`, `EndingResolver` and the story bible.
33. **Filmed talks go through `CinemaShots` / `LineDirector`** (lens in mm, hold each shot about 4 s, HUD hidden). Level talks go through `StatueDialogueRouter`. Don't drive the camera directly.
34. **Layout and renders at 16:9 phone only.** Don't test or lay out for 4:3 or tablets.
35. **Anything that hunts the diver registers with `Hunters`** (`IHunter`), so `PredatorAlertUI` shows it. Don't write a second alert.
36. **Mazes stay dark and quiet:** no callout lines inside them, and the Pearl of Luminescence is the only light.
37. **No minigame harms a marine animal, spirit or deity.** Failing costs time, progress or a retry. Only toxic water, geysers and syokoy bites cost HP.
38. **Use `PollutionDirector.MarkCleared` for a zone outside region progress** (the tutorial reef, an early clear), not a fake `ZoneCompletedEvent`.
39. **Builders only fill empty line lists.** After rewriting a dialogue script, clear the scene's list or refill it, then rebuild.
40. **Big environment models are slimmed in Blender before Unity** (Maguayan was 11.3M triangles). Run heavy mesh work in background Blender, not through the live MCP session.
41. **Phones first:** new static scenery should work with `DistanceCuller` and `PhoneShadowTrim`. Run **Apply Phone Texture Limits** after adding textures.
42. **Back up the save before any play-mode test** (rule 3 still holds). Use **Play From** for zones. `IntroCutsceneDirector.Finish` and the tutorial clear checkpoints and flags on purpose.

---

## 10. Known issues & open questions

- **Level 3 Zone 2 (Hinatuan) is in testing.** Sunken Gongs, The Eclipse, the bowl's edge scene and the lure are built (2026-11-27 → 12-01) and still being play-tested.
- **Level 3 Zone 3 (City of Mati) is in revision.** It still runs the first-pass Quiet Dive and Tidegate Steering. Not built: the redressed still deep, Yúmud's keepsake (Lucresia), the exit tunnel and its predators. `YumudWaking`'s narration isn't wired to the cleanse.
- **Level 3 relics aren't items:** the Agung of the Eclipse and Yúmud's Stillness. The Kataw Tangkal ("Sea-Glass Sight") is a proposal. HUD space for extra relic buttons is undecided.
- **The ending scene isn't built.** `EndingFlow` falls back to the credits (or the main menu).
- **The secret ending needs two more keepsakes** (the dive slate in Coron, the photograph in Ajuy), a keepsake flag per region in the save, the hidden pickups and the hub talks (`BranchChoices.SecretAvailable`).
- **Cultural review is pending:** the Mindanao spirits (Bukidnon, Mandaya, Manobo), moving Tambanokano to Hinatuan and Yúmud to Mati, and the Tubod's Baybayin glyphs.
- **Cutscene performance:** the vessel is about 580k triangles with 2K textures, and 0A ran at 9–15 fps in the editor with the Simulator. Profile on a phone.
- **Cutscene gaps:** shot 22 (the wake-up Timeline in `01_Tutorial`) isn't built; the full Main Menu → New Game path with a real save isn't fully exercised; some crew clips are still stand-ins.
- **Maguayan residents builder menu** sits at top-level `Lalim ▸ Maguayan` instead of `Tools ▸ Lalim`.
- **Retired Level 3 code** (four steps, their pieces and DDA assets) is still in the project.
- **Mindanao fix plan rounds 3–5** (cinematography, story bridges, game balance into Maze B and the exit run) are partly covered by the Zone 1/2 reworks. Zone 3 needs them.
- **Two castle models** (`Models/Castle/castle.fbx` and `Models/Environment/Castle/Castle.fbx`) are still both in the project (from Oct 22).
- **`03_NameInput`** is in the build list but no longer reachable from New Game.
- **Capstone paper:** the "audio-first" decision in `CAPSTONE_DOC_REVIEW_2026-11-06.md` §0 is the team's call.
- Earlier open issues not resolved above still apply. See [Oct 22 §10](DETAILED_UPDATES_2026-10-22.md#10-known-issues--open-questions), [Oct 8 §10](DETAILED_UPDATES_2026-10-08.md#10-known-issues--open-questions) and [Oct 4 §10](DETAILED_UPDATES_2026-10-04.md#10-known-issues--open-questions).

---

## 11. Footnotes

[^tests]: The `Lalim.Tests` filter matters: unfiltered runs include URP package tests, and `EditorTests.ValidateDefaultRendererAfterReset` hangs.

[^playfromzone]: `PlayFromZone` copies the real slot-0 save to `lalim_save_slot_0_before_play_from_zone.json` (and SaveManager's own `_backup` copy to `lalim_save_slot_0_backup_before_play_from_zone.json`), then writes a synthetic save for the chosen zone. For Level 3 it marks the Visayas done and grants Moontide, the Kataw gift and the Pearl of Luminescence. If **Restore My Save** is greyed out after a crash, copy the `_before_play_from_zone` file back manually.

---

*Generated 2026-12-01 from the working tree (`git status` against `5422903`), the plan documents and the scripts' own headers. If something here disagrees with the code, the code wins — please update this file.*
