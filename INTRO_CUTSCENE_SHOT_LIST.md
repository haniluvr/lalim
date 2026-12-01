# LALIM — Intro Cutscene Shot List

> **Scene:** `Scenes/Cutscene/01_Cutscene.unity` (prologue + shots 1–21) → `Scenes/Tutorial/01_Tutorial.unity` (shot 22)
> **Runtime:** ~2:43 of linear footage, plus name input and dialogue (player-paced) and loading (variable)
> **Tooling:** Unity Timeline 1.8.12 + Cinemachine 3.1.7 (both installed; see Camera Rig)
> **Status:** Draft v1.0 (dense shared prologue world with islands, skybox, wave surface, 0B close-ups, 0C-1 decay; underwater 0A; third person only; player-model stand-ins; everything moves; provided assets in: red tug, dinghy, islands, water wave; gear → Settings; narration look + tap-driven prologue; small boat; every line uses the in-game dialogue system with its HUD; no Skip). Narration and all dialogue are final. No voice acting yet.

---

## Legend

| Abbrev. | Meaning | Abbrev. | Meaning |
|---|---|---|---|
| EWS | Extreme wide shot (establishing) | CU | Close-up (face) |
| WS | Wide shot (full body + setting) | ECU | Extreme close-up (eyes, object detail) |
| MS | Medium shot (waist up) | OTS | Over-the-shoulder |
| MCU | Medium close-up (chest up) | POV | Point of view (through the player's eyes) |
| 3/4 | Three-quarter angle | HA / LA | High angle / low angle |

**Audio channels** (from the project's Audio Mixer): `Music` (BGM) · `SFX` · `Ambient` · `Voice`

**Lines are text-only for now, in the game's own dialogue box.** There is no voice acting yet. Every line, narration included, appears in the same dialogue box as in the levels, with its HUD: **Story Review, Auto, Speed and Pause/Play**. There is **no Skip button**. A line stays up until the player taps (or Auto moves on); if it's still up when its shot ends, the Timeline waits there. "Text" entries below are those lines; the `Voice` channel is reserved for VO later. Each line has an ID (e.g. `INTRO_05_01`) in the Dialogue Script so recorded audio can be dropped in without re-timing.

**Transitions:** CUT = hard cut · DISS = cross-dissolve · FTB / FFB = fade to / from black · J-CUT = the next shot's sound starts before its picture

**Recurring motif — the ocean's breath:** a slow, deep swell sound introduced in the prologue (0A–0B). It comes back strained in 0C, absent in 0D, and returns as a low, hostile version in shot 18 when the ocean itself drags the player down.

---

## Prologue — The Living Sea (mythic, stylized)

> **Look:** in-engine, with a "myth" post-processing grade (warm, softly desaturated, painterly bloom, film grain) so it reads as legend, not the present day. **The deities are never shown:** the narration is a metaphor, so each shot shows what the words describe (the tides, the sky meeting the waterline, time passing, fishermen, empty nets). Staying in-engine lets 0D flow straight into shot 1 in one continuous camera move.
> **Narrator — Lola:** the **player in her elder years**, telling her own story. The intro never says so: Lola narrates in the third person ("she") for the whole game, and only the ending reveals that she is the player (see `Story/style/narration.md`). The old bridge line in shot 1 ("I was young then…") was changed on 2026-11-12 because it gave the twist away.
> **Narration look:** Lola's lines use the dialogue system's **narration look** (mockup: the "STORYBOARD WITH UI" Canva board, page 5): no box or name, a long soft dark shadow across the lower screen, large white narration text on top, and a white ▼ bottom-right once the line has finished typing. The HUD stays top-left (Story Review, Auto, Speed, Pause/Play), with a **gear top-right** that opens the game's Settings. Capture: `Captures/IntroBlockout/narration_look.png`.
> **Timing is tap-driven:** the times in this table are only how long each shot plays at most before it waits. The ▼ means "tap for the next line": the shot holds its framing, view, action and animation until the player taps (or Auto moves on). A tap before the shot has finished goes straight to the next line and its shot. While a shot holds, Timeline-driven moves stop, but anything running on its own (water, particles, idle loops) keeps moving.

| Shot # | Time / Duration | Framing & View | Action & Animation | Dialogue / Audio / SFX / BGM / Ambience | Technical / Notes |
|---|---|---|---|---|---|
| **0A** | 0:00 – 0:08<br>(up to 8 s, then holds until tap) | **WS just under the surface**, half above / half below the waterline (storyboard page 5): the sky (provided panoramic skybox) and **islands on both sides** above, the gently moving surface overhead, the waterline across the frame, the sunken kingdom below. Slow push-in. | FFB over 2 s. A dense, living world: the sunken castle with glowing windows, six ruined arches and five sea-god statues on a packed reef (rocks, coral, kelp, sponges, anemones), seven light shafts. Two Sirena, seven Kataw and a dugong swim slow loops; seven fish schools, three stingrays, two turtles and a whale shark drift through. | **Text (Lola, `INTRO_00_01`):** *"Long before cartographers drew borders across the archipelago, the ocean breathed as a single living entity."*<br>**BGM:** ancient motif: low drone, distant kulintang, soft chant.<br>**Ambient:** the ocean's breath (slow inhale/exhale swell), muffled underwater. | One shared world for 0A, 0B-1, 0B-2 and 0C-1 (`0A_Underwater` in the builder). Surface: the provided water wave in two layers (glossy from above, see-through from below). Underwater fog + fog-colored backdrop walls so the sky only shows above the waterline. **Heavy shot** (see Implementation Status). |
| **0B-1** | 0:08 – 0:12.5<br>(up to 4.5 s, then holds until tap) | **Close-up detail of the 0A world**: just under the moving surface, looking up and along it. Slow drift. | **The tides:** the waves roll overhead (the animated surface) while a Kataw glides just under them; the castle and light shafts below. | **Text (Lola, `INTRO_00_02A`):** *"Amansinaya's exhalations shaped the tides,"*<br>**BGM:** motif swells, warm and reverent.<br>**Ambient:** the ocean's breath, fuller.<br>**SFX:** tide rush as a swell passes overhead. | The line is a metaphor: no figure of Amansinaya. Same set as 0A (fog on). |
| **0B-2** | 0:12.5 – 0:17<br>(up to 4.5 s, then holds until tap) | **Close-up detail of the 0A world at the waterline**, just above the water beside the right-hand island, the sky meeting the sea. Slow drift and tilt up. | **The sky meeting the waterline:** the glossy sea and the island's shoreline join the sky along the horizon. | **Text (Lola, `INTRO_00_02B`):** *"while Bathala's gaze stitched the sky to the waterline."*<br>**BGM:** motif holds a long, bright chord.<br>**Ambient:** soft wind, lapping water.<br>**SFX:** a soft shimmer. | No figure or eye of Bathala; the horizon carries the image. No fog here (above water). |
| **0C** | 0:17 – 0:29<br>(up to 12 s, then holds until tap per beat) | Three beats:<br>**0C-1 (4 s)** the **same 0A view**, locked (time-lapse).<br>**0C-2 (3.5 s) WS** of fishermen on bancas.<br>**0C-3 (4.5 s) MS** of a net hauled up beside a banca. | **0C-1 — time passing over the same world:** days and nights rush past (sky and sun pulse bright/dark three times) while everything decays: the sky dims and browns, the water turns murky brown-green, the fish schools vanish, then the wanderers, then the merfolk (Sirena gone), the light shafts go out, and trash fills the seabed and the water.<br>**0C-2 — fishing:** fishermen cast lines, heads down, under the dirty sky.<br>**0C-3 — empty nets:** a net comes up empty, dripping. | **Text (Lola), one line per beat:**<br>• 0C-1 `INTRO_00_03`: *"But as centuries turned, the ancient pacts of gratitude frayed."*<br>• 0C-2 `INTRO_00_04`: *"Fishermen forgot to whisper thanks to the waves,"*<br>• 0C-3 `INTRO_00_05`: *"nets dragged across ancestral beds without blessing,"*<br>**BGM:** the motif turns dissonant and thins.<br>**Ambient:** the breath becomes strained and uneven.<br>**SFX:** time-lapse whoosh (0C-1), lines cast (0C-2), empty net hauled up and dripping (0C-3). | 0C-1 is driven by `CutsceneEnvironment` (sky exposure/tint and sun pulse, fog clean → murky) and activation tracks (fish off 18.2 s, wanderers 19 s, merfolk 19.6 s, light shafts 19.8 s, trash on 18.5 s). The dirty sky and water hold until the end of 0D, then shot 1 is clean present day. Trash: the project's *Mess Maker Free* low-poly props. |
| **0D** | 0:29 – 0:36<br>(up to 7 s, then holds until tap) | **WS underwater over the reef**, camera rising slowly toward the surface. | Silt clouds billow up from the damaged reef and swallow the light. Fish scatter. Everything goes murky and still. | **Text (Lola, `INTRO_00_06`):** *"and the sea's memory grew clouded with silt and silence."*<br>**Mix:** all sound drains away and drops to **silence exactly as the word "silence" appears**.<br>**BGM:** out. | Silt: VFX Graph volumetric particles. **Reuse this silt effect in shot 18** (the dark current) as a visual callback. The camera keeps rising, so the move carries straight into shot 1 with no cut. |

## Act 1 — Arrival (present day, calm, golden hour)

| Shot # | Time / Duration | Framing & View | Action & Animation | Dialogue / Audio / SFX / BGM / Ambience | Technical / Notes |
|---|---|---|---|---|---|
| **1** | 0:36 – 0:46<br>(10 s) | **Continuous from 0D:** the camera rises through murky water and **breaks the surface** (split water-line frame), then settles into an **EWS behind the ship, low over the water**. Island small on the horizon, ship's stern in the lower third. Slow push-in. | As the camera breaks the surface, the myth grade snaps to realistic present-day golden-hour light. The ship sails toward the island, bobbing on the swell. Wake trails behind it. Gulls cross the frame. Lola's bridge line appears (0:37–0:41), then the **LALIM** title card fades in and out over the wide (0:41–0:46). | **Text (Lola, `INTRO_01_01`):** *"I was young then, sailing home. I did not yet know the sea had begun to call my name."*<br>**SFX:** surface-break whoosh/splash as the camera exits the water.<br>**BGM:** the main theme (calm, strings + kulintang) takes over from the prologue motif.<br>**Ambient:** open-ocean waves, wind, distant gulls.<br>**SFX:** low engine hum, hull creak. | The surface break needs a water-line split effect (underwater fog below, clear sky above) or a quick white-flash wipe as a cheaper fallback. Ship root on a bob/roll animation shared by all deck shots so motion stays consistent. Same Cinemachine spline as 0D, so there is no cut. |
| **2** | 0:46 – 0:52<br>(6 s) | **WS, 45° high-angle 3/4 view of the ship**, front quarter. Slow orbit (~15°) around the ship. | Player stands at the bow railing, small in frame. The captain, **Kapitan Ariston**, is visible at the wheelhouse window. On the aft deck, the two deckhands work: **Jazon** coils rope beside the **dinghy hanging off the stern**, and **Kian** stows gear. Flag and ropes move in the wind. | **BGM:** continues.<br>**Ambient:** waves louder (closer), wind on the mic.<br>**SFX:** rigging rattle, water slapping the hull. | First reveal of the player model and the whole cast: the player is the boat's only passenger, with Kapitan Ariston and two deckhands. Also plants the dinghy at the stern for the storm. Player on a looping idle animation (weight shift). CUT from shot 1. |
| **3** | 0:52 – 0:58<br>(6 s) | **CU of the player, 3/4 profile**, facing the sea (screen-left to right). Slight handheld drift. | Player looks out at the ocean; hair and clothes move in the wind. Slow blink, soft breath. Calm, thoughtful expression. | **BGM:** thins out to a solo instrument.<br>**Ambient:** wind, waves (softer).<br>**SFX:** none. | Shallow depth of field (URP Depth of Field, Bokeh) with the sea blurred behind. Needs blink and breathing blendshapes or bones. CUT from shot 2. |
| **4** | **HOLD**<br>(player-paced; Timeline pauses at 0:58) | **Same CU as shot 3**, held. Very slow push-in while waiting. | **Player Name Input modal** opens over the frame. Player idle loops (blink, breathe, hair motion) until a name is confirmed. Modal closes on confirm. | **BGM:** loops a quiet bed.<br>**Ambient:** ducked −6 dB while the modal is open.<br>**SFX:** UI open chime, key taps, confirm chime. | Timeline **Signal** `OnNameInputRequested` → `director.Pause()` → resume on confirm. Turn the existing `03_NameInput` UI into a prefab that overlays this scene. Save the name via `SaveManager`. Validate the name (not empty, max length). Mobile: make sure the on-screen keyboard doesn't cover the input field. **Skip is disabled until a name is set.** |
| **5** | 0:58 – ~1:28<br>(~30 s, tap-paced) | **Captain enters frame** beside the player. Coverage:<br>• **OTS over the player** onto the captain<br>• **OTS over the captain** onto the player<br>• **WS two-shot at the bow**, ending on the island getting closer at sunset | Kapitan Ariston walks up and leans on the rail next to the player. They talk while the sun sets. On `INTRO_05_09` he taps the rail twice and murmurs to the sea. He nods toward the cabin on his last line. | **Text:** lines `INTRO_05_01` – `INTRO_05_10` (plus `05_05A`–`05_05C`, where she says she is a marine biology student) (full lines in the Dialogue Script). Opens with *"There you are. {PlayerName}, isn't it?"* and ends with *"We make landfall by morning — if the weather holds."*<br>**BGM:** main theme returns softly.<br>**Ambient:** waves, wind. | Use the existing dialogue UI, tap to advance. Signal `OnDialogueRequested` pauses Timeline until the dialogue finishes. Insert `{PlayerName}` at runtime. The "whispered thanks" line and the captain's *"Salamat po"* echo the prologue's lost pacts of gratitude. "If the weather holds" foreshadows the storm and motivates shot 6. Needs a captain NPC model with talk/idle animations and a rail-tap gesture. |

## Act 2 — Rest (warm interior, night)

| Shot # | Time / Duration | Framing & View | Action & Animation | Dialogue / Audio / SFX / BGM / Ambience | Technical / Notes |
|---|---|---|---|---|---|
| **6A** | 1:28 – 1:33<br>(5 s) | **WS of the cabin from the corner by the bed**, looking toward the door. Support post and lantern center frame, window-pane moonlight across the floor. | The door opens from the aft deck (night sea visible behind her); player steps in, closes the door, stretches or yawns, and walks around the post to the bed. | **BGM:** gentle lullaby or music-box variation of the main theme.<br>**Ambient:** muffled waves through the hull, ship creaks.<br>**SFX:** door creak, footsteps on wooden floor. | DISS from shot 5 (marks the time skip: sunset → night). Cabin follows the Cabin Interior Reference, fitted inside the boat's deckhouse. Warm key from the lantern on the post, swinging gently with the boat's roll; cool moonlight through the side windows. |
| **6B** | 1:33 – 1:40<br>(7 s) | **MS, top-down / high angle over the bed**, slow push-in to MCU. | Player sits, lies down, pulls the blanket up, settles, closes their eyes. Breathing slows. | **BGM:** fades toward silence.<br>**SFX:** bed creak, blanket rustle, soft sigh.<br>**Ambient:** steady, slow waves. | Needs a sit-to-lie animation (or a blended Timeline animation track). The roll must be visible in the lantern, not the camera (keep the camera calm here). |
| **7** | 1:40 – 1:45<br>(5 s) | **Black screen** (FTB over the end of 6B). | Sleep. Fade 3 s, hold black 2 s. | **BGM:** out.<br>**Ambient:** waves fade to near silence; a faint distant thunder roll on the last second (foreshadowing). | Optional caption: *"Later that night…"* Calm-before-the-storm beat: the silence here makes the alarm hit harder. |

## Act 3 — The Storm (cold blue light, lightning, rain)

| Shot # | Time / Duration | Framing & View | Action & Animation | Dialogue / Audio / SFX / BGM / Ambience | Technical / Notes |
|---|---|---|---|---|---|
| **8** | 1:45 – 1:48<br>(3 s) | **ECU / CU of the player's face**, tilted low angle. | **J-CUT:** alarm starts 0.5 s before the picture. Hard cut in: eyes snap open, panic, quick breathing. | **SFX:** the boat's emergency siren (loop), thunder crack.<br>**BGM:** tension stinger (low brass/percussion hit).<br>**Ambient:** storm wind and rain on the hull. | Lightning flashes through the side windows and porthole light the face in pulses (plus a small red emergency lamp if used). Impulse shake on the cut. Panic face (blendshape: eyes wide, brows up). |
| **9** | 1:48 – 1:52<br>(4 s) | **MS, side angle of the bed.** Camera rolls ±5° with the ship. | Player sits bolt upright, looks around frantically. The lantern swings hard on the post; candle, cup and books slide off the window bench; the globe tips and rolls; the chair slides; rain lashes the windows. | **SFX:** objects falling, heavy creaking, rain hammering.<br>**Text (`INTRO_09_01`):** *"What's happening?!"*<br>**SFX:** breath, gasp (placeholder until VO).<br>**BGM:** storm theme starts building. | Ship roll is now strong: animate the camera's Dutch (roll) in sync with the props. Physics props or pre-animated drops. |
| **10** | 1:52 – 1:58<br>(6 s) | **Over-the-shoulder follow inside the cabin → through the doorway** onto the aft deck. Handheld shake. **No corridor:** the cabin door opens straight onto the deck. | Player staggers across the rolling cabin, braces on the doorframe, and shoves the door open. Wind and rain blast in. She steps out onto the aft deck, which is already awash. | **Text (`INTRO_10_01`, Kapitan Ariston on the loudhailer):** *"{PlayerName}! Everyone out on deck — now!"*<br>**SFX:** loudhailer crackle, staggering footsteps, doorframe slam, door bursting open, wind blast.<br>**Ambient:** storm gets loud on door open.<br>**BGM:** builds. | The interior door must line up with the deckhouse door on the exterior model. Water washing across the aft deck at the doorway (shallow animated plane + spray). The captain's line comes from the wheelhouse loudhailer (the siren/horn on the boat model). |
| **11** | 1:58 – 2:04<br>(6 s) | **WS, back view of the player at the gunwale (rail)**, storm filling the frame. Slow push-in. | Player grips the rail and stares at the storm: huge waves, lightning, black clouds. Rain soaks everything. | **BGM:** storm theme swells to its peak.<br>**Ambient:** howling wind, crashing waves, rain.<br>**SFX:** thunder synced to the lightning flashes. | Mirrors shot 3 (same idea, calm sea vs. storm). Lightning = a directional light flash plus a sky emissive pulse, each firing a camera impulse. Rain VFX (VFX Graph is installed). Wave spray particles. |
| **12** | 2:04 – 2:09<br>(5 s) | **OTS from behind Kian → MS two-shot.** | **Kian**, the young deckhand, runs in from the stern, grabs the player's shoulder, turns her around, and points toward the dinghy at the stern while shouting. | **Text (deckhand, shouted):**<br>• `INTRO_12_01`: *"Hey! What are you doing out here?!"*<br>• `INTRO_12_02`: *"We're taking on water — get in the dinghy, now!"*<br>**SFX:** wind and rain.<br>**BGM:** urgent loop. | Dialogue box **auto-advances** (no tap) to keep the urgency. Subtitles always on. Kian needs a raincoat and a shout animation. |
| **13** | 2:09 – 2:14<br>(5 s) | **WS, side-on tracking shot** along the aft deck. | Player runs aft toward the stern davit, where **Jazon** is swinging the dinghy out over the stern. A wave crashes over the deck; she stumbles and recovers. Through the wheelhouse window, Kapitan Ariston fights the wheel. | **SFX:** footsteps on wet deck, wave crash, metal groan.<br>**Ambient:** storm.<br>**BGM:** driving. | Wave-over-deck VFX (spray plus water sheet). The aft deck is short, so the run is only a few strides; keep the shot tight. |
| **14** | 2:14 – 2:18<br>(4 s) | **MS, low angle from the dinghy** looking up at the player at the rail. Jazon in the background at the stern davit. | Player swings a leg over the rail and starts climbing into the swinging dinghy while Jazon holds the line. The boat lurches; she slips half in, half out. | **Text (`INTRO_14_01`, Jazon):** *"Hold on!"*<br>**SFX:** dinghy banging against the stern, creaking davit pulley, rope strain, effort grunt. | Dinghy hangs from the stern davit, swinging out of sync with the boat (sells instability). Camera is parented to the dinghy so it swings with it. Plant: show the rope in frame here. |
| **15** | 2:18 – 2:21<br>(3 s) | **ECU of the dinghy rope** at the stern davit's pulley. | Rope frays strand by strand… then **snaps**. Slow-mo (~0.3×) for the snap, then back to real time. | **SFX:** rope groan → sharp whip-crack snap.<br>**BGM:** cuts out on the snap (1 beat of silence). | Slow-mo via Timeline clip speed on this track only. Fiber burst particles. |
| **16** | 2:21 – 2:24<br>(3 s) | **WS, high angle from the deck looking down** at the water. | The dinghy drops and tips; player falls backward into the black ocean. Big splash. | **SFX:** short cry (placeholder until VO), fall whoosh → splash.<br>**Mix:** on the splash, low-pass all channels and switch to the underwater snapshot. | Underwater audio Mixer snapshot (low-pass ~800 Hz). Splash VFX. Cut on the splash. |
| **17** | 2:24 – 2:29<br>(5 s) | **WS, low angle underwater**, looking up at the player silhouetted against the stormy surface. | Player kicks and claws upward toward the light; bubbles stream up. | **SFX:** muffled bubbles, heartbeat (fast).<br>**Ambient:** storm muffled overhead (low-passed).<br>**BGM:** none (or a deep drone). | Underwater post-processing (fog, color grade, caustics). Reuse the project's existing underwater volume / `UnderwaterBounds` look if suitable. |
| **18** | 2:29 – 2:34<br>(5 s) | **MS of the player's legs** as the current takes hold (2 s) → **WS from below**, player dragged down away from the surface (3 s). | **A dark current**, the ocean itself, coils around the player: murky silt-filled water spirals around the legs and body and pulls downward. The player fights but is spun and dragged down into the dark, out of frame. Nothing with a face; it's the sea. | **SFX:** deep rumble, rushing undertow whoosh, muffled struggle.<br>**Ambient:** the **ocean's breath** motif returns, low and heavy, as one long inhale that pulls the player down.<br>**BGM:** low drone with a faint echo of the prologue motif.<br>**Heartbeat:** faster. | Reuse the 0D **silt VFX** in a spiral/vortex shape (VFX Graph, vortex force) so players connect it to the "clouded" sea from the prologue. Add a radial distortion / swirl on screen. Player on a struggle animation driven along a downward spiral path. |
| **19** | 2:34 – 2:39<br>(5 s) | **Third person, from below and beside her** as she sinks, looking up past her toward the shrinking light and the boat's hull above. (No point-of-view shots anywhere in the cutscene.) | She drifts down, limp, turning slowly; the camera sinks with her and keeps her framed. Silt swirls past. | **SFX:** heartbeat slows; last bubble release.<br>**Ambient:** fades.<br>**Text (`INTRO_19_01`, unknown voice):** *"…{PlayerName}…"* | Camera tracks the player stand-in (Cinemachine Rotation Composer). Animate post-processing: vignette, blur, saturation down. The whisper is Amansinaya, unrevealed. |
| **20** | 2:39 – 2:43<br>(4 s) | **Black screen** (FTB from shot 19). | Unconscious. Fade 2 s, hold black 2 s. | **Audio:** silence, then one final heartbeat. | Signal `OnLoadTutorial` at the end of the clip. |
| **21** | Variable<br>(min 2 s) | **Loading screen** (full-screen UI). | Loading bar or animated icon. Optional lore tip or relic art. | **BGM:** soft ambient pad on the `Music` channel, or silence.<br>**Ambient:** faint underwater hum. | Reuse `04_Loading`. Load `01_Tutorial` asynchronously. Enforce a minimum display time so the fade-in timing is stable. |

## Act 4 — Awakening (Tutorial scene)

| Shot # | Time / Duration | Framing & View | Action & Animation | Dialogue / Audio / SFX / BGM / Ambience | Technical / Notes |
|---|---|---|---|---|---|
| **22** | Tutorial 0:00 – 0:08<br>(8 s) | **HA top-down CU of the player lying on the seabed** → crane up and around into the **3rd-person gameplay camera**. | FFB 2 s. Player's eyes open; they lift their head and slowly push up off the sand, floating upright. Light rays from above. | **BGM:** gentle, mystical underwater theme.<br>**Ambient:** underwater ambience, distant whale or fish calls.<br>**SFX:** soft sand puff, bubbles.<br>**Text (`INTRO_22_01`, Amansinaya):** *"Rise, child of the shore. The sea has been waiting for you."* | Small Timeline in `01_Tutorial` that ends by **blending into the gameplay camera** and enabling input. HUD fades in after control is handed over. The tutorial's first objective starts here. |

---

## Dialogue Script

**Cast:** the player is the boat's **only passenger**. Crew: **Kapitan Ariston** (captain, at the wheel), **Kian** (young deckhand) and **Jazon** (older deckhand). The deckhands' names are new and easy to change.

All lines are final and text-only until VO is recorded. `{PlayerName}` is replaced at runtime. The player is a woman (she grows up to be Lola), but nobody in the intro uses gendered words for her: Kapitan Ariston calls her *anak* ("child"), which is neutral in Filipino.

**How lines show:** every line uses the in-game dialogue system with its HUD (Story Review, Auto, Speed, Pause/Play). Lola's narration uses its **narration look** (no box or name; large white text over a long soft shadow; white ▼); everyone else uses the normal dialogue box (speaker name, typewriter reveal). The whole cutscene is one dialogue session: the review keeps every line from the start, and Auto/Speed stay as the player set them. Narration is tap-driven (the shot holds until the tap; an early tap goes to the next shot). Other lines appear at their time, and the Timeline waits at the end of their shot if they're still up. The **Delivery** column is for the future VO and the tone of the writing.

| ID | Shot | Speaker | Line | Delivery | Advance |
|---|---|---|---|---|---|
| `INTRO_00_01` | 0A | Lola | Long before cartographers drew borders across the archipelago, the ocean breathed as a single living entity. | Narration | Tap / Auto |
| `INTRO_00_02A` | 0B-1 | Lola | Amansinaya's exhalations shaped the tides, | Narration | Tap / Auto |
| `INTRO_00_02B` | 0B-2 | Lola | while Bathala's gaze stitched the sky to the waterline. | Narration | Tap / Auto |
| `INTRO_00_03` | 0C-1 | Lola | But as centuries turned, the ancient pacts of gratitude frayed. | Narration | Tap / Auto |
| `INTRO_00_04` | 0C-2 | Lola | Fishermen forgot to whisper thanks to the waves, | Narration | Tap / Auto |
| `INTRO_00_05` | 0C-3 | Lola | nets dragged across ancestral beds without blessing, | Narration | Tap / Auto |
| `INTRO_00_06` | 0D | Lola | and the sea's memory grew clouded with silt and silence. | Narration | Tap / Auto |
| `INTRO_01_01` | 1 | Lola | That year, a young woman sailed home across these waters. She did not know the sea had already begun to call her name. | Narration | Tap / Auto |
| `INTRO_05_01` | 5 | Kapitan Ariston | There you are. {PlayerName}, isn't it? We don't get many passengers on this old boat. | Dialogue | Tap / Auto |
| `INTRO_05_02` | 5 | {PlayerName} | Thank you for taking me, *Kapitan*. It's been years since I've been home. | Dialogue | Tap / Auto |
| `INTRO_05_03` | 5 | Kapitan Ariston | I can tell. You've been staring at that island since we left port. | Dialogue | Tap / Auto |
| `INTRO_05_04` | 5 | {PlayerName} | It looks smaller than I remember. | Dialogue | Tap / Auto |
| `INTRO_05_05` | 5 | Kapitan Ariston | Islands don't shrink, *anak*. We just grow up. | Dialogue | Tap / Auto |
| `INTRO_05_05A` | 5 | Kapitan Ariston | So what brings you back? Visiting family? | Dialogue | Tap / Auto |
| `INTRO_05_05B` | 5 | {PlayerName} | Fieldwork. I'm studying marine biology. My thesis is on the reefs I grew up swimming over. | Dialogue | Tap / Auto |
| `INTRO_05_05C` | 5 | Kapitan Ariston | A scientist, eh? Then you'll see it for yourself. | Dialogue | Tap / Auto |
| `INTRO_05_06` | 5 | Kapitan Ariston | The sea's the one that changed. Thinner catch every year. The reefs have gone quiet. | Dialogue | Tap / Auto |
| `INTRO_05_07` | 5 | Kapitan Ariston | My *lolo* used to whisper thanks to the waves before every voyage. Nobody does that anymore. | Dialogue | Tap / Auto |
| `INTRO_05_08` | 5 | {PlayerName} | Maybe somebody should. | Dialogue | Tap / Auto |
| `INTRO_05_09A` | 5 | Lola (narration) | Kapitan Ariston taps the rail twice and murmurs to the sea. | Narration | Tap / Auto |
| `INTRO_05_09` | 5 | Kapitan Ariston | *Salamat po*. | Dialogue | Tap / Auto |
| `INTRO_05_10` | 5 | Kapitan Ariston | Go get some rest. We make landfall by morning — if the weather holds. | Dialogue | Tap / Auto |
| `INTRO_09_01` | 9 | {PlayerName} | What's happening?! | Dialogue | Tap / Auto |
| `INTRO_10_01` | 10 | Kapitan Ariston (loudhailer) | {PlayerName}! Everyone out on deck — now! | Loudhailer | Tap / Auto |
| `INTRO_12_01` | 12 | Kian | Hey! What are you doing out here?! | Shout | Tap / Auto |
| `INTRO_12_02` | 12 | Kian | We're taking on water — get in the dinghy, now! | Shout | Tap / Auto |
| `INTRO_14_01` | 14 | Jazon | Hold on! | Shout | Tap / Auto |
| `INTRO_19_01` | 19 | Unknown (Amansinaya, unrevealed) | …{PlayerName}… | Whisper | Tap / Auto |
| `INTRO_22_01` | 22 | Amansinaya | Rise, child of the shore. The sea has been waiting for you. | Dialogue | Tap / Auto, then gameplay |

**Notes**
- *Salamat po* ("thank you", respectful) is left untranslated on purpose; the line before it makes the meaning clear.
- "Hold on!" lands right before the rope snaps in shot 15.
- `INTRO_22_01` now plays inside the tutorial's opening talk (`TutorialScript.Waking`), spoken by an unnamed voice ("Unknown"); the Sirena names her as Amansinaya a few lines later. Shot 22's camera move is still not built.

---

## Technical Setup

**Timeline structure**
- One `PlayableDirector` in `01_Cutscene` with a single master Timeline. Each act is a group of tracks (Cinemachine, animation, audio, activation, VFX, post-processing).
- Holds (name modal, shot 5 dialogue) and line timings are fields on the director, not Timeline Signals (see Implementation Status).
- Shot 22 is a separate small Timeline in the Tutorial scene.

**No Skip button**
- The cutscene uses the dialogue HUD instead: Story Review, Auto, Speed, Pause/Play.
- **Gear (top-right)** opens the game's Settings modal (`SettingsModal.prefab`, in-game context, so Erase Save Data is disabled). While it's open the cutscene waits: the Timeline, typing, Auto and taps all stop, but sound keeps playing so volume changes can be heard. Closing it resumes exactly where it was.
- The `P` dev hotkey still jumps straight to the Tutorial (editor / dev builds only).
- The `P` dev hotkey should also bypass the whole cutscene.

**Scene flow change**
- Current: `Main Menu → New Game → Loading → Name Input → Tutorial`
- New: `Main Menu → New Game → Loading → 01_Cutscene (prologue, name modal in shot 4) → Loading → Tutorial`
- `03_NameInput` becomes a UI prefab used inside the cutscene, or is retired.

**Mobile**
- Landscape. Subtitles always on, with large text (the prologue is narration-heavy).
- Keep VFX and particle counts low in Act 3 (rain, spray, lightning) and in 0D / 18 (silt).
- Test that the keyboard doesn't overlap the modal on small phones.

**Save**
- Write the player name as soon as it is confirmed.
- Mark `IntroCutsceneSeen` in the save only after shot 21 starts, so a crash mid-cutscene replays it.

## Camera Rig (Cinemachine 3.x)

**Setup**
- `com.unity.cinemachine` **3.1.7** is installed. It also pulled in `com.unity.splines` 2.9.0.
- Put a **Cinemachine Brain** on the Main Camera, with an **Impulse Listener** for shake.
- Drive all shots from a **Cinemachine Track** in the master Timeline: one `CinemachineCamera` per shot, cuts and blends set by clip overlaps.
- Name cameras `CM_<shot>_<purpose>` and group them under `Cameras/` in the scene.

**Noise profiles** (built-in): `Handheld_normal_mild`, `Handheld_normal_strong`, `6D Shake`.

| Shot | Camera(s) | Position Control | Rotation Control | Noise / Impulse | In-transition |
|---|---|---|---|---|---|
| 0A | `CM_00A_Underwater` | Keyframed push-in just under the surface | Aim keyframed (slight tilt) | None | FFB |
| 0B-1 | `CM_00B1_Tides` | Keyframed drift just under the surface (0A world) | Aim keyframed | None | Cut |
| 0B-2 | `CM_00B2_SkyWaterline` | Keyframed drift at the waterline by the island (0A world) | Aim keyframed (tilt up) | None | Cut |
| 0C | `CM_00C1_Decay` (same framing as the end of 0A, locked), `CM_00C2_Fishers`, `CM_00C3_EmptyNet` | Fixed / keyframed per beat | Aim keyframed | None | Cuts |
| 0D → 1 | `CM_00D_Rise` | **One Spline Dolly** rising from the reef, through the surface, to behind the ship | Rotation Composer → ship | Gentle underwater sway (mild, low amplitude) → off at surface | Cut into 0D, **no cut into 1** |
| 1 (end) | `CM_01_Establish` | Spline Dolly push-in | Rotation Composer (ship) | `Handheld_normal_mild`, very low | Blend 1 s from `CM_00D_Rise` |
| 2 | `CM_02_HighQuarter` | Orbital Follow (ship), 45° elevation | Rotation Composer (ship) | None | Cut |
| 3–4 | `CM_03_PlayerCU` | Follow (offset from head) | Rotation Composer (head) | `Handheld_normal_mild` | Cut |
| 5 | `CM_05_OTS_Captain`, `CM_05_OTS_Player`, `CM_05_TwoShot` | Fixed | Rotation Composer (speaker) | `Handheld_normal_mild` | Cuts per line |
| 6A | `CM_06A_Cabin` | Fixed (corner) | Rotation Composer (player) | None | DISS (fade track) |
| 6B | `CM_06B_Bed` | Spline Dolly push-in | Rotation Composer (head) | None | Cut |
| 8 | `CM_08_Panic` | Fixed | Rotation Composer (head) | Impulse on cut (`6D Shake`) | Cut from black |
| 9 | `CM_09_BedSide` | Fixed, animated Dutch ±5° | Rotation Composer (player) | `Handheld_normal_strong` | Cut |
| 10 | `CM_10_CabinDoor` | Follow (over the shoulder), from inside the cabin out through the doorway | Rotation Composer (player) | `Handheld_normal_strong` | Cut |
| 11 | `CM_11_Storm` | Spline Dolly push-in | Rotation Composer (horizon) | Handheld + impulse per lightning | Cut |
| 12 | `CM_12_OTS_Crew` | Fixed → short dolly to two-shot | Rotation Composer (crew → pair) | `Handheld_normal_strong` | Cut |
| 13 | `CM_13_DeckTrack` | Follow (side offset) | Rotation Composer (player) | Strong handheld + impulse on wave hit | Cut |
| 14 | `CM_14_FromDinghy` | Parented to the dinghy | Rotation Composer (player) | `Handheld_normal_strong` | Cut |
| 15 | `CM_15_RopeECU` | Fixed | Hard Look At (rope) | None (stillness sells the slow-mo) | Cut |
| 16 | `CM_16_HighDown` | Fixed | Rotation Composer (falling player) | Impulse on splash | Cut |
| 17 | `CM_17_UnderUp` | Fixed (low) | Rotation Composer (player) | Underwater sway | Cut |
| 18 | `CM_18_Legs`, `CM_18_Below` | Follow (legs) → fixed below | Rotation Composer (player) | Sway + low rumble impulse, increasing | Cut |
| 19 | `CM_19_Sinking` | Keyframed, sinking below and beside her | Rotation Composer tracking the player | Sway | Cut |
| 22 | `CM_22_Wake` (Tutorial) | Spline Dolly crane | Rotation Composer (player) | None | FFB; **ease-in-out 2 s blend** into the gameplay camera |

**Gameplay camera hand-off (shot 22):** a smooth blend needs the third-person gameplay camera to be a `CinemachineCamera` too, or to have a vcam that mirrors its pose. Otherwise, end `CM_22_Wake` exactly on the gameplay camera's start pose and cut.

## Asset List

**Status:** **HAVE** = in the project and used, as is · **ADAPT** = in the project, needs changes or a check · **NEW** = has to be made or sourced.

### Provided Assets (imported 2026-10-28)

All in `Assets/Lalim/Models/Cutscene/`, placed by the builder. Sources and licenses still need to be written down for the capstone credits.

| Asset | From | In the project | Tris | Used for | Notes |
|---|---|---|---|---|---|
| **Red tug** | `~/Downloads/ships-drafts-lowpoly-models/source/Ships2.fbx` (a sheet of 4 low-poly boats: orange, dark, and two red) | `RedBoat/RedBoat.fbx`: the front red boat only, cut out in Blender | 17.9k, 86 objects, flat-color materials | **The boat** (shots 1–16). Picked for its clean decks and its look against the blue sea; the others can be swapped in the same way | Imported at **14 m long**, rotated so the bow faces +Z, centered; origin is the waterline. Measured: foredeck 0.73 → 2.3 m rising to the bow (bow scenes at z ≈ 3.5, deck 1.16), deckhouse z −4.1 → −0.5, aft deck 0.63 m from z −4.1 to −7. The deckhouse is a closed shell (door and portholes modeled on the outside), hollow inside: 1.9 × 3.3 × 2.0 m |
| **Dinghy** | `~/Downloads/assets/a-boat-skiff-emergency-dinghy` | `Dinghy/Dinghy_LOD.fbx` + its PBR textures | **4k** (decimated in Blender from 500k) | ~~The only lifeboat~~ Replaced by the vessel's own wooden boat (cutscene.blend `Cube.483`, round 3) | 3 m long. Looks AI-generated (`texture_pbr_v128`), so check its license. PBR look; restyle to flat color later |
| **Islands** | `~/Downloads/assets/islands` | `Islands/Islands.fbx` + `Colour_Palette.png` | 51k | Horizon island (×4, 620 m ahead) and the 0A archipelago map (×6, seen from above) | The "New Rock" pieces are most of the triangles; trim for mobile later |
| **Water wave** | `~/Downloads/water wave` (81×81 wave plane + a 501-frame Maya `.mc` point cache, which Unity can't read) | `WaterWave/WaterWave_frames.bytes` (6.6 MB: every 6th frame, in meters) + `M_WaterWave.mat` | 12.8k | The sea around the boat: **calm** (about ±0.4 m, acts 1–2) and **storm** (about ±1.2 m, faster, act 3), each switched by the Timeline | Played by `WaveCachePlayer` (builds the mesh when enabled, blends frames on the CPU in play mode; ping-pongs because the source doesn't loop; keeps moving during line holds, freezes with Pause/Settings). Covers about ±630 m; a flat ocean plane continues beyond at −1.4 m |

**Removed:** `DivingBoat/` (the earlier boat) was deleted from the project on 2026-10-29. `source-2/LowPoly Island.fbx` was never imported.

**Style:** the tug, islands and sea are flat-color low-poly, matching the game. The dinghy is still PBR and the cabin is placeholder boxes.

**Not done yet:** the boat doesn't bob with the waves, so storm crests can pass through the hull and aft deck; the dinghy davit is a placeholder post and arm.

### Cabin Interior Reference

**Reference:** [Low Poly Captain Quarter by Anke DB (@Ankerwisp) on Sketchfab](https://sketchfab.com/3d-models/low-poly-captain-quarter-bb4dffdf68fb4976bd45dbcfd7dc1fac). A hand-painted, low-poly captain's cabin made in Blender, inspired by *Sea of Thieves*; 28.4k tris.

**Screenshots:** [`Reference/Cabin/`](Reference/Cabin/) (`cabin_ref_01`–`05`.webp: front, two 3/4 views, two top-down views).

**Target: our cabin follows this look and furniture, sized and windowed to fit the boat** (see Fitting the Cabin Into the Boat). It is rebuilt by hand in Blender, since the model is view-only on Sketchfab (no download) and tagged **NoAI**. It must not be fed into AI generators (Tripo, Unity AI generators, etc.). Credit Anke DB as the reference in the game credits.

**Room layout** (from the screenshots)

| Element | Description |
|---|---|
| Shell | Rectangular wooden room with plank walls and a dark plank floor. The reference has a curved bank of stern windows and a tall grid window per side wall; **ours uses the boat's own windows instead** (see below) |
| Central post | A thick round **wooden mast/pillar in the middle of the room**, wrapped with **coiled rope** at mid-height and at its base. In ours it's the support post under the boat's mast, which stands on the deckhouse roof right above |
| Lantern | An iron **lantern hung on the mast**, giving the main warm light. This is our swinging lantern for 6A–9 |
| Rope line | A taut **rope stretched diagonally from the mast to the left wall** |
| Window bench / desk | A built-in bench/shelf under the windows (curved in the reference, **straight under a side window in ours**), holding small props: candle, cup/teapot, books, papers or a map |
| Chair | Wooden chair with an **X-braced back**, facing the window bench |
| Bed | **Single wooden bed** with a simple frame, mattress and pillow, along the right side near the windows |
| Rug | **Round dark red/plum rug with a compass-rose star** in the center of the floor, around the mast |
| Corner props | **Barrel** (banded), **globe on a stand** and a **chest**, grouped in the front-left corner |
| Wall art | Dark silhouette decoration (ships or flags) on the left wall |

**Look**
- Flat-shaded low poly with soft hand-painted color. Muted wood browns, mauve/pink ambient light, deep plum shadows, warm orange highlights.
- **Signature lighting:** low warm sun pouring through the window grids and casting **window-pane shadows across the floor and bed**. Reproduce this with a low directional light and real-time shadows (or a baked shadow decal on mobile).

### Fitting the Cabin Into the Boat

Boat references: [`Reference/Ship/`](Reference/Ship/) (`redboat_preview.png` is the tug). The boat is small, so the cabin is small too, and its walls and windows match the outside.

- **Where it is:** the whole inside of the tug's **deckhouse**, with its door opening **straight onto the aft deck**. There is no corridor anywhere on the boat.
- **Size (built):** 1.8 m wide × 3.1 m long × 1.95 m tall (x ±0.9, z −3.88 → −0.75, floor 0.65 m, ceiling 2.60 m), just inside the deckhouse shell.
- **Windows:** the tug's own **round portholes**, two per side, as panes on the inside walls.
- **Walls:** keep the reference's warm **wood-lined walls**.
- **Furniture (built, scaled down to fit):** single bed along the starboard wall, support post with rope coil and lantern, narrow bench along the port wall with the small props and the globe, X-back chair, compass rug, barrel and chest in the back-port corner.
- **Door:** in the back wall (starboard half), opening onto the aft deck. The shell's own door is only modeled outside, so from inside the doorway looks straight out.

**Our story's lighting and moving parts**
- **Night (6A–7):** cool **moonlight through the side windows**, with the post lantern as the warm key light.
- **Storm (8–9):** **lightning flashes** and rain streaks on the side windows and porthole light the room in pulses. If a red emergency light is used, make it a small modern lamp on the wall.
- **Things that fall or move in shot 9:** candle, cup, books and papers slide off the window bench; the globe tips and rolls; the chair slides; the lantern swings hard on the post; the rope line sways.
- **Budget:** aim for ~10–15k tris for mobile (the reference is 28.4k).

**Build:** a separate Blender file, using the background-CLI workflow for heavy operations.

### Environments & Sets

| Asset | Shots | Status | Notes |
|---|---|---|---|
| Underwater kingdom (castle, ruin arches, statues, coral seabed, light shafts, water backdrop) | 0A | HAVE | Project assets placed by the builder (see shot 0A). Needs a proper underwater water-surface shader and caustics |
| Ink border-line overlay | 0A | NEW | Line renderer or decal with a dissolve |
| Skybox | all | HAVE | Provided `free-skybox-basic-sky` panorama (`Textures/Cutscene/Sky`, Panoramic skybox `M_Sky_Intro`, 4K). Exposure/tint over time: day, night (cabin), grey storm, and the 0C decay |
| Reef set (coral, rocks, seaweed) | 0A, 0D | HAVE | `Davis3D/LowpolyOceanPack` coral, sponge, kelp, rock prefabs |
| 0C-1 decay | 0C-1 – 0D | HAVE (blockout) | Same 0A world: sky/sun/fog animation in `CutsceneEnvironment`, life switched off, trash switched on |
| Island (horizon view) | 1–5 | HAVE | `Islands.fbx` ×4, 620 m ahead of the boat |
| Present-day ocean surface, calm | 1–10 | HAVE | Provided water wave, calm scale (about ±0.4 m); flat ocean beyond |
| Storm ocean surface | 8–16 | HAVE | Provided water wave, storm scale (about ±1.2 m, faster). Still needs foam/spray and a darker storm material |
| Ocean surface seen from below | 17–19, 0D→1 | NEW | Underside plane/material for the surface break and stormy surface |
| Skyboxes: myth dawn, golden hour, night, storm | 0B, 1–5, 6–7, 8–16 | NEW | Four skies (or one procedural sky with presets) |
| The boat (exterior) | 1–5, 6A, 10–16 | HAVE | `RedBoat.fbx` (low-poly red tug). Still needs bobbing with the waves and a flag |
| Dinghy off the stern (×1) | 2, 13–16 | HAVE | `Dinghy_LOD.fbx` (4k) on a placeholder stern davit (post + arm, to be modeled) |
| Cabin interior | 6A–10 | NEW (placeholder boxes in place) | Inside the tug's deckhouse, 1.8 × 3.1 × 1.95 m, in the **Low Poly Captain Quarter** style (see Fitting the Cabin Into the Boat). Night and storm lighting setups |
| Tutorial seabed | 22 | HAVE | Already in `01_Tutorial` |

### Characters

| Asset | Shots | Status | Notes |
|---|---|---|---|
| Player | 2–19, 22 | ADAPT | Placeholder in every shot: `Models/MC/Player_final_final.fbx` (scaled to 1.7 m) with the player animator (Float on deck, Swim in the water). Has only **Float** and **Swim** clips, so lying, sitting, running and falling are posed by rotation for now. Needs face blendshapes and the Mixamo clips |
| Kapitan Ariston (captain) | 2, 5, 13 (at the wheel); 10 (loudhailer voice) | NEW | Placeholder: the player model, tinted pale blue |
| Kian (young deckhand) | 2, 12 | NEW | Placeholder: the player model, tinted green |
| Jazon (older deckhand) | 2, 13–14 | NEW | Placeholder: the player model, tinted purple |
| Fishermen silhouettes (×2–3) | 0C-2 | NEW | Low detail, seen as silhouettes |
| Lola | — | — | Text-only narrator; no model needed in the intro |
| Sirena (×2), Kataw (×7), dugong | 0A–0C-1 | HAVE | `PF_Sirena`, all six `PF_Kataw_*`, `PF_Dugong`: swimming loops (gameplay scripts removed; Sirena via her `Swimming` bool) |
| Sea life | 0A–0C-1 | HAVE | Seven `PF_School_*` (blue tang, reef fish, tuna, clownfish), `PF_Wanderer_StingRay` ×3, `PF_Wanderer_Turtle` ×2, `PF_Wanderer_WhaleShark` |
| Jellyfish, manta ray | 0A | NEW | Not in the project; stingrays stand in for the mantas |

### Animations

| Character | Clips | Status |
|---|---|---|
| Player | Float, Swim | HAVE (in `Player_final_final.fbx`) |
| Player | Idle at rail (weight shift), look-out idle, walk, yawn/stretch, sit on bed, lie down, sleep breathing, wake startle, sit-up + look around, run, stagger, stumble + recover, brace on doorframe, shove door open, grip rail, climb over rail, slip, fall backward, swim-up struggle, dragged-in-current struggle, unconscious drift, wake on seabed + push up | NEW (swim-up and unconscious drift can start from Swim/Float) |
| Player (face) | Blink, breathe, calm, panic, eyes-open | NEW (blendshapes) |
| Kapitan Ariston | Idle, walk-in, lean on rail, talk gestures, look at sea, rail tap, nod, fight the wheel (13) | NEW |
| Kian | Stow-gear work loop (2), run in, grab shoulder, point, shout | NEW |
| Jazon | Coil-rope loop (2), swing the dinghy out, brace and hold the rope (13–14), shout | NEW |
| Fishermen | Net haul loop | NEW |
| Amansinaya | Rise from water, exhale | NEW |

### Props

| Asset | Shots | Status |
|---|---|---|
| Stern davit (post, arm, pulley) + dinghy rope: intact, fraying, snapped | 13–15 | NEW (placeholder post, arm and rope in place) |
| Central support post with rope coils + diagonal rope line | 6A–9 | NEW (part of the cabin build) |
| Iron lantern hung on the post (swinging) | 6A–9 | NEW (pivot at the hook so it can swing) |
| Single bed + mattress, pillow, blanket | 6A–9 | NEW |
| Straight window bench/desk under a side window + X-back chair | 6A–9 | NEW |
| Loose bench props: candle, cup/teapot, books, papers/map | 9 | NEW (separate meshes so they can slide and fall) |
| Barrel, globe on stand, chest | 6A–9 | NEW (the globe should be separate so it can tip and roll) |
| Round compass-rose rug, wall silhouette art | 6A–9 | NEW |
| Cabin door (interior side) | 6A, 10 | NEW (not in the reference; lines up with the deckhouse door outside) |
| Life ring, tyre fenders, anchor, mast, lamp | 1–16 | HAVE (in `RedBoat.fbx`) |
| Small red emergency lamp (optional) | 8–9 | NEW |
| Fishing nets: in the water, and one hauled up empty (sagging, dripping) | 0C-2, 0C-3 | NEW |
| Banca boats (×2–3) | 0C-2 | NEW |

### VFX

| Effect | Shots | Status |
|---|---|---|
| Breathing ocean glow | 0A, 0B-1 | NEW (water material emissive pulse) |
| Water surface from below (0A, 0B-1) and above (0B-2) | 0A–0B-2 | HAVE | The provided water wave, two layers (glossy teal from above, see-through underside from below) |
| Trash (seabed + drifting), murky water | 0C-1 – 0D | HAVE | 70 *Mess Maker Free* low-poly trash props; murk = fog color/density |
| **Silt clouds** (shared) | 0D, 18, 19 | NEW (VFX Graph; the same effect powers the dark-current vortex in 18) |
| Surface-break water line | 0D→1 | NEW |
| Ship wake, bow spray | 1–2 | NEW |
| Gulls | 1–2 | NEW (simple flipbook or tiny meshes) |
| Rain (exterior + streaks on windows) | 8–16 | NEW |
| Lightning (sky flash + bolt) | 8, 11 | NEW |
| Wave crash over deck, spray | 11, 13 | NEW |
| Water washing across the aft deck at the cabin door | 10–13 | NEW |
| Rope fiber burst | 15 | NEW |
| Body splash | 16 | NEW |
| Bubbles | 16–19, 22 | ADAPT (`Materials/Environment/M_Bubbles.mat`, `T_Bubble.png`) |
| Dark-current vortex + screen swirl | 18 | NEW (built on the silt effect) |
| Caustics | 17, 22 | HAVE (`UnderwaterMenu/Caustics.png` + `CausticsAnimator.cs`) |
| God rays | 0A, 22 | HAVE (`Davis3D/.../Prefab_GodRay.prefab`) |
| Sand puff | 22 | NEW |

### Lighting & Post-Processing

| Asset | Shots | Status |
|---|---|---|
| Volume profiles: Myth grade, Golden hour, Cabin night, Storm, Underwater, Blackout (animated vignette/DoF/saturation) | all | NEW (Underwater may already exist in Tutorial: ADAPT) |
| Lights: golden-hour sun, moonlight, lantern point light, lightning flash, optional red emergency lamp, searchlight beam | various | NEW |

### UI & Text

| Asset | Shots | Status |
|---|---|---|
| Name Input modal (overlay prefab) | 4 | ADAPT (pull from `Scenes/03_NameInput`) |
| Gear button → Settings modal | all | HAVE (`Sprites/UI/Icons/icon_settings.png`, `Prefabs/UI/SettingsModal.prefab`) |
| Dialogue box + HUD (Story Review, Auto, Speed, Pause/Play) | every line | HAVE (`Prefabs/LevelFlow/PF_DialogueSystem.prefab`). A session mode was added to `DialogueManager` so the HUD and review carry across the whole cutscene |
| LALIM title card | 1 | ADAPT (check `Sprites/Logos`) |
| Loading screen | 21 | HAVE (`Prefabs/UI/PF_LoadingScreen.prefab`) |

### Cinematic Setup

| Asset | Status |
|---|---|
| Master Timeline (`01_Cutscene`) + Tutorial wake Timeline | NEW |
| ~32 Cinemachine cameras, ~9 dolly splines, impulse sources | NEW (package installed) |
| Audio Mixer snapshots: Default, Modal duck, Underwater (low-pass), Blackout | NEW (mixer and channels exist) |

---

## Audio List

Names follow the project's existing pattern (`SFX_<Area>_<Name>`, `LOOP_…`, `AMB_…`, `MUS_…`) with `Intro` as the area. **Reuse** means an existing project file can stand in, at least as a temp.

### SFX

| ID | Shots | Description | Type | Status / Reuse |
|---|---|---|---|---|
| **Prologue** | | | | |
| `SFX_Intro_InkDraw` | 0A | Quill/ink scratching as border lines sketch themselves | One-shot | NEW |
| `SFX_Intro_InkWash` | 0A | Soft wave wash erasing the ink | One-shot | NEW |
| `SFX_Intro_TideRush` | 0B | Tide sweeping outward on Amansinaya's exhale | One-shot | NEW |
| `SFX_Intro_HorizonShimmer` | 0B-2 | Soft shimmer as the horizon line glows | One-shot | Reuse candidate: `SFX_Spatialized/Glitter Sound Effect…mp3` |
| `SFX_Intro_TimeLapse` | 0C-1 | Rising, pulsing whoosh of days and nights rushing past | One-shot | NEW |
| `SFX_Intro_BancaCreak` | 0C-2 | Wooden banca creak, oar knock | One-shot | NEW |
| `SFX_Intro_FishingLines` | 0C-2 | Lines cast, nets slapping the water | One-shot | NEW |
| `SFX_Intro_NetHaulEmpty` | 0C-3 | Wet net hauled up over the side, nothing in it | One-shot | Reuse: `SFX_Luzon_NetLift.mp3` |
| `SFX_Intro_NetDrip` | 0C-3 | Water dripping from the empty net | One-shot | NEW |
| `SFX_Intro_SiltBillow` | 0D | Low, muffled whoosh of silt clouds rising | One-shot | NEW |
| `SFX_Intro_FishScatter` | 0D | Fish darting away | One-shot | Reuse: `SFX_Caluya_FishScatter.mp3` |
| **Act 1 — Arrival** | | | | |
| `SFX_Intro_SurfaceBreak` | 1 | Underwater-to-air whoosh and splash as the camera exits the water | One-shot | NEW |
| `SFX_Intro_TitleStinger` | 1 | Hit under the LALIM title card | One-shot | Reuse: `SFX_ActTitle.mp3` |
| `LOOP_Intro_ShipEngine` | 1–5 | Low diesel engine hum | Loop | NEW |
| `SFX_Intro_HullCreak_01–04` | 1–7 | Metal and wood creaks of the small boat, randomized | One-shot ×4 | NEW |
| `LOOP_Intro_Rigging` | 2–5 | Ropes and flag rattling in the wind | Loop | NEW |
| `SFX_Intro_HullSlap_01–03` | 2–5 | Water slapping the hull | One-shot ×3 | NEW |
| `SFX_Intro_Footsteps_Deck` | 5 | Captain's footsteps on the wooden deck | One-shot set | NEW |
| `SFX_Intro_RailTap` | 5 | Two knocks on the rail (with "Salamat po") | One-shot | NEW |
| **UI** | | | | |
| `SFX_UI_ModalOpen` | 4 | Name modal appears | One-shot | NEW (or reuse `SFX_UI_Tap.mp3`) |
| `SFX_UI_KeyTap` | 4 | Typing feedback | One-shot | Reuse: `SFX_UI_Tap.mp3` |
| `SFX_UI_Confirm` | 4 | Name confirmed | One-shot | Reuse candidate: `SFX_Correct.mp3` |
| `SFX_UI_DialogueAdvance` | every line | Tap to advance | One-shot | Reuse: `SFX_UI_Tap.mp3` |
| `SFX_UI_TextBlip` | all text | Soft typewriter blip (optional) | One-shot | NEW |
| **Act 2 — Rest** | | | | |
| `SFX_Intro_DoorCreak` | 6A | Cabin door opening | One-shot | NEW |
| `SFX_Intro_Footsteps_Cabin` | 6A | Footsteps on interior wood floor | One-shot set | NEW |
| `SFX_Intro_LanternSwing_Soft` | 6A–6B | Gentle metal creak of the swinging lantern | Loop | NEW |
| `SFX_Intro_BedCreak` | 6B | Sitting and lying on the bed | One-shot | NEW |
| `SFX_Intro_BlanketRustle` | 6B | Blanket pulled up | One-shot | NEW |
| `SFX_Intro_ThunderDistant` | 7 | Faint, far thunder roll on the black screen | One-shot | NEW |
| **Act 3 — The Storm** | | | | |
| `LOOP_Intro_Alarm` | 8–13 | The boat's emergency siren/horn (fades under as the scene moves on) | Loop | NEW |
| `SFX_Intro_ThunderCrack_01–03` | 8, 11 | Close, sharp thunder (synced to lightning) | One-shot ×3 | NEW |
| `SFX_Intro_ObjectsFall` | 9 | Candle, cup/teapot, books and papers sliding off the window bench and hitting the floor | One-shot set | NEW |
| `SFX_Intro_GlobeRoll` | 9 | Globe tipping off its stand and rolling across the planks | One-shot | NEW |
| `SFX_Intro_ChairScrape` | 9 | Wooden chair sliding across the floor | One-shot | NEW |
| `SFX_Intro_StructureGroan_01–02` | 9–14 | Deep structural groans of the hull under stress | One-shot ×2 | NEW |
| `SFX_Intro_LanternSwing_Hard` | 9 | Lantern banging and swinging hard | One-shot | NEW |
| `SFX_Intro_LoudhailerCrackle` | 10 | Loudhailer click-on and crackle around the captain's line | One-shot | NEW |
| `SFX_Intro_Footsteps_Stagger` | 10 | Staggering steps across the rolling cabin floor | One-shot set | NEW |
| `SFX_Intro_DoorframeBrace` | 10 | Hand slamming the doorframe to brace | One-shot | NEW |
| `SFX_Intro_DoorSlam` | 10 | Cabin door bursting open onto the aft deck | One-shot | NEW |
| `SFX_Intro_WindBlast` | 10 | Wind rushing in as the door opens | One-shot | NEW |
| `SFX_Intro_WaveCrash_01–02` | 11, 13 | Wave crashing over the deck | One-shot ×2 | NEW |
| `SFX_Intro_Footsteps_RunDeck` | 13 | Running on the wet open deck | One-shot set | NEW |
| `SFX_Intro_MetalGroan` | 13 | Metal fittings straining | One-shot | NEW |
| `SFX_Intro_DinghyBang` | 14 | Dinghy banging against the stern | One-shot | NEW |
| `SFX_Intro_PulleyCreak` | 14 | Davit pulley creaking under load | One-shot | NEW |
| `SFX_Intro_RopeStrain` | 14–15 | Rope creaking under tension | One-shot | NEW |
| `SFX_Intro_FiberFray` | 15 | Slow-motion fibers popping one by one | One-shot | NEW |
| `SFX_Intro_RopeSnap` | 15 | Sharp whip-crack snap | One-shot | NEW |
| `SFX_Intro_FallWhoosh` | 16 | Air rushing during the fall | One-shot | NEW |
| `SFX_Intro_Splash` | 16 | Big body splash into the sea | One-shot | NEW |
| `SFX_Intro_Plunge` | 16 | Muffled bubble burst right after going under | One-shot | NEW |
| `LOOP_Intro_BubbleStream` | 17–18 | Bubbles streaming up | Loop | NEW |
| `SFX_Intro_SwimStruggle` | 17–18 | Muffled kicks and thrashing | One-shot set | NEW |
| `LOOP_Intro_Heartbeat` | 17–20 | Heartbeat: fast in 17–18, slowing in 19 | Loop | Reuse: `LOOP_Caluya_HiddenHeartbeat.mp3` (needs fast/slow versions) |
| `LOOP_Intro_UndertowRumble` | 18 | Deep rumble of the dark current | Loop | NEW |
| `SFX_Intro_CurrentWhoosh` | 18 | Rushing undertow pull | One-shot | NEW |
| `SFX_Intro_LastBubbles` | 19 | Last breath escaping | One-shot | NEW |
| `SFX_Intro_HeartbeatFinal` | 20 | One final heartbeat in the silence | One-shot | NEW (cut from the heartbeat loop) |
| **Act 4 — Awakening** | | | | |
| `SFX_Intro_SandPuff` | 22 | Sand puff as the player pushes up | One-shot | NEW |
| `SFX_Intro_WakeBubbles` | 22 | Small bubble release on waking | One-shot | NEW |
| `SFX_Intro_WhaleCall` | 22 | Distant whale call | One-shot | Reuse: `SFX_PadreBurgos_WhaleCall.mp3` |

### Efforts (placeholder until voice acting)

Vocal sounds with no words. Needed even without VO so the scenes don't feel silent.

| ID | Shots | Description | Status |
|---|---|---|---|
| `SFX_Intro_Player_Breath_Calm` | 3–4 | Soft breathing | NEW |
| `SFX_Intro_Player_Yawn` | 6A | Yawn/stretch | NEW |
| `SFX_Intro_Player_Sigh` | 6B | Settling-in sigh | NEW |
| `SFX_Intro_Player_PanicBreath` | 8 | Fast, shallow breathing | NEW |
| `SFX_Intro_Player_Gasp` | 9 | Sharp gasp | NEW |
| `SFX_Intro_Player_Grunt` | 14 | Effort grunt climbing | NEW |
| `SFX_Intro_Player_Cry` | 16 | Short cry while falling | NEW |
| `SFX_Intro_Captain_Chuckle` | 5 | Light chuckle | NEW |

### Ambience

| ID | Shots | Description | Status / Reuse |
|---|---|---|---|
| `AMB_Intro_OceanBreath` | 0A–0C, 18 | **Signature motif:** slow, deep inhale/exhale swell. Strained version for 0C, low and heavy version for 18 | NEW |
| `AMB_Intro_DawnWind` | 0B | Soft dawn wind | NEW |
| `AMB_Intro_Reef` | 0C-3, 0D | Underwater reef bed | Reuse: `AMB_Water.mp3` |
| `AMB_Intro_OpenOcean` | 1–5 | Waves and wind on open water | NEW |
| `AMB_Intro_Gulls` | 1–2 | Distant gull calls | NEW |
| `AMB_Intro_CabinNight` | 6A–7 | Muffled waves through the hull, quiet creaks | NEW |
| `AMB_Intro_StormInterior` | 8–10 | Rain on the deckhouse roof and windows, muffled wind | NEW |
| `AMB_Intro_StormExterior` | 10–16 | Howling wind, heavy rain, crashing waves | NEW |
| `AMB_Intro_StormUnderwater` | 17–18 | Storm heard from underwater | NEW (or the exterior loop through the Underwater snapshot) |
| `AMB_Intro_UnderwaterHum` | 21 | Faint underwater hum on the loading screen | Reuse: `AMB_Water.mp3` (low volume) |
| `AMB_Tutorial_Wake` | 22 | Calm underwater ambience | Reuse: `AMB_Water.mp3` or `AMB_Luzon_Amansinaya.mp3` |

### Music

| ID | Shots | Description | Status / Reuse |
|---|---|---|---|
| `MUS_Intro_Prologue` | 0A–0D | Drone, distant kulintang, soft chant; turns dissonant in 0C; must end dead on the word "silence" in 0D | NEW |
| `MUS_Intro_MainTheme` | 1–5 | Calm main theme (strings + kulintang) with a loopable quiet bed for the name modal in shot 4 | ADAPT: check whether the existing `MUS_Intro.mp3` fits |
| `MUS_Intro_Lullaby` | 6A–6B | Music-box variation of the main theme | NEW (temp: `NekoLegends/.../Fairy Water Cave.wav`) |
| `MUS_Intro_StingerTension` | 8 | Low brass/percussion hit on the alarm | NEW |
| `MUS_Intro_Storm` | 9–15 | Builds, peaks at shot 11, needs a clean hard stop for the rope snap in 15 | NEW (temp: `LOOP_Caluya_ChaseTension.mp3`) |
| `MUS_Intro_DeepDrone` | 17–19 | Low drone with a faint echo of the prologue motif | NEW |
| `MUS_Intro_LoadingPad` | 21 | Soft ambient pad (optional) | NEW |
| `MUS_Tutorial_Awakening` | 22 | Gentle, mystical underwater theme | NEW |

### Audio Totals

| Group | Total | Reuse / adapt | New |
|---|---|---|---|
| SFX (incl. UI) | 63 | 9 | 54 |
| Efforts | 8 | 0 | 8 |
| Ambience | 11 | 3 | 8 |
| Music | 8 | 1 (+2 temps) | 7 |
| **All audio** | **90** | **13** | **77** |

Counts treat numbered variation sets (e.g. `_01–03`) and footstep sets as one entry each.

## Decisions Log

| # | Question | Decision |
|---|---|---|
| 1 | Shot 2 angle | 45° high-angle three-quarter view of the ship. |
| 2 | Shot 5 dialogue partner | The captain. |
| 3 | What pulls the player under (shot 18) | A dark current: the ocean itself drags the player down. No creature. |
| 4 | Camera tooling | Cinemachine 3.x. |
| 5 | Prologue | Added before shot 1 (0A–0D) with the final narration. Shot 1 now continues from it in one camera move. |
| 6 | Narrator | Lola, who is the player in her elder years. Only hinted in the intro; full reveal saved for the end of the game. |
| 7 | Voice acting | None yet. All lines are on-screen text, with line IDs ready for VO. |
| 8 | Dialogue | Final, see Dialogue Script. Captain named Kapitan Ariston. |
| 9 | Spelling | Amansinaya. |
| 10 | Cinemachine | 3.1.7 installed (with Splines 2.9.0). |
| 11 | The boat | The old vessel from the user's `cutscene.blend` (`Vessel.fbx`, round 3; replaced the red tug, which had replaced the diving boat). The player is the only passenger; crew is Kapitan Ariston plus two deckhands, Kian and Jazon. The dinghy off the stern is the only lifeboat. |
| 12 | No corridor | The cabin door opens straight onto the aft deck. Shot 10 is now cabin → doorway → deck. |
| 13 | Cabin | Low Poly Captain Quarter look and furniture, fitted inside the tug's deckhouse (1.8 × 3.1 × 1.95 m) with its own portholes. |
| 14 | Art style | Low-poly, matching the game's Davis3D look. Restyle the boat and dinghy materials; hand-paint the cabin to fit. |
| 15 | Player animations | Mixamo clips retargeted. The player rig is currently imported as **Generic**, so it must be switched to **Humanoid** and its bone mapping checked first. |
| 16 | NPC models | Same pipeline as the player model (Tripo), then rigged the same way, so all characters match. |
| 17 | Implementation order | Blockout first: Timeline, cameras, timings, dialogue, signals and scene flow with placeholder shapes, then swap in real assets shot by shot. |
| 19 | Prologue visuals | The narration is a metaphor: no deity figures. 0B-1 shows the tides, 0B-2 the sky meeting the waterline, 0C-1 a time-lapse (rapid day/night, the sea decaying), 0C-2 fishermen fishing, 0C-3 empty nets. |
| 20 | Cutscene UI | Every line, narration included, uses the in-game dialogue box with Story Review, Auto, Speed and Pause/Play. No Skip button. Narration speaker name: "Lola". |
| 21 | Line timing | A line stays up until tapped (or Auto); if it's still up at the end of its shot, the Timeline waits there. |
| 24 | Settings in the cutscene | A gear top-right opens the game's Settings modal; the cutscene (Timeline, typing, Auto, taps) waits while it's open, sound keeps playing. |
| 25 | Provided assets | Red tug, dinghy (decimated to 4k), islands (horizon + 0A map) and the water wave (calm + storm) are in. Cabin, people, effects and audio are still placeholders. |
| 30 | Prologue world | 0A, 0B-1, 0B-2 and 0C-1 share one dense underwater world with islands on both sides; 0B-1/0B-2 are close-up details of it; 0C-1 is the same view decaying (dark, dirty, life and Sirena gone, trash). |
| 31 | Sky and sea look | Provided panoramic skybox for the whole cutscene; the sea uses the provided water wave with a glossy deep-teal look like the reference ("water waves" on Sketchfab). |
| 26 | Third person only | No point-of-view shots; shot 19 is now from below and beside her. |
| 27 | Placeholders | Every person is the player model (crew tinted) until their own models exist. |
| 28 | Everything moves | Cameras dolly/push/track, the boat rocks (rougher in the storm), the sea animates, people walk/run/fall/sink, merfolk and sea life swim. |
| 29 | Shot 0A | Underwater kingdom like storyboard page 5 (replaces the top-down archipelago map). |
| 22 | Narration look | Lola's lines: no box or name, a long soft dark shadow across the lower screen, large white text, white ▼ when the line has finished. Built into DialogueManager (`DialogueLine.isNarration`). |
| 23 | Narration timing | Tap-driven. Shot times in the prologue are maximums; the shot holds until the tap, and an early tap goes straight to the next line and shot. |
| 18 | Defaults until told otherwise | The player keeps her current model/outfit on the boat. Audio uses the reuse/temp files listed above, and the rest stays silent until sourced. |

## Implementation Status

**Blockout built (2026-10-28)**: everything in shots 0A–21 runs end to end in `01_Cutscene` with placeholder shapes.

| Piece | Where | Notes |
|---|---|---|
| Builder | `Scripts/Editor/IntroCutsceneBuilder.cs` → **Tools ▸ Lalim ▸ Cutscene ▸ Build Intro Blockout** | Rebuilds everything under `[IntroCutscene]` and the Timeline asset. Refuses to run in play mode or over another unsaved scene. Hand edits under `[IntroCutscene]` are replaced on rebuild |
| Timeline | `Timelines/Intro/IntroCutscene_Blockout.playable` (163 s) | One Cinemachine track (30 cameras, static framing for now, handheld noise where the shot list asks) + activation tracks for every stand-in, the dinghy/rope states and the day / night / storm / underwater lights |
| Director | `Scripts/Cutscene/IntroCutsceneDirector.cs` | Lines, holds, title card, blackout curve, end. Every line is a **Line cue** (`start` = when it appears, `holdAt` = the end of its shot, where the Timeline waits if the line is still up). The name hold (57.5 s), shot 5 dialogue (61 s → resume 85 s) and end (163 s) are fields too, editable in the inspector |
| Shot 5 dialogue | `DialogueManager` (existing `PF_DialogueSystem`) | The Timeline block 1:01–1:25 is reserved: each line parks the Timeline on its speaker's camera (65 s = over the player onto the captain, 73 s = over the captain onto the player, 81 s = wide to the island), then it resumes at 1:25 |
| Settings | Gear on its own canvas (sort 20, above the dialogue system) + `SettingsModal.prefab` on an overlay canvas (sort 200), wired in the director | Opening Settings calls `DialogueManager.SetBlocked(true)` (added: freezes the world, typing, Auto and taps without pausing audio); closing unblocks |
| Environment | `CutsceneEnvironment` (on the director): runtime copy of the panoramic sky with exposure/tint keyed over time, the 0C-1 day/night pulse and decay (held through 0D), sun intensity, and the underwater fog ranges (0–12.5 s, 17–21 s, 29–36 s, 144–163 s). Restores the sky and fog when the cutscene ends | The fog moved here from the director |
| Motion | `CutsceneKeyframes` (cameras and people keyed to Timeline time: holds with the cutscene), `BoatBob` (heave/pitch/roll, rougher from 1:45), `PathSwimmer` (merfolk loops), `StandInPose` (Float/Swim, Sirena's `Swimming` bool, crew tint), `WaveCachePlayer` (sea). Tracking shots use Cinemachine Rotation Composer on the stand-in | Things on the boat (cabin, deck people, dinghy, cabin cameras) are parented to it, so they rock with it |
| Underwater fog | Director field: on during 0–8 s, 29–36 s and 144–163 s (blue-green, exp²) | Restored when the cutscene ends |
| Lines & HUD | `DialogueManager` (existing `PF_DialogueSystem`) | Every line goes through the dialogue system. Narration lines set `DialogueLine.isNarration`, which switches the box to the narration look (box sprite and name hidden, text block widened over the lower screen in white, soft shadow behind, white ▼) and back for normal lines; size, colors and shadow are inspector fields on DialogueManager. Narration cues are tap-driven (an early tap jumps the Timeline to the next shot). The cutscene is one **dialogue session** (`BeginSession` / `EndSession`, added to `DialogueManager`): the HUD (Story Review, Auto, Speed, Pause/Play) stays up between lines, the review keeps every line, and Auto/Speed carry over. In-game conversations are unchanged. `CutsceneCaptionUI` now only draws the LALIM title card |
| Name modal | `Scripts/Cutscene/CutsceneNameModal.cs` | Built from the save-slot modal's art (Square Modal, rounded-btn, PlusJakartaSans, Spicy Sale title). Confirm is disabled until something is typed; Enter confirms |
| Scene flow | `MainMenuUI.OnNewGame` → `01_Cutscene` → `01_Tutorial` (loading screen) | The old `03_NameInput` scene is no longer in the New Game path (it never had a name UI). `P` skips the cutscene to the Tutorial |
| Save | `CurrentSave.playerName` + `tutorialFlags` gets `intro_cutscene_seen` | No save format change |

**Token:** lines use the dialogue system's `{player}` token (the shot list writes it as `{PlayerName}`).

**Verified, v1.0 (dense prologue world):** captured 0A (islands both sides, skybox, dense ruins/reef, light shafts), 0B-1 (under the moving surface with a Kataw), 0B-2 (waterline by the island, glossy sea), 0C-1 at 18 / 19.6 / 20.9 s (sky and water darkening, life gone, trash in), and 0C-2 under the dirty sky. Saves byte-identical. Captures: `0A_dense_with_islands.png`, `prologue_0B_0C_decay.png`.
**Performance warning:** the editor reads about 9–15 fps at the start of 0A (90 reef pieces, 6 arches, 5 statues, 10 swimming characters, 7 fish schools, 6 wanderers, two animated surface layers, plus the editor and Simulator drawing at the same time). Static scenery is marked for static batching. Needs a profile on a phone and likely a pass (fewer/lighter reef pieces, LODs, fewer schools, cheaper surface).

**Verified, v0.9 (motion + player-model stand-ins):** play-tested 0A (fog, castle and ruins, light shafts, Sirena and Kataw swimming with their Swim animation, fish schools and wanderers moving, camera push-in), the bow/cabin/deck shots with player-model stand-ins and the boat rocking, and the third-person sinking shot. About 25–37 fps in the editor during 0A (the busiest shot); check on a phone. Saves byte-identical. Captures: `0A_underwater_kingdom.png`, `19_third_person_sinking.png`, `contact_sheet_player_model.png`.

**Verified, v0.8 (provided assets):** every shot re-framed and checked on a contact sheet (`Captures/IntroBlockout/contact_sheet_real_assets.png`) with the red tug, dinghy, islands and wave sea; the calm sea animates in play mode and the storm sea replaces it at 1:45; about 60 fps in the editor; saves byte-identical. Captures: `redboat_calm_sea.png`, `redboat_storm_deck.png`.

**Verified in play mode, v0.7:** gear top-right (mirrors the Review button); it opens the Settings modal over the cutscene; while open the Timeline and the line stay frozen (time scale 0, dialogue blocked) and audio isn't paused; closing resumes, and the held line then advances on tap. Saves byte-identical.

**Verified in play mode, v0.6:** narration look on Lola's lines (shadow band, white text, white ▼, HUD top-left); the shot holds at its end until the tap; an early tap jumps straight to the next shot (0B-1 → 0B-2); the normal dialogue box comes back for the captain's lines. Saves byte-identical.

**Verified in play mode, v0.5 (played `01_Cutscene` directly):** narration in the dialogue box as "Lola"; the Timeline waits at the end of a shot for an unread line and resumes on tap; Auto and Speed (2×) carry across lines and into shot 5; the review keeps every line from the prologue through shot 5; Pause freezes the cutscene (time and sound) and Play resumes; no Skip button; the final line, fade and Tutorial load, with time and audio restored. Save files were byte-identical before and after.

**Verified earlier (v0.4 blockout):** narration timing and fade-in; name hold, Confirm enabling, name filled into the dialogue; all 10 shot 5 lines cutting to the right camera and resuming at 1:25; storm shout captions; Skip → final fade → Tutorial loads. Save files were byte-identical before and after.

**Finish round 1 (2026-11-15): cameras, effects, light.** Built by the same builder (`IntroCutsceneBuilder.cs` + `IntroCutsceneBuilder.Effects.cs`) and verified on a contact sheet and in play:
- **Camera moves:** 0D → 1 is one unbroken move (`CutsceneKeyframes` curve mode: Catmull-Rom through the keys, eased only at the ends). It looks down at the silted reef, rises, waits about 1 m under the surface while the 0D line holds (36 s), and breaks through at about 36.45 s into the golden-hour wide behind the boat. The fog follows the camera's height (`CutsceneEnvironment`), and the decayed sky and the myth grade end at the break. Shot 2 is a ~15° orbit; shot 9's camera rolls ±5° (a `roll` on the keys); shot 12 dollies back from over Kian's shoulder to a two-shot (clear of the davit post); shot 14's camera hangs from the swinging dinghy.
- **Cross-dissolve 5 → 6A** (`IntroCutsceneDirector.Dissolve`): the camera's last frame of shot 5 (world only, no UI) is rendered to a texture and faded out over the cabin over 1.6 s, replacing the dip to black.
- **The boat rides the sea:** `WaveCachePlayer.TrySampleHeight` gives the wave height anywhere, and `BoatBob` sits the hull at the height under its bow, stern and sides and tilts with them (the sine bob eases back), so storm crests lift it instead of passing through. The dinghy (on a `Davit_Pivot`) and the cabin lantern (on a hook) swing (`PendulumSwing`), gently, then hard from 1:45.
- **Grades per act** (`CutsceneGrade`, profiles in `Settings/Cutscene/Grade_*.asset`): Myth (warm, desaturated, bloom, grain, vignette), Golden hour, Close-up focus (Bokeh DoF in shots 3–4), Night, Storm (cold, desaturated, hard contrast, grain), Underwater, and Fade-out (shot 19: colour drains, vignette closes, focus goes). Post-processing is on for the main camera.
- **Lightning and jolts** (`CutsceneLightning`): 16 strikes over 1:45–2:21 (a cold directional flash, the sky's exposure, a dim flash at the cabin portholes) and Cinemachine impulses on the strikes and on beats (8's alarm, 13's wave, 15's snap, 16's splash, 18's current); every shot camera has an impulse listener.
- **Effects** (particles, switched on by activation tracks): rain round the camera on deck (11–16), silt over the 0D reef, the wake and bow spray (acts 1–3), gulls (shots 1–2, `GullFlight`), the wave crashing over the deck (13), the rope's fibres (15), the body splash (16), bubbles from her and the dark current coiling round her (17–19). The storm sea uses a darker, greyer material (`M_WaterWave_Storm`).

**Finish round 2 (2026-11-16): sets, part 1.**
- **The cabin is the user's `cabin-2.blend`** (a hand-painted pirate captain's quarters: stern gallery windows over a raised desk, a mast, a piano, a globe, a bed, chests, a rug), exported by `~/Documents/assets/export_cabin2_unity.py` to `Models/Cutscene/Cabin/Cabin.fbx`. It was an open stage set, so the export adds a ceiling, the wall behind the bed and the doorway's end wall (in the room's own plank texture) and a hinged door. It is far bigger than the tug's deckhouse (about 6 × 9 m), so it is a film set's cheat (`IntroCutsceneBuilder.Sets.cs`): its doorway stands on the deckhouse door facing aft, it shows only during the cabin shots (88–118 s), the 69 tug pieces that would cut through it hide then (`CutsceneHide`), and its door shuts behind her in 6A and swings open in 10. Her walk, the bed poses and cameras 6A, 6B, 8, 9 and 10 are placed from points in the cabin's own space (`CabinPoint`). The lantern hangs from its ceiling; the window lightning flashes in its gallery. (The first `cabin.blend`, a white steel cabin, was replaced by the user mid-round.)
- **The distant island** is a new model in the look of the Quill "Booty Bay" reference (`~/Documents/assets/build_island_bootybay.py` → `Models/Cutscene/IslandBootyBay/Island_BootyBay.fbx`, 5k tris, flat colours): a broad faceted spire leaning right over a jungle collar, a pale beach with a foam line, palms, sea stacks, a hut and a beached boat. It replaces `Islands.fbx` on both sides of the 0A view (the right-hand one is 0B-2's island) and on the horizon in shots 1–5, each turned so its beach faces the camera.

**Round 3 plan (2026-11-16, user's call), in progress:**
- **The prologue (0A–0D) moves to the Realm of Maguayan**: new shots of the hub environment instead of the custom underwater-kingdom blockout.
- **The player shots use the user's `~/Documents/assets/cutscene.blend`**: the old vessel (a 15 m textured tug) and the three Booty Bay islands. It replaces the red tug (`RedBoat.fbx`). Already done in Blender:
  - the vessel's textures relinked to `~/Downloads/the-old-vessel/textures` (`relink_vessel_textures.py`; the 10 maps the download lacks are switched off by `unlink_missing_maps.py`);
  - the water made stylized: one flat 2 km sheet called `Sea` with the `Water_Stylized` toon material (`stylize_water.py`, `add_far_sea.py`, then rebuilt flat in the live file);
  - the ship levelled (it was tilted for the old realistic waves) and set at its red-underside waterline;
  - the user removed the sky sphere and the old wave plane, and moved the ship to about y −1030.
  - Waves come later, in Unity.
- **No separate lifeboat any more**: the vessel carries its own wooden boat on a davit (`Cube.483`, material "Wooden Boat"). It replaces the `Dinghy_LOD.fbx` dinghy and the placeholder davit post and arm. In the builder that covers:
  - `Dinghy_Hanging`, which swings on `Davit_Pivot`;
  - `Dinghy_Dropped`, which becomes a tipped copy of the vessel's boat;
  - the ropes;
  - shots 2 and 13–16, and camera 14, which rides the boat.
  - Export it as its own object, with its pivot at the davit's hook.
- **The cabin interior is not touched**: the user will change it again.
- **Done (2026-11-16): the vessel is in Unity** and replaces the red tug in every player shot.
  - Export: `~/Documents/assets/export_vessel_unity.py` writes `Models/Cutscene/Vessel/Vessel.fbx`, plus textures packed for URP Lit. The packed maps are BaseMap (opacity in alpha), MaskMap (metallic in R, smoothness in A), Normal, AO and Emission.
  - Materials: **Tools ▸ Lalim ▸ Cutscene ▸ Setup Vessel Materials** (`VesselMaterialSetup.cs`) builds 27 materials in `Materials/Cutscene/Vessel` and remaps the FBX onto them.
  - The deck is 0.63, the same as the old tug's, so the vessel goes in at its real size (15.4 m), bow toward +Z.
  - Restaged:
    - the bow scenes sit just aft of the windlass (z about 4.9), and the bow cameras are lowered to her eye line;
    - the captain walks up the port side deck;
    - the storm scenes are on the aft deck, forward of the aft mast;
    - she runs forward along the starboard side deck to the lifeboat;
    - the lifeboat is the ship's own wooden boat, swinging on its starboard davit (the model's `Lifeboat` child, pivot at the hook);
    - the rope snaps at the hook, and a tipped copy of the boat lies in the water beside the hull;
    - the fall and the underwater shots moved beside the hull under the davit;
    - the effects moved with them: wake, bow spray, deck wave, rope fibres and splash.
  - The cabin set's door now stands on the vessel's aft deckhouse door. It still hides most of the ship during 88–118 s, because the room is bigger than the deckhouse.
  - `CutsceneHide` now puts the hidden pieces back when the cabin set switches off at 118 s. Before this fix, the ship stayed hidden for all of act 3.
  - Contact sheets: `Captures/IntroBlockout/round3_vessel_sheet*.png`.
- **Done (2026-11-16): the cabin is inside the vessel, and the vessel is scaled 1.8×.**
  - The cabin is the vessel's own deckhouse room. `~/Documents/assets/furnish_vessel_cabin.py` furnishes it in cutscene.blend (collection `COL_Cabin_SetDressing`) with pieces from `~/Downloads/furniture_set.glb` and copies of the ship's props:
    - the bunk aft starboard, with a blanket and her backpack on the sea chest;
    - the captain's table forward port, with the radio, books and a cup under a wall shelf, plus a chair and a bench;
    - crates, a barrel and a bucket between the port doors;
    - a wardrobe and an open bookshelf.
  - The furniture textures live in `~/Documents/assets/textures/cabin_furniture`.
  - The export cuts out the port aft door as `Cabin_Door` (hinged; it shuts behind her in 6A and opens in 10).
  - The export also gives the room's walls, partitions and doors inward-facing copies. They faced outward, so Unity showed the sea through them.
  - The old cabin-2 set, its cheat and `CutsceneHide` are no longer used in the build. The `Models/Cutscene/Cabin` files are still in the project.
  - Scale:
    - the stand-ins are 1.7 m and the model was built small (doors 0.99 m, cabin 1.4 m high), so the vessel is placed at `BoatScale` 1.8;
    - that gives doors at 1.78 m, a 2.5 m cabin ceiling, a 2.3 m bunk, a 1.13 m deck and a 27.7 m ship;
    - every ship-relative position in the builder goes through `XZ()` (x and z scaled, height as given) or `S3()` (all scaled): DeckY, BowY, DavitHook, `Cabin()`, the cabin points, the effects, BoatBob's hull samples and the sea patches.
  - Shots reframed for the bigger ship: 3–4, 5 (two-shot and outro), 8, and 11 (now rides the boat, over her shoulder).
  - Contact sheets: `Captures/IntroBlockout/round3_cabin_sheet.png`, `round3_scaled_sheet*.png`.
- **Done (2026-11-16): the prologue (0A–0D) plays in the Realm of Maguayan** (`IntroCutsceneBuilder.Prologue.cs`).
  - At build time the builder copies the hub's environment from `Maguayan.unity`: the city model, the temple crystals and god rays, the Heart of the Sea on its pedestal, the seabed caustics and light shafts, and the marine life.
  - Gameplay is stripped from the copy: offerings, the portal, colliders and scripts other than the visual ones.
  - The city sits on the seabed behind the boat (origin `MaguayanOrigin` (0, -32, -150)), with its avenue pointing at the ship. The hub's own surface height (32 m) lands on the sea level.
  - Fogged backdrop walls hide the sky under the water.
  - It's switched on only from 0 to 38.5 s.
  - The old kingdom blockout, the fishermen set at x 2200 and the reef under the boat are gone.
  - Shots:
    - 0A: high over the avenue of trident statues to the domed temple;
    - 0B-1: low along the statues, merfolk and jellyfish;
    - 0B-2: tilts from the temple up toward the light;
    - 0C-1: the 0A view decaying (trash on, life off, murky fog);
    - 0C-2: up at the fishermen's bancas on the surface, their lines hanging into the city;
    - 0C-3: a net towed down the avenue;
    - 0D: from over the silted avenue end up through the surface to behind the boat, still one move into shot 1.
  - The underwater fog now uses Maguayan's blue for the whole prologue (`CutsceneEnvironment` fog ranges 0–40 and 141–163).
- **Done (2026-11-16): the prologue decays through the water, with close-ups on each line.**
  - No more falling trash.
  - Over 0C (17 to 29 s) the water steadily dirties:
    - the fog goes from Maguayan blue through a dull green to brown silt, and thickens (`CutsceneEnvironment`: linear decay, three-stop fog colour, 0D kept murky at density 0.032);
    - the light from above dims to 35% (`EditorSetupDecayLight`);
    - drifting sediment builds up round the camera: fine specks from 17 s (`FX_Murk_Light`), soft haze clumps from 23 s (`FX_Murk_Heavy`);
    - the life leaves bit by bit: fish at 20, wanderers at 22, merfolk at 24.5, light shafts at 26.
  - Close-ups:
    - 0A: the wide ends early; a close-up of the Heart of the Sea glowing among its crystals carries the first line;
    - 0B-1: a guardian's trident;
    - 0B-2: up into the temple's rose-window dome;
    - 0C-1: the Heart again, locked, its glow going out (`Heart_Glow` off at 19.6 s) as the water turns;
    - 0C-2: a baited hook sinking into the Realm under the bancas;
    - 0C-3: low on the avenue as a rope net scrapes over it.
  - Fixed a long-standing console error ("Particle Velocity curves must all be in the same mode") in the silt and wake effects.
  - Contact sheets: `round3_prologue_murk*.png`.
- **Round 5 (2026-11-17): birds, audio, lighter title.**
  - **Title card:** the LALIM title now uses the game's UI teal, a bit lighter than before: a gradient fill from #DBFCFF down to #78DEE8 at face alpha 0.86, an outline of #2B87A1, and a soft teal underlay. It is vertically centred on a gentle arch (`TextArc`, radius 2460) at font size 260, and grows from 0.7× to 1.1× over its 41–46 s card.
  - **Birds:** the gulls are the user's `bird.fbx` (`Models/Cutscene/Birds`), imported as Legacy with its one 0.65 s flap clip looping. Each of the five birds in the file is used separately, and `GullFlight` staggers their flap phase and speed.
    - `FX_Gulls`: 5 birds at 3.4× crossing shots 1–2 (36–88 s).
    - `FX_IslandBirds`: 14 birds at 32–44× circling the island peak at heights of 18–58 m (36–100 s). Seen from the deck, they read as a flock wheeling round the peak.
  - **Audio:** the cutscene was silent, because the music library keeps the previous scene's BGM and the main menu has none. The new `CutsceneAudio` component (built by `BuildAudio` in `IntroCutsceneBuilder.Effects.cs`) plays on the game's Music, Ambient and SFX channels, so the settings sliders apply:
    - Music cues, crossfaded through `MusicDirector`:
      - Fairy Water Cave (prologue)
      - the Bakunawa lullaby from 17 s
      - MUS_Intro on the surface break
      - silence in the cabin
      - the Caluya, then Padre Burgos chase-tension loops for the storm
      - the lullaby again underwater
    - Ambient beds, looping and faded:
      - AMB_Water and a low rumble in the prologue
      - calm surf and wind on deck
      - muffled surf and rain in the cabin
      - rough surf, storm wind and rain in the storm
      - heartbeat
      - underwater water and rumble
    - One-shots:
      - net, rope drags and bubbles
      - the surface splash
      - the ActTitle sting under the title
      - door bangs
      - splashes and the rope snap
      - the Bakunawa growl
      - thunder after each lightning strike, nearer as the storm builds
    - **Real recordings (same day, user approved the download):** the storm, sea, wind, thunder, splash, door, rope and hull-creak sounds are now CC0 recordings from OpenGameArt. They're in `Audio/Cutscene/Source`, with sources listed in `Audio/Cutscene/CREDITS.md`.
      - `CutsceneAudioBaker` (Tools ▸ Lalim ▸ Cutscene ▸ Bake Cutscene Audio) builds the `AMB_Cutscene_*` loops: calm and rough surf assembled from single recorded waves, plus rain and wind cut into seamless loops at an even loudness. It also cuts `SFX_Cutscene_ThunderRoll`. The beds are imported as streaming Vorbis, to keep phone memory down.
      - In the cabin, the surf and rain are low-passed, so they sound heard through the walls (the new `lowPass` field on a bed). Hull creaks play in the cabin and in the storm.
      - Thunder: far strikes are a low roll; near strikes crack, then roll.
      - One-shots each get their own voice (10 voices), so pitches don't interfere.
      - Only the low pressure rumble (prologue and the drowning) is still synthesized.
      - Verified with a 4× sweep from 36 to 146 s: every bed and hit sounds at its time.
  - Captures: `round9_shot1.png`, `round9_title.png`, `round9_shot2.png`, `round9_island2.png`, `round9_audio.txt`.

- **Round 4 (2026-11-17): the user's 18 play-through notes.**
  - Done:
    - **Prologue look:** it starts as Maguayan looks in the game.
      - The hub's own sun with caustics, its water surface from below, its fog (0.052, 0.704, 1.0) and flat ambient are used.
      - Grades `Maguayan` and `MaguayanUnderwater` use the hub's own volume profiles; the Myth grade is gone.
      - The murk comes only from 17 s ("the ancient pacts of gratitude frayed"): fog to brown silt, the hub's sun dimming, grade `Murk`, sediment particles.
    - **0C-2:** the user's `~/Documents/fishermen.blend` (`export_fishermen_unity.py` → `Models/Cutscene/Fishermen/Fishermen.fbx`), three bancas on the surface; a line with sinker, hook and bait sinks from the middle one's rod.
    - **0C-3:** the project's `square-net.fbx`, towed by its corners, with the new `Lalim/Net Drag` shader and `NetDrag.cs`. The belly trails and billows from the net's own motion; fogged, rope-coloured, no cloth simulation.
    - **0D:** two cameras joined inside the silt (`CM_00D_Silt`, then `CM_00D_Rise` under the ship, holding on the hull from 12 m before the surface break). The Realm moved back to z -185.
    - **Title card:** the main menu's own LALIM letters (copied from `02_MainMenu` at build time) over a soft deep-blue glow, up in the sky.
    - **Name modal:** no overlay, the modal on the right, a new camera `CM_04_NameHold` with her on the left third.
    - **Dialogue framing:** Cinemachine's screen y runs downward, so the earlier offsets pushed faces down. Faces now sit in the upper part (screenY -0.19), over the box and its name tag. The 81 s shot is from behind them toward the bow.
    - **Shot 8:** follows her head.
    - **Cabin door:** swings into the cabin, where the cameras see it; in shot 10 she wrenches it open and it bounces.
    - **Collisions:** while stand-ins are placed, the vessel wears temporary mesh colliders and every upright deck position is pushed out of overlaps (`ClearOfBoat`). The rail position moved 0.4 m off the bollard.
    - **Main menu:** its sun now carries `SeabedCaustics` (the tutorial's and Maguayan's component).
  - Waiting on the user:
    - **Animations (notes 12, 14, 18, sliding):** the stand-ins still float or swim. `~/Documents/assets/mixamo/Player_Mixamo_Upload.fbx` is a T-posed, mesh-only copy of the player for Mixamo's auto-rigger (`export_player_for_mixamo.py`). Clips per the Mixamo download list below, saved to `~/Downloads/mixamo/`.
    - **Audio:** the project has no storm, thunder or tension music. CC0 candidates were found on OpenGameArt (a tense naval loop, "frenzied swimming", "battle at sea" SFX, "100 cc0 sfx 2"); downloading needs the user's go-ahead.

- **Done (2026-11-16): the dialogue framing.**
  - Dialogue cameras follow the people in the exchange through a Cinemachine target group on head anchors (`HeadAnchor`, 1.45 m). A rotation composer and group framing keep faces high in the frame, clear of the dialogue box.
  - The shot 5 conversation is restaged: the captain and the player stand side by side at the bow and turn to each other (yaw ±70) as he starts speaking.
    - 65 s: over her shoulder onto his face.
    - 73 s: over his shoulder onto hers. Both cameras sit off the line between them, so the listener's head stays at the frame edge.
    - 81 s: a two-shot of both faces from the bow (it was an island wide with them cut off at the edge).
  - Shots 12 (Kian) and 14 (Jazon) frame both people.
  - Shot 11 follows her at the rail.
  - Tracked shots frame head and shoulders (offset 1.3 m) a little high.
  - Contact sheets: `round3_prologue_sheet.png`, `round3_dialogue_sheet*.png`, `round3_dialogue_ots.png`.
  - Not done yet:
    - the Unity sea is still the old animated WaterWave sea (no stylized look; waves come later);
    - the Maguayan prologue;
    - the vessel is about 580k triangles with 2K textures, heavy for phones, so a decimation pass may be needed.

**Next rounds:** the rest of the sets (the stern davit, bancas, fishermen and nets for 0C, a real 0D reef), then characters and animations (see Mixamo download list), then audio.

**Arrived (2026-11-17):** the user re-rigged the player on Mixamo (`Models/MC/PlayerRigged/Player_rigged.fbx`, now the gameplay player prefab's body, with Float/Swim retargeted) and downloaded five clips on it: `P_StandingIdle`, `P_Walk`, `P_Run`, `P_LayingSleeping`, `P_OpenDoorOutwards` (in `PlayerRigged/Animations`, Humanoid). In the cutscene (same day) every player stand-in is this model, played through `AC_PlayerCutscene`, which holds those five clips plus Float/Swim retargeted onto her. The builder's `IntroCutsceneBuilder.Rigged.cs` sets this up. The crew still use the old player model, tinted.
  - Bow (1–5) and rail (11–12): Standing Idle.
  - Cabin (6A, 10): `CutsceneAnimCues` switches clips on the director's clock.
    - Walk in, at the keyframes' pace (0.55–0.9×).
    - Open Door Outwards as she reaches the door (113.5 s, 1.5×).
    - Walk out.
    - While the Timeline waits on a line, a walk eases to Standing Idle.
  - Asleep (6B–8): Laying Sleeping, fitted onto the mattress by her torso (a hand hangs down past her body), with her HeadAnchor on her real head for the face shots.
  - Run (13): Running, paced to 0.55× (the keyframes move her about 1.1 m/s). Running and Open Door play in place, since the keyframes move her.
  - Propped up (9), climbing (14–15), falling (16) and underwater (17–20): still Float/Swim with whole-body tilts, until clips exist for those.
  - Seen in play: `round10_*.png`.
  - Shot 13 is now `CM_13_RunCloseUp`: a 50mm close-up (27° vertical) from in front of her, ahead of her path, keyframed to travel backward with her as she runs.
- **Round 6 (2026-11-17, user's notes; built, not play-tested at the user's request):**
  - **Kian** (the user's character1) has his own Mixamo-rigged model at `Models/Cutscene/Crew/Jun`. His texture is the "stylized character 3d model" base colour, on material `M_Jun`. He has Standing Idle, Walking and Running, imported by `CrewRiggedSetup` (Tools ▸ Lalim ▸ Cutscene ▸ Setup Rigged Crew).
    - He stands idle while stowing gear (1–5), and in shot 12 runs in, then stands.
    - The run-in covers only about 1.1 m in 2 s, so his run plays slowed down.
  - **Cabin door:** its window (frame and glass) and knob were baked into the vessel's merged meshes (`Cylinder.668`, `Cylinder.007`), so they stayed behind when the leaf swung. The builder now moves those triangles to `Door_Fittings_*` meshes on the hinge and keeps the rest in `Models/Cutscene/Vessel/Generated`.
  - **Bunk:** she sinks 5 cm into the mattress after the torso fit, so she lies flat in it.
  - **0C-3:** the net is dragged over the roofs of the west village, about 2 m above House_07 and House_24, outside the arches, the bridges and the temple. A new camera is in the lane east of it.
  - **Jazon** (the user's character2) has his own rigged model at `Models/Cutscene/Crew/Tonyo`, with Standing Idle, Walking and Fast Run (`T_Run`). He stands idle coiling rope (1–5) and at the davit (13–15). Walk and run aren't used by his current shots.
  - **Textures:** each is the one generated with that mesh. Jazon is the "stylized character" model, so he gets the stylized base colour. Kian is the `8bbabf0d…` model, so he gets that model's base colour; it was the stylized one by mistake before. Checked by exact vertex and triangle counts against the source models in Downloads.
  - **The user's player clips (2026-11-17), wired and play-checked:**
    - Waking (9): she sits up in the bunk, fitted so her head clears the upper bunk.
    - Sit To Stand (10): she gets up off the bunk's edge, walks to the door and opens it. The door moment and its sounds moved +1.2 s to make room.
    - Standing Up (14): onto the boat's edge.
    - Falling Into Pool (16): the clip does the topple; the root carries her out and down.
    - Treading Water (17–18): she struggles upright while being dragged down, then goes limp (Float at half speed).
  - **Shot 9** is now `CM_09_FaceECU`: an extreme close-up of her face from the front, placed from her head in the Waking pose. Then shot 10 opens beside the bunk on her sitting up and standing.
  - **Shot 17:** the vessel export's `M_Vessel_Effect` sheets (Plane.079–081) read as pale slabs on the hull's edges from underwater. The builder now removes them.
  - **Kapitan Ariston:** Mixamo's auto-rigger fails on him, so `~/Documents/assets/rig_captain.py` rigs `captain.blend` itself.
    - Mixamo-named humanoid bones, bone-heat weights, the cape on the spine only, a T-pose rest pose.
    - `anim_captain.py` adds Captain_Idle (120 f), Captain_Walk (32 f) and Captain_Run (20 f), all in place at 30 fps.
    - Output: `captain_rigged.blend`, with a preview in `captain_anim_sheet.png`.
    - **v2 (user's notes):**
      - Joints follow the user's Mixamo marker placement: chin 0.758, elbows (±0.189, 0.582), wrists (±0.246, 0.488), knees (±0.081, 0.240), groin 0.417 m.
      - Mixamo's Standard Skeleton (65 bones, fingers and toe ends) plus 9 cape bones in three chains. The cape is picked out by its navy colour and weighted by hand to its chains.
      - Idle, Walk and Run plant the feet: two-bone IK onto ground paths, with heel-toe roll. Measured sole contact is within 3 mm in idle and walk; the run has normal airborne frames. The cape billows and sways in the wind in all three.
      - v1 is in `assets/backup/`.
      - **The run, reworked (user's note):** proper running mechanics. The foot lands under the hips, rolls back, and pushes off heel-high with the toes planted. It then kicks up behind (heel toward his seat, toes down) and the knee drives forward to land again. All three actions now repeat in Blender past their last frame. Preview: `assets/captain_run_sheet.png`.
    - **In Unity (2026-11-18):**
      - `export_captain_unity.py` writes `Models/Cutscene/Crew/Ramon/Captain_rigged.fbx` with his texture. His actions are takes in the FBX.
      - `CrewRiggedSetup` imports him as **Generic**, not Humanoid: Unity's Humanoid clips dropped the cape bones' curves (the clip mask wouldn't apply through the importer). Generic keeps all 750 curves, including the cape's. He only plays his own clips, so he doesn't need retargeting.
      - Clips C_Idle, C_Walk and C_Run, on `AC_RamonCutscene`. Material `M_Ramon`.
      - Both captain stand-ins use him: idle by the wheelhouse (1–4); in shot 5 he walks in, then idles beside her. Shot 5 opens on a cut, so his walk-in starts a few steps off (~1.6 m in 3 s at 1.3× his walk) instead of crossing 5 m with sliding feet.
      - Play-checked: `round13_capt_*.png`.
  - **Round 8 (2026-11-18, user's notes):**
    - **0C (prologue):** the Heart of the Sea dims slowly over 17.3–20.8 s (`CutsceneDimmer`: light, halo `_Intensity`, gem emission), and the water murks gradually (smoothstepped decay, no day/night pulse, Murk grade 18–36.6 s).
    - **Dialogue:** narration lines (e.g. "Kapitan Ariston taps the rail twice and murmurs to the sea.") are Narrator lines, not bracketed stage directions. "Hold onto the rope!" is now "Hold on!" (135.8 s). "???" is now **Unknown**, in the cutscene (`INTRO_19_01`) and the tutorial's waking voice.
    - **Portraits:** `PF_DialogueSystem` has busts for Unknown (`Sprites/Characters/unknown.png`), Kian (`jun.png`), Jazon (`tonyo.png`) and Kapitan Ariston (`kapitan-ramon.png`), matched by speaker name.
    - **6A / 6A2:** she opens the door (Opening Door Inwards), walks through, shuts it (close sound at 91.8 s) and walks to the bunk. She turns and sits on its edge (Stand To Sit; root lifts 0.21 m onto the mattress). New shot `CM_06A2_SitDown` (94.5–97.5 s) is a 50mm front view of her sitting. 6B now runs 97.5–105.
    - **Bunk:** the upper bunk is raised 0.25 m (`RaiseUpperBunk`, its deck now at 2.88 m boat-local). Her head clears it waking (top 2.57 m) and in Sit To Stand (2.62 m seated).
    - **10–12:** out of the door she starts Nervously Look Around, which carries on through 11. In 12, as Kian runs in, she plays Looking Around once (0.8×) and holds its last frame.
    - **11B / 11C (cutaways inside 11):** `CM_11B_Wheel` (119.6–121.0 s): Kapitan Ariston fights the wheel (`C_Steer`, a new 2.4 s Captain_Steer clip). The real wheel (`Cylinder.718`, on `Wheel_Pivot`) is turned by `CutsceneSpin` on the same curve, so his hands stay on it. `CM_11C_CrewRun` (121.0–122.4 s): Kian and Jazon run aft down the port deck. `BuildTimeline` now splits any shot that wholly contains another around it.
    - **13–14:** she climbs onto the edge just forward of the davit's wooden post (boat-local 3.21, -1.70), facing outboard. On "Hold on!" she goes into Box Idle with her right hand on the post (the post on the left of 14's frame).
    - **15:** no stand-in rope: the dinghy's own rope (`Rope_Intact`) is split under the davit hook (`SplitAtHeight`). The top end stays swinging on the davit; the bottom end goes with the dinghy, which drops 3.4 m and tips over 139.5–141.
    - **16:** she falls from where she stood on the edge, outboard into the sea (splash at boat-local ≈ (5.6, 0, -1.66)). The dropped dinghy is moved well aft (`XZ(4.4, 0.05, -3.4)`), so they never meet.
  - **Round 9 (2026-11-18, user's notes):**
    - **0D → 1:** the camera no longer crosses the surface (its underside read badly). 0D's rise ends on the hull from below at 36.45 s. A slow cross-dissolve (1.6 s, the same one used at 88 s; `IntroCutsceneDirector._dissolveTimes = {36.45, 88}`) turns the myth into the present on shot 1, which now starts at 36.45 s. The surface splash sound is gone.
    - **Cabin door:** the leaf only had outward faces, so from inside it vanished and left its window and knob floating. `AddInsideFaces` gives it an inward copy (`Generated/Cabin_Door_Inside.asset`).
    - **16–18:** no round bubbles. `FX_Churn` is a burst of ragged foam (`T_FX_Foam`, drag-stopped, drifting up) as she plunges in, thinning as she struggles. `FX_ChurnJets` adds thin white streaks of driven water.
    - **Idle:** she already loops Standing Idle (8.6 s) whenever she stands at the bow. The clip is very subtle.
    - **Shot 4 (name prompt, `CM_04_NameHold` 56.9–58 s):** she plays Looking Around (0.8×) as the shot opens and holds its last pose, looking off, while the prompt waits at 57.5 s. From 58 s she eases back to Standing Idle.
    - **Shot 4, revised:** she now keeps looking around for as long as the prompt is up. `P_LookingAroundLoop` is a looping copy of the clip (`Animations/Generated/P_LookingAroundLoop.anim`, with loop pose), played at 0.55×. Shot 12 still plays the one-shot version and holds it.
  - **Round 10 (2026-11-18): the sea.** It is now a stylized water shader, `Assets/Lalim/Shaders/StylizedWater.shader` ("Lalim/Stylized Water"), in the look of the "Easy Water" reference:
    - colour: turquoise shallows against the hull going to deep teal-blue (from the camera depth texture; the cutscene camera now requests it);
    - surface: two rotated scrolling ripple layers (Davis3D `T_Water_N`) plus a broad swell, so no visible tiling;
    - caustics: thin bright wavy lines that fade with distance into their own average brightness, so there is no band;
    - foam: against the hull and on the wave crests;
    - light: sun glints, and the sky reflected at grazing angles.
    The materials live in `Materials/Cutscene/Water`, and `IntroCutsceneBuilder.WaterMaterial` sets their values:
    - `M_StylizedWater_Calm` (the wave patch)
    - `M_StylizedWater_Far` (the horizon plane, queue 2990, drawn first)
    - `M_StylizedWater_Storm` (dark, rough, foamy, faint caustics)
  - **Round 11 (2026-11-18):**
    - **Morning water:** richer blue-teal, subtler caustics (0.4), smaller ripples, and a sun sheen along the sun's path when the sun is low.
    - **Shot 16:** the haze and white on her came from the water, not fog. "Falling Into Pool" drops her ~1.4 m itself and hits the water 1.5 s in (142.5 s), but the splash was at 143.85 s, so she spent over a second under the storm waves, tinted, with contact foam on her.
      - Her root now reaches the surface at 142.5 s.
      - The splash, its sound and the camera jolt moved there too.
      - The splash is ragged foam spray.
      - Contact foam is a thin line (0.3 m calm, 0.4 m storm, falling off fast) instead of a metre-deep band.
    - **Shader Graph nodes:** the water maths lives in `Assets/Lalim/Shaders/StylizedWaterNodes.hlsl`, as reflected nodes under "Lalim/Water" (Depth Color, Caustic Lines, Contact Foam, Sun Glitter). `StylizedWater.shader` includes the same file.
    - **Depth-fog pass:** the `UnderwaterDepthFog` Full Screen Pass (on `Lalim_URP_Renderer` and `Default_Forward_Renderer`) is now saved switched off. `UnderwaterDepthFog.cs` turns it on while any instance is enabled and off when the last one goes. Before, it copied the screen and drew a full-screen pass every frame in every scene, the cutscene and menus included. `EnvironmentPrefabsBuilder` adds it switched off.
  - **Title card (2026-11-18):** the LALIM logo image (water-drop letters, `Sprites/Logos/T_LalimLogo_Water.png`, from the user's `Group 1-3.png` at 2048 px) replaces the font lettering. It is centred, 1500 units wide, and faded and grown in by the director over 41–46 s as before.
  - **Cutscene → tutorial, and the tutorial's talk shots (2026-11-19):**
    - The tutorial resumed at Surge because the save slot still had a tutorial checkpoint (`cp_tut_2`) from testing. `IntroCutsceneDirector.Finish` now clears `lastCheckpointId` (and sets `lastSceneName`), so the tutorial starts at its opening.
    - Talks are staged and filmed the way Maguayan does it (`MaguayanArrival`), cut per line by a `LineDirector` (`TutorialBeat.TalkRoutine`):
      - **With the Sirena:** she is set beside the player behind the first cut (`TutorialSirena.StageBeside`), 1.7 m off, with her eyes level with the player's. They face each other, cheated toward a camera that looks past them at the cave.
      - **Eye heights:** her eyes are 1.86 m above her pivot, the player's average is 0.91 m; both were measured on a two-shot.
      - **Shots:** the talk is a 40mm two-shot of their heads and shoulders, the narration a 24mm wide. The camera sits at their eye height, looking slightly down so faces sit above the dialogue box, with a soft fill light.
      - **Waking (no Sirena yet):** narration is a high shot down on her; the Unknown voice is a low shot looking up past her to the light; her lines are an eye-level medium shot. The Sirena stays behind the camera.
    - **Main menu, too (2026-11-19):**
      - `02_MainMenu`'s `LalimTitle` shows the same logo. A logo Image replaces the five TMP letters, which are now inactive.
      - `LalimTitleAnimator` has an optional `_logo` field: the logo rises, fades in and floats on the menu director's timing. The splash screen still uses the letters.
      - `MenuCanvas` is now Screen Space Overlay (order 0) rather than Screen Space Camera. The depth of field from the global Settings Volume was blurring UI drawn over the far background, the logo included. The settings and save-slot dialog canvases (190/200) still draw above it.
    - **Revised:**
      - Smaller (1150 units wide, about 54% of a phone's width) and sharper: imported at 4096 px, with high-quality compression and Kaiser mipmaps.
      - It fades into view over 1.5 s (eased) and swells only slightly (0.95 → 1.02); it fades out over 0.6 s.
      - Water on it (`TitleSplashes`, on the director's clock): ~0.2–0.6 s into the fade a splash of 26 glassy drops (`T_TitleDrop.png`) is thrown up from the letters' bases and falls back. Then about every 0.4 s a drop swells under a letter and drips off.
    - **Tutorial talks:** the Sirena stops with her eyes level with the player's (`TutorialSirena.EyeLevelY`; her head bone is "Head"). Before a talk she comes face to face (1.9–2.8 m apart, the player turned to her), then the side two-shot. With the Sirena far away, the talk is a solo eye-level medium shot of the player (50mm, 30° off her front) from the Sirena's side.

### Mixamo download list (for the characters round)

Download from mixamo.com (free, needs an Adobe login), **FBX for Unity, 30 fps**. Put everything in `~/Downloads/mixamo/` with these file names. The player model's skeleton has the standard humanoid bones, so the clips drive a cutscene-only Humanoid copy of `Player_final_final.fbx` (the gameplay model and its Float/Swim stay untouched).

**Characters** (download *With Skin*, T-pose; pick ones whose shape suits the game's chunky stylized look):
- `Crew_Ramon.fbx`: Kapitan Ariston, an older man (a stockier build reads well)
- `Crew_Jun.fbx`: Kian, a young deckhand
- `Crew_Tonyo.fbx`: Jazon, an older deckhand
- `Fisher.fbx`: one fisherman for 0C (used two or three times, as silhouettes)

**Clips** (download *Without Skin*; tick *In Place* for walks and runs). The name is the file name to save as; search Mixamo for the words in brackets.
- Player: `P_IdleRail` (breathing idle), `P_LookOut` (looking around / looking far), `P_Walk` (walking), `P_Yawn` (yawn / stretch), `P_SitDown` (sitting down), `P_LieDown` (sit to lay / lying down), `P_Sleep` (sleeping idle / laying idle), `P_WakeStartle` (waking up / startled), `P_SitLookAround` (sitting looking around / terrified), `P_Stagger` (injured walk / stagger), `P_Run` (running), `P_GripRail` (holding on / braced idle), `P_ClimbOver` (climbing over / jump over), `P_Slip` (stumble / slip), `P_FallBack` (falling back / falling backward), `P_SwimUp` (swimming / treading water), `P_Struggle` (struggling / drowning), `P_Drift` (floating / unconscious)
- Kapitan Ariston: `R_Idle` (idle), `R_WalkIn` (walking), `R_Lean` (leaning on rail / leaning idle), `R_Talk` (talking), `R_Tap` (knocking / tapping), `R_Nod` (head nod yes), `R_Wheel` (steering / driving)
- Kian: `J_Work` (picking up / box lifting), `J_RunIn` (running), `J_Grab` (grab / pull), `J_Point` (pointing), `J_Shout` (yelling / shouting)
- Jazon: `T_CoilRope` (pulling rope / rope work), `T_HoldRope` (pulling / tug of war), `T_Shout` (yelling)
- Fisherman: `F_Haul` (pulling / hauling net), `F_Cast` (throwing / casting)

**Not built or verified yet:**
- Shot 22 (the wake-up Timeline in `01_Tutorial`).
- The full Main Menu → New Game path with a real save. It writes the name into the new game's save, which the direct play-test above didn't exercise.
- Audio; sets and props; characters and their animations (stand-ins still: the player model, tinted, posed by rotation); the 0D silt and the dark current are simple particles (no VFX Graph yet); no foam on the storm sea yet.

## Open Questions

None right now.
