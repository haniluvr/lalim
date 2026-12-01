# Continuity Check (current lines vs. your notes)

Found while studying the cutscene and every NPC's script. Nothing has been changed yet; each item says what the rewrite would do.

## Contradictions and gaps

| # | Where | Problem | Proposed fix |
|---|---|---|---|
| 1 | `INTRO_01_01` | "I was young then… the sea had begun to call my name," then the sea whispers {PlayerName} in shot 19. That tells the player in the first minute that the narrator is them. | **Resolved:** changed to the third-person line in the game and the shot list. |
| 2 | Intro, shot 5 | Nothing says she is a **marine biology student**. She says only that she is going home. | Kapitan Ariston asks what brings her; she says she's doing her thesis fieldwork on the reefs back home. This also explains why she knows pH and salinity later. **Resolved:** lines `INTRO_05_05A`–`05_05C` added. |
| 3 | Tutorial `Meeting()` | The Sirena never explains **how she can breathe** or that **the current was the sea's gods**, which your notes say she does. | **Resolved:** the new `Meeting()` lines. |
| 4 | Tutorial vs. `INTRO_22_01` | The intro ends with Amansinaya's voice ("Rise, child of the shore…"), but the tutorial's `Waking()` has the player alone and confused, so the greeting is never followed up. | **Resolved:** `INTRO_22_01` opens `Waking()` as "???", and the Sirena names her in `Meeting()`. |
| 5 | L1 `AmansinayaQuest()` | Amansinaya greets her like a stranger ("Hush, little diver"), but in the prologue she is the ocean's breath and the one who took her. | **Resolved:** Level 1 rewrite; she admits it on their first meeting. |
| 6 | Tutorial `KitGift()` | "That's my water sampling kit!" A sirena owning a modern kit is never explained. | **Decided:** the Sirena was human; the kit was hers. Revealed in Branch 3. |
| 7 | Tutorial → hub | The tutorial ends "I'll take you to the arches myself", and the hub opens with the Sirena's arrival lines. There is no place for your planned underwater city scene. | **Written:** the hub's arrival talk is the Realm of Maguayan scene. The hub still looks like a dark plain with arches, not a city (see below). |
| 8 | Prologue 0A vs. the game | The sunken castle with Sirena and Kataw in the prologue never comes back. | It is the Realm of Maguayan; the player sees it again, empty, after the tutorial. **Decided.** |
| 9 | L2 Kataw | Lore says the Kataw rank above the sirena and ruled Bantay Tubig; the game makes the Realm of Maguayan the drowned city instead, and in the game the Kataw are a humble fishing village. | **Resolved:** Tatay Jose, the Elder, says his grandmothers lived in Biringan and came to the mangroves when the sea clouded. |
| 10 | L2 `KatawGift()` | Placeholder gift and lines (already known; see the relic decisions memory). | Lines now describe the necklace (coral, shell, sea glass, one knot from every Kataw), matching Bulalakaw's later line. The item itself is still the placeholder. |
| 11 | L2 Manunubo | "Not yet" answers "What is down there?" but never pays off in Manunubo's own scenes. | Fine as setup for the Bakunawa; keep it, and pay it off in Branch 2. |
| 12 | All levels | No narration anywhere outside the intro, and no lines exist for the branch scenes or endings. | Branch scene lines written (`BranchSceneScripts.cs`). Narration in the levels and the ending scenes are still to write. |
| 13 | Branch scenes | `DialogueLine` has no choice support, and the save has nowhere to store branch choices. | **Resolved:** swim-in stone circles at the Waterline; choices saved in `SaveData.branchChoices` (`Mechanics/Branch/`). |
| 14 | Level 1, Zone 1 | "Bili" was a typo. | **Resolved:** Bani, Pangasinan. |
| 15 | Intro dialogue notes | The shot list says no one in the intro uses gendered words for her ("anak" is neutral). Narration in the third person will call her "she". | **Decided:** narration says "she" all game long. |

## Repetition to fix in the rewrite

