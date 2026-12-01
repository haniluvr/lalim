# Mindanao (Act III) fix plan

Audit of `Scenes/Levels/03_Mindanao/04_Mindanao.unity`, 2026-11-19, against the Realm of Maguayan and the Waterline. Renders were taken at phone 16:9. Nothing has been changed yet.

## What the reference scenes do that Mindanao doesn't

| | Maguayan / Waterline | Mindanao now |
|---|---|---|
| **Look** | The sun casts caustics on the sand (SeabedCaustics), with Maguayan's own volume profile (bloom, colour curves), a gradient dome, a water surface with its sky window, light rays and drifting motes | The generic VP_Underwater, flat trilight ambient, no caustics, no motes, no rays. 79 point and spot lights, the "skylight" spots at 2,700–33,000 intensity, which read as solid cyan columns (and are heavy for phones) |
| **Sets** | Real assets (maguayan_slim, the Waterline reef, crystals, corals, the wreck, whale bones, animals), dressed in sectors with the play space kept clear | Zone 1 and 2: low-poly cones and scattered kit. **Zone 3 (Mati) is still blockout**: Tambanokano on a plain disc inside grey box walls. The mazes are bare rock |
| **Talk filming** | LineDirector: hand-placed base shot, low close-up on first and last lines, her lines on her, relic shot, hold ≥ 3–4 s | Already on for all three statues (`_cutBetweenSpeakers`), but the base shots are off: **Bulalakaw's head is cut off**, and **Yúmud's shot is empty floor with her as a dark shape at the top** |
| **Sequencing** | An opening wide shot held over the narration; cutscenes for the big moments (the mutya's light, the portal's rise); the act card | No arrival shot for any zone or maze. No cutscene for Yúmud turning white and growing wings, for Tambanokano waking, or for the tide flushing the hole. The games start with only a callout |
| **Story** | Bible-checked lines, narration in Lola's voice, call-backs | Act III lines were rewritten 2026-11-12, with narration, and read well. Missing: **the Sirena's name from Yúmud** (the Mindanao keepsake for the secret ending), narration between the two games in each zone and at the maze entrances, and the Act III → Branch 3 threads (Amansinaya too faint, "someone must carry the breath") |
| **Games** | n/a | All six play through (full test 2026-11-03). Open: you go into Tunnel B at about 32 HP (lowest 17); the three relics (Talawahig Stone, Yúmud's Stillness, Agung) aren't real items; the exit-run predators aren't built |

## Proposed rounds (a contact sheet after each, like the intro cutscene)

1. **Look** (lighting, rendering, post-processing, shaders): Maguayan's look per zone (caustics on the sun, its volume profile tinted per zone: river-mouth green-brown → Hinatuan's blue pool → Mati's dark trench), a gradient dome, light rays and motes. Replace the spotlight columns with Lalim/Light Ray shafts; cut the light count for phones. Check the custom renderer features with the URP Render Graph validator.
2. **Sets and dressing** (environment, set design, props, vegetation): Zone 3's City of Mati built for real (the blockout replaced), Hinatuan's pool and Laguindingan's river mouth dressed from the existing kits, maze walls given life, with play areas and game pieces kept clear.
3. **Cinematography and sequencing**: fixed talk base shots, an arrival wide shot per zone and per maze, intro shots for each game showing its pieces, and cutscenes for Yúmud's change, Tambanokano waking and the tide flushing, and the cleanse.
4. **Story and narration** (book-bible checked): narration bridges between the games and at the mazes, the Sirena's-name keepsake at Hinatuan, the Act III → Branch 3 threads, a repetition pass.
5. **Games**: HP balance into Tunnel B, real relic items with their powers, the exit run with predators and the Agung.

## Round 1 (the look) — done 2026-11-19

Built by `Tools ▸ Lalim ▸ Level 3 ▸ Build Look` (`MindanaoLookBuilder.cs`; safe to run again). Compare with `MindanaoContactSheet` (nine fixed shots; `RenderPlay` moves the diver into each shot's zone, polluted or cleansed).

- **Each zone's water** (PollutionDirector zones, which were empty): Laguindingan jade, Hinatuan bright blue, Mati deep navy, the tunnels dark teal. Polluted water is olive silt that clears on each cleanse, and the zone's murk thins with it.
- **Light:** the sun at Maguayan's strength (a cooler white, because Maguayan's lilac turned the pale sand violet), seabed caustics fading out from y −30 to −140 (full in Laguindingan, half in Hinatuan's pool, none in the trench), and Maguayan's bloom and colour curves in Mindanao's own copy of its profile. The ambient is a little darker, and CaveDarkness is softer under rock (0.85 → 0.55).
- **God rays:** the 25 solid cyan columns are now soft additive shafts (Maguayan's temple-ray shader on its shaft mesh), from each skylight to the floor. Hinatuan's seven 2,700+ spots are at 30%, so they light pools instead of burning white discs.
- **Rendering cost:** the camera's far plane now follows the fog for exp² fog too (it only did for exp before). At the river mouth that is 903 renderers in view instead of 7,279. To keep the cut-off cave from showing, Mindanao has its own flat sky dome (`M_UnderwaterSky_Cave`), and its depth fog uses the linear water colour with no extra depth darkening.
- **URP Render Graph:** the game has no custom renderer features, only Unity's Full Screen Pass for the depth fog, so there was nothing to validate.
- **Still for later rounds:** characters read dark-ish under the rock; Laguindingan is one green until the sets add colour; Mati's tide-gate area is still blockout.

## Decisions needed from you

- **The order of the rounds** (proposed above: the look first, because the sets and shots depend on it).
- **Which assets for the City of Mati and the zone sets.** On disk: `underwater-houses.blend`, `desert_temple.blend`, `stylized_underwater(_pieces).blend`, `corals(_pieces).blend`, `crystals.blend`, `maguayan_slim.blend`. Or one you'll add.
