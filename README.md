<p align="center">
  <img src="Assets/Lalim/Sprites/Logos/black_cat.png" width="80" alt="Studio Logo"/>
</p>

<h1 align="center">LALIM</h1>
<h3 align="center">An underwater educational adventure game built in Unity</h3>

<p align="center">
  <img src="https://img.shields.io/badge/Unity-6000.x-black?logo=unity" alt="Unity Version"/>
  <img src="https://img.shields.io/badge/C%23-12.0-239120?logo=csharp" alt="C# Version"/>
  <img src="https://img.shields.io/badge/URP-17.x-blue" alt="URP"/>
  <img src="https://img.shields.io/badge/Branch-hym--test-orange" alt="Branch"/>
  <img src="https://img.shields.io/badge/Platform-iOS%20%7C%20Android%20%7C%20Editor-lightgrey" alt="Platforms"/>
</p>

---

## Table of Contents

1. [What is Lalim?](#1-what-is-lalim)
2. [Lore & Story](#2-lore--story)
3. [Levels at a Glance](#3-levels-at-a-glance)
4. [Getting Started](#4-getting-started)
5. [Project Structure](#5-project-structure)
6. [Core Systems](#6-core-systems)
7. [Gameplay Mechanics](#7-gameplay-mechanics)
8. [Editor Tools](#8-editor-tools)
9. [Tests](#9-tests)
10. [Documentation & Change Log](#10-documentation--change-log)
11. [Known Issues](#11-known-issues)
12. [Contributing](#12-contributing)
13. [License](#13-license)

---

## 1. What is Lalim?

**Lalim** (Tagalog: *depth*) is a third-person underwater exploration and educational adventure game set in the seas of the Philippine archipelago. The player, a young marine biology student, is pulled into the sea and guided by its spirits to heal three increasingly polluted ocean regions: **Luzon**, **Visayas**, and **Mindanao**.

Each level is a self-contained underwater world filled with ambient sea life, its guardian spirits, culture-rooted minigames, and relic rewards. Between levels, the player makes branch choices that decide which of eight endings she reaches. The game is a **capstone project** blending marine biology education, Philippine mythology, and adaptive game design (DDA).

### Tech Stack

| Concern | Choice |
|---|---|
| Engine | Unity 6000.x (Unity 6 LTS) |
| Render Pipeline | Universal Render Pipeline (URP 17.x) |
| Language | C# 12 |
| Cutscenes | Timeline + Cinemachine 3.1.7 |
| Version Control | Git + Git LFS (large binaries) |
| Target Platforms | iOS, Android (16:9 phones), macOS Editor |
| Audio | Unity Audio Mixer (4 channels: Music, SFX, Ambient, Voice) |
| Physics | Unity PhysX (3D) |
| AI/DDA | Custom `ChallengeManager` + per-minigame `MinigameDifficultyProfile` |

---

## 2. Lore & Story

The sea is dying because people stopped keeping the old pact of gratitude, *Kasumpâ akó* ("I am your sworn friend"): take only what you need, give back the first of what you are given, and ask before you take. The sea's guardians are fading with it, and only someone **from** the shore can renew the pact.

On a stormy night, Amansinaya, the ocean's breath, takes a young marine biology student overboard. The Sirena teaches her to live below, takes her to the drowned **Realm of Maguayan**, and sends her through the seas of Luzon, the Visayas and Mindanao to wake their nine guardians. After each island group she stops at **the Waterline**, where sky meets sea, and makes a choice. Each choice hardens into a *mutya* that she offers in Maguayan's temple. The *lola* narrating the whole story turns out to be her, years later, and who she has become depends on what she chose.

The full story bible (plot outline, narration style, lore research, characters) is in **[Story/](Story/README.md)**.

### Guardians & Levels

| Level | Region | Guardians | Mythos |
|---|---|---|---|
| 1 | Luzon (Bani → Lobo → Coron) | **Amansinaya** (Zone 1), **Haik** (Zone 2), **Neguno** (Zone 3) | Ancient Filipino sea gods of the ocean's breath, navigation, and the deep |
| 2 | Visayas (Caluya → Ajuy → Padre Burgos) | **Manunubo** (Zone 1), the **Kataw** and their elder Tatay Jose (Zone 2), **Bakunawa** (Zone 3) | Spirit of the ocean, the merfolk, the moon-eating sea serpent |
| 3 | Mindanao (Laguindingan → Hinatuan → City of Mati) | **Bulalakaw** (Zone 1, Bukidnon), **Tambanokano** (Zone 2, Mandaya), **Yúmud** (Zone 3, Manobo) | Keeper of rivers and springs, the giant tide-crab who chases the Moon, the spirit of the still deep |

### Relics

Guardians gift relics after their tasks. Relics are equippable items used in later levels.

| Relic | Source | Ability |
|---|---|---|
| Water Sampling Kit | The Sirena (tutorial) | Reads pH, salinity and temperature at Level 1's water stations |
| Radiant Conch | Amansinaya (L1 Z1) | Emits a calming pulse; calls fish herds in Level 2 |
| Paraluman (compass) | Haik (L1 Z2) | Passive: points toward the nearest correct sanctuary in Level 2, and to the Oracle in Level 3's Sunken Gongs |
| Woven Net Fragment | Neguno (L1 Z3) | Throwable net used for selective catching in Level 2 |
| Moontide | Manunubo (L2 Z1) | Reveals and activates tide currents (also used in Level 3) |
| Kataw Gift | Tatay Jose (L2 Z2) | Placeholder (proposed: the Kataw Tangkal, "Sea-Glass Sight") |
| Pearl of Luminescence | Bakunawa (L2 Z3) | Lights Mindanao's dark mazes (and gives the diver away to syokoys while lit) |
| Agung of the Eclipse | Tambanokano (L3 Z2) | Planned: a gong pulse that scares hunters away (not an item yet) |
| Yúmud's Stillness | Yúmud (L3 Z3) | Planned: become a hiding spot for a few seconds (not an item yet) |

---

## 3. Levels at a Glance

### Opening — Intro Cutscene & Tutorial ✅
> Scenes: `Scenes/Cutscene/01_Cutscene.unity`, `Scenes/Tutorial/01_Tutorial.unity`

A Timeline cutscene: the prologue in the Realm of Maguayan, the old vessel, the storm, and the fall overboard. The player names herself during the cutscene. In the tutorial she wakes on a polluted reef, and the Sirena teaches every skill one at a time before the water clears.

### Level 1 — Luzon ✅ Complete
> Scene: `Scenes/Levels/01_Luzon/02_Luzon.unity`

Three zones, each with its own guardian, minigames, and relic reward. The diver enters through the Teleport hub and works through each zone from the canyon shallows to the deep tunnel.

| Zone | Guardian | Minigames | Relic |
|---|---|---|---|
| 1 – Shallows | Amansinaya | Trash collection (3rd person) → Trash sorting (1st person) | Radiant Conch |
| 2 – Canyon | Haik | Water readings × 3 areas → Coral site prep + planting × 3 areas | Paraluman (compass) |
| 3 – Deep | Neguno | Ghost-net untangling × 3 areas | Woven Net Fragment |

### Level 2 — Visayas 🚧 In Development
> Scene: `Scenes/Levels/02_Visayas/03_Visayas.unity`

Three zones across the inner Visayan sea. World models, characters, all four minigames, the Kataw village (teachers Camila, Roderick, Nanay Emcy and Enriko), tide currents, glow stones and the ritual audio are in the scene.

| Zone | Location | Guardian | Minigame | Relic |
|---|---|---|---|---|
| 1 | Caluya | Manunubo | Fish gathering (Radiant Conch + herd ribbon) | Moontide |
| 2 | Ajuy | Kataw Elder (Tatay Jose) | Selective catching (Woven Net) | Kataw Gift |
| 3 | Padre Burgos | Bakunawa | School relocation (Bakunawa chase) → Moon Phase Ritual | Pearl of Luminescence |

### Level 3 — Mindanao 🚧 In Development
> Scene: `Scenes/Levels/03_Mindanao/04_Mindanao.unity` · Design: [Lalim Level 3 Mindanao Zones, Spirits and Minigames.md](Lalim%20Level%203%20Mindanao%20Zones,%20Spirits%20and%20Minigames.md)

Tambanokano's tides have stopped, so the Mindanao sea can't flush its poison. A dark maze guarded by syokoys sits between each pair of zones; the Pearl of Luminescence lights it.

| Zone | Location | Guardian | Minigames | Reward | Status |
|---|---|---|---|---|---|
| 1 | Laguindingan | Bulalakaw | Light the Tubod → River Mouth Run | Bulalakaw's Pull (no relic) | ✅ Built |
| 2 | Hinatuan | Tambanokano | Sunken Gongs → The Eclipse | Agung of the Eclipse | 🧪 **In testing** |
| 3 | City of Mati | Yúmud | Quiet Dive → Tidegate Steering | Yúmud's Stillness | ✏️ **In revision** |

### Between levels — Realm of Maguayan, the Waterline, Credits
> Scenes: `Scenes/Others/Maguayan/Maguayan.unity`, `Scenes/Others/Waterline/Waterline.unity`, `Scenes/Others/Credits/Credits.unity`

- **Realm of Maguayan:** the hub. Arrival and temple talks, the Heart of the Sea, three mutya offering bowls, a portal to the arches, and swimming residents. The whole city opens up on later visits.
- **The Waterline:** the branch scene after each island group (dusk, full moon, dawn). She chooses by swimming into one of three identical stone circles.
- **Credits:** an ABZÛ-style camera glide through Maguayan. The ending scene isn't built yet, so the game goes to the credits.

---

## 4. Getting Started

### Prerequisites

- **Unity 6000.x** (the exact version the project was created with)
- **Git LFS** installed: the project uses LFS for FBX models, textures, video and audio. Run `git lfs install` once after cloning. The environment models are large (Mindanao alone is about 1 GB).
- A Mac with **Xcode** installed (for Metal shader warm-up recordings and iOS builds).

### Cloning

```bash
git clone https://github.com/Ombrei/Lalim_Capstone_Final.git
cd Lalim_Capstone_Final
git lfs pull
```

### Opening

1. Launch **Unity Hub**.
2. Click **Add → Add project from disk** and select the cloned folder.
3. Open the project. Unity will import assets and compile scripts (this can take a long time the first time).
4. ⚠️ If you see a package resolve error about `com.coplaydev.unity-mcp`, **remove that line from `Packages/manifest.json`**. It's a local path to a Claude↔Unity bridge tool that only exists on the original dev machine.

### Playing the Game

**Full flow (recommended):**
1. Open `Scenes/00_BootSequence/00_BootSequence.unity`
2. Press **Play**
3. Order: Boot → Splash → Main Menu → New Game → Intro cutscene (name prompt) → Tutorial → Realm of Maguayan → portal → Teleport arches → Level 1

**Jump to a zone (Levels 1–3):**
- **Tools ▸ Lalim ▸ Play From ▸ Level N · Zone M**: plays the zone with a synthetic save and restores your real save when Play stops. After a crash, run **Play From ▸ Restore My Save**.

**Level 1 directly:**
1. Open `Scenes/Levels/01_Luzon/02_Luzon.unity`
2. Press **Play**: `DevBootstrapper` loads all managers and restores save slot 0

**Replay Level 1 from the beginning:**
- **Tools ▸ Lalim ▸ Level 1 ▸ Reset Level 1 Progress**

### Dev Hotkeys (Editor & Dev Builds)

| Key | Action |
|---|---|
| P | Skip the intro cutscene / the tutorial |
| F9 | Ability / vitals debug readout |
| F10 | Toggle infinite stamina |
| F11 | Cycle difficulty preset (0 / 0.5 / 1) |
| I | Toggle inventory modal (ignored while typing in a text box) |
| 1 | Press the equipped relic's HUD button (in the mazes: light or dim the Pearl) |

### Save File Location (macOS)

```
~/Library/Application Support/DefaultCompany/Lalim_Capstone_Final/lalim_save_slot_0.json
```

---

## 5. Project Structure

```
LALIM/
├── Assets/
│   ├── Lalim/                  ← All project-specific content
│   │   ├── Animations/         ← Player, dugong, cutscene character controllers
│   │   ├── Audio/              ← Music, Ambient, SFX (split by level), Cutscene/ (CC0 recordings)
│   │   ├── Data/               ← ScriptableObjects: items, difficulty, config
│   │   │   ├── Difficulty/     ← Per-minigame DDA profiles (Levels 1–3)
│   │   │   └── Items/          ← Relic and tool item data
│   │   ├── Materials/          ← URP materials (Cutscene/, Mindanao/, Visayas/, VFX/, Environment/…)
│   │   ├── Models/             ← FBX models
│   │   │   ├── Bakunawa/       ← Bakunawa_Scaled.fbx (with its own animations)
│   │   │   ├── Cutscene/       ← Vessel, cabin, islands, crew, fishermen, birds, wave
│   │   │   ├── Environment/    ← Luzon/, Visayas/, Mindanao/, Maguayan/, Waterline/, Tutorial/
│   │   │   ├── Kataw/          ← 6-body merfolk rig
│   │   │   ├── MC/PlayerRigged/← Mixamo-rigged player + clips
│   │   │   ├── Sirena/, Manunubo/, Bulalakaw/, Tambanokano/, Yumud/, Syokoy/ …
│   │   │   ├── relics/
│   │   │   └── sea creatures + elements (fbx)/
│   │   ├── Prefabs/
│   │   │   ├── Characters/     ← Kataw, Sirena and spirit prefabs
│   │   │   ├── Core/           ← Per-manager scene prefabs
│   │   │   ├── Creatures/      ← Wanderers, residents, boss models
│   │   │   ├── LevelFlow/      ← Reusable quest-system prefabs (+ PF_SirenaCoachBox)
│   │   │   ├── LevelTemplate/  ← Zone template prefabs (for Lvl 2 & 3)
│   │   │   ├── Relics/         ← Relic world-model prefabs
│   │   │   └── UI/             ← HUD, modals (Settings, SaveSlots), loading screen
│   │   ├── Resources/          ← Runtime-loaded assets
│   │   │   ├── Audio/          ← MusicLibrary.asset, SfxLibrary.asset
│   │   │   ├── SeaCreatureClips.asset
│   │   │   └── ShaderWarmup/   ← Per-scene .graphicsstate files
│   │   ├── Scenes/
│   │   │   ├── 00_BootSequence/
│   │   │   ├── 01_SplashScene/
│   │   │   ├── 02_MainMenu/    ← underwater menu scene
│   │   │   ├── 03_NameInput/   ← no longer in the New Game path
│   │   │   ├── 04_Loading/
│   │   │   ├── Cutscene/       ← 01_Cutscene.unity (intro)
│   │   │   ├── Levels/
│   │   │   │   ├── 01_Luzon/   ← 02_Luzon.unity  ✅
│   │   │   │   ├── 02_Visayas/ ← 03_Visayas.unity 🚧
│   │   │   │   ├── 03_Mindanao/← 04_Mindanao.unity 🚧
│   │   │   │   └── _Template/  ← 00_LevelTemplate.unity
│   │   │   ├── Others/         ← TeleportScene/, Maguayan/, Waterline/, Credits/
│   │   │   └── Tutorial/       ← 01_Tutorial.unity
│   │   ├── Scripts/
│   │   │   ├── Abilities/      ← SurgeAbility, RiptideAbility, SwimStaminaPool…
│   │   │   ├── Challenges/     ← Per-minigame components
│   │   │   │   ├── Catching/   ← NetThrower, NetBag, RootPool…
│   │   │   │   ├── Gathering/  ← Herd, ConchCall, Predator, Hunters…
│   │   │   │   ├── GhostNet/   ← GhostNetMinigame, NetPuzzle…
│   │   │   │   ├── Mindanao/   ← Tubod, geysers, gongs, Tambanokano, syokoys…
│   │   │   │   ├── MoonRitual/ ← MoonPhases, MoonCircle
│   │   │   │   └── Relocation/ ← Bakunawa, Sanctuary, ReleaseSpot…
│   │   │   ├── Core/           ← GameConstants, SaveManager, MusicDirector, DeviceProfile…
│   │   │   ├── Cutscene/       ← IntroCutsceneDirector, credits, cutscene motion
│   │   │   ├── DDA/            ← ChallengeManager, Level1–3 difficulty knobs
│   │   │   ├── Editor/         ← All Tools ▸ Lalim menu scripts
│   │   │   ├── Editor/Tests/   ← EditMode unit tests
│   │   │   ├── Inventory/      ← InventoryManager, RelicLoadout, ItemData…
│   │   │   ├── Mechanics/      ← PlayerController, creatures, zones, Maguayan, CinemaShots
│   │   │   │   ├── Branch/     ← Waterline branch scenes, endings
│   │   │   │   ├── Mutya/      ← Offerings, Heart of the Sea
│   │   │   │   └── Quest/      ← LevelFlowDirector, ZoneQuest, QuestStep types, dialogue scripts
│   │   │   ├── Tutorial/       ← TutorialDirector, beats, gates, Sirena
│   │   │   └── UI/             ← HUD, modals, dialogue, toasts, tutorial UI
│   │   ├── Shaders/            ← Water surface, stylized water, spirit glow, vortex, light rays…
│   │   ├── Sprites/            ← 2D art: portraits, logos, UI icons
│   │   ├── Timelines/          ← Intro/IntroCutscene_Blockout.playable
│   │   ├── UnderwaterMenu/     ← Main-menu scripts, materials, textures, seabed mesh
│   │   └── Videos/             ← LoadingReef_Loop.mp4, PortalSwirl_Loop.mp4
│   ├── URPDefaultResources/    ← URP renderer and quality configs
│   └── _Recovery/              ← Unity crash copies (ignored by .gitignore)
├── Packages/                   ← Unity Package Manager
│   └── manifest.json           ← ⚠️ Remove com.coplaydev.unity-mcp line before committing
├── ProjectSettings/
├── Story/                      ← Story bible (plot, narration, lore, characters)
├── CHANGELOG.md                ← Dated change log
├── CONTRIBUTING.md             ← How to contribute
├── CREDITS.md                  ← Credits text (used by the credits scene)
├── DETAILED_UPDATES_2026-10-04.md  ← Deep-dive: Sep 26 → Oct 4 changes
├── DETAILED_UPDATES_2026-10-08.md  ← Deep-dive: Oct 4 → Oct 8 changes
├── DETAILED_UPDATES_2026-10-22.md  ← Deep-dive: Oct 8 → Oct 22 changes
├── DETAILED_UPDATES_2026-12-01.md  ← Deep-dive: Oct 22 → Dec 1 changes
├── TUTORIAL_IMPLEMENTATION_PLAN.md, INTRO_CUTSCENE_SHOT_LIST.md, MINDANAO_FIX_PLAN.md
├── Lalim Level 3 Mindanao Zones, Spirits and Minigames.md
├── CAPSTONE_DOC_REVIEW_2026-11-06.md
├── GEMINI.md                   ← AI agent rules (Antigravity/Gemini)
├── CLAUDE.md                   ← AI agent rules (Claude)
├── LEVEL1_IMPLEMENTATION_PLAN.md
└── graphify-out/               ← Dev-tool graph dump (ignored by .gitignore)
```

---

## 6. Core Systems

### Scene Flow

```
Boot → Splash → Main Menu ─New Game→ Intro Cutscene (name) → Tutorial → Realm of Maguayan
                    │                                                        │ portal
                Load Game ──────────────────────────────────────→ Teleport arches → Level
                    │                                                        │
                 Credits                         first time: Waterline (branch choice)
                                                                             │
                                                Realm of Maguayan (offer the mutya) → arches → next level
After Branch 3: third mutya offered → ending (not built yet) → Credits → Main Menu
```

- Loading screens **crossfade** into the incoming scene (never through black).
- The loading screen does real staged loading (memory → scene → shader warm-up) and shows what it's doing.
- `MusicDirector` (`DontDestroyOnLoad`) carries BGM seamlessly across all loads.

### Quest System

Each level follows the same loop per zone:

```
ZoneQuest (toxic water enters) →
  TalkStep (statue dialogue) →
  [Minigame Steps] →
  RelicRewardStep →
  CleanseZoneStep (pollution recedes; filmed wide shot) →
  UnlockBarrierStep →
  LevelExitStep (→ Waterline or Maguayan)
```

`LevelFlowDirector` drives zones in order. On resume, it restores completed step IDs and places the player at the last checkpoint.

### Story, Dialogue & Filming

- Every line goes through `DialogueManager`. Lola's narration uses the narration look (`DialogueLine.isNarration`: no box, large white text on a soft shadow).
- Level talks are filmed by `StatueDialogueRouter` (base shot, close-ups on first and last lines, her lines on her, the relic). The Waterline, Maguayan's temple and the tutorial use `CinemaShots` + `LineDirector` (lens in mm, each shot held about 4 s).
- Branch choices are stored as plain circle indices (`SaveData.branchChoices`). `EndingResolver` turns them into one of eight endings.

### Audio Architecture

```
MusicDirector (DontDestroyOnLoad) — session BGM, crossfades in 2.5 s
  └─ MusicLibrary (Resources/Audio/MusicLibrary) — scene → BGM mode
ZoneAmbience (per level) — zone ambient beds, crossfades in 3 s
Sfx + SfxLibrary (Resources/Audio/SfxLibrary) — shared cue set
AmbientOneShots — fire-and-forget positional sounds
CutsceneAudio — the intro's music cues, beds and one-shots on the director's clock
UiTapSound (DontDestroyOnLoad) — ButtonTap on every menu press
AudioLevels — Music / SFX / Ambient / Voice mixer knobs
```

To add a new SFX cue: add it to the `SfxCue` enum → add an entry to `SfxLibrary` → call `Sfx.Play(SfxCue.X)`.

### Save System

- **Slots:** three save slots (`lalim_save_slot_N.json` + `_backup`), managed through the shared save-slot modal (Load from the main menu, Save from the pause menu, with rename and delete).
- **Data saved:** player name, zone/step progress, checkpoint ID, HP, stamina, cooldowns, equipped relics, swim-bar fill, shuffle draws, branch choices and the ending.
- **Autosave:** triggers after each zone is cleansed, on level exit, and when a relic is equipped. A new game only claims a slot when the player saves.
- **Safety:** never run step completion code against the real save without a backup. Use **Play From** for zone tests.

### Graphics Settings & Performance

- `DeviceProfile` picks a preset (Smooth · Medium · High · Ultra) from the device's memory on a fresh install.
- The Quality tab adds Anti-Aliasing, Post-Processing quality, Depth of Field, Low Power Mode (30 fps) and an Ultimate Quality switch.
- At runtime, `DistanceCuller` switches far scenery off by grid cell, `PhoneShadowTrim` stops small props casting shadows on phones, and the depth-fog pass runs only in scenes that use it.

### Dynamic Difficulty Adjustment (DDA)

- Each minigame has a `MinigameDifficultyProfile` asset in `Data/Difficulty/`.
- `ChallengeManager` publishes `ChallengeCompletedEvent` / `ChallengeFailedEvent` and tracks time, errors, and hints used.
- The `ExplorationMetricsTracker` adjusts the next difficulty knob value (0 = easiest, 1 = hardest).
- Knob names are defined in `Level1DifficultyKnobs`, `Level2DifficultyKnobs` and `Level3DifficultyKnobs`.

### Abilities

| Ability | Input | Key Rule |
|---|---|---|
| Surge (basic) | Tap Shift / button | 8 m dash, chainable 3× as a combo; charges the swim bar |
| Riptide (basic) | Hold 0.6 s | 1.75× speed; spends swim-bar segments (10 s each) |
| Spirit Sense | Q | Costs 1 orb; a sea-angel guide leads to the objective; Spirit Glow on targets |
| Tidebond | — | Ride the dugong at 2.25×; 7 s cooldown |
| Seagrass Mend | Dugong card | Heals 30 HP over 3 s; 40 s cooldown |
| Bubble Barrier | — | 20 s toxic + hit shield; charges from swimming and skills |

**Swim stamina bar:** 6 segments. Surge combo 1 = +⅓ seg, combo 2 = +½ seg, combo 3 = +1 full seg. Riptide spends 1 segment per 10 s.

---

## 7. Gameplay Mechanics

### Tutorial

The Sirena teaches one skill at a time in a small coach box at the top left, with HUD spotlights ("Tap to use Surge"): HP → movement → Surge → Riptide → Spirit Sense (finding her lost Water Sampling Kit) → inventory → Tidebond → Seagrass Mend → Bubble Barrier. Abilities stay locked until taught. The toxic water clears at the end, and a cave opens to the Realm of Maguayan.

### Minigames — Level 1

| Minigame | View | Mechanic |
|---|---|---|
| Trash Collection | 3rd person | Swim to glowing trash, tap to pick up |
| Trash Sorting | 1st person | Drag trash into the correct shrine bowl |
| Water Readings | 1st person | Tap STOP while the needle is in the green band |
| Coral Site Prep & Planting | Top-down | Swipe algae → tap dead corals → plant Coral Seed |
| Ghost-Net Untangling | Top-down | Tap tangled rope nodes to untangle the net mesh |

### Minigames — Level 2

| Minigame | Mechanic |
|---|---|
| Fish Gathering (Caluya) | Blow the Radiant Conch to calm scared herds and guide them to Manunubo's light; evade predator sharks using hiding zones |
| Selective Catching (Ajuy) | Throw the Woven Net at the right fish schools (Spirit Sense colours targets); don't catch protected species |
| School Relocation (Padre Burgos) | Carry schools in the net-bag to matching sanctuaries while Bakunawa patrols and hunts you |
| Moon Phase Ritual (Padre Burgos) | Stand in 8 shuffled stone circles in moon-phase order (New → Waning Crescent) to appease Bakunawa; a wrong circle restarts the ritual |

### Minigames — Level 3

| Minigame | Mechanic |
|---|---|
| Light the Tubod (Laguindingan) | Return six Baybayin glyph tiles to their standing stones (the heavy one needs the dugong), then turn the stones as mirrors to carry the sunlight into the spring's crystal |
| River Mouth Run (Laguindingan) | Ride the woken river behind Bulalakaw through erupting geysers and break three junk dams with a mid-dash Surge; Bulalakaw offers a Pull when you fall behind |
| Sunken Gongs (Hinatuan) | Find six lost gongs and hang them on the Oracle's chains; a knocked gong sings and Tambanokano walks toward the sound. A hung gong can be rung on purpose as a lure |
| The Eclipse (Hinatuan) | Tambanokano climbs for the full Moon; ring the gong he faces to sink him back into his tide-hole while dodging his claws |
| Quiet Dive (City of Mati) | Plant survey stakes across the fragile trench floor without filling the silt meter *(in revision)* |
| Tidegate Steering (City of Mati) | Turn stone tide-gates so one unbroken stream flushes the still deep *(in revision)* |
| Mazes (between zones) | Pitch black; light the Pearl to see (it also shows you to the syokoys). Syokoys roam and bite; hide in weed, on the dugong or in the Bubble Barrier with the Pearl out |

### Underwater Feel

- Behind-the-back third-person camera with a wall-safe spring arm.
- Water surface overhead (Snell's window) and moving caustics on the seabed (`SeabedCaustics`).
- `CaveDarkness`: light and fog darken under rock and come back under skylights.
- `DiverIdleFloat`: bob + sway + 72° upright lean when still.
- `TideCurrent`: path-based currents, invisible until the Moontide relic is equipped.
- Rigged sea creatures animated via `CreatureRig` + `SeaCreatureClips`; baked-mesh creatures in the Visayas and Mindanao driven by `AmbientSwimmers`.
- `KatawVillager`: Kataw NPCs bob, watch the diver, glow amber (quest givers), and emit ambient hums.

---

## 8. Editor Tools

All tools live under **Tools ▸ Lalim** in the Unity menu bar (except **Lalim ▸ Maguayan ▸ Build Residents**).

### Opening, Hub & Branch Scenes

| Tool | What it does |
|---|---|
| **Cutscene ▸ Build Intro Blockout** | Rebuilds `[IntroCutscene]` and its Timeline in `01_Cutscene` (hand edits under it are replaced) |
| **Cutscene ▸ Setup Vessel Materials / Setup Rigged Crew / Bake Cutscene Audio** | The vessel's materials, the crew's rigs, the ambience loops |
| **Player ▸ Setup Rigged Player** | Puts the Mixamo-rigged model into the player prefab |
| **Tutorial ▸ Build Tutorial Scene** | Wires `01_Tutorial` (safe to rerun) |
| **Tutorial ▸ Build Sirena Box Prefab / Auto Play-Through** | The Sirena coach box; plays and times the tutorial in play mode |
| **Teleport Scene ▸ Add Sirena And Dugong** | The Sirena, the dugong and their spots at the arches |
| **Lalim ▸ Maguayan ▸ Build Residents** | The Realm's swimming residents |
| **Waterline ▸ Build Waterline Scene / Build Portal Prefab** | The branch-scene set and its portal |
| **Credits ▸ Build Credits Scene** | The end credits from a copy of Maguayan |

### Level 1 Tools

| Tool | What it does |
|---|---|
| **Level 1 ▸ Build Level Flow** | Idempotent build of all zone/step objects in 02_Luzon |
| **Level 1 ▸ Reset Level 1 Progress** | Clears save slot 0 progress for Level 1 |
| **Level 1 ▸ Water Surface And Caustics** | The water overhead and seabed caustics |
| **Level 1 ▸ Scatter Zone 1 Trash** | Re-places zone 1 trash pickups flat on the sand |
| **Level 1 ▸ Set Up Statue Talk Framing** | Places TalkPoint/TalkDugong + 3/4 camera for each statue |
| **Level 1 ▸ Drape Ghost Nets** | Lowers and levels ghost nets over their animals |
| **Level 1 ▸ Find Zone 2 Sites** | Geometry-tests zone 2 floor, installs pool into `ZoneSiteShuffle` |

### Level 2 Tools

| Tool | What it does |
|---|---|
| **Level 2 ▸ Build Zone 3 Glow Stones** | Fluorescent pebble clusters along Trench B and the Padre Burgos abyss |
| **Relics ▸ Build Pearl of Luminescence** | Optimised Pearl mesh + material; rebuilds `PF_Relic_PearlOfLuminescence` in place |
| **Relics ▸ Build Kataw Gift Placeholder** | Rebuilds `PF_Relic_KatawGift_PH` with the necklace placeholder |

**Code-only Level 2 builders (no menu item yet)**: call from an editor script or the Unity MCP bridge with `03_Visayas` open:

| Class | What it does |
|---|---|
| `Level2Currents.Build(…)` | Threads Moontide current routes through Visayas open water |
| `Level2KatawVillage.Build(seed)` | Places Kataw family groups in Ajuy's root village |
| `Level2LevelPieces.Build…()` | Ajuy throwing ledges and lip lantern; Padre Burgos abyss ladders and hide caves |

### Level 3 Tools

| Tool | What it does |
|---|---|
| **Level 3 ▸ Build Zone 1 / Zone 2 / Zone 3 Games** | Each zone's games and its guardian's lines |
| **Level 3 ▸ Build Look** | Each zone's water, light, caustics and god-ray shafts |
| **Level 3 ▸ Build Kit Materials / Set Colliders / Scan Maze Tunnels** | Set materials, colliders on solid pieces, maze graphs from the real tunnels |
| **Level 3 ▸ Build Maze A / Maze B Syokoys** · **Rebuild Maze Syokoys Only (A and B)** | Maze guards, crevices and checkpoints |
| **Level 3 ▸ Fit Toxic Water (Zones + Tunnels)** | Zone-wide and tunnel toxic volumes |
| **Level 3 ▸ Build Zone 1 Glow Stones / Tubod Baybayin Glyphs** | Cavern glow stones; the Tubod's glyph textures |
| **Level 3 ▸ Build Ambient Swimmers (sea life)** | Makes the level model's ~760 sea animals swim |
| **Level 3 ▸ Create Difficulty Profiles** | Creates or tops up the Level 3 DDA assets |

### Testing, Performance & Setup Tools

| Tool | What it does |
|---|---|
| **Play From ▸ Level 1–3 · Zone 1–3** | Launches a zone with a synthetic save; the real save is restored on Play stop |
| **Play From ▸ Restore My Save** | Restores the real save if Unity crashed during a Play From test |
| **Performance ▸ Apply / Report Phone Texture Limits** | Android and iOS texture size and ASTC overrides |
| **Use Rigged Sea Creatures** | Builds `SeaCreatureClips.asset`; swaps Luzon's static meshes for rigged FBX |
| **Add Solid Scenery Colliders** | Adds mesh colliders to arches, walls, rocks by name prefix |
| **Level Template ▸ Build Template Prefabs / Create Template Scene / Add Missing Level Pieces / Fix Up Level IDs** | Level template workflow. **Fix Up Level IDs is required after duplicating the template.** |
| **Abilities ▸ Build Ability HUD / 6. Build Pause Modal / 7. Build Settings Modal / 8. Build Save Slots Modal** | HUD and modal builders |
| **Build Reusable Level Prefabs** | Saves all `Prefabs/LevelFlow/` prefabs from the open scene |
| **UI ▸ Use UI Prefabs In Open Scene** | Applies shared UI prefabs to the open scene |

---

## 9. Tests

EditMode tests under `Lalim.Tests`: **119 `[Test]` methods and 20 `[TestCase]` rows** in 14 files (counted 2026-12-01; the full suite hasn't been re-run since the Oct 4 pass).

```
Window ▸ General ▸ Test Runner ▸ EditMode
Filter assembly/group to: Lalim.Tests
```

> ⚠️ **Do NOT run unfiltered.** An unfiltered run pulls in ~570 URP package tests, and one (`EditorTests.ValidateDefaultRendererAfterReset`) hangs indefinitely.

Tests cover: abilities, stamina math, dialogue and story lines (Levels 1–3, the Realm of Maguayan), branch endings, mutya offerings, DDA, settings presets, save/load, inventory, quest steps, and scene-loading helpers.

**Pure-math classes that still need tests:**
- `SwimStaminaPool`: charge rules, Riptide segment consumption, refill
- `RelicLoadout`: equip/unequip, cooldown timing
- `ZoneSiteShuffle`: seed-stable draw, spacing
- `MoonPhases`: glyph generation, phase colour lookup, order correctness
- `WaterBrightness.Contrast`: luminance formula at the 0.25 and 0.45 boundaries
- `PlanktonByZone`: band selection and blend rate
- `SchoolReleaseSwirl`: figure-eight path math, done callback timing

---

## 10. Documentation & Change Log

| Document | What it covers |
|---|---|
| **[DETAILED_UPDATES_2026-12-01.md](DETAILED_UPDATES_2026-12-01.md)** | All work from 2026-10-22 → 2026-12-01 (uncommitted): intro cutscene, rebuilt tutorial, Realm of Maguayan, the Waterline and endings, credits, Level 3 Mindanao (Zones 1–2 reworked; Zone 2 in testing, Zone 3 in revision), spirit models, graphics settings and phone performance, save-slot modal, story bible. 1,414 files added (after the 2026-12-01 clean-up). |
| **[DETAILED_UPDATES_2026-10-22.md](DETAILED_UPDATES_2026-10-22.md)** | All work from 2026-10-08 → 2026-10-22: underwater main menu, Bakunawa v2 and boss encounter, Pearl of Luminescence and Kataw Gift models, dialogue portraits, Moon Phase Ritual, School Relocation, Selective Catching, Fish Gathering, Level 2 editor tools. Committed as `372643b` + `372d601`. |
| **[DETAILED_UPDATES_2026-10-08.md](DETAILED_UPDATES_2026-10-08.md)** | All work from 2026-10-04 → 2026-10-08: audio system, swim-bar redesign, inventory and relic HUD, Level 2 groundwork, creature animation pipeline, scene tools. ~86 files added. |
| **[DETAILED_UPDATES_2026-10-04.md](DETAILED_UPDATES_2026-10-04.md)** | All work from 2026-09-26 → 2026-10-04: the skill kit, HUD, Level 1 build (3 zones, 5 minigames), scene flow, dialogue, relics, teleport hub, loading screen. 545 files added. |
| **[Story/](Story/README.md)** | The story bible: plot outline, narration style, lore research, continuity check, one file per character. Read it before writing any line. |
| **[Lalim Level 3 Mindanao Zones, Spirits and Minigames.md](Lalim%20Level%203%20Mindanao%20Zones,%20Spirits%20and%20Minigames.md)** | Level 3 design: spirits, minigames, flow, DDA values, asset status. |
| **[MINDANAO_FIX_PLAN.md](MINDANAO_FIX_PLAN.md)** | Audit of the Mindanao scene and its fix rounds (Round 1, the look, done). |
| **[TUTORIAL_IMPLEMENTATION_PLAN.md](TUTORIAL_IMPLEMENTATION_PLAN.md)** | The tutorial's design and build record (P0–P6). |
| **[INTRO_CUTSCENE_SHOT_LIST.md](INTRO_CUTSCENE_SHOT_LIST.md)** | The intro cutscene's shots, dialogue, assets, audio, decisions and build record. |
| **[CAPSTONE_DOC_REVIEW_2026-11-06.md](CAPSTONE_DOC_REVIEW_2026-11-06.md)** | The capstone paper checked against the build, with paste-ready text. |
| **[CREDITS.md](CREDITS.md)** | The credits text. |
| **[CHANGELOG.md](CHANGELOG.md)** | Concise version-keyed change log. |
| **[CONTRIBUTING.md](CONTRIBUTING.md)** | How to set up, branch, submit work, and follow code conventions. |
| **[LEVEL1_IMPLEMENTATION_PLAN.md](LEVEL1_IMPLEMENTATION_PLAN.md)** | Original implementation plan for Level 1 (zones, lore research, DDA, achievements). |
| **[CHALLENGES_SETUP_GUIDE.md](CHALLENGES_SETUP_GUIDE.md)** | How to set up and configure each type of minigame challenge. |
| **[GEMINI.md](GEMINI.md)** | Rules and conventions for AI assistants using the Antigravity/Gemini toolchain. |
| **[CLAUDE.md](CLAUDE.md)** | Rules and conventions for AI assistants using Claude. |

---

## 11. Known Issues

- **Nothing since 2026-10-22 is committed.** See [DETAILED_UPDATES_2026-12-01.md](DETAILED_UPDATES_2026-12-01.md) §2 before staging (large binaries, AI-tool folders, personal documents).
- **Level 3 Zone 2 (Hinatuan) is in testing; Zone 3 (City of Mati) is in revision.** Zone 3 still runs the first-pass games; its exit tunnel and predators aren't built.
- **Level 3 relics aren't items yet:** the Agung of the Eclipse and Yúmud's Stillness. The Kataw Gift's ability is still a proposal.
- **The ending scene isn't built.** The game goes to the credits instead. The secret ending's keepsakes aren't built either.
- **No Padre Burgos zone BGM.** `Audio/Music/PadreBurgos/` holds only the 8 ritual melodies and the Bakunawa lullaby.
- **Cultural review pending** for the Mindanao spirits and the Tubod's Baybayin glyphs.
- **Cutscene performance** on phones needs profiling (the vessel is about 580k triangles).
- **Shader warm-up recordings only exist for Metal (Mac/iOS).** Android (Vulkan/GLES) needs recordings from a connected device.
- **Old tracked dev files:** `.gitignore` covers `graphify-out/`, `Assets/Screenshots/`, `.obsidian/` and `Captures/`, but one screenshot and `.claude/settings.json` were committed earlier and are still tracked. Untrack them with `git rm --cached <path>` if they shouldn't be in the repo. (The stale `Scripts/Core/graphify-out/`, `Assets/_Recovery/` and `Assets/_AxisTest/` were removed in the 2026-12-01 clean-up.)
- **`Packages/manifest.json`** has a local-path MCP package. Remove it before committing to shared branches.

---

## 12. Contributing

See **[CONTRIBUTING.md](CONTRIBUTING.md)** for the full guide.

Quick summary:
- Branch from `hym-test` (the active dev branch)
- Follow the conventions in `GEMINI.md` (AI agents) or this README (humans), and read the story bible before writing lines
- Run the `Lalim.Tests` EditMode suite before submitting
- Never commit `Assets/_Recovery/`, `graphify-out/` (repo root) or `Assets/Lalim/Scripts/Core/graphify-out/`, `Assets/Screenshots/`, `Captures/`, `.claude/`, or the local MCP package path (`.gitignore` covers all of these except `.claude/settings.json` and the manifest line). The AI-tool folders (`skills/`, `blender-skills/`, `.claude/skills/`) and root `*.docx` files are git-ignored too.

---

## 13. License

See **[LICENSE](LICENSE)** for terms.

This project is an academic capstone and is not currently open for commercial use.

---

*Last updated: 2026-12-01 — if this README disagrees with the code or detailed update docs, the code wins.*
