# Lalim Level 3: Mindanao Zones, Spirits and Minigames

Oct 28, 2026 · @Hana · **revised 2026-11-21** (Tambanokano moved to Zone 2 and roams it; Yúmud moved to Zone 3 and transforms at the end of the act; Zone 1 has two new games) · **revised 2026-11-27** (Zone 2's games are now Sunken Gongs and The Eclipse)

## Overview

Level 3 turns on one idea: Tambanokano's tides have stopped, so the Mindanao sea cannot flush its poison. Each zone mends one part of the water's breath, and each is guarded by one Mindanao water spirit.

- **Zone 1, Laguindingan:** the river from its source to its mouth. The Tubod, the spring where the river is born, has gone dark, and junk dams choke the mouth.
- **Zone 2, Hinatuan:** the Enchanted River's caves. Tambanokano has left his tide-hole chasing the Moon and walks the basin round and round, lost and restless. The gongs that once called him home are lost.
- **Zone 3, City of Mati:** the trench under Pujada Bay. With no tide, it has become a still, silted deep, and Yúmud waits in it.

The act's arc follows the water: the river wakes (Zone 1), the tide breathes again (Zone 2), the last still deep is flushed and its guardian wakes (Zone 3), right before Branch 3's dawn at Dahican.

Every minigame is a skill or action challenge, not a quiz. Each builds on mechanics already in the game and never harms a marine animal, spirit or deity.

## Water spirits per zone

| Zone | Spirit | Group | Why it fits |
| --- | --- | --- | --- |
| 1. Laguindingan | Bulalakaw (with the Talawahig, "dwellers in the water") | Bukidnon | Its home is the centre of the sea, and it also frequents springs, streams and rivers: the Tubod and the river mouth. |
| 2. Hinatuan | Tambanokano | Mandaya | The giant crab whose movements make the tides. His tide-hole is under the Oracle, at the bottom of the bowl in the middle of the Hinatuan basin; he has left it chasing the Moon's reflection, which is why he roams and why the tides have stopped. |
| 3. City of Mati | Yúmud | Manobo | A spirit of deep, still water. With the tides stopped, the trench under Pujada Bay is the deepest still pool in the Mindanao sea. |

**The swap moves each spirit away from its own people's land.** Tambanokano is a Mandaya spirit, and the Mandaya live around Mati; Yúmud is Manobo, and Hinatuan is Manobo country. Since 2026-11-27 his tide-hole is in Hinatuan (under the Oracle), so the story no longer explains the move by his being lost far from home; what supports it is that the Manobo also tell of a moon-eater of their own (a scorpion- or tarantula-shaped one), and that his tide reaches Mati ("My tide runs south now, all the way to the trench off Mati"). It goes on the cultural-review list.

Dropped as not being water or sea spirits: Magbabaya Tiponan, the engkantos of Hinatuan and Manduyápit. Zone 1 is in Misamis Oriental, which borders Bukidnon, so the Bukidnon spirit stands in for it; Higaonon-specific names could not be verified. The Aswang Project source spells the name Bulalakau.

## Level 2 relics carried into Level 3

| Level 2 relic | Used in | Role |
| --- | --- | --- |
| Moontide (Manunubo) | Zones 1 and 3 | See and ride the currents (`TideCurrent`): the river in River Mouth Run, the tide streams in Tidegate Steering |
| Kataw gift (Tatay Jose) | Zones 1 and 3 | See toxic edges, weak points and fragile floor |
| Pearl of Luminescence (Bakunawa) | Both mazes | Lights the two mazes (hiding only works with it out) |

The Kataw gift is still a placeholder in the code: a necklace of coral, shell and sea glass that the elder says was "made by many hands". The recommendation is to make it the **Kataw Tangkal** (amulet) with a passive "Sea-Glass Sight": within about 25 m, toxic edges, seeps and safe water glow green or red. It is free and always on, a weak version of Spirit Sense, which costs an orb and has a 40-second cooldown. It fits what the Kataw taught: look before you take.

## Zone 1: Laguindingan, Bulalakaw

Bulalakaw keeps the river from the Tubod, where it is born, to the mouth, where it meets Macajalar Bay. Floods of mud from forests that are gone tore the Tubod's stones away and buried them, and the spring went dark; downstream, junk dams choke the mouth. It starts wary and hostile ("surface-child"), and becomes the player's guide once she has mended its spring.

| Order | Minigame | Mechanics | What you do |
| --- | --- | --- | --- |
| 1 | Light the Tubod | Spirit Sense, Tidebond tow, Kataw Tangkal, Bubble Barrier, Surge | Find the Tubod's six glyph stones, set each at its matching standing stone, then bend the sunlight from the ceiling holes around the circle into the crystal. |
| 2 | River Mouth Run | Moontide, Surge, Riptide, Bubble Barrier | The spring wakes too fast: the ground shakes and the riverbed erupts. Ride the Moontide current with Bulalakaw through the geyser field, and break the three junk dams at the mouth. |

**Reward, Bulalakaw's Pull (no relic):** lighting the Tubod earns Bulalakaw's help in River Mouth Run: it leads her down the river and, when she falls behind (18 m) and it is on screen, it offers a Pull: a button on its body (the interact icon, no number) for 3 seconds, its ring draining counter-clockwise. Tap in time and it draws her to 1.5 m behind its tail (the dash stops there; no overshoot); miss it and the offer is gone, no pull, until the next one 6 s later if she is still behind. Zone 1 gives no relic; the Talawahig Stone was removed (2026-11-25).

**The Tubod's model** is `cornucopia.blend` (the fountain, its crystal and gold ring, six standing crystals and the glyph tiles). It is not called a cornucopia in the game. *Tubod* is the Cebuano word for a spring, and Cebuano is spoken in Misamis Oriental.

**The glyphs (cultural review):** the tiles in the model carry Norse runes (ᚱ, ᚠ, ᛞ). For Mindanao, retexture them with **Bukidnon textile motifs**, or with **Baybayin** as a fallback. Baybayin comes from the Tagalog and Visayan regions, so in Mindanao it would read as the pact's shared script across the islands; with Baybayin, the six stones spell *Kasumpâ akó* (KA · SU · M · PA · A · KO), the pact itself. With textile motifs the circle still holds the pact, as Lola tells it, without spelling it. Either way, list it for the cultural review alongside the spirits.

## Zone 2: Hinatuan, Tambanokano

His tide-hole is the bowl in the middle of the Hinatuan basin: the floor drops about 20 m into a hollow some 250 to 300 m across, with the Oracle at the bottom, over the hole itself (settled 2026-11-27). Tambanokano left it chasing the Moon's reflection, and he cannot stop: every bright thing on the water looks like her. Long ago the people hung six gongs around his hole, one on each side of the Oracle's ring of columns; when he reached for his mother the Moon, they rang them, and he let go and went home. Floods and the towns' waste carried the gongs off into the caves, so nothing calls him down any more. He walks the Hinatuan basin round and round, half asleep, and with him out of his hole the tide has stopped. Every footfall shakes the floor. He is not hostile: huge, drowsy, gently funny, and lost ("little crab"). He stops to rest at the mouth of the pool on each round, and that is where you talk to him.

| Order | Minigame | Mechanics | What you do |
| --- | --- | --- | --- |
| 1 | Sunken Gongs | Spirit Sense, Compass, Surge, Bubble Barrier | Find the six lost gongs (in the whale skeletons, inside giant clams, in the side caves) and hang them back on the Oracle's chains while Tambanokano walks his round. A gong sings when it is knocked, and he turns toward the sound, so carry it gently. |
| 2 | The Eclipse | Surge, Spirit Sense, the six gongs | As the last gong is hung, the full Moon fills the skylight over the Oracle and he climbs toward her: the old eclipse. Ring the gong he is facing, the way the people once did, until he sinks back into his hole. |

**From game 1 to game 2 (Path B, chosen 2026-11-27):** first the gongs come back, then they are used. As the sixth gong settles on its chain, night falls up above and the full Moon fills the skylight over the Oracle (`TambanokanoEclipse`). His eye opens wide, lightning runs through it, and he climbs toward her, the tide surging with each step: the eclipse of his legend, happening again. The bridge ends on Branch 2's call-back: Lola remembers the last moon-eater she met, and what she did there (`EclipseCallback`): she sang it free ("In Padre Burgos she had sung a moon free. This time she had six old gongs, and her two hands."), she woke the town ("She had heard this once before, off a pier in Padre Burgos: a whole town banging pots and an old gong at the sky. Now the noise was hers to make."), or she let it take its bite ("…She thought of that thin moon now, and swam for the first gong."). She rings the gongs the way the people once did. He sinks and lowers himself into his hole "like an old man into a bath", the tide runs again, and Lola says the sea breathed in. His report: "You rang them the way they used to. Mmm. I had forgotten they were calling me home."

**Reward, Agung of the Eclipse:** a gong whose pulse scares hostile creatures within about 15 m for 5 seconds. Long ago the people beat gongs when he reached for his mother the Moon, and the noise drove him back. He gives you the one he carried off the night he first ran from them: the thing that once scared him, from someone who has just learned what gongs are for. You need it in Maze B, the syokoy maze between Zones 2 and 3.

## Zone 3: City of Mati, Yúmud

With no tide, the trench under Pujada Bay has gone still, and a thousand years of silt lies over its floor under a cracked crust. Yúmud waits in the deep: dark, almost black, wingless, with two pale eyes. She trusts nothing from outside and tests you before she opens up. **At the cleanse she turns white and grows her wings: the last guardian waking, and the act's closing image.** In Unity this is `YumudTransformation` (the dark-to-white `_Transform` blend and the `Wings_Folded` blend shape).

| Order | Minigame | Mechanics | What you do |
| --- | --- | --- | --- |
| 1 | Quiet Dive | Stamina, Kataw Tangkal, Spirit Sense | Plant 5 survey stakes across the fragile trench floor while a silt meter punishes fast swimming. Proves you can enter without disturbing her deep. |
| 2 | Tidegate Steering | Moontide, Tidebond, Surge | Now that Tambanokano's tide runs again, turn 3 old stone gates to let it into the still deep and flush it. |

**Reward, Yúmud's Stillness:** tap to become a hiding spot for about 6 seconds, so predators lose you. You need it in the exit tunnel (`07_Tunnel` to `08_Exit`), where predators guard the way out.

**Secret ending:** the Sirena came to Yúmud's deep once, long ago, still human enough to say her name. Yúmud gives it back: Lucresia (the Mindanao keepsake; see `Story/plot-outline.md`).

## Minigame details

Every minigame follows the pattern the existing ones use: tasks and errors reported to the challenge system, a hint, and difficulty knobs. None of them harms a marine animal, spirit or deity; failing always costs time, progress or a retry, except River Mouth Run's geysers and the bad water in Light the Tubod, which cost HP (as toxic water does elsewhere). Each zone has two games in story order, then the report, relic gift, closing, cleanse and the gate. A dark maze sits between each pair of zones, guarded by syokoys: being spotted starts a chase, and the equipped Pearl of Luminescence lights it.

**Toxic drain (2026-11-26):** each zone's polluted water drains HP across the whole zone, as in Levels 1 and 2 (the level rate, paused in dialogue). Level 3 drains at the same pinned base rate as Luzon and Visayas (0.5 HP/s). Zone 1 is the exception to "clean at the cleanse": when the crystal has filled, its water runs clean with the zone-cleansed sound (drain off, murk and fog clear over about 8 s); the moment it has cleared the earthquake starts, and Bulalakaw's wake talk opens straight away. River Mouth Run is in clean water. In part 2 only the sunlight from the roof shows a beam until a stone really passes the light on; within two notches of its right aim a stone's beam also tilts up or down toward the next stone's (or the crystal's) height, so the ray climbs smoothly on the last turn instead of jumping up; "Set the mark" shows only in front of a stone's glyph; the cloud drift is off (turning one stone never moves another). Zone 1's water box now reaches the west wall (the Tubod and the start area lie west of x = 0, which the old box missed, so the drain never started there).

**Zone 1 ceiling (2026-11-26):** the Laguindingan cave ceiling and its stalactites were lowered 10 m (scene transforms, not the Blender build); the river keeps at least 8.6 m of headroom, the dam walls are now 31 m tall, and the last 45 m before the maze stay free of dams so Bulalakaw waits there.

**Mazes (2026-11-26):** inside a maze it is pitch black (sun, ambient and reflections out, black thick water, exposure down), so the Pearl of Luminescence is the light. No callout lines in the mazes. A syokoy never sees past the range it gives up a chase at (34 m): with the Pearl's ×1.8 sight a sentry could spot her beyond it, and its chase and search swapped endlessly within one frame, which froze Unity in Maze A (fixed 2026-11-26). The darkness is written only when it changes. **Syokoys move like Pac-Man ghosts (2026-11-26):** no more sentries holding a junction or pacers on a stretch. Every syokoy in both mazes roams the whole tunnel network, taking any way but back at each junction (it only turns round at a dead end), and every 10–24 s (at random) swims to one of the maze's chambers (Maze A 10, Maze B 14; never two to one chamber) and lingers there 4–9 s looking round. That leaves stretches of tunnel empty for a while: the diver's chance to slip past. Only the two mouths are kept clear (20 m). Rebuild just the syokoys with Tools > Lalim > Level 3 > Rebuild Maze Syokoys Only (A and B). **A catch is a bite (2026-11-27):** a syokoy that reaches her bites for 15 HP (contact damage: the Bubble Barrier takes one), shoves her about 3 m away and holds still for 0.7 s, then keeps hunting her (it can bite again after 1.6 s), so she has to get away fast: break its line of sight, hide with the Pearl out, or outswim it. A catch no longer sends her back to a checkpoint; only running out of HP does (the usual death and respawn), and then the syokoys go back to roaming. Bulalakaw's closing: "If it catches you, it bites: swim, and don't let it bite twice." **Hiding from syokoys (2026-11-26):** weed or a crevice, the dugong's back, or the Bubble Barrier (it camouflages her and the dugong) hide her, but only with the Pearl out; a lit Pearl gives her away wherever she hides, and the HIDDEN tag shows only when she truly is hidden. Bulalakaw's closing says so ("Hide in the weed, on your dugong's back, or inside your bubble. But put your pearl out first..."), and the diver's last line is now "...I'll light the Pearl of Luminescence, and put it out whenever I hide." The predator arrows (here and in Level 2's Fish Gathering) have no ring: they ride an unseen wide oval round the middle of the screen (about 0.16 of the width each side, 0.23 of the height up and down). The diver's last line in Bulalakaw's closing: "It's pitch black in there. I'll light the Pearl of Luminescence, and dim it whenever a syokoy is near." Talks with Bulalakaw (wake and closing) are framed even when it is on its lap up to 70 m away: under the fade it is put at its home pose (by the Tubod for the wake, at the maze mouth for the closing; never wherever its lap had taken it), upright in its float pose, and staged face to face with her: turned (and lifted into open water if rock is in the way) so a clear spot lies straight in front of its face, and she floats there, eyes level with its eyes, ~4.5 m away. The two-shot is side-on to that line; then over her shoulder at its head and chest, and the reverse.

**Zone 1 flow (2026-11-25):** swim up to Bulalakaw on its lap round the Tubod and it stops where it is and floats; the Talk button shows and the talk is framed round it, wherever it stopped. Light the Tubod; the quake; Bulalakaw's wake talk; River Mouth Run to the mouth of Maze A; a short closing talk there with the quake still going (go into the maze now; how the syokoys see, hear, chase and catch; hide in the weed or on the dugong; keep the pearl dim). No reward at the end; then the cleanse and the gate, and the quake settles once she is inside the maze.

### Zone 1, game 1: Light the Tubod

**Goal:** return the Tubod's six glyph stones to their places in the circle, then link the sunlight around the circle into the spring's crystal.

- **Story link:** Bulalakaw: "This is where my rivers begin. Its stones are scattered, and its light is gone." Mending the river where it begins comes before anything downstream.
- **Setup:** Third person, in the Laguindingan cavern around the Tubod. Sunlight falls through the circular holes in the cavern ceiling in soft shafts (the Lalim light-ray shader). Each standing stone shows its glyph faintly; its tile is missing.
- **How it plays, part 1 (find and set):** the six tiles lie in the cavern around the spring, half-buried in silt, wedged in junk or lying in toxic water; they glow faintly under Spirit Sense. Carry each back; heavy ones slow your swim, and the biggest needs the dugong to tow it with Tidebond. A heavy tile's prompt is "Use Tidebond" (tapping it calls the dugong); once she rides the dugong it turns to "Pick up". Swim near a heavy tile and the dugong also leaves your side and circles it (Bulalakaw's first talk mentions the heavy stones, the diver answers that Tidebond lends her the dugong's strength, and Bulalakaw says to watch where it circles). Set each at the base of the standing stone with the same glyph. The circle reads clockwise from the spring's front. Quest text, part 1: "The standing stones stand bare. Their marks lie lost somewhere in the murk." Part 2: "Sunlight touches only the first stone. The circle must carry it, stone to stone, into the crystal."
- **How it plays, part 2 (light the circle):** each stone with its tile set works as a mirror. The sun shaft falls on KA; turn each stone a notch at a time (interact) so the light bounces KA → SU → M → PA → A → KO, and KO sends it into the crystal. A stone with no tile does not reflect; an aimed stone shows a faint line where it points, and its tile swings round to face the way it points.
- **Challenge:** a tile set at the wrong stone is rejected with a dull thud, which counts as an error; three errors restart the round. Tiles in toxic water drain HP (Bubble Barrier lets you work there, Seagrass Mend heals). In part 2 the shafts drift slowly as clouds pass over the holes, so a finished chain can break and you must re-aim.
- **The eruption (into game 2):** when KO's light reaches the crystal it fills with light from the bottom up and starts to glow. The water clears (the zone-cleansed sound, an 8 s fade), and at once the Tubod wakes too fast: an earthquake (Bakunawa's language from Padre Burgos, Level 2 Zone 3), a pulse through the riverbed and the first geyser. Bulalakaw's conversation opens straight away, with no pause (`BulalakawWake`): its thanks is its help (it will lead her down the river and pull her to it when she falls behind), and it explains game 2 (ride the current, it won't wait, the vents hurt, the bubble takes one blow, hit the dams hard). The marks stay on their stones; the circle and the crystal stay lit.
- **Hint:** Spirit Sense shows which tile matches which stone (part 1) and the beam's next bounce (part 2) for 15 seconds. The hint bulb places or aims one stone.
- **Difficulty knobs:** tiles that need towing, tiles in toxic water, notch angle, shaft drift speed, error limit.
- **Reuses:** item pickup (as in the trash and sorting games), Tidebond towing, the rotating-pivot code from the tide gates, the light-ray shader. **New:** the beam bounce between stones, and the eruption sequence.

