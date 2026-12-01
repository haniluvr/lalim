# Plot Outline

Status: **approved direction** (2026-11-12), with the decisions below. Parts marked *established* already exist in the scripts or the shot list.

**Decided:** the narration calls the player "she" all game long · she is a marine biology student · Act I Zone 1 is **Bani, Pangasinan** · the Sirena was once human · the drowned city is **the Realm of Maguayan** (renamed from Biringan) · branch choices are made by swimming into stone circles · Tagalog and other Philippine-language words are written in *italics*.

---

## The spine in one paragraph

The sea is dying because people stopped keeping the old pact of gratitude, *Kasumpâ akó*, "I am your sworn friend". The gods of the sea are fading with it. A pact made with the shore can only be renewed by someone **from** the shore, so on a stormy night Amansinaya, the ocean's breath itself, reaches up and takes a young marine biology student who once said *somebody should* thank the sea. The Sirena teaches her to live below, takes her to the drowned Realm of Maguayan, and sends her through the seas of Luzon, the Visayas and Mindanao to wake their guardians. After each island group she stops at the waterline, where sky meets sea, and makes a choice. At the end the sea asks where she belongs. The *lola* who has been narrating all along turns out to be her, years later, and who she has become depends on what she chose.

## The pact (world rule)

- *Kasumpâ akó* is a promise between the shore and the sea: **take only what you need, give back the first of what you are given, ask before you take.** (Amansinaya's lore; Tagbanwa and Hinatuan permission customs.)
- When the shore keeps it, the gods are strong and the sea is alive. When the shore forgets, the gods fade and the sea clouds over (*established*: prologue 0C–0D).
- **Only a child of the shore can renew it.** The gods cannot do it themselves, and neither can the Sirena (see her secret below). This is why the sea needed the player.
- Each relic is a guardian's half of the promise, given to the one who kept her half.

## Who she is

A marine biology student going home to do her thesis fieldwork on the reefs of the island she grew up on. She notices species, temperature and the colour of the water the way a student does, and that habit is what makes her good at the guardians' tasks (Haik's readings, the Kataw's "look before you take"). It is set up in the intro, in her talk with Kapitan Ariston.

## How she breathes

The Sirena explains it in the tutorial, in folklore terms: the merfolk's human guests never drown.

> "You fell, and the sea caught you before the dark could. While it holds you, its breath is yours."
> "And the current that pulled me down?"
> "That was no current. That was Amansinaya, the breath of the sea. She took you herself."
> "Why me?"
> "On the boat, an old man thanked the waves, and you said somebody should. The sea heard you."

The last line ties the tutorial to `INTRO_05_07`–`05_08`.

## Sirena's secret (decided: keep)

The tutorial already has the Sirena say *"I lost something on this reef long ago"* and *"That's my water sampling kit!"* She was human once. Decades ago she was the last diver the sea called. She chose to stay and became sea folk, and once she belonged to the sea she could no longer speak for the shore. So the pact stayed broken, and she has waited for the next one ever since.

- **Hints:** the kit; she knows how lungs and cold work; a slip about "the sun on your skin"; she hums a song from the land without knowing why; she never enters the circles in the Waterline.
- **Reveal:** Branch 3, where it gives the "stay forever" option its weight: she is showing the player one possible future.
- It mirrors the duyong legend (a woman who chose the water) and the *lola* twist (the narrator is the player's own future).

## Scene order

| # | Scene | What happens | Status |
|---|---|---|---|
| 1 | Intro cutscene | Prologue (Lola) → boat → storm → dragged down | *established*; two line changes done |
| 2 | Tutorial | Wakes on the seabed; the Sirena explains the breath and the current; learns to move; the reef heals | **rewritten** (2026-11-12), with narration |
| 3 | **The Realm of Maguayan** | The lost city from the prologue. The Sirena explains the pact, the fading gods and her quest; the arches to the three seas | **written** (2026-11-12): the hub's first-visit talks; the hub still needs dressing as the city |
| 4 | Act I: The Anomaly in the Shallows (Luzon) | Bani → Lobo → Coron | **rewritten** (2026-11-12), with narration |
| 5 | **Branch 1: The First Catch** | the Waterline, dusk | **coded** (scene to dress) |
| 6 | Act II: The Descent into the Deep (Visayas) | Caluya → Ajuy → Padre Burgos | **rewritten** (2026-11-12), with narration |
| 7 | **Branch 2: The Moon-Eater** | the Waterline, full moon | **coded** |
| 8 | Act III: The Turning of the Tide (Mindanao) | Laguindingan (Bulalakaw) → Hinatuan (Tambanokano, roaming) → Mati (Yúmud, who wakes at the end) | **reworked 2026-11-21**: spirits swapped and new Zone 1 games; lines rewritten the same day. **Zone 2 reworked 2026-11-27** (Sunken Gongs and The Eclipse; his tide-hole under the Oracle), its lines rewritten to match (see the Level 3 doc) |
| 9 | **Branch 3: Where the Sun First Rises** | the Waterline, dawn | **coded** |
| 10 | **Ending** (one of eight) | Lola's last scene and the reveal | **new** |

### The Realm of Maguayan (renamed from Biringan, 2026-11-13)

In Visayan belief, **Maguayan** (also Magwayen) is the lady of the sea and of the dead: she ferries the souls of the drowned across the water to the afterlife. Some tellings give her a conch she blows three times to fight sea monsters such as the Bakunawa. Her realm is the game's drowned city.

How the game uses it:
- The Realm lies **under the sea where the waters of the three island groups meet**. Maguayan once ferried the souls of the drowned here.
- **The living only come if they are invited.** The player can be there because Amansinaya took her.
- "The place where the lost are found" is literally true for a girl lost overboard.
- **Seven arches:** three wake for Luzon, the Visayas and Mindanao. The other four have sunk into the sand (free for later content).
- The prologue's sunken castle (0A), with the sirena and Kataw swimming round it, is the Realm alive. The player recognises it, empty now, after the tutorial.
- Maguayan herself is not seen there: her realm has emptied with the sea's decline. She can appear in the endings as the boatwoman who carries the player back to the shore (see the lore research).
- The environment is `~/Documents/assets/maguayan.blend` (temple, palace, houses, reef, foliage). It is too heavy for phones as is (11.3M triangles) and has to be slimmed before Unity.
- Earlier drafts used Samar's Biringan legend (the *engkanto*'s hidden city); its food taboo still sets up Branch 1.

**Flow (decided 2026-11-13, updated the same day):** the Realm is its own scene, `Maguayan`, separate from the arches (`TeleportScene`, back to its sea-floor look). Tutorial → Maguayan → (portal) → TeleportScene → level → branch scene (the Waterline for now) → **back to Maguayan** (offer the mutya, explore the whole city) → (portal) → TeleportScene → next level. After Branch 3 the third mutya is offered in the temple and the ending plays from there.
- **At the X** (the end of the avenue): the arrival talk, what this place is. A few sirena still live here and keep the lights they can (the Realm is no longer empty: resident sirena, male and female, go about their day: up and down their own bridge, alone, in pairs or in small groups; out between the guardian statues to their houses and in through the door; into the temple to float and watch the Heart of the Sea a while before going back out; a few float and talk beside the bridges; every sirena's and syokoy's eyes glow).
- **The Sirena leads her down the avenue into the temple.** The temple is **Maguayan's**: the souls she ferried rested there before their last crossing, and it is where the shore and the sea first swore *Kasumpâ akó*. Inside: the pact, why only someone from the shore can mend it ("Why not you?" goes unanswered; she looks up at the dome like someone looking at the window of a house she used to live in), and the quest: three guardians in each of the three seas, nine in all.
- **The Heart of the Sea, Laot** (Tagalog: the deep open sea; the Sirena names it in the temple talk: the ocean's heart, which once lit the whole Realm and now beats slower with every broken promise) floats over its own pedestal just behind the bowl, ringed by large glowing crystals; it glows softly even before any mutya, brighter with each one. Light falls through the dome's windows in slanting shafts.
- **The way to the arches is the vortex in the temple's central bowl**, in front of the Heart of the Sea (`MaguayanPortal`). While it is open, the bowl's floor gives way to a swirling funnel of light; floating in it for a couple of seconds (the swirl quickens) starts the teleport: a beam of light shoots up around her, she fades into its rising sparkles, and when the light has played out the arches (TeleportScene) load. It opens after the temple talk, closes (the bowl's floor back in place) while a mutya waits to be offered, and stays shut after Branch 3.
- **First visit:** only the avenue and the temple can be roamed. **Later visits** (after any island group): the avenue walls drop and the whole city is open.
- **The temple:** coloured glowing crystals light it; the Heart of the Sea floats above the central bowl.
- The arches' dugong talk (`DugongIntro`) still repeats the nine guardians; trim it once the trip to the arches is decided.

1. Arrival. Narration: she recognises the castle from a dream she doesn't remember having (the prologue).
2. The empty windows: the Kataw and the sirena who lived here left as the sea clouded. (In Act II Tatay Jose, the Kataw Elder, says Ajuy is where his people went. **Done.**)
3. The pact and the quest: three seas, nine guardians, nine promises. When all are kept, the breath can return.
4. The dugong returns (*established* lines): at Sirena's call it swims in from behind the diver, circles her twice and settles at her side. The Luzon arch wakes.

### Act III title

**Act III: The Turning of the Tide.** It describes Mindanao (Tambanokano's stopped tides start again), calls back the ocean's-breath motif (in and out), and hints that the story is about to turn toward the final choice.

**Act III's shape (reworked 2026-11-21).** The act follows the water from the hills to the open sea:
- **Laguindingan:** the river wakes. Bulalakaw's spring, the Tubod, is relit from the six stones of *Kasumpâ akó* (the pact, carved by the first fishers): the light runs round the circle into its crystal, which fills and glows. The spring wakes too fast, the ground shakes and the riverbed erupts, and the river is ridden to its mouth with Bulalakaw as a guide, through the geysers, while the quake goes on.
- **Hinatuan:** the tide breathes again. Tambanokano left his tide-hole under the Oracle chasing the Moon and walks the basin, lost: the gongs that once called him home were carried off by floods. The player asks, brings the six gongs back (Sunken Gongs), and when the full Moon rises and he climbs for her, rings them the way the people once did until he sinks home (The Eclipse, 2026-11-27). The turning of the tide happens here, mid-act, and so does Lola's "the sea breathed in".
- **Mati:** the last still deep is flushed. Yúmud waits in the silted trench under Pujada Bay; when the tide pours in she turns white and grows her wings, the act's closing image before Branch 3's dawn at Dahican.

The full design (games, relics, flow) is in `Lalim Level 3 Mindanao Zones, Spirits and Minigames.md`.

---

## The Waterline (*Ang Hangganan*)

A new scene, half above and half below the surface, the same split frame as prologue shots 0A and 0B-2. The prologue says Bathala's gaze "stitched the sky to the waterline"; this is that seam, the one place where land and sea can both see her.

- **Flow:** level exit → Waterline: the opening talk → the circles, each shown in turn → the question card (up until she chooses) → the choice → the closing lines → the teleport light rises round the chosen mutya over its circle, and it settles into her hands → the mutya's lines → the exit portal opens → she is free to swim to the Waterline's own portal (the user's `teleport_2.blend`, under the reef's arch): until then its stones lie scattered round its pedestal on the sand; now they rise and close into a stone ring and the blue swirl opens, turning until she swims through it, which takes her back to Maguayan, where she offers the mutya. After Branch 3 the ending plays in Maguayan once the third is offered.
- **Lighting:** dusk (Luzon), full moon (Visayas), dawn (Mindanao).
- **Who appears (decided 2026-11-14):** only she, her dugong (who never speaks; the narration shows what it does) and the Sirena, who never steps into a circle. No guardian, spirit or person appears or speaks: the shore is only lights and far-off sounds, and the old powers (Amansinaya, the Bakunawa) are things the Sirena tells of or the sky shows.
- **The question card:** once the circles have been shown, the act toast shows (with no title) a line of what's at stake out of the act just finished, then the question on its own line, and **stays up until she chooses**: "Amansinaya's oldest law says the first catch goes back to the sea. You haven't eaten since the storm. What will you do?" (Act I: Amansinaya's *sinaya*, Neguno's Kablay, the ghost nets of Coron) · "The serpent you calmed in Padre Burgos is swallowing the last moon. Will you save it, and how?" (Act II: the moon's song calmed it and it gave her the Pearl of Luminescence, one of the six moons it swallowed; it made peace with her, not with the town) · "Tambanokano's tides breathe again, and someone must carry the sea's breath. Where do you belong?" (Act III: the tide that runs again, nine guardians awake).
- **The future:** in every opening the Sirena tells her the choice won't stay here; the sea keeps a record of it and it shapes what comes after (Branch 3: "it decides how your story ends").
- **Light and water:** from underwater the sky only shows through the surface's window; the water itself takes the sky's colour (violet-blue at dusk, near black under the moon, teal at dawn), and the light rays follow it (golden, a faint shimmer at night, bright at dawn).

### How she chooses (decided: swim-in circles)

Three low stone circles on the sand, built like the moon ritual's circles in Padre Burgos. Each holds **a thing, not a word**: the edge of the deep, a searchlight beam, the shoal circling her own hands. She swims into one and holds still; the rim fills like a slow breath, and then it is done.

To keep the choice **subtle but impactful**:
- All three circles look the same: same stone, same moonlight colour, same size. No text, icons, red/green, or "are you sure?" box.
- **Filming (CinemaShots):** the talks are a medium two-shot (55 mm) of her and the Sirena side by side, with the reef's arch behind them (the Sirena comes to her for each talk). When the circles wake, the camera visits each pedestal with its mutya and its words. After the choice: a cutscene of the teleport light rising round the chosen mutya, then a medium shot as it floats into her hands; after the mutya's lines, a cutscene of the exit portal's full rise. In Maguayan the temple talk's narration is on the Heart of the Sea and the talk a two-shot with the Heart behind them; an offering is filmed on the bowl and her as the mutya settles in, then on the Heart as it answers (it brightens only then).
- **More filming (CinemaShots, LineDirector):** every filmed talk holds a shot at least ~4 s before cutting, so it never flicks back and forth. The Waterline opens on a few seconds of a wide shot of the reef's arch and light rays, held over the opening narration. Maguayan's arrival talk: its narration on a wide shot down the avenue to the temple, the rest a two-shot of her beside the Sirena with the city behind them. The Heart close-ups are low, with the Heart high in the frame. The tutorial talks are a two-shot whenever the Sirena is near. At the arches, later visits' talks are a two-shot (the first keeps its fixed shot for the dugong's entrance). Statue talks in the levels cut within the conversation: the hand-placed three-quarter shot as the base, a low close-up looking up at the speaker on its first and last lines, a shot of her on her lines, and the relic as it appears. A cleansed zone gets a few seconds of a wide shot as the pollution recedes, under the Quest Complete toast.
- Nothing names the leaning, and nothing says right or wrong. No score or sound sting; the only card is the question, up while she chooses.
- Swimming out of a circle before it fills cancels it, so nobody chooses by accident.
- After the choice, **Lola narrates what she did** in one or two lines, and the scene answers quietly (the water clears a little, a light goes out, the shoal swims away). The real weight only lands at the ending.
- Each choice gets one short call-back later in the game: a villager's remark, a guardian's look.

---

## The three branch scenes

In the first two branches every option is something a good person might do. Two keep the pact in different ways, toward the sea or toward the shore; the third breaks it for a reason the player can understand. These leanings exist only in the save data and this document, never on screen.

### Branch 1: The First Catch (after Luzon, dusk)

The shallows are healing. The first shoal in years circles her, and the Sirena tells her the old law (the first catch of a healed sea goes back) and that this catch is hers. A searchlight sweeps the water above: a boat from the town is still searching. She has not eaten since the storm.

| Circle | What's there | Leaning (hidden) |
|---|---|---|
| At the edge of the drop-off, where the reef falls into the deep | the old way: the first catch is never eaten (*sinaya*) | sea |
| Under the searchlight beam from the boat above | the shore is hungry too; she trusts the fishers with the sea's gift | shore |
| On the warm sand, where the shoal circles her hands | she keeps it; it breaks the oldest rule, and in *engkanto* lore eating the spirits' food binds you to them | take |

### Branch 2: The Moon-Eater (after the Visayas, full moon)

The Bakunawa, woken in Padre Burgos, is eating the moon over a sleeping coastal town: unseen, a shadow creeping across the moon's face. The Sirena tells the legend and why it is angry; she has spent two acts cleaning up after that town. The town is only its pier lights and, if she wakes it, the din of pots and gongs across the water.

| Circle | What's there | Leaning (hidden) |
|---|---|---|
| On the rock under the moon's reflection, between the serpent and the moon | she sings to it with the Radiant Conch (Manunubo's ritual) | sea |
| In the shallows by the town's pier lights | she wakes the town, so the people come out and beat their gongs, the old human way to save the moon | shore |
| In the dark, away from both | she lets it take the moon; they poisoned its sea | take |

**Call-back (written 2026-11-27):** the next moon-eater she meets is Tambanokano in Act III. When the full Moon rises in The Eclipse, Lola remembers what she did here, one line per circle (`Level3DialogueScripts.EclipseCallback`).

### Branch 3: Where the Sun First Rises (after Mindanao, dawn)

The tides run again. She comes out of the tunnel from Yúmud's deep (not Tambanokano's hole, since 2026-11-21) onto the edge of the Pacific. All nine promises are kept and the breath comes back, but Amansinaya is too old and faint to carry it (the Sirena says so; Amansinaya doesn't appear). The sea needs a new breath. The Sirena tells her secret. The sun comes up over the Pacific; on Dahican beach, turtle hatchlings run for the water.

| Circle | What's there | Destination |
|---|---|---|
| In the deep centre, where Amansinaya's light rests | she becomes the sea's breath | the guardian |
| Under the path of the sunrise on the water, toward the beach | she goes home | the shore |
| Beside the Sirena | she stays with her | the deep |
| *(secret, see below)* A fourth stone that rises only after she speaks the Sirena's real name, Lucresia (all three keepsakes returned) | she asks the sea to let the Sirena go home too | the secret ending |

---

## The mutya (offerings in Maguayan's temple, decided 2026-11-13)

**What a mutya is.** In Philippine belief a *mutya* (also *mutia*) is a pearl or a charm stone, a small white magical stone that forms inside a living thing and protects whoever keeps it. The best known is the *mutya ng saging*, a pearl that drops from a banana heart at midnight; a crocodile's *mutya* keeps its owner from drowning. The word also means pearl, jewel and beloved (the old song *Mutya ng Pasig*). Sources: Grace Odal-Devora's paper on the word (UP), Tagalog dictionaries, folk-belief collections (*anting-anting*).

**The *Mutya ng Dagat*** (pearl or jewel of the sea): a luminous pearl or sea-stone formed in the deepest trenches or inside an ancient giant clam (*taklobo*). In folklore the water guardians (*Bantay Tubig*), such as the Sirena, the Kataw and Maguayan, protect these jewels. In the game the Bantay Tubig once laid every Mutya ng Dagat they kept in the bowls of Maguayan's temple; the Sirena, a Bantay Tubig herself, names the first one and says the guardians "were meant to keep them".

**How the game uses it.** In the Realm, whatever passes between the shore and the sea leaves a mutya behind, the way a pearl grows around a grain of sand. At the end of each branch scene, what she chose hardens into a mutya in her palm. Back in Maguayan she lays it in one of the temple's three offering bowls: the mutya (the orb model) floats and turns above the bowl, the bowl's light glows in its colour, and the **Heart of the Sea, Laot**, above the temple's central bowl beats brighter. The three mutya are the sea's record of her choices: they are what the ending reads, and the ending plays after the third is offered.

**Every mutya its own colour (2026-11-14):** they float over the circles side by side, so no two look alike (blue pearl, amber gold-hearted pearl, sea-green clouded pearl; silver moonstone, bronze gong stone, red stained pearl; turquoise tide pearl, rose-gold dawn pearl, violet dusk pearl, clear pearl). A taken one is paler and dimmer. The bowls keep their own colours (Luzon sea blue, Visayas moon gold, Mindanao sunrise rose). What the mutya is depends on the circle she chose:

| Bowl | Branch | Sea (kept) | Shore (kept) | Took |
|---|---|---|---|---|
| Left of the temple doors (facing them), **blue** | 1. The First Catch | blue pearl, cool as deep water | gold-hearted pearl, a searchlight seen from below | clouded pearl, warm as the sand |
| Right of the doors, **gold** | 2. The Moon-Eater | moonstone that hums (the song) | gong stone that rings softly | stained pearl, like a moon half eaten |

| Bowl | Branch 3 | Guardian | Home | Deep | Secret |
|---|---|---|---|---|---|
| Inside the doorway (a copy of the outside pedestal), **rose** | Where the Sun First Rises | tide pearl (a slow tide inside) | dawn pearl, rose-gold like Dahican at sunrise | dusk pearl, violet at its heart | clear pearl with a tiny *banca* inside |

- Nothing names a leaning. A mutya from a broken promise keeps its bowl's colour but is paler and dimmer, and the heart brightens less for it ("a heart turning over in its sleep"). Every offering still brightens the heart.
- While a mutya waits, the Sirena's Talk in the temple says which bowl it belongs in. Code: `MutyaOfferings`, `MutyaDialogueScripts`, `OfferingPedestal`, `MutyaOrb`, `HeartOfTheSea`.

## Endings: 27 paths, 7 endings, plus a secret one

**Harmony** = how many of Branches 1 and 2 kept the pact (sea or shore), so 0, 1 or 2. Branch 3 picks the destination.

| | Harmony 2 | Harmony 1 | Harmony 0 (took both times) |
|---|---|---|---|
| **The guardian** | **1. The New Breath**: she becomes the sea's guardian; fishers whistle to her again | **2. The Faded Shrine**: she becomes a god of a half-dead sea and waits, as Amansinaya waited | **7. Silt and Silence** |
| **The shore** | **3. *Kasumpâ*** (true ending): she goes home and keeps the pact; she studies the sea, teaches it, and returns to it every year on the night of the storm | **4. The Shore**: she goes home and finishes her studies; the sea fades to a dream she half believes | **7. Silt and Silence** |
| **The deep** | **5. Daughter of the Deep**: she becomes sea folk and keeps the deep roads beside the Sirena | **6. Lost in *Lalim***: she stays and slowly forgets the land, her name and the boat, like the *engkanto*'s guests | **7. Silt and Silence** |

**7. Silt and Silence** (took both times): whatever she chooses, the pact cannot hold. The gods go out like the light shafts in the prologue, and the ocean dies. This is the dead-ocean ending.

Path count: 4 + 4 + 4 + 4 + 4 + 4 + 3 = 27.

### Secret ending: 8. What the Sea Gives Back (*Ang Ibinabalik ng Dagat*)

**Decided (2026-11-12): three keepsakes, not an unexplained circle.** The secret ending is earned by giving the Sirena back three things from her human life, one per island group. Each is optional, off the main path, found with Spirit Sense, and given back to her in the Realm of Maguayan on the next visit (each return plays a short talk where she remembers a little more):

| Island group | Where | Keepsake | What it gives back |
|---|---|---|---|
| Luzon | Coron (Neguno's ghost nets) | Her old **dive slate**, tangled in a net. The handwriting matches the faded labels on the water sampling kit; her name is worn away except the first letter, L. | Her hand: she used to write everything down |
| Visayas | Ajuy (the Kataw village) | A **photograph** the Kataw kept sealed in a jar: a young woman on a *banca* off Bani beside a young fisherman. "Bani, 1985" on the back. (It may be Kapitan Ariston's *lolo*, who thanked the waves every voyage.) | Her past: someone on the shore loved her |
| Mindanao | Mati (Yúmud's deep, moved from Hinatuan 2026-11-21) | **Her name: Lucresia.** Yúmud watches everything that enters her deep. The Sirena came there once, long ago, still human enough to say it. Spirit Sense finds the echo of the name; Yúmud gives it back. | Herself |

- **In Branch 3:** a player who returned all three can speak her real name, Lucresia. The narration explains what happens: she flinches "as if someone had called her from the shore", and a fourth stone rises beside her. Nothing appears without a reason; the player earned it and understands it.
- **What happens:** she gives the breath back and asks the sea to let the Sirena go home. The Sirena walks up Dahican beach at dawn, human again, as Lucresia, and old, because decades have passed for her.
- **Override:** if she took both times (Silt and Silence), the sea is too far gone to give anything back, and the secret is not offered.
- **Replaces** the earlier rule (one sea and one shore choice in Branches 1–2). Code still to change: `BranchChoices.SecretAvailable`, a keepsake flag per region in the save, the hidden pickups, the hub talks.

**Her yearning, hinted once per stage (to write):**
- Tutorial: when the player asks about going home, she watches the light at the surface a moment too long.
- Branch 1, at the searchlight: "They'll keep looking longer than you think."
- Hub after Luzon: "Is the sun still that hot up there? I can't remember anymore."
- Branch 2, at the town's pier: "I used to sit on a pier like that and watch the boats come in."
- Hub after the Visayas: she is humming a song from the land and stops when the player arrives.
- Each returned keepsake goes one step deeper; Branch 3's "Some mornings. Not this one." is the payoff.

## Lola in every ending

*Lola* means grandmother. In every ending the narrator is a grandmother telling the story to children, and the children call her *Lola*. Who she is changes with the ending, so the twist holds true in all eight:

| Ending | Who Lola is | The reveal |
|---|---|---|
| 1. The New Breath | The sea itself. The fishers' children call the sea *Lola*, grandmother, when they whistle before casting. | A child on a *banca* whistles and says "*Salamat*, *Lola*." The narration's last line is the sea answering: "You're welcome, *apo*. I remember being you." |
| 2. The Faded Shrine | The forgotten guardian of a half-dead sea, a *lola* no one visits. | She looks at the far shore lights, the way Amansinaya once did, and wonders who's next: who will be the one to hear her, and come down, and save the sea this time? |
| 3. *Kasumpâ* | An old marine biologist, telling her *apo* and a class of schoolchildren on the shore. | A child asks how she knows all this. *Lola* sets an old water sampling kit and a glowing conch on the table. |
| 4. The Shore | A retired scientist telling her *apo* a bedtime story. | "It's just a story, *apo*." Then she taps the window frame twice and murmurs "*Salamat po*." |
| 5. Daughter of the Deep | An old sirena whom the Kataw children of Ajuy call *Lola*. | In the middle of the song she sings them, "she" becomes "I". |
| 6. Lost in *Lalim* | An old sirena who has forgotten her own name; the Kataw children still call her *Lola*. | She tells the story of "a girl" and cannot say why it makes her cry. |
| 7. Silt and Silence | A grandmother on a grey shore. | Her *apo*, who has never seen a fish, asks, "*Lola*, what's a reef?" |
| 8. What the Sea Gives Back | One of two *lolas* on the shore. | "Which one of you was the girl?" She smiles. "I was." |

How the twist stays hidden until then: see `style/narration.md`.
