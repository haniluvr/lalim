# Capstone document review: consistency with the current build

Document reviewed: `Capstone1Document_HOMBRE_FILIO_MARQUEZ_RENTOY_PAGADUAN.docx` (June 2026).
Compared against the code and scenes on `hym-test` (including uncommitted work as of 2026-11-06), `README.md`, `DETAILED_UPDATES_2026-10-04/08/22.md`, `TUTORIAL_IMPLEMENTATION_PLAN.md`, `INTRO_CUTSCENE_SHOT_LIST.md` and `Lalim Level 3 Mindanao Zones, Spirits and Minigames.md`.

## How to use this file

Each item says Keep, Modify, Remove or Add, gives the reason in a line or two, and then gives the text to paste into the document as a quote block. The paste text copies the document's own style ("Name - description" bullets, present tense) so it can go straight into the .docx.

Text in [square brackets] is a choice or a number only the team can fill in. Delete the brackets once it's decided.

The paste text describes the game as it is currently designed. That includes Level 3 parts that are still in progress (the Mindanao minigames are coded but not committed, Bulalakaw has no model yet, and the Kataw Gift's ability is still a proposal). A proposal document can describe planned features, so this is fine. Just don't call them finished in Chapter 4.

## 0. Decide first: "audio-first"

The document's central claim is that LALIM is audio-first: spatial audio is "the main navigation mechanic" and the visuals are kept light to save the GPU. Chapter 1's scope, Tables 1 to 3, the Sky comparison, SDG 10 and the HRTF definition all depend on it.

The build is a visual third-person 3D game. Players find their way with the joystick, the quest box, the Spirit Sense wisp and glow, the Compass bar and glow stones, and the scenes use caustics, a custom water-surface shader and a procedurally animated Bakunawa. Spatial audio supports this:

- Settings has Spatial audio and Headphone optimization toggles (`GameSettings`).
- `AudioNavigationManager` plays escalating audio hints (a subtle cue, then a ping, then a voice hint) at 30, 60 and 90 seconds, and DDA adjusts those delays.
- There is zone ambience, positional sound effects, whale calls in the tutorial and the moon-ritual melodies.
- Unity's spatializer plugin is empty (`ProjectSettings/AudioManager.asset`), so there is no HRTF, only standard stereo panning.

All replacement text below describes the game as "3D exploration supported by spatial audio cues." If the team would rather build real audio-only navigation, the document can stay as it is, but that is a large amount of new work.

## 1. Title and name

Modify. The cover uses "Sea Conservation", but several places use "Sea Exploration".

Find these and replace them:

- Project Objectives (main objective), which leaves out the DDA part of the title.
- Chapter 2 introduction, first paragraph.
- Chapter 3 introduction, first paragraph.
- Measurable Benefits, first sentence.
- Appendix C (AI Declaration Statement).

Replace every version of the title with:

> LALIM: A 3D Mobile Game Application for Philippine Sea Conservation using a Rule-Based Dynamic Difficulty Adjustment Algorithm

## 2. Chapter 1: Project Objectives

Modify all four parts.

- The main objective omits the full title, the target users and the partner agency.
- Objective 1 can't be measured as written. It should name what is built.
- Objective 2 should name the inputs the DDA actually uses.
- Objective 3 lists eight ISO/IEC 25010 characteristics, but the Conceptual Framework lists six (no Maintainability or Portability). Pick one list and use it in both places.

ISO/IEC 25010 was revised in 2023: Usability became Interaction Capability, Portability became Flexibility, and Safety was added. Cite the 2011 version on purpose, or switch to the 2023 names everywhere.

Replace the whole Project Objectives section with:

> The main objective of the study is to develop LALIM: A 3D Mobile Game Application for Philippine Sea Conservation using a Rule-Based Dynamic Difficulty Adjustment Algorithm, an educational game that supports the marine conservation awareness efforts of the Bureau of Fisheries and Aquatic Resources (BFAR) among children aged 8–12.
>
> Specifically, the study aims to:
>
> - Design and develop a 3D underwater game with three regional levels (Luzon, Visayas and Mindanao), each made of three zones guided by a Philippine sea deity or water spirit, with fifteen conservation minigames that address the marine issues identified by BFAR: marine debris and waste segregation, water quality, coral and habitat restoration, ghost nets, selective catching that spares protected species, and land-based pollution and siltation.
> - Implement a rule-based Dynamic Difficulty Adjustment (DDA) algorithm that scores each minigame on errors, hesitation time, completion time, time to the first correct action and hint use, combines this with exploration metrics (deaths, near-deaths and remaining health), and adjusts a single on-device difficulty value that sets each minigame's Easy, Normal and Hard parameters.
> - Integrate Philippine maritime mythology into the gameplay through deity-guided quests, relic rewards and myth-based mechanics, such as the Moon Phase Ritual that appeases the Bakunawa.
> - Evaluate the application using the ISO/IEC 25010 standard for [Functional Suitability, Performance Efficiency, Compatibility, Usability, Reliability, Security, Maintainability and Portability] with IT and game development experts, and assess its usability and engagement with children aged 8–12 using a Likert-scale instrument.

An optional fifth objective, if the panel wants an educational outcome:

> - Measure the change in players' marine conservation awareness through a pre-test and post-test administered before and after gameplay.

## 3. Chapter 1: Scope

### 3.1 Gameplay

#### Audio-First Exploration System

Modify. Spatial audio supports navigation but isn't the primary mechanic, and there is no binaural (HRTF) processing.

> 3D Exploration with Spatial Audio Cues - Players swim through 3D underwater environments in third person using an on-screen joystick, with optional gyroscope camera control. Spatial audio supports navigation and immersion: zone ambience, distant whale calls, creature sounds and other effects are heard from where they happen in the world, and players can optimize the audio for headphones or phone speakers. When a player stops making progress, the game plays audio hints that grow stronger over time.

#### Marine Conservation Narrative and Environmental Storytelling

Modify. Keep the list of issues, add land-based pollution and siltation, and replace "coastal sceneries" (the levels take place on reefs, in canyons, trenches and caves).

> Marine Conservation Narrative and Environmental Storytelling - Players travel through polluted underwater zones and deal with the ecological problems identified by BFAR: overfishing and IUU (Illegal, Unreported, and Unregulated) fishing, habitat loss and coastal degradation, coral bleaching, plastic pollution and climate change, as well as land-based pollution and siltation. Each zone starts murky and toxic, and its fog, colors and marine life are visibly restored once the player completes the zone's tasks. Environmental information is presented in a child-friendly manner through the guardians' dialogue, local fish species and Philippine reef environments.

#### Regional Progression Structure

Modify. Add the three zones per region and the real locations, and drop "audio-guided missions".

> Regional Progression Structure - The game is divided into three regions corresponding to Luzon, Visayas and Mindanao. Each region has three zones set in real Philippine locations: the shallows, canyon and deep waters of the Mindoro corridor in Luzon; Caluya, Ajuy and Padre Burgos in the Visayas; and Laguindingan, Hinatuan and the City of Mati in Mindanao. Each zone has its own guardian deity or water spirit, conservation minigames and a relic reward, and the relics earned in one region are needed to progress through the next.

#### Adaptive Puzzle and Hazard System

Modify. The inputs listed in the document are wrong.

> Adaptive Minigame and Hazard System - The conservation minigames and the hazards inside them, such as predator sharks and the Bakunawa, adjust in difficulty based on player performance through the rule-based DDA system. All processing happens on the device without any cloud-based service.

#### DDA Input-Output Mapping

Replace completely. None of the rules in the document exist in the code: no "hesitation over five seconds enhances Spirit Sense range" and no "more than three errors reduce hazard spawns by twenty percent". The replacement below is what `DDAConfig` and `DDAManager` do.

> DDA Input-Output Mapping - After each minigame, the DDA system computes a performance score from 0 to 1 using five weighted inputs: the number of errors (weight 1.5), hesitation time counted after three seconds of inactivity (1.0), completion time compared with the minigame's expected time (1.0), time to the first correct action (1.0) and hint use (0.5). The score is blended with the player's earlier scores, with 35 percent weight on that history, so a single bad attempt does not swing the difficulty. A score above 0.75 raises the difficulty by 0.05, a score below 0.35 lowers it by 0.05, and a score in between leaves it unchanged, with each change smoothed over time. Exploration also counts. A failed minigame scores 0.2, a death scores 0, and a third death in the same section forces the difficulty down by 0.15. A section cleared without dying and with average health above 60 percent scores 0.85, while a section with three or more near-deaths scores 0.3. The result is one difficulty value from 0 (Easy) through 0.5 (Normal) to 1 (Hard), saved with the player's progress, that sets each minigame's parameters. For example, the Trash Collection minigame places 12, 18 or 25 pieces of trash, and the Bakunawa swims at 5.6, 6.2 or 7 meters per second against the diver's 5.

#### Mission and Scaling

Modify. There is no tuna handline fishing and no acoustic wayfinding challenge, and "Luzon introduces single-task waste collection" is wrong (Luzon has five minigames).

> Mission and Scaling - Conservation missions include reef cleanup and waste segregation (collecting debris and sorting it into plastic, glass and metal), water testing and coral restoration, ghost net removal, selective catching (netting only the target fish schools and sparing protected species), fish relocation, and tracing pollution and silt to their source in Mindanao. Complexity grows across the three regions. Luzon introduces short minigames that each teach one skill. The Visayas adds predators, a pursuing Bakunawa and multi-step tasks. Mindanao combines several abilities and relics in each challenge and ends with Blink Run, in which the player crosses a dark trench lit only by lightning flashes.

### 3.2 Game Characters

Replace the whole list. Amanikable, Dagang and Berberoka are not in the game. Bakunawa belongs to the Visayas, Neguno guards Luzon's third zone, and the dugong has no filtering or path-mapping role.

> Game Characters
>
> - The Player - A young woman returning home by boat, named by the player at the start of the game. A storm sinks the boat, and she wakes on a polluted reef where the sea's guardians ask for her help.
> - Lola - The player in her elder years, who narrates the story's prologue.
> - Sirena - A sirena who meets the player on the reef at the start of the journey, teaches her every skill in the tutorial, gives her the Water Sampling Kit and leads her to the Teleport hub, whose arches open to each region.
> - Dugong Companion - A dugong that the player meets in the tutorial and that swims with her from the Teleport hub onward. The player can ride it with Tidebond for faster travel, and its Seagrass Mend support heals her.
> - Amansinaya - The primordial Tagalog sea goddess and guardian of Luzon's shallows (Zone 1). She asks the player to collect the debris polluting her waters and sort it into offering bowls at her altar, and rewards her with the Radiant Conch.
> - Haik - A Tagalog sea being invoked for protection at sea and from storms, guardian of the Luzon canyon (Zone 2). He asks the player to test the water and replant the reef's dead coral, and rewards her with the Compass.
> - Neguno - The guardian of Luzon's deep waters (Zone 3), whose animals are trapped in ghost nets. He rewards the player with the Woven Net Fragment.
> - Manunubo - The Visayan spirit of the ocean and guardian of Caluya (Zone 1). He asks the player to gather frightened fish herds while avoiding predator sharks, and rewards her with the Moontide.
> - Kataw - The merfolk of Ajuy's root village (Zone 2). Their elders, Amihan, Lakan and Inang Sela, teach the player to throw the net, identify the right fish and fish with patience, and reward her with the Kataw Gift.
> - Bakunawa - The moon-eating sea serpent of Philippine folklore and guardian of Padre Burgos (Zone 3). It rises from the abyss, hunts the player while she relocates fish schools, and is appeased through the Moon Phase Ritual. It rewards her with the Pearl of Luminescence.
> - Bulalakaw - A Bukidnon water spirit whose home is the center of the sea and who also frequents rivers, guardian of the Laguindingan river mouth (Mindanao Zone 1). It blames the surface world for the silt and waste the rivers carry, and rewards the player with the Talawahig Stone.
> - Yúmud - A Manobo water spirit of deep rocky pools and guardian of Hinatuan (Zone 2). She is dark and wingless while her pool is polluted and turns white and grows wings once it is clean. She rewards the player with Yúmud's Stillness.
> - Tambanokano - The Mandaya giant crab, child of the Sun and the Moon, who causes the tides, and guardian of the City of Mati trench (Zone 3). Lightning flashes whenever he opens his eyes. He rewards the player with the Agung of the Eclipse.
> - Syokoy - Sea creatures of Philippine folklore that guard the dark mazes between the Mindanao zones and chase the player if they spot her.
> - Kapitan Ramon, Jun and Mang Tonyo - The captain and deckhands of the boat that carries the player home in the opening cutscene.

### 3.3 Gameplay Mechanics

#### Sustainable Fishing Simulation

Replace. There is no fishing rod or handline mechanic (the `08_FishingRod` item has no code behind it).

> Selective Catching and Fish Relocation - In the Visayas, the Kataw teach the player to throw the Woven Net only at target fish schools and to leave protected species alone, and netting a protected species counts against her. The player also guides frightened fish herds home with the Radiant Conch and relocates fish schools to their matching sanctuaries, carrying no more than three schools at a time. These activities reflect BFAR's campaign against overfishing, bycatch and IUU fishing.

#### Coastal Cleanup Missions

Modify. The cleanup happens on the reef floor, not on a coast.

> Reef Cleanup Missions - Players collect debris scattered across Amansinaya's polluted shallows, reinforcing the BFAR principle "Lahat ng nasa lupa, napupunta sa tubig": everything on land eventually reaches the ocean.

#### Waste Segregation System

Keep, with a small edit so it matches the minigame.

> Waste Segregation System - Players sort the debris they collected into plastic, glass and metal offering bowls at Amansinaya's altar. Each sorting mistake counts as an error for the DDA system.

#### Habitat Restoration Puzzles

Modify. Name the actual minigames.

> Habitat Restoration Challenges - In Luzon, players read the pH, salinity and temperature of the water in three canyon areas, then clear algae, remove dead coral and plant coral seeds. In Mindanao, they follow polluted trails upstream to their outfalls and plant filter beds, push silt clouds away from living coral, and clear the rubble that blocks underground springs. These challenges show how habitat loss affects marine biodiversity and the livelihood of fishing communities.

#### Marine Species Codex

Remove. `CodexModalUI` and `MapModalUI` were deleted in commit `7f393ad`, and only an unused `CodexEntryUnlockedEvent` is left. What the game has instead is loading-screen facts and Level 1 achievements, so replace the Codex bullet with:

> Educational Facts and Achievements - Loading screens show short facts about Philippine marine life, conservation and the game's mythology. Level 1 also awards achievements for careful play: Clean Sweep (sorting with no mistakes), Steady Hands (all three water readings taken without the needle leaving the target band), Net Breaker (a ghost-net area cleared without a hint) and Untouched (a zone cleansed while above 80 percent health).

If the team decides to rebuild the Codex, keep the original bullet and add it back to the work plan.

#### Branching Narrative System

Remove. The four endings are not built. The Level 3 plan only mentions a separate ending scene. Delete this bullet, the four ending bullets under Game Levels, and the Ending Resolution Screen under Application Design. If the team still plans an ending, write instead:

> Ending - After the player escapes the Mindanao trench, a closing scene ends the story. [Describe the planned ending here once it is decided.]

#### Myth-as-Mechanic Integration

Modify. Berberoka and the Aman Sinaya tidal patterns are not in the game, and the Bakunawa is in the Visayas. Delete the second copy of this bullet near the end of Application Design and keep this one:

> Myth-as-Mechanic Integration - The guardians' myths shape the gameplay. Manunubo's Moontide relic reveals hidden tide currents that carry the player. The Bakunawa, the serpent that swallows the moon, is appeased through a Moon Phase Ritual in which the player stands in eight stone circles in the order of the moon's phases. In Mindanao, Tambanokano's lightning is the only light in Blink Run, and Yúmud's change from dark and wingless to white and winged shows the player that her pool has been restored.

#### Add: Abilities

> Abilities - The player unlocks six abilities in the tutorial:
>
> - Surge - A quick dash of about eight meters. Up to three dashes in a row form a combo that refills the swim stamina bar.
> - Riptide - Holding the Surge button gives a sustained burst at 1.75 times normal speed, using one segment of the swim stamina bar for every ten seconds.
> - Spirit Sense - For one shell, a guiding wisp leads the player to the current objective and makes hidden targets glow.
> - Tidebond - For two shells, the player calls the dugong and rides it at 2.25 times normal speed.
> - Seagrass Mend - The dugong's support ability, which heals 30 health over three seconds once it has charged.
> - Bubble Barrier - A bubble that protects the player from toxic water and attacks for 20 seconds. It charges as she swims and uses her other abilities.

#### Add: Toxic water and cleansing

> Toxic Water and Cleansing - Every zone begins polluted. Toxic water slowly drains the player's health and darkens the screen's edges until the zone's tasks are done, and then the water clears and marine life returns.

### 3.4 Game Buttons

Replace the whole list. Ritual Offering, the Codex and the map button don't exist. Moontide is a relic and doesn't display tide or moon status. Spirit Sense's guide is visual.

> Game Buttons
>
> - Joystick - Dragging the joystick swims in that direction. Dragging elsewhere on the screen turns the camera.
> - Surge / Riptide - Tapping performs a Surge dash, and holding starts or stops a Riptide.
> - Spirit Sense - Spends one shell to send a guiding wisp toward the current objective.
> - Tidebond - Spends two shells to call the dugong and ride it. Tapping again lets go.
> - Seagrass Mend - Heals the player once the dugong's support card has charged.
> - Bubble Barrier - Raises the protective bubble once it is fully charged.
> - Relic - Uses the equipped relic, such as the Radiant Conch's calming pulse or a throw of the Woven Net.
> - Interact - Talks to characters, picks up items and starts minigames.
> - Inventory - Opens the bag, where the player reads item descriptions and equips relics.
> - Pause - Opens the pause menu.
> - Hint - Inside a minigame, shows the next step. Hint use counts toward the DDA score.
>
> The screen also shows the player's health bar, the swim stamina bar (six segments) and her shells (four, refilling one every 15 seconds), with the quest box at the top left showing the current objective.

Players choose a region at the Teleport hub, not on a map. That goes in §3.7.

### 3.5 Game Levels

Replace all three levels. The missions in the document (The Silent Reef, The Overfished Waters, the whale shark and noise pollution, The Acidified Trenches, journal entries, the Tide Lens, the Recycled Coral Stone) don't match any level in the game. The team can keep its level titles; only the descriptions need to change. Level 2 was still being wired and hadn't been play-tested end to end as of the October 22 notes, so confirm its status before Chapter 4.

> Game Levels
>
> - Level 1 (The Bleached Waters of Luzon) - The player arrives in the polluted waters of the Mindoro corridor, where the reef has gone dead and toxic water drains her health. Three guardians each ask for help with one zone, and each zone's water clears when its tasks are done.
>   - Zone 1 (The Shallows, Amansinaya): The player collects debris scattered across the reef in third person, then sorts it into plastic, glass and metal offering bowls at Amansinaya's altar in first person. Amansinaya gives her the Radiant Conch.
>   - Zone 2 (The Canyon, Haik): Using the Water Sampling Kit, the player takes water readings in three areas by stopping a moving needle inside the safe band. In the same three areas she clears algae, removes dead coral and plants coral seeds. Haik gives her the Compass.
>   - Zone 3 (The Deep, Neguno): The player untangles ghost nets in three areas to free the animals trapped inside, and Neguno gives her the Woven Net Fragment. A tunnel then leads out of the level.
> - Level 2 (The Visayas) - The player travels across the inner Visayan sea to help its guardians restore their fish populations, using the relics she earned in Luzon.
>   - Zone 1 (Caluya, Manunubo): The player uses the Radiant Conch to calm frightened fish herds and guide them to Manunubo's light, hiding from predator sharks along the way. Manunubo gives her the Moontide, which reveals hidden tide currents.
>   - Zone 2 (Ajuy, the Kataw): In the Kataw's root village, three elders teach the player to throw the Woven Net, identify target fish and wait for the right moment. She then nets the target schools and leaves protected species alone. The elders give her the Kataw Gift.
>   - Zone 3 (Padre Burgos, Bakunawa): The Bakunawa rises from the abyss. While it patrols and hunts her, the player carries fish schools in her net bag to their matching sanctuaries, with the Compass pointing to the nearest one. She then performs the Moon Phase Ritual, standing in eight stone circles in the order of the moon's phases from New Moon to Waning Crescent. A wrong circle restarts the ritual. Completing it plays the Bakunawa's lullaby and appeases it, and it gives her the Pearl of Luminescence.
> - Level 3 (The Dying Depths of Mindanao) - Tambanokano's tides have stopped, so the Mindanao sea can no longer flush out its pollution. Each zone restores one stage of the tide, and dark mazes guarded by syokoy lie between the zones, lit by the Pearl of Luminescence.
>   - Zone 1 (Laguindingan, Bulalakaw): The player follows a polluted trail upstream to three outfalls and plants a filter bed at each one, then pushes drifting silt clouds into settling pits without letting them smother living coral. Bulalakaw gives her the Talawahig Stone, which opens a short current lane.
>   - Zone 2 (Hinatuan, Yúmud): The player plants survey stakes across the fragile floor of Yúmud's pool while swimming slowly enough not to stir up the silt, then clears the rubble from three buried springs without disturbing the animals sheltering in it. Yúmud gives her Yúmud's Stillness, which lets her hide from danger for a few seconds.
>   - Zone 3 (City of Mati, Tambanokano): The player turns three stone gates to send the tide back into Tambanokano's clogged tide-hole. Then, with the Pearl wrapped so it won't draw his gaze, she swims through the dark trench to three tide markers using only his lightning flashes for light. Tambanokano gives her the Agung of the Eclipse, whose sound scares off the predators guarding the tunnel out of the level.

Also delete the Harmony, Sacrifice, Co-existence and Corruption ending bullets (see Branching Narrative System above). If any ending text is kept, at least remove the "co-op partner" line from the Sacrifice Ending.

### 3.6 Inventory / Bag

Replace. The Tide Lens isn't in the game. The Waste Segregation Bag, Fishing Rod and Recycled Coral Stone have item files but no code uses them. The pearl is called the Pearl of Luminescence and comes from the Bakunawa.

> Inventory/Bag
>
> - Relics - Artifacts given by the guardians after each zone. Some can be equipped and used from the relic button; others work automatically while the player carries them.
>   - Water Sampling Kit - A gift from the Sirena in the tutorial that reads the water's pH, salinity and temperature at the Luzon water stations.
>   - Radiant Conch - From Amansinaya. Emits a calming pulse that guides frightened fish herds.
>   - Compass - From Haik. Points toward the nearest correct sanctuary and the next objective.
>   - Woven Net Fragment - From Neguno. A throwable net used to catch only the target fish schools.
>   - Moontide - From Manunubo. Reveals hidden tide currents that the player can ride.
>   - Kataw Gift - From the Kataw elders. A necklace of coral, shell and sea glass. [Proposed ability: within about 25 meters, it outlines toxic edges, seeps and fragile ground in red and safe water in green.]
>   - Pearl of Luminescence - From the Bakunawa. Lights the dark mazes of Mindanao.
>   - Talawahig Stone - From Bulalakaw. Opens a current lane for about six seconds that carries the player, the dugong and loose objects.
>   - Yúmud's Stillness - From Yúmud. Lets the player become a hiding spot for about six seconds so that predators lose track of her.
>   - Agung of the Eclipse - From Tambanokano. A gong whose pulse scares off hostile creatures within about 15 meters for five seconds.
> - Marine Conservation Tools - Items used in the restoration minigames.
>   - Coral Seed - Used to replant coral at restoration sites and to grow filter beds at polluted outfalls.

### 3.7 Tutorial Module

Modify. The tutorial exists but works differently from the document. DDA doesn't run in it, so remove "difficulty adjustment system" from what it teaches. Add the opening cutscene, the main menu and the Teleport hub at the same time.

> Opening Cutscene - A narrated prologue in which Lola tells how the ocean once lived in harmony with its guardians and how the people forgot to care for it. The present-day story follows: the player sails home on Kapitan Ramon's boat and enters her name, until a storm sinks the boat and she sinks beneath the waves. All lines use the game's dialogue box, with options to review earlier lines, auto-advance and change the text speed.
>
> Tutorial Module - The player wakes on a polluted reef where the Sirena teaches her how to play. Each skill is introduced one at a time with its button highlighted on screen, while the Sirena gives short instructions in a small dialogue box: health, swimming, Surge, Riptide and the swim stamina bar, Spirit Sense (which leads the player to the Sirena's lost Water Sampling Kit), the inventory, Tidebond, Seagrass Mend and Bubble Barrier. The player cannot die during the tutorial, and checkpoints let her resume where she left off. At the end the water clears and the Sirena leads her through a cave to the Teleport hub. The tutorial takes about five to six minutes.
>
> Teleport Hub - An underwater ruin with three arches that open to Luzon, Visayas and Mindanao. Each arch shows whether its region is locked, open or completed, and the Sirena waits there between levels.

### 3.8 Application Design

#### Boot & Initialization Sequence

Modify. There is no thermal check or storage check.

> Boot and Loading Sequence - The application opens with the studio logo and an animated LALIM title, followed by the main menu. Loading screens show progress and short facts while the game frees memory, loads the next scene and prepares its shaders, then crossfade into the new scene.

#### Audio Calibration & Accessibility Setup Wizard

Remove. There is no first-run wizard, no HRTF check, no gyroscope calibration and no Android Accessibility Suite profile. Delete the bullet; the options that do exist are under Settings.

#### Main Menu / Navigational Hub

Modify. There is no Codex. Check that the button names below match the final menu.

> Main Menu - An animated underwater scene in which the player and the dugong swim in among sunken ruins before the menu appears. It offers New Game, Load Game (save slots), Settings and Credits.

#### Core Gameplay Interface (Minimal HUD)

Modify. There is no oxygen meter, DDA flow-state indicator or co-op ping.

> Gameplay Interface - The exploration screen shows the player's health, swim stamina bar and shells, the quest box with the current objective, the ability buttons, the equipped relic and the interact button. Elements that have not been taught yet stay hidden during the tutorial.

#### Pause & Quick Settings Overlay

Modify. There is no hint-intensity toggle and no thermal monitoring. Confirm the button labels against the pause menu.

> Pause Menu - Pauses the game and lets the player resume, save, open the settings or return to the main menu.

#### Oral Tradition Codex / Lore Archive

Remove (see Marine Species Codex in §3.3).

#### Session Summary & Progress Tracker

Remove; nothing like it exists. Replace it with what the game actually shows:

> Zone Completion - When a zone is cleansed, a Quest Complete notice lists the rewards earned and the game saves automatically. Achievements earned along the way appear as notices during play.

#### Ending Resolution Screen

Remove (see Branching Narrative System in §3.3).

#### Settings & System Configuration

Modify. Touch-zone sizing, contrast, motion reduction and the Thermal-Safe, Balanced and High Fidelity modes don't exist.

> Settings - Audio settings control the volume of music, voice, sound effects and ambience separately, with spatial audio and headphone optimization options. Quality settings offer graphics presets as well as individual texture, shadow, ambient, effects and resolution quality, and a choice between 60 frames per second and a 30 frames per second battery-saving mode. Control settings include gyroscope camera control, right-handed or left-handed HUD layout, auto swim, haptic feedback, camera sensitivity and inverted camera movement. System settings let the player clear the cache, erase save data and read the privacy policy and user agreement.

#### Credits & Cultural Attribution Log

Modify. Remove the "cultural/anthropological consultants" and UNESCO compliance claims unless they are real.

> Credits - Lists the development team, the adviser, the partner organization and the sources of the mythology, music and sound effects used in the game. [Confirm against the credits screen.]

#### Audio-Guided Hint System

Modify. The tiers are 30, 60 and 90 seconds, not 5, 10 and 15, and they don't use haptics or the dugong.

> Hint System - Every minigame has a hint button, and Spirit Sense can point toward the next objective at any time. During exploration, if the player makes no progress, the game plays audio hints that escalate over time: a subtle directional sound after about 30 seconds, a distinct ping after 60 seconds and a voice hint after 90 seconds. The DDA difficulty shortens or lengthens these delays, and hint use is one of the DDA inputs. [The voice hint needs recorded clips. Drop the third tier if none are recorded.]

#### Touch and Haptic Accessibility Features / WCAG 2.2 AA Compliance Implementation

Modify both bullets into one. Nothing has been audited against WCAG 2.2 AA or the Android Accessibility Suite, and there is no touch-zone sizing, gesture alternative, frequency-band adjustment or colorblind mode.

> Control and Accessibility Options - Players can mirror the HUD for left-handed play, look around by tilting the phone, turn on auto swim to keep moving without holding the joystick, adjust camera sensitivity, invert the camera's vertical movement and turn haptic feedback on or off. Dialogue is shown as text with adjustable speed, an auto-advance option and a log for reviewing earlier lines. All settings are saved on the device.

#### Adaptive Performance and Thermal Optimization / Thermal Threshold Specification

Modify both bullets into one. The Adaptive Performance package is installed but no script uses it, and none of the 42 °C scaling rules exist.

> Performance Options - Players can pick a graphics preset or adjust the quality of textures, shadows, ambient effects, sound effects and resolution individually, and can switch from 60 to 30 frames per second to save battery and reduce heat. Shaders are prepared during loading to prevent stutters during play.

If the team wants to keep thermal scaling, it has to be built first, and the original text can stay.

#### Offline-First Mobile Architecture

Modify. Drop the downloadable packs.

> Offline-First Mobile Architecture - The game works entirely offline to accommodate users with unstable internet connectivity. Gameplay, progression, adaptive difficulty and story content need no internet connection at any point.

#### Data Persistence Constraints

Modify. Saves are plain JSON with a backup file. There is no binary compression and no 50 MB cap.

> Data Persistence - Progress is saved locally as a JSON file per save slot, with a backup copy for recovering from a damaged save. A save holds the player's name, zone and quest progress, last checkpoint, health, stamina, ability cooldowns, relics and the DDA difficulty value. The game saves automatically at checkpoints, after each zone is cleansed, on leaving a level and when a relic is equipped. No player data leaves the device.

#### Cultural and Educational Progression

Keep as is.

#### Cultural Validation Methodology

Modify. No anthropologist review has taken place. The Level 3 plan lists cultural review as still open, and its sources are early-1900s fieldwork collected through the Aswang Project. Manila Ocean Park isn't mentioned anywhere else in the project.

> Cultural Sources and Validation - The mythological content is based on published folklore sources, including early twentieth-century ethnographic accounts of the Bukidnon, Manobo and Mandaya peoples for the Mindanao spirits. [List the sources used for the Luzon and Visayas guardians.] Because these are living beliefs, the researchers will review the characters' portrayals with cultural advisers before release. The environmental content is based on the researchers' interview with BFAR and on published reports such as the Global Coral Reef Monitoring Network's 2025 report.

## 4. Chapter 1: Delimitations

Modify the first and fourth bullets, keep the rest, and add four new ones.

- First bullet: Player Settings has minimum SDK 26 (Android 8.0), not API 29. Either raise the build setting to 29 or change the document. The README also lists iOS, so decide whether iOS is in scope. The 2 GB RAM claim hasn't been tested on a phone (the cutscene runs at 9 to 15 fps in the editor).
- Fourth bullet: there is no networking code, so co-op has to go.

Replace the Delimitations list with:

> Listed below are the limitations of the study:
>
> - The mobile application is available only for Android [8.0 (API Level 26)] and above and is designed for phones in landscape orientation with a 16:9 screen; tablets are not supported. [Add the minimum RAM and processor after testing on the target device.]
> - Environmental education focuses on the marine conservation issues identified by BFAR: overfishing and IUU fishing, habitat loss and coastal degradation, coral bleaching, plastic pollution and climate change.
> - The DDA and player progression data are saved locally on the device only, with no cloud synchronization.
> - The game is single-player only.
> - Evaluation involves children ages 8–12 for usability testing and IT and game development experts for technical validation using ISO/IEC 25010.
> - Dialogue is presented as on-screen text in English with Filipino terms; the game has no voice acting.
> - The game has no advertisements, in-app purchases or online features such as leaderboards.
> - The mythological content is adapted from published secondary sources and is subject to review by cultural advisers.

## 5. Other chapters

### Chapter 1: Introduction, Background and SDGs

Background, the paragraph beginning "This gap highlights the need…", last sentence. Replace "which combines adaptive gameplay, audio-driven exploration, and Philippine marine mythology" with:

> which combines adaptive gameplay, 3D underwater exploration supported by spatial audio, and Philippine marine mythology

Background, SDG 10 paragraph. Replace with:

> Third, the study addresses SDG 10: Reduced Inequalities by prioritizing accessibility for users with low-end devices and unstable connectivity. The game runs fully offline, offers adjustable graphics quality and a 30 frames per second battery-saving mode, and includes control options such as a left-handed HUD layout, gyroscope camera control and auto swim, while adaptive gameplay balancing keeps the game playable for children of different skill levels.

Background, SDG 12 paragraph. Replace with:

> Fourth, the project supports SDG 12: Responsible Consumption and Production through adjustable graphics quality, a battery-saving frame rate option and lightweight asset management. These reduce unnecessary hardware strain and battery use, extend device usability and encourage sustainable software development practices for mobile platforms.

Significance of the Study, SDG 10 bullet. Replace with:

> SDG 10: Reduced Inequalities - By prioritizing accessibility for users with low-end devices through offline play, adjustable graphics quality, flexible control options and adaptive gameplay balancing.

Significance, SDG 14 bullet. Replace the end, "through coastal cleanup missions, sustainable fishing simulations, and habitat restoration puzzles", with:

> through reef cleanup and waste segregation missions, selective catching that spares protected species, and habitat restoration challenges.

Significance, Future Developers / Researchers bullet. Replace with:

> Future Developers / Researchers - This study serves as a reference for future researchers and developers in creating 3D educational mobile games with lightweight, rule-based adaptive systems for low-end Android devices.

### Chapter 2: Review of Related Literature

pH paragraph (begins "Beyond the direct damage caused by illegal fishing…"). The mechanic it justifies (Tide-Pool Resonance puzzles with Amanikable and Dagang) isn't in the game, but Haik's Water Readings minigame fits the same evidence. Replace the opening clause "and serves as the scientific basis for LALIM's pH puzzle mechanics" with:

> and serves as the scientific basis for LALIM's water testing mechanics

Replace the paragraph's last sentence, from "making it an appropriate and scientifically grounded mechanic…" to the end, with:

> making it an appropriate and scientifically grounded basis for LALIM's Water Readings minigame, in which the sea being Haik asks the player to measure the pH, salinity and temperature of three areas of the Luzon canyon before its coral can be replanted.

Philippine games paragraph (begins "Within the Philippine gaming landscape…"). The magindara isn't in the game, and "audio-first navigation" no longer fits. Replace the second and third sentences with:

> None incorporates adaptive gameplay systems or ocean literacy. The maritime dimension of Philippine mythology, such as the bakunawa whose hunger swallows the moon and the Kataw merfolk of the Visayan seas, remains largely unexplored in the current digital ecosystem.

DDA paragraph (begins "In LALIM specifically, the rule-based DDA system monitors three on-device behavioral inputs…"). The three rules it describes don't exist. Replace everything from the start of the paragraph up to "for resource-constrained educational game environments." with:

> In LALIM specifically, the rule-based DDA system scores every conservation minigame on five on-device behavioral inputs. Error count, weighted most heavily, detects sustained difficulty. Hesitation time, counted after three seconds of inactivity, detects confusion or disengagement. Completion time compared with each minigame's expected time, time to the first correct action, and hint use complete the score. The score is blended with the player's earlier results, and fixed thresholds decide whether one shared difficulty value rises, falls or stays the same. Exploration metrics such as deaths, near-deaths and remaining health adjust the same value between minigames. Each minigame then reads this value to set its own parameters, such as the number of trash pieces to collect or the speed of the pursuing Bakunawa. All metrics are processed entirely on the device through local conditional logic with no cloud dependency, consistent with the heuristic, threshold-based parameter adjustment approach documented by Souza et al. (2025) and Dobrescu et al. (2023) for resource-constrained educational game environments.

The paragraph after Table 1's introduction (begins "The comparative analysis presented in Table 1…"), last sentence. Replace "applying deterministic heuristic logic specifically to acoustic wayfinding and Philippine mythology" with:

> applying deterministic heuristic logic specifically to conservation minigames and Philippine mythology

Table 1, LALIM column. Replace these cells:

| Row | Current | Replace with |
|---|---|---|
| Key Metric | Thermal-Awareness & Accessibility | Low-Cost Local Adaptation |
| Primary Output | 3D Spatial Audio | 3D Exploration with Spatial Audio Cues |
| Context | Acoustic Wayfinding & Storytelling | Conservation Minigames & Mythological Storytelling |

Paragraph after Table 1 (begins "The same hardware constraints…"). It argues for audio-first design. Keep the literature, but replace its opening clause, "The same hardware constraints that necessitate rule-based DDA also demand a fundamental rethinking of how immersion is achieved, shifting from visually intensive rendering toward audio-first interaction design," with:

> The same hardware constraints that call for rule-based DDA also affect how immersion is achieved, because

The next paragraph (begins "The alternative design paradigm…"). Add this sentence at the end so the claim matches the game:

> LALIM applies these findings selectively: it keeps a lightweight 3D visual world and uses spatial audio cues and escalating audio hints to support navigation.

Table 2, LALIM column. Replace these cells:

| Row | Current | Replace with |
|---|---|---|
| Gameplay Style | Audio-Driven 3D Exploration | 3D Underwater Exploration with Conservation Minigames |
| Navigation System | 3D Spatial Audio Navigation | Third-Person Navigation with Spirit Sense, Compass and Spatial Audio Cues |
| Accessibility Features | Audio-First & Accessibility-Focused | Flexible Controls (Left-Handed Layout, Gyroscope, Auto Swim) and Adjustable Text Speed |
| Endangered Species Content | PH-Specific: Dugong, Turtles, Whale Sharks | PH-Specific: Dugong Companion, Sea Turtles and Protected Fish Species |
| Sustainable Fishing Mechanics | Tuna Handline Simulation | Selective Catching that Spares Protected Species |

The paragraph after Table 2 (begins "Beyond marine conservation games…") is fine. In the one after it (begins "LALIM redirects saved hardware resources…"), replace the first sentence with:

> LALIM directs its limited hardware budget toward two goals: 3D exploration that stays playable on budget phones, supported by spatial audio cues, and lightweight heuristic AI that keeps the game accessible across skill levels without draining the battery, through local, rule-based DDA.

In the same paragraph, replace the last sentence, "LALIM repurposes low-poly rendering toward hardware sustainability and multisensory interaction, shifting the immersion budget from GPU-intensive post-processing to CPU-efficient Acoustic Wayfinding," with:

> LALIM uses low-poly rendering and adjustable quality settings to keep frame rates stable on budget hardware.

In the following paragraph, replace "adapting the exploratory spirit of its inspiration into an audio-first, accessibility-focused, culturally grounded mobile architecture for developing regions" with:

> adapting the exploratory spirit of its inspiration into a lightweight, culturally grounded mobile game for developing regions

Table 3, LALIM column. Replace these cells:

| Row | Current | Replace with |
|---|---|---|
| Graphical Style | Low-Poly / Stylized: Used to save GPU cycles for high-fidelity audio processing. | Low-Poly / Stylized: Used to keep frame rates stable on budget hardware. |
| Navigation | Audio-First: Uses 3D spatial audio and binaural cues as the primary map. | Guided Exploration: Spirit Sense, a compass and spatial audio cues lead the player. |
| Hardware Focus | Low-Resource Optimized: Engineered for budget Android hardware and thermal stability. | Low-Resource Optimized: Adjustable quality and a 30 fps battery-saving mode for budget Android hardware. |
| Accessibility | Audio-first with comprehensive accessibility suite | Flexible controls and adjustable text speed |

Summary paragraph (begins "To summarize, the reviewed literature…"). Replace its last sentence with:

> No existing title combines Philippine maritime mythology, heuristic DDA, ocean literacy, spatial audio cues, offline-first architecture and optimization for low-end devices within a single framework.

### Conceptual Framework and System Architecture

Conceptual Framework, last sentence. Replace the list of characteristics so it matches the evaluation objective:

> Such output is then subjected to evaluation based on ISO/IEC 25010 standards, considering [the same characteristics as the fourth specific objective].

System Architecture. The text explains the Presentation and Logic layers but never the Data layer. Add after the Logic Layer sentence:

> Lastly, the Data Layer stores the player's progress locally on the device as JSON save files with a backup copy, while game content such as items, relics and DDA difficulty profiles is packaged with the application as Unity data assets.

Also remove "with the help of headphones or earphones" from the Presentation Layer sentence, or change it to "optionally with headphones or earphones".

### Definition of Terms

Remove "Head-Related Transfer Function (HRTF) Panning" and "Unity Adaptive Performance API"; neither is used. Keep "Deterministic Heuristic Scoring Algorithm" and "Metadata" as they are. Replace or add the following:

> Spatial Audio - Sound that is placed in the 3D game world so that the player hears it coming from its source's direction and distance.
>
> Telemetry - The local measurement and logging of in-game player metrics such as hesitation time, error frequency and completion time for on-device processing.
>
> JSON Serialization - The process of converting live game data, such as player progress, into a text file so it can be saved to the phone's storage and loaded again later.
>
> Difficulty Knob - A minigame setting, such as the number of items to collect or the speed of a predator, whose Easy, Normal and Hard values are blended according to the DDA difficulty value.
>
> Zone - One of the three areas in each region, each with its own guardian, minigames and relic.
>
> Relic - An artifact a guardian gives the player after a zone is completed, often needed to progress in the next region.
>
> Spirit Sense - An ability that spends one shell to send a guiding wisp toward the current objective and make hidden targets glow.
>
> Swim Stamina Bar and Shells - The two energy meters: the swim stamina bar powers Riptide and refills with Surge combos, while shells pay for Spirit Sense and Tidebond and refill over time.
>
> Checkpoint - A saved position the game returns the player to when she loads her save or after she is defeated.
>
> Cleansing - The moment a zone's toxic water clears after its tasks are completed.

Throttling can stay or go. Nothing in the document uses it once the thermal sections are removed.

### Chapter 3

Phase 2, wireframes sentence. Replace "Main Menu, Settings, Exploration Interface, Mission Interface, and Achievement Screens" with:

> Main Menu, Settings, Exploration HUD, Minigame Interfaces, Inventory and Dialogue screens

Design Discussion. The main menu that shipped is an underwater scene with sunken ruins and the player and dugong swimming in, closer to Design 1's setting with Design 3's centered character. Check the screenshots and, if needed, add one sentence after the Design 3 paragraph:

> The final main menu builds on Design 3 as an animated underwater scene, in which the player character and the dugong companion swim in among sunken ruins before the menu options appear.

Testing and Operating Procedures. Replace the second sentence ("The development team will be testing all features…") with:

> The development team will test all features of the LALIM mobile application, including 3D underwater navigation with spatial audio cues, the Rule-Based Dynamic Difficulty Adjustment, the conservation minigames in each region, the abilities and relics, saving and loading, and the tutorial.

Work Plan (Table 10). The months after December 2026 read January 2026 and February 2026. Change them to January 2027 and February 2027, and update the Done, On-going and To-do marks (Application Development is in progress).

Appendix D (Risk Management Plan). Two mitigations name features that don't exist.

Crash risk, mitigation column:

> Test on low-end Android devices throughout development, use the graphics presets and the 30 fps mode, and review device logs to find and fix crashes. Tune performance for stability on 2GB RAM devices at the very least.

Performance risk ("Poor performance or frame drops due to heavy 3D assets and spatial audio processing"), mitigation column:

> Optimize 3D models, textures and sound effects, prepare shaders during loading, and offer graphics presets and a battery-saving frame rate.

Audio navigation risk. Replace the risk name with:

> Players get lost or confused while exploring.

and its mitigation with:

> Run usability tests on navigation with the target age group, and refine the Spirit Sense guide, the Compass, the quest box text and the audio hints based on beta testers' feedback.

### Chapter 4 draft (already in the .docx)

Replace. It describes the old design (three Acts, "the Convergence", Amanikable, tuna handline fishing, bomb fishing, an "Inventory Pouch", the Codex and four endings). Keep the first paragraph of the Project Description and replace the next three with:

> The game is built around 3D underwater exploration supported by spatial audio. Players swim in third person and are guided by the quest box, the Spirit Sense wisp and the Compass, while spatial sound and escalating audio hints add direction and atmosphere. The story is guided by the Sirena and a dugong companion, and each zone's guardian deity or water spirit sets its tasks.
>
> The game is divided into three regions that correspond to Luzon, Visayas and Mindanao, each with three zones. Luzon focuses on reef cleanup and waste segregation, water testing, coral replanting and ghost net removal. The Visayas introduces fish gathering, selective catching that spares protected species, fish relocation under the Bakunawa's pursuit and the Moon Phase Ritual. Mindanao addresses land-based pollution, siltation, blocked springs and the restoration of the tides.
>
> The application's core adaptive feature is a rule-based DDA module that scores each minigame on errors, hesitation time, completion time, time to the first correct action and hint use, and adds exploration metrics such as deaths and remaining health. These inputs are processed through local conditional logic with no cloud dependency, so adaptive balancing keeps working offline. Supporting systems include the inventory of relics and conservation tools, six abilities taught in the tutorial, checkpoints and local save slots, and a settings module with audio, quality and control options.

### Typos and references

- Level 1 description: "The key obje is ctive is for the player" should read "The key objective is for the player".
- Introduction: "blast fishing and cyanide fishing which is the both forms of IUU fishing" should read "blast fishing and cyanide fishing, both forms of IUU fishing".
- Review of Related Literature: "Guiterrez" is probably "Gutierrez"; check the reference.
- The Likert Scale: "Table 5 shows the Likert Scale" should be Table 9.
- Criterion's Performance: "the scores shown in Table 7 are elaborated below" should be Table 8.
- Figure 14's caption says "Design 3 and Design 1", but the text compares Design 2 and Design 3.

## 6. The repo's own docs are out of date

`README.md` (October 22) still says Level 3 is "Not yet started" and that there are 98 tests. `04_Mindanao.unity`, the six Level 3 minigame steps, the syokoy maze, `Level3DifficultyKnobs`, the tutorial and the cutscene all exist now, and much of it is uncommitted. Commit that work and update the README and CHANGELOG before the document cites them.