- "little diver": Amansinaya, the Kataw villagers, Tambanokano, Roderick (then Lakan).
- "Do you feel it?" / "Can you feel it?": Amansinaya (twice), Yúmud, Tambanokano.
- Every gift scene follows the same pattern ("Take this… Keep it close… I'll keep it safe.").
- Every closing ends "Go, {player}."
- The player's replies are mostly "I'll keep it safe" / "I will" / "I'll find him", and they never sound like a scientist.

## Level 1 (rewritten 2026-11-12)

- The Luzon scene still held an older draft than the code: Amansinaya gave the Water Sampling Kit after the trash, which clashed with the tutorial (the Sirena gives it), and Haik said "Amansinaya gave me this kit". The scene now has the new lines.
- Neguno's test of asking permission (*Tabi po*) is set up by Haik's closing ("ask before you take. He judges the asking.").
- Haik's compass "points toward wherever you are needed. That is not always the same place as home." foreshadows Branch 3.
- Repetition removed for Level 1: no "little diver", no "Do you feel it?", no "I'll keep it safe", and no closing ends "Go, {player}."

## Level 2 (rewritten 2026-11-12)

- The Visayas scene's Elder said "Camila the throw, Roderick the seeing… Find Camila at the western Root Pool" (then Amihan and Lakan), but the pools have Roderick teaching the throw in the western pool. The scene now has the code's lines, which send the player to Roderick. A test checks this.
- The Kataw Elder (Tatay Jose)'s portrait is an old bearded man: he is a grandfather, not a grandmother. His lines are gender-neutral.
- Bakunawa's closing ("I will remember your song… Do not make me regret it.") leads into Branch 2, where it rises toward the moon.
- Every Level 2 gift now opens with a narration line, so the reward rises on line 2 (`RewardLine`); the scene's relic steps were updated.

## Level 3 (rewritten 2026-11-12)

- The Mindanao scene's act banner still read "ACT I / The Anomaly in the Shallows" (the toast prefab's default). It now reads "ACT III / The Turning of the Tide".
- Tambanokano calls her "little crab" (was "little diver"), in his talks and in the Blink Run callout.
- Tambanokano's closing ends "Far above her, for the first time in a very long time, the sea breathed in.", leading into Branch 3, where the tides run again.
- Hinatuan's real lore (fish nobody can catch unless they ask the spirits first) opens Yúmud's zone.
- Every Level 3 gift now opens with a narration line, so the reward rises on line 2 (`RewardLine`); the scene's relic steps were updated.
- Not checked against the models: Tambanokano's look ("the size of a church, its shell crusted with coral") and Yúmud's ("something dark… two pale eyes").

## The Realm of Maguayan (written 2026-11-12 as Biringan, renamed 2026-11-13)

- The hub's first-visit talks (`SirenaDialogueScripts.Greeting` and `DugongIntro`) are now the Realm of Maguayan scene; the return visits mention more windows lit each time, and the Kataw as the Sirena's old neighbours.
- **The hub does not look like the Realm yet.** It is a dark plain with the arches, glowing stones and plants. The narration mentions distant lit windows, and a feeling she has been there before (the prologue's castle). Dressing the hub as the city (distant lit windows, the prologue's castle shape, sunken arches) is still to do.
- The narration explains why there are three arches when the legend has seven portals: four have sunk into the sand.
- Sirena hints: "before that I lived somewhere with a lot more sun", "I knew some of them" (the Kataw grandmothers).
- The dugong now appears on line 6 of the arch talk (`DugongAppearsOnLine`); a test checks it is the line where she calls it. PF_Sirena carries the same lines.

## Renames (2026-11-20)

The bible now uses the new names: Kapitan Ramon → **Kapitan Ariston**, Mang Tonyo → **Jazon**, Jun → **Kian**, Kataw Elder → **Tatay Jose**, Lakan → **Roderick**, Amihan → **Camila**, Inang Sela → **Nanay Emcy**, Dalisay → **Enriko**. The Sirena's human name is **Lucresia** (ending 8). Character files: `characters/`.