### Zone 1, game 2: River Mouth Run

**Goal:** ride the woken river to its mouth through the erupting riverbed and break the 3 junk dams, so the river can carry its old silt out to sea.

- **Story link:** the spring runs again, and the gas trapped under the riverbed bursts out as geysers. Bulalakaw swims ahead of you in the current as a guide. The river does the carrying; nothing is destroyed. "The tides are dead, but my rivers still run."
- **Setup:** Third person, in the river channels from the Tubod to the mouth. Moontide shows the current streaming toward the bay. Geysers stud the riverbed; calm eddies sit between the dams. More geysers (45) erupt across the whole Zone 1 cave floor away from the current, at least 3 m off it and 20 m apart, clear of the Tubod ring, the dams and Bulalakaw's place at the maze (2026-11-26).
- **How it plays:** the current carries you fast, from the Tubod all the way to the mouth of Maze A (about 1.4 km), and you steer sideways within the stream. The quake shakes on all through the run. Every geyser on the riverbed erupts at random: a ring of rising bubbles and a sickly glow warn about 1.5 seconds ahead, then it erupts for about 2 seconds. The current is one path down the long channel; where the cavern splits round its two rock islands it becomes three (the middle passage, Bulalakaw's, and the north and south passages), and the three meet again for the last stretch to the mouth, where it is one path (2026-11-26). Bulalakaw swims ahead at its own pace down the middle and does not wait. The Pull is a timed offer on Bulalakaw itself: when you fall 18 m or more behind and it is on screen, a Pull button appears on it for 3 seconds, its ring draining counter-clockwise (no number). Tap it in time and it draws you to 1.5 m behind its tail (a dash, or a quick blink through the dark when rock stands between you); miss it and there is no pull. The next offer comes 6 seconds later. The pull doesn't dodge geysers for you. The three junk dams glow with a breathing red aura so they read from far down the river. Each junk dam is a huge wall across the hall, floor to ceiling and wall to wall (placed at the narrowest points after the branches merge; up to 72 × 41 m, about 180 pieces each). A Surge that hits it mid-dash punches a hole where it strikes, and the collapse spreads out from the hole across the wall (Riptide broke dams until 2026-11-26, but it was unreliable); swim into it without one and the dam bounces you back. When Bulalakaw reaches the end of the river it swims to its place just short of the Maze A entrance and waits there. The current's path is smoothed into one clean line (and the branches each into one), with its streaks in a narrow band down the middle.
- **Challenge:** a geyser hit costs HP and knocks you aside; it does not restart you. A Bubble Barrier takes the hit instead and then pops. If your HP runs out you wake at the last eddy you passed. A Surge is only 8 m, so you must time it as the current carries you onto the dam.
- **Hint:** Spirit Sense shows each geyser's timing (green when it is safe) for 15 seconds. The hint bulb calms the next geyser once.
- **Difficulty knobs:** stream speed, how many vents wake, warning time, eruption length, the rest between eruptions, geyser damage, dam strength.
- **Reuses:** `TideCurrent` and Moontide, Surge and Riptide, and the outfall pipes' burst timing (from the retired Outfall Tracker) for the geysers. **New:** the geyser and the junk dam, and Bulalakaw as a guide in the current.

### Zone 2, game 1: Sunken Gongs

**Goal:** find the six lost gongs and hang them back on the six chains of the Oracle's ring, where they once hung around Tambanokano's tide-hole.

- **Story link:** the people's gongs once drove him back from the Moon (Cole 1916). Without them nothing calls him home, so he walks after every reflection. Bringing them back gives him a way home. She asks him first ("If you'll let me"), which keeps the *kasumpâ akó* promise: ask before you take.
- **Setup:** Third person, in the Hinatuan basin around the Oracle: the ring of columns at the bottom of the central bowl (about 20 m deep), about 150 m across, with an empty chain on each of its six sides, under seven skylights. The gongs lie where the floods left them: two in the whale skeletons, two shut inside giant clams, two in the side caves to the west and east. Tambanokano walks a loop of the basin, under the rock arches and round the Oracle (he is 16 m across; the arches are 35 m wide and the halls 30 to 70 m tall).
- **How it plays:** Spirit Sense hears the gongs' faint bronze hum and points to the nearest one. Pick it up with interact; while you carry it, the Compass points to the Oracle. Hang it by swimming into an empty chain's ring and pressing interact; it rings once, softly, and he pauses, uneasy. A gong inside a clam: clear the silt off the shell with a Surge dash and the clam opens by itself a moment later.
- **Challenge:** a carried gong sings when it is knocked: swimming fast, a Surge dash, or brushing rock. When one sings, Tambanokano turns toward the sound and walks over, and his footfall near you costs HP and shoves you away (like a syokoy's bite; the Bubble Barrier blocks one). So you swim gently, and cross open floor while he is on the far side of his loop. Toxic water drains HP as usual (0.5 HP/s).
- **The lure (built 2026-12-01):** a gong already back on its chain can be rung on purpose, hands free: its "Ring" prompt, or a Surge dash into it. The Oracle carries the note across the whole bowl, so he always hears it. He walks in, stops at the edge of the ring of columns wherever he reaches it, and looks across at the gong for a while (12 / 10 / 8 s by difficulty) before going back to his loop. That clears the stretch of loop he left, so she can carry the next gong across it. A lure ring is not a DDA error (she meant it), and each hung gong rests 20 s before it can call him again (10 s just after it is hung). Only gongs already hung can be used, so the first gong on hard (none hung at the start) is done without help. He teaches it in his first talk: she works it out ("one already back on its chain could call you to the Oracle"), and he answers "Ring one and I will come and look, every time. Only let it go quiet before you ring it again." Since the same day he also stops at the ring's edge for an accidental ring near the Oracle, instead of pushing round it.
- **Hint:** Spirit Sense shows the gongs and his next stretch of loop for 15 seconds. The hint bulb quiets the carried gong once (the next knock makes no sound).
- **Difficulty knobs:** gongs already hung at the start, how gently you must carry (the swim speed that makes a gong sing), his loop speed, how far he hears, how long a lure holds him (`crabLureSeconds`), footfall damage.
- **Reuses:** pickup and carry (the Tubod's tiles), Spirit Sense, the Compass, Surge, and the giant clams and whale skeletons already in the set. **New:** the gong's ring (noise), Tambanokano's loop, and his turn-to-the-sound walk.

### Zone 2, game 2: The Eclipse

**Goal:** drive Tambanokano back down into his tide-hole under the Oracle by ringing the gongs as he climbs for the full Moon.

- **Story link:** the legend itself: he reached for his mother the Moon, and the people's gongs drove him back. This time the gongs are rung not to chase him off but to bring him home.
- **Setup:** Third person, inside the Oracle's ring at night. The full Moon fills the skylight above, and its light falls straight down the ring. The six gongs hang on their chains around him. A climb meter across the top of the screen fills toward a moon as he climbs (it warms to red near the top); the compass points at the gong he faces. She waits outside the ring on the west side, level with the gongs, as the Moon rises and he begins to climb (the bridge lines, `TambanokanoEclipse`).
- **How it plays:** he climbs the moonlight toward the skylight, facing one side of the ring at a time and reaching up. Ring the gong on the side he is facing (Surge into it, or interact) and he flinches and sinks a step; a gong behind him does nothing. As he sinks he turns to another side, so you swim round the ring to it. Three stages; he turns faster in each.
- **Challenge:** his claws sweep the water in front of him, telegraphed by the lightning in his eye and the water to be swept glowing red; caught, it costs HP and shoves you back. The higher he climbs, the higher his claws reach: low, they sweep under the gongs; high, right across them. Every eighth of his climb sends a tide surge down the bowl's slopes and round the ring that pushes you off your line. If he reaches the skylight, the Moon goes dark (the eclipse) and that stage starts over; it does not restart the game. Nothing here harms him.
- **Hint:** Spirit Sense marks the gong he is facing. The hint bulb rings one gong for you.
- **Difficulty knobs:** climb speed, how often he turns, claw sweep speed and width, claw damage, stage count, surge strength.
- **Reuses:** the six gongs hung in game 1 and the knockback for the surges. **New:** the climb meter, the facing gong, the red claw zone, and the night with the Moon in the skylight.
- **Built (round 2, 2026-11-28):** `TheEclipseStep` (`02b_TheEclipse`, built by `Zone2GamesBuilder.BuildEclipse`), `EclipseSky` (the Moon, its spot light down the ring, the night tint, his eye lightning, the claw zone) and `ClimbMeter`. He climbs up the middle of the ring from his hole (root y −96) past the floor (−80) to the Moon (−34), rearing up to 28° as he goes; the walker holds him (`TambanokanoWalker.Hold`) and only steps his legs. A ring on the faced gong sinks him 0.28 of the climb; he starts each stage at 0.3 and climbs the whole way in 55 s at speed 1. Hung gongs show "Ring" and ring on a Surge dash within 3.6 m. Knobs (easy / normal / hard): stages 2 / 3 / 3; climb speed 0.7 / 1 / 1.3; he turns by himself every 9 / 7 / 5 s; claw warning 1.2 / 1 / 0.8 s; claw damage 8 / 12 / 16 HP; surge 0.6 / 1 / 1.4. At the end he sinks into his hole, the day comes back, and after a fade he is at his rest for the report.

### Zone 3, game 1: Quiet Dive

**Goal:** plant 5 survey stakes across the fragile floor of Yúmud's deep without stirring up the silt.

- **Story link:** Yúmud trusts nothing from outside and tests you before she opens up. Entering her deep without disturbing it is that test, so this comes first.
- **Setup:** Third person, on the floor of the trench under Pujada Bay (the stake sockets and fragile crust move here from Hinatuan). The Kataw Tangkal outlines fragile sediment crusts in red and solid rock in green. A silt meter sits on the HUD.
- **How it plays:** swim to each glowing stake socket and hold the interact button for about 1.5 seconds to plant a stake. Moving at a gentle pace keeps the silt meter low and lets it drain. Swimming fast, Surge dashing, Riptide and touching a fragile crust all push the meter up.
- **Challenge:** if the meter fills, silt billows up and the deep clouds over for about 8 seconds; you must hold still until it clears, and the fill counts as an error. Three errors restart the round. The first trickles of the returning tide push you gently off your line, and you must correct without dashing. Overhangs make some routes narrow.
- **Hint:** Spirit Sense paints a safe line over the floor to the next socket for 15 seconds. The hint bulb drains the meter once.
- **Difficulty knobs:** stake count, meter fill and drain rates, pace tolerance, current strength, route width.
- **Reuses:** stamina and swim speed, the Tangkal outlines, and `TideCurrent` for the tide's pushes. **New:** the silt meter and the stake sockets (built: `StakeSocket`, `FragileCrust`).

### Zone 3, game 2: Tidegate Steering

**Goal:** turn 3 stone tide-gates so the restored tide flows from the open sea into Yúmud's still deep and flushes it.

- **Story link:** Tambanokano's tide runs again, but the trench's old gates still turn it away. Letting it in is what finally clears the deep, and the cleanse that follows is Yúmud's waking.
- **Setup:** Third person, on the trench floor. Three ancient stone gates stand on pivots, each marked with an arrow. Moontide makes the current streams visible.
- **How it plays:** swim into a gate's ring and press interact (or Surge into it) to turn it one notch of 45 degrees. Each turn bends the streams, and the aim is one unbroken stream from the sea inlet into the deep. Streams carry you fast and still water is slow, so you ride one stream to the next gate, set it, and ride the changed stream onward. Tidebond lets you cross the still water between streams.
- **Challenge:** every 20 seconds or so the tide turns and all streams run backward for about 6 seconds (the tide breathing in and out), so avoid being mid-stream. Drifting kelp and junk can jam a misaligned gate; free it with a Surge dash. After three fizzles in a row the gates ease their turn speed. Nothing here harms you.
- **Hint:** Spirit Sense draws the correct stream as a ghost arrow for 15 seconds. The hint bulb turns one gate to its right notch.
- **Difficulty knobs:** gate count, notch angle, tide-turn interval, debris rate, stream speed.
- **Reuses:** `TideCurrent`, Moontide, Tidebond and Surge (built: the TideGate pieces in Zone 3). **New:** none beyond the existing build; the story around it changes.

### Retired

- **Outfall Tracker** and **Silt Wake** (Zone 1): replaced by Light the Tubod and River Mouth Run. Bulalakaw's line about the rivers' own mud, loosened by forests that are gone, moves into the Tubod's story (the floods that scattered its stones).
- **Blink Run** (Zone 3): its lightning blinks and claw shadow live on in The Eclipse.
- **Spring Unblocker** and **Moon Lure** (Zone 2, designed 2026-11-21; replaced 2026-11-27 by Sunken Gongs and The Eclipse): Spring Unblocker repeated Zone 1's Tidebond towing and Surge breaking, and Moon Lure's pull-only steering was fiddly. Spring Unblocker is built and still runs in the scene until Zone 2 is rebuilt; Moon Lure was never built.

## Level 3 flow, zone by zone

### Zone 1: Laguindingan, Bulalakaw

| Step | Story beat | You do | Reward or ability |
| --- | --- | --- | --- |
| 01\_Talk | Bulalakaw is wary: the surface world's floods scattered its spring's stones and dammed its river. | Swim up to it on its lap round the Tubod: it stops, and you talk. | Moontide and the Kataw Tangkal are already equipped. |
| 02\_Minigame, game 1 | "This is where my rivers begin." You mend the spring. | Light the Tubod | Uses Spirit Sense, Tidebond, Tangkal, Surge. |
| 02a2\_Wake | The water runs clean, then the ground shakes and Bulalakaw at once thanks her with its help and explains the river. | Dialogue. | **Bulalakaw's Pull** in game 2. |
| 02\_Minigame, game 2 | The spring wakes too fast and the riverbed erupts. You ride the river behind Bulalakaw to the mouth of Maze A. | River Mouth Run | Uses Moontide, Surge, Riptide, Bubble Barrier, Pull. |
| 05\_Closing | At the mouth of Maze A, the ground still shaking: go in now; the syokoys see ahead, hear fast swimming, chase and catch; hide in the weed or on the dugong; keep the pearl dim. | Dialogue. | None (no report, no relic). |
| 06\_Cleanse | The river runs clear. | Automatic. | None. |
| 07\_Gate, then maze | The gate opens into Maze A. | Swim the maze lit by the Pearl; being spotted by a syokoy starts a chase. | Pearl of Luminescence. |

### Zone 2: Hinatuan, Tambanokano

| Step | Story beat | You do | Reward or ability |
| --- | --- | --- | --- |
| 00, the bowl's edge (2026-12-01) | Out of Maze A she reaches the rim of the bowl. Lola opens Hinatuan; she sees him at rest by the Oracle, an aftershock of the Laguindingan quake rings a gong lying on the floor, and he gets up and walks over to look; she sees the gong, others scattered further off, and the six empty hooks on the columns; he lies down again, and she decides to go and ask him. | Watch (a short scene, `HinatuanArrival`, once per save, when she first comes within about 185 m of the Oracle before the talk). | None. |
| 01\_Talk | Tambanokano, lost and half asleep, has wandered from his tide-hole chasing the Moon. The gongs that called him home are lost, and the tide has stopped. She asks if she may bring them back, and works out the lure. | Talk to him where he rests. | None. |
| 02\_Minigame, game 1 | The six gongs lie in the bones, the clams and the caves. | Sunken Gongs | Uses Spirit Sense, the Compass, Surge. |
| 02\_Minigame, game 2 | The last gong is hung; the full Moon rises and he climbs for her. | The Eclipse | Uses the six gongs, Surge, Spirit Sense. |
| 03\_Report | He settles into his hole, and the tide runs again. "You rang them the way they used to." | Return and talk. | None. |
| 04\_RelicGift | He gives you the gong he carried off the night he first ran from them. | Receive the relic. | **Agung of the Eclipse**, used next in Maze B. |
| 05\_Closing | He tells you his tide ends in the trench off Mati, where Yúmud keeps the still deep. | Dialogue. | None. |
| 06\_Cleanse | The caves clear as the tide flushes them. Lola: the sea breathed in. | Automatic. | None. |
| 07\_Gate, then maze | The gate opens into Maze B. | Swim the maze lit by the Pearl; strike the Agung to scatter the syokoys. | Pearl, Agung. |

### Zone 3: City of Mati, Yúmud

| Step | Story beat | You do | Reward or ability |
| --- | --- | --- | --- |
| 01\_Talk | Yúmud trusts nothing from outside. Her deep has gone still and silted. She is dark and wingless. | Talk to her. | The Tangkal outlines the fragile floor. |
| 02\_Minigame, game 1 | "Enter without disturbing my deep." | Quiet Dive | Uses stamina, Tangkal, Spirit Sense. |
| 02\_Minigame, game 2 | Having tested you, she lets you open the old gates to the tide. | Tidegate Steering | Uses Moontide, Tidebond, Surge. |
| 03\_Report | The tide pours in. Yúmud begins to soften but is still dark. | Return and talk. | None. Optional: Spirit Sense finds the echo of a name in her deep; ask her about it, and she gives back the Sirena's name, Lucresia (the Mindanao keepsake). |
| 04\_RelicGift | She lends you her stillness. | Receive the relic. | **Yúmud's Stillness**, used next in the exit tunnel. |
| 05\_Closing | She tells you the way out is guarded. | Dialogue. | None. |
| 06\_Cleanse | The deep is clean and Yúmud wakes: she turns white and grows her wings. The act's closing image. | Automatic. | None. |
| 07\_Tunnel, 08\_Exit | The tunnel opens toward the Pacific dawn, and predators guard the way out. | Swim the tunnel; use Yúmud's Stillness to slip past them (the Agung also works). | Yúmud's Stillness. |

After 08\_Exit comes Branch 3 (the Waterline at dawn), then the return to Maguayan and the ending.

## Mechanic coverage

| Mechanic | Where it is used |
| --- | --- |
| Surge | Light the Tubod, River Mouth Run, Sunken Gongs (the clams), The Eclipse (ringing a gong), Tidegate Steering |
| Riptide | River Mouth Run; it also tempts you in Quiet Dive, where it fills the silt meter |
| Spirit Sense | Finding the glyph stones and the lost gongs; the gong he faces in The Eclipse; the hint in every game |
| Tidebond | Light the Tubod (towing the heavy stone), Tidegate Steering |
| Seagrass Mend | Light the Tubod (toxic water) |
| Bubble Barrier | Light the Tubod (stones in toxic water); Sunken Gongs (blocks one footfall); the mazes (hides you from the syokoys, with the Pearl out) |
| Compass | Sunken Gongs (points to the Oracle while you carry a gong) |
| Moontide | River Mouth Run, Tidegate Steering |
| Kataw Tangkal | Light the Tubod, Quiet Dive |
| Pearl of Luminescence | Both mazes |
| Bulalakaw's Pull (not a relic) | River Mouth Run |
| Agung of the Eclipse | Maze B (Sunken Gongs and The Eclipse teach what gongs do) |
| Yúmud's Stillness | Exit tunnel (`07_Tunnel` to `08_Exit`) |
| Not used in Level 3 | Radiant Conch, Woven Net Fragment, Water Sampling Kit, Coral Seed |

## Difficulty (DDA) in Levels 1 to 3

One difficulty number from 0 (Easy) through 0.5 (Normal, the start) to 1 (Hard) is shared by every level and saved with the game. Each minigame result and each exploration section nudges it, and each minigame turns it into its own Easy, Normal and Hard values. Values below are read from `DDAConfig.cs` and the profile assets in `Data/Difficulty`; Level 3 has no profile assets yet, so its values are a proposal.

### How a result moves difficulty

1. **Score the minigame, 0 to 1.** `DDAManager` takes a weighted average of five signals: errors (weight 1.5), hesitation (1.0), completion time against the minigame's expected time (1.0), time to the first correct action (1.0) and hint use (0.5). Zero errors scores 1.0, two errors 0.5. Finishing in the expected time scores 0.5, and 1.5 times the expected time scores 0. A minigame with no hint button leaves hints out.
2. **Blend with history.** The score is pulled 35% toward the average of all earlier minigame scores, so one bad game does not swing the level.
3. **Compare to the thresholds.** Above 0.75 means too easy, so difficulty rises by 0.05. Below 0.35 means struggling, so it falls by 0.05. In between, nothing changes. The change is smoothed to about 0.035, so crossing from Normal to Hard takes roughly 14 good results.
4. **Failure and exploration also count.** A failed or abandoned minigame sends a score of 0.2. A death sends 0 at double step. From the third death in the same section, every respawn forces an unsmoothed step down of 0.15. On reaching a new section, a deathless section with average HP above 60% sends 0.85, and one with three or more near-deaths (HP under 25%) sends 0.3. Sections under 20 seconds are ignored.
5. **Apply it.** Each minigame reads its profile, where every knob blends from Easy to Normal to Hard with Normal exactly at 0.5. Older challenges also use the global multipliers: task quantity 0.8 to 1.4, time limit 1.3 to 0.8, and hints 5 down to 1.

Level 2 minigames set their hint budget to 0, so hints do not affect their score. Keep that in mind for Level 3, where every game has a hint bulb: set the hint budget to 0 for the same behaviour, or give it a budget to make hint use count.

### Level 1 difficulty values

| Zone | Minigame | Expected time, first action | Knobs (Easy / Normal / Hard) |
| --- | --- | --- | --- |
| 1. Amansinaya | Trash Collection | 200 s, 8 s | pieces 12 / 18 / 25; hidden share 0 / 0.15 / 0.4 |
| 1. Amansinaya | Sorting | 90 s, 6 s | label mode 0 / 1 / 2 (Hard has no bowl names); hint budget fixed at 2 |
| 2. Haik | Water Readings | 60 s, 5 s | band width 0.35 / 0.22 / 0.12; needle speed 0.25 / 0.45 / 0.7; needle wobble 0.12 / 0.2 / 0.3; lockout 0.3 / 0.6 / 1 s; reference shown yes / yes / no |
| 2. Haik | Coral Site Prep | 45 s, 5 s | algae to clear 60% / 75% / 85%; skeletons 2 / 3 / 5; taps each 3 / 4 / 6; decoys 0 / 1 / 3 |
| 3. Neguno | Ghost Nets | 90 s, 8 s | animals 3 / 5 / 7; scramble 0.6 / 0.8 / 1; hints 3 / 2 / 1 |

### Level 2 difficulty values

| Zone | Minigame | Expected time, first action | Knobs (Easy / Normal / Hard) |
| --- | --- | --- | --- |
| 1. Caluya | Fish Gathering | 240 s, 12 s | herds 3 / 5 / 7; fish per herd 6 / 5 / 4; conch radius 16 / 12 / 9 m; conch cooldown 4 / 6 / 8 s; predator speed 4.6 / 5.6 / 6.4 m/s; sight 12 / 16 / 20 m; bite 8 / 14 / 20 HP |
| 2. Ajuy | Selective Catching | 240 s, 15 s | net radius 4 / 3.2 / 2.6 m; throw cooldown 1 / 1.5 / 2 s; school speed 1.6 / 2.2 / 2.8 m/s; protected per pool 1 / 2 / 3; protected speed 0.9 / 1.1 / 1.4; school size 6 / 5 / 4; schools to net 8 / 14 / 25 |
| 3. Padre Burgos | School Relocation | 420 s, 10 s | Bakunawa speed 5.6 / 6.2 / 7 m/s (the diver swims 5); sense range 35 / 45 / 60 m; strike 12 / 20 / 28 HP; calm time 14 / 10 / 7 s; chase before it gives up 45 / 60 / 80 s |
| 3. Padre Burgos | Moon Ritual | 120 s, 15 s | phase labels shown yes / no / no; phases reshuffle after a restart no / no / yes; free hint after 3 restarts / never / never |

### Level 3 difficulty values (proposed)

Starting values to tune in testing. They need a `Level3DifficultyKnobs` key file and six profile assets, built the same way as Levels 1 and 2.

| Zone | Minigame | Expected time, first action | Knobs (Easy / Normal / Hard) |
| --- | --- | --- | --- |
| 1. Laguindingan | Light the Tubod | 240 s, 15 s | stones to tow 0 / 1 / 2; stones in toxic water 1 / 2 / 3; notch angle 45° / 30° / 22.5°; shaft drift 0.5 / 1 / 1.6 times; error limit 4 / 3 / 2 |
| 1. Laguindingan | River Mouth Run | 150 s, 8 s | stream speed 0.8 / 1 / 1.2 times; geysers per stretch 3 / 5 / 8; warning 2 / 1.5 / 0.9 s; eruption 1.5 / 2 / 2.5 s; dam strength 1 / 1 / 1 Surge hit; error limit 4 / 3 / 2 |
| 2. Hinatuan | Sunken Gongs | 300 s, 20 s | gongs already hung 2 / 1 / 0; swim speed that makes a gong sing 85% / 65% / 50% of top speed; his loop 150 / 110 / 80 s; he hears a gong from 40 / 60 / 90 m; footfall damage 8 / 12 / 16 HP |
| 2. Hinatuan | The Eclipse | 150 s, 6 s | stages 2 / 3 / 3; climb speed 0.7 / 1 / 1.3 times; he turns every 9 / 7 / 5 s; claw warning 1.2 / 1 / 0.8 s; claw damage 8 / 12 / 16 HP; surge 0.6 / 1 / 1.4 times |
| 3. City of Mati | Quiet Dive | 200 s, 15 s | stakes 4 / 5 / 7; silt fill rate 0.7 / 1 / 1.4 times; calm pace limit 70% / 55% / 40% of top speed; tide push 0.5 / 1 / 1.6 times; error limit 4 / 3 / 2 |
| 3. City of Mati | Tidegate Steering | 180 s, 12 s | gates 2 / 3 / 4; tide turn every 30 / 20 / 12 s; turn lasts 4 / 6 / 8 s; jams per minute 0 / 2 / 4; stream speed 1.2 / 1 / 0.8 times |

## Character and set asset status

| Asset | Source | Status |
| --- | --- | --- |
| Yúmud | `yumud.blend` (from `sea-angel.blend`) | In Zone 3 as `PF_Yumud`; the dark-to-white look and wing growth are built (`YumudTransformation`). `YumudWaking`'s narration is not wired to the cleanse yet. |
| Tambanokano | `sweet-crab` | In Zone 2 as `PF_Tambanokano`, idle (16 × 8 × 16 m). Needs a walk cycle, a loop route round the basin, a turn toward a sound, and a rearing climb with a claw sweep for The Eclipse. |
| Gongs (agung) | none yet | Six hanging gongs for the Oracle's chains (and the Agung relic's model). |
| Syokoy | `deep_one` | Rigged, with Patrol and Chase clips (`AC_Syokoy`); the two mazes were rebuilt 2026-11-21; since 2026-11-26 every syokoy roams the whole maze like a Pac-Man ghost, with random chamber visits. |
| Bulalakaw | `PF_Bulalakaw` | In the scene; needs a swim for River Mouth Run, where it guides the player. |
| The Tubod | `cornucopia.blend` | Model done. Retexture the glyph tiles (Norse runes now; see the Zone 1 note). |

## Still to change in the game

- **The scene:** done 2026-11-21: the guardians are swapped (Tambanokano in Zone 2, turned to face north-east onto open floor; Yúmud in Zone 3, her transformation listening for Zone 3's cleanse), both talk spots and talk cameras reframed for their sizes, Quiet Dive moved to the Mati trench floor, Blink Run removed, and the Zone 2 and 3 statues carry the new lines. Still to build: Zone 2's games (see the Zone 2 note below) and Tambanokano's walk, loop and climb, with his tide-hole under the Oracle in Hinatuan; the Tubod set, the geysers and dams, and the two Zone 1 games (Zone 1 still runs Outfall Tracker and Silt Wake, with only Bulalakaw's closing updated); the Zone 3 tide-hole is still built as a hole, to be redressed as the mouth of the still deep. Set dressing: Tambanokano now stands on the Oracle shrine floor (`Z2_Oracle_*`), which the Hinatuan set was built around for Yúmud.
- **The lines:** rewritten 2026-11-21 in `Level3DialogueScripts.cs` (all three spirits, the new games' callouts, the Agung in Maze B, Yúmud's keepsake talk and waking) and Branch 3's opening in `BranchSceneScripts.cs`. Still to write: narration between games and at the maze entrances. The new callouts get wired as the games are built, and the statue routers are refilled when the zones are rebuilt (the builders only fill empty lists); the quest objectives in `Zone2GamesBuilder` and `Zone3GamesBuilder` still name the old spirits.
- **Zone 2 (2026-11-27):** the games are now Sunken Gongs and The Eclipse. **Sunken Gongs is built** (round 1, `Zone2GamesBuilder` → `02a_SunkenGongs`; Spring Unblocker removed from the zone): six procedural bronze gongs (`Mesh_Agung`, a synthesized gong sound), two built giant clams (the map's clams are ~1 m; these reuse the mesh at ~5 m) that open by themselves after a Surge dash blows their silt off, six chains under the ring at the middle of each side (ring centre (1700, 400.5), beam underside about y −41), and Tambanokano walking a 16-point loop at 80 m round the Oracle (`TambanokanoWalker`: a scripted six-leg tripod gait on his rig over the idle clip; he walks through the Oracle's strewn broken pillars, turns toward a ringing gong he can hear and looks from about 24 m off). His footfall hurts only when she is under it (within 5 m across and 4 m above the foot; once per 2 s). The Eclipse is round 2 (built 2026-11-28, see its section). **Play-test notes (2026-11-28, evening):** the gongs hang from ropes (the user's repeatable rope segment, `Assets/Lalim/Models/Rope`, stacked into `Mesh_GongRope_LOD0/1` with a LOD group), faces turned in to the ring, and are solid while hung or lying (a thin box collider, off while carried). The prompt at a free hook is "Place", and a free hook shows a soft radial aura (additive, facing the camera, breathing) instead of a solid sphere. A carried gong lies flat, face up, trailing low behind her, so it never hides her. The quest box keeps only the goal ("Find the six lost gongs and place them on the Oracle's chains."; The Eclipse: "Ring the gongs to bring Tambanokano home.") and no longer closes itself: it used to close every time the context text changed. How to play moved into Tambanokano's first talk and the Eclipse bridge (see `Story/characters/tambanokano.md`). Spirit Sense also lights the silt over a shut clam, and its glow on the gongs works again: their material's emission keyword was being switched off (a pure black emission colour), so the glow never showed. **Play-test note (2026-12-01):** the bowl's edge scene and the lure are built (see the flow table and Sunken Gongs). The water only shows about 40 m (exp² fog), and his rest is 90 m from the rim, so the scene's cameras stand within about 36 m of what they film rather than at her eye: over her shoulder as the rim falls away (24 mm), the ring of columns from just outside it (20 mm), him at rest from the bowl floor (32 mm, the clearest of five angles, since the rocks and corals have no colliders), him walking to the sound (28 mm), the gong that rang (50 mm), up an empty chain (32 mm), and her at the rim with the bowl beyond (40 mm). If he is still walking back when she taps Talk, he is set at his rest first (the scene is also the talk's prelude). Fixed on the way: his rest was found by a ray that hit his own shell collider (it lifted him 12 m); the builder now removes his colliders before placing it. **Play-test note (2026-11-30):** Tambanokano is solid (`Zone2GamesBuilder.BodyColliders`): a convex hull round his shell on `Spine1` and a capsule on each leg segment and claw bone, so they follow his walk, plus a kinematic Rigidbody. He still walks through his own colliders, the diver can swim under his shell between his legs, and the Eclipse gongs stay clear of him (5.8 m at the nearest, outside the 3.6 m dash reach). **Round 1 notes (2026-11-28):** Tambanokano is bigger (scale 3.6: about 27 m across, 12.5 m tall; it still fits inside the ring for The Eclipse) and slower (his loop takes 320 / 260 / 200 s, about 1.6 to 2.5 m/s); his steps are paced to his speed so his feet plant instead of sliding, his body bobs and rolls, and the gait no longer piles up on bones the idle clip doesn't key. His rest (and the talk, and the zone checkpoint) moved out of the Oracle's strewn pillars to open floor 95 m out on the west, facing the Oracle. His talks are filmed as a giant (`StatueDialogueRouter._giantFrame` 10 m, a `FaceAnchor` at his eye stalks): she floats about 12 m from his eyes and lower, the two-shot stands near her, low, on a 20 mm lens with him looming over her, the dugong waits at her other side, and his singles hold his eyes, claws and shell. Sunken Gongs explains itself: the free hooks glow while she carries a gong, and the quest text changes with what she is doing (searching: where the six are; by a silted clam: dash beside it and it opens by itself; carrying: hang it on a glowing hook, gently). Later the same day the light shafts over the gongs were removed at the user's request, and the gongs show no "Pick up" prompt until his first talk has started the game. The talk prompt itself never showed once he was 27 m across (the statue's only collider was a 1.6 m capsule buried in his body, out of the diver's 10 m look and 3 m reach); the statue now has a trigger the size of his body (`TalkTrigger`). Tambanokano's lines (first talk, report, gift) and the new games' callouts and `TambanokanoEclipse` are rewritten in `Level3DialogueScripts.cs`; Spring Unblocker's callouts stay while its code runs. To build: his walk, loop and climb, the six gongs on the Oracle's chains, the gong and clam pickups, and the climb meter.
- **The relics:** the Agung and Yúmud's Stillness are not real items yet (the Talawahig Stone was removed, 2026-11-25).

## Open points and sources

- **Cultural review:** these are living beliefs of the Bukidnon, Manobo and Mandaya, and the source details come from early-1900s fieldwork. Check with cultural advisers before finalising: the spirits themselves; moving Tambanokano (Mandaya) to Hinatuan and Yúmud (Manobo) to Mati; and the Tubod's glyphs (Bukidnon textile motifs, or Baybayin as a fallback, in place of the model's Norse runes).
- **HUD space:** the Kataw Tangkal, Agung and Yúmud's Stillness add relic buttons to the HUD (Bulalakaw's Pull is its own button, only during River Mouth Run). Decide whether only one new relic is equipped at a time.

Sources:

- [Filipino mythology (Wikipedia)](https://en.wikipedia.org/wiki/Filipino_mythology)
- [Hinatuan River (Wikipedia)](https://en.wikipedia.org/wiki/Hinatuan_River)
- [Manobo deities and spirits (Aswang Project)](https://aswangproject.com/manobos-deities-spirits)
- [Bukidnon spirit world (Aswang Project)](https://www.aswangproject.com/the-mindanao-bukidnon-spirit-world)
- [Mandaya religion and spirits (Aswang Project)](https://aswangproject.com/religion-of-the-mandaya-myths-spirits-idols)
- [Mandaya mythology (Pantheon)](https://pantheon.org/articles/m/mandaya_mythology.html)


## Level 3 sea life (2026-11-26)

The Mindanao level model's ~760 fish, turtles, rays, eels, squid, octopus, hammerheads and whales were still meshes. `AmbientSwimmers` (on `[AmbientSwimmers]` next to `Mindanao_Level`) now swims them: each school (one kind, within 5 m) loops gently through where it was placed, head first, with a tail sway and a slow bob; loops are checked against the rock when built, and a school with no room hovers and sways in place (31 of 179, plus the octopus). Crabs and lobsters shuffle on the seabed; shells and starfish stay still. Only animals within 120 m of the camera move. Build: Tools > Lalim > Level 3 > Build Ambient Swimmers (sea life); run it again after re-importing the level.