**Done in the game (2026-11-20):**
- Lines and speaker names in the intro, the tutorial, the hub, Level 2, the shot list, the cutscene and Visayas scenes, `PF_Sirena`, and `Level2LineTests.cs`. Scene objects (`Teacher_*`, `Lantern_Teacher_*`, `Tide_Ajuy_*`, `Spirit_TatayJose`) and the tide routes in `Level2Currents.cs` were renamed too.
- Portraits: the speaker entries in `PF_DialogueSystem` were renamed. The files are now `kapitan-ariston.png`, `kian.png` and `jazon.png`.
- Enriko uses `kataw-male.png` and the `PF_Kataw_Male` body. No line calls him "she" or "her".
- Jazon is never called "Mang".
- Kept on purpose: internal asset paths and code names (`Crew/Jun`, `Crew/Tonyo`, `Crew/Ramon`, `AC_*Cutscene`, `M_Ramon`, the `KatawElder` constant, rig keys).

## Guardian and syokoy files (2026-11-20)

Added `characters/` files for Amansinaya, Haik, Neguno, Manunubo, the Bakunawa, Bulalakaw, Yúmud, Tambanokano and the syokoy, drawn from the level scripts, the plot outline and the lore research. Found while writing them:
- **Syokoy or siyokoy?** **Resolved (2026-11-21):** "syokoy" everywhere: the lines, the code, the Maguayan and Credits scenes' resident objects, and this bible.
- **Bulalakaw's gender** is never stated in the lines. Left open.
- **Yúmud is "she"** (Bulalakaw's line, `YumudTransformation`), and she is the one who gives the Sirena's name back in the secret ending.
- **"Little one" twice.** **Resolved (2026-11-21):** the Sirena's first tutorial line is now "Easy. You're safe now. Breathe."; "little one" belongs to the Bakunawa.

## Level 3 rework (2026-11-21)

Decided: Tambanokano moves to Zone 2 (Hinatuan) and roams it; Yúmud moves to Zone 3 (Mati) and wakes, white and winged, at the end of the act. Zone 1 gets two new games, Light the Tubod and River Mouth Run. The design is in `Lalim Level 3 Mindanao Zones, Spirits and Minigames.md`; the act's shape is in `plot-outline.md`.

**What it broke in the lines (rewritten 2026-11-21 in `Level3DialogueScripts.cs`; the Branch 3 opening fixed in `BranchSceneScripts.cs`):**
- **Bulalakaw:** the first talk ("Show me where it comes from") and the outfall and silt callouts go; the closing's "Past them is Hinatuan, Yúmud's pool" becomes the huge, restless thing in Hinatuan's caves. Its report line about the rivers' own mud now belongs to the Tubod's story (the floods that scattered its stones). In River Mouth Run it swims with her as a guide; its voice stays clipped ("surface-child") but turns protective.
- **Tambanokano:** written as asleep in his hole off Mati. Now he is awake but lost, roaming Hinatuan's caves after the Moon, and the player leads him home. His voice stays (drowsy, ancient humour, "little crab"). The turning of the tide and "the sea breathed in" move to his zone; his closing points to Mati and Yúmud.
- **Yúmud:** written in Hinatuan, after Bulalakaw ("Bulalakaw let me through"). Now she is in the Mati trench, after Tambanokano, and her deep is still because the tide stopped. Her voice stays (still, few words). Her cleanse is the act's last beat, so it needs a closing narration into Branch 3.
- **Hinatuan's lore** (fish nobody can catch unless they ask the spirits first) stays as Lola's opening narration for Zone 2: it is about the place, not about Yúmud.
- **Branch 3** opens with "The tunnel from Tambanokano's hole opened onto the edge of the Pacific" (`BranchSceneScripts.cs`); the exit tunnel now leaves Yúmud's deep.
- **The keepsake:** the Sirena's name, Lucresia, now comes from Yúmud's deep in Mati.

**Written 2026-11-21:** the Lucresia keepsake talk (`YumudKeepsake`, not wired: needs the keepsake flag and pickup); the lead-in to Branch 3 (Yúmud's closing: "Someone will have to carry that breath. The one who always did is very tired."); Yúmud's waking at the cleanse (`YumudWaking`). **Still to write:** narration between the games and at the maze entrances.

**In the scene (2026-11-21):** the guardians are swapped and the Zone 2 and 3 statues carry the new lines. Zone 1 still runs its old games (Outfall Tracker, Silt Wake) with its old lines, apart from Bulalakaw's closing (the Hinatuan warning, without the Tubod line). Moon Lure and the new Zone 1 games are not built, so their callouts are not heard yet.

**Zone 1 built (2026-11-22):** Light the Tubod and River Mouth Run replace Outfall Tracker and Silt Wake. New canon to keep consistent: the light runs KA → SU → M → PA → A → KO into the crystal, which fills and glows; the wake brings an earthquake (Bakunawa's language from Padre Burgos) that lasts through River Mouth Run; Bulalakaw's `BulalakawWake` conversation sits between the games; geyser hits cost HP and a Bubble Barrier takes one hit and pops. Flag: that HP cost is an exception to the design doc's "failing costs time, progress or a retry" rule (noted there). Bulalakaw's game callouts were removed on request.

**Zone 1 flow (2026-11-25):** the author removed the Talawahig Stone; Zone 1 has no relic. Its reward is Bulalakaw's Pull in River Mouth Run. The river now runs to the mouth of Maze A, and Bulalakaw's closing there is the maze warning (no report). To fix elsewhere: any mention of the Talawahig Stone (the Zone 2 Spring Unblocker text credits "Bulalakaw's Talawahig Stone" for its current lanes; the relic list and codex if they name it).

**Zone 2 games (2026-11-27):** the author chose Path B. Spring Unblocker and Moon Lure are replaced by **Sunken Gongs** (bring back the six gongs that once called Tambanokano home and hang them on the Oracle's chains while he walks his round) and **The Eclipse** (the full Moon fills the Oracle's skylight and he climbs for her; she rings the gong he faces until he sinks home). New canon to keep consistent:
- His tide-hole is under the Oracle, in the Hinatuan basin. The people once hung six gongs around it, one on each side of the ring; floods and the towns' waste carried them into the caves. The buried springs are gone from his story.
- She asks before she starts ("If you'll let me"); he agrees ("You ask? Mmm. They frightened me"). This carries the *kasumpâ akó* promise (ask before you take) into Act III.
- His report: "You rang them the way they used to. Mmm. I had forgotten they were calling me home." His gift is the gong he carried off the night he first ran (it was "one of them").
- The Pearl is no longer used in Zone 2, so his "it smells of the Moon" thread and the Pearl-as-moon lure are gone; the Pearl stays the light of the mazes.
- Rewritten in `Level3DialogueScripts.cs`: his first talk, report and gift; new `TambanokanoEclipse` (the bridge between the games); the Sunken Gongs and Eclipse callouts replace Moon Lure's (none wired). Spring Unblocker's callouts stay while its code runs in the scene.

**Flagged, needs the author (2026-11-27):** the Level 3 doc's spirit table says he "wandered far from his home off Mati", and the cultural note leans on that (he is lost, out of his people's land). But the doc has placed his tide-hole in Hinatuan since 2026-11-21, and Path B puts it under the Oracle. Either the hole is in Hinatuan (and the "home off Mati" line goes, with the cultural note reworded), or the Oracle's hole is a way down to a home off Mati (which his closing, "My tide runs south now, all the way to the trench off Mati", could carry). Not changed.

**Zone 2 lines, narration pass (2026-11-27):** checked against `style/narration.md`. *agung* is now italic where it is a plain word (his closing, the Maze B callout); "Agung of the Eclipse" stays plain as the relic's name. The report's staged contrast ("Not to hurt me. To bring me home.") became "You rang them the way they used to. Mmm. I had forgotten they were calling me home."; "Feel it pulling at you?" (the old "Do you feel it?" habit) became "That pull at your legs is the tide…". The bridge's "the hole in the roof" became "the gap in the cave roof" (it read like his tide-hole), and her line there sounds like her now: "He's going to cover the skylight. From down here, that's an eclipse. The gongs!"

**Flagged: two moon-eater gong scenes (2026-11-27).** Branch 2, just before Act III, is the Bakunawa eating the moon, and its shore circle is waking the town to beat pots and gongs (the Sirena tells the custom). The Eclipse repeats that act a zone later with Tambanokano. It can stand as an echo (both legends really do end with gongs), and it is a ready place for the outline's rule that each branch choice gets one short call-back: a line in The Eclipse that changes with her Branch 2 choice (she woke the town; she sang; she let it take the moon). **Written (2026-11-27), not wired:** `EclipseCallback`, one Lola line per Branch 2 circle, added at the end of `TambanokanoEclipse(circle)`: she sang it free ("In Padre Burgos she had sung a moon free. This time she had six old gongs, and her two hands."), she woke the town ("She had heard this once before, off a pier in Padre Burgos: a whole town banging pots and an old gong at the sky. Now the noise was hers to make."), or she let it take its bite ("…She thought of that thin moon now, and swam for the first gong."). No line when the choice isn't known. A test checks the three are different, Lola's, and under 170 characters. To wire: The Eclipse's step passes `BranchChoices.Get(save, BranchId.MoonEater)`.

**Settled by the author (2026-11-27):** his home is under the Oracle. The map backs it: the floor of Zone 2 drops about 20 m into a bowl some 250 to 300 m across, with the Oracle at the bottom. The Level 3 doc's "wandered far from his home off Mati" is gone, and the cultural note is reworded (the Manobo moon-eater, and his tide reaching Mati). His closing ("My tide runs south now, all the way to the trench off Mati") stays: his tide reaches Mati, his hole is in Hinatuan.

**Zone 2, the bowl's edge and the lure (2026-12-01):** she now sees Tambanokano before she meets him (`TambanokanoArrival`, played by `HinatuanArrival` at the rim). Kept consistent with the rest:
- The Hinatuan lore line (fish nobody can catch unless they ask the spirits first) moved from his first talk to the arrival's opening, still Lola's and still about the place.
- "A crab the size of a church" and the lightning in his eye moved to the arrival; his first talk no longer has him "walk out of the dark" (a test checks it).
- The aftershock that rings the gong is the Laguindingan quake (Bulalakaw: "The quake is running east through the stone"), so the sound has a cause.
- She calls him "it" until they meet; Lola calls him "the crab". No narration says "I". At most three of Lola's lines in a row (a test checks it). Every line under 170 characters.
- She counts six empty hooks, and they are all empty then; a gong already hung at the start (DDA: two on easy, one on normal) only appears once the game starts. The old flag stands: nobody explains who hung it.
- The lure is taught in the talk, as the quest-box rule asks: her idea, his answer. The Eclipse's "He only hears the gong in front of him" doesn't contradict it: in Sunken Gongs he answers any gong, while climbing for the Moon he hears only the one he faces.

**Cultural review list (add to the capstone's review):**
- The Mindanao spirits themselves (Bukidnon, Manobo, Mandaya; early-1900s sources).
- Moving Tambanokano (Mandaya, whose homeland is around Mati) to Hinatuan, and Yúmud (Manobo, whose homeland includes Hinatuan) to Mati. Since 2026-11-27 his hole is in Hinatuan, so being lost no longer explains it; the Manobo moon-eater and his tide reaching Mati support it. It should be checked.
- Zone 2's eclipse game: real eclipse beliefs and gong customs (Cole 1916 for the Mandaya; check living practice), and the Oracle shrine model, which is Greek-style (columns, amphorae): treat it as an old sunken shrine for now, or redress it.
- The Tubod's glyph tiles: the model (`cornucopia.blend`) carries Norse runes (ᚱ, ᚠ, ᛞ). Retexture them with Bukidnon textile motifs, or with Baybayin as a fallback; Baybayin comes from the Tagalog and Visayan regions, so in Mindanao it reads as the pact's shared script. With Baybayin the six stones spell *Kasumpâ akó*.
