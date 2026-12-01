# The Sirena (Lucresia)

*The player's guide. Her human name, **Lucresia**, was decided 2026-11-20. "Sirena" is also the name of her kind: see the end of this file.*

- **Physical description:** a long dark tail, a face "almost a woman's", and two glowing green eyes (`PF_Sirena`).
- **Personality traits:** gentle, patient, a little wry ("You're breathing seawater, and that's the part you can't believe?"). Hides her sadness and slips into human habits.
- **Speech patterns:** warm and plain. Calls the player "{player}", later "*kapatid*".
- **Background:** keeps the deep roads, the paths that join every sea of the islands. Her secret is that she was human: Lucresia, a diver decades ago and the last one the sea called. She chose to stay and became sea folk, and after that she could no longer speak for the shore, so the pact stayed broken. The water sampling kit was hers ("Someone left it on this reef a long time ago").
- **Relationships:**
  - She is the player's guide and teacher.
  - The dugong is her friend; she calls it to the player.
  - The Kataw grandmothers were her old neighbours in the Realm of Maguayan.
  - The young fisherman in the 1985 photograph off Bani loved her (it may be Kapitan Ariston's *lolo*).
  - Yúmud kept her name.
  - She speaks of Amansinaya and explains why Amansinaya took the player.
- **Arc:**
  - **Tutorial:** she finds the player on the grey seabed, explains the sea's breath and Amansinaya, teaches her to move, and leads her to the Realm.
  - **The Realm of Maguayan:** she explains the pact and the quest. "Why not you?" goes unanswered.
  - **Branch scenes:** she tells each legend and never steps into a circle.
  - **Branch 3:** she reveals her secret.
  - **Ending 8:** if the player speaks the name Lucresia, the sea lets her go home. She walks up Dahican beach at dawn as Lucresia, human and old, and she is one of the two *lolas* on the shore.
- **Gifts:**
  - The Water Sampling Kit (`KitGift`).
  - The dugong, through Tidebond and Seagrass Mend.
  - What she teaches in the tutorial: swimming, Surge and Riptide.
- **Her yearning, hinted once per stage:** she watches the surface light too long; "They'll keep looking longer than you think"; "Is the sun still that hot up there?"; the pier in Branch 2; humming a song from the land; and "Some mornings. Not this one." (full list in the plot outline).
- **Keepsakes (secret ending):**
  - Her dive slate, in Neguno's ghost nets. Her name is worn away except the first letter, L.
  - The 1985 photograph, kept by the Kataw.
  - Her name, Lucresia, which Yúmud gives back from her deep in Mati.
- **Scenes appeared in:**
  - Tutorial: Meeting, the lessons as a coach, KitGift, Farewell, FollowMe.
  - The Realm of Maguayan: Arrival, the temple talk, the mutya offerings, the returns after each island group.
  - The arches: the dugong talk.
  - The Waterline, in all three branches.
  - Ending 8.
- **Dialogue portrait:** `sirena.png`.
- **Lines:**
  - `TutorialScript.cs`: `Meeting`, `KitGift`, `Farewell`, `FollowMe`, and the coach lines (`SirenaCoachUI.Say`).
  - `SirenaDialogueScripts.cs`: `Arrival`, `TempleTalk`, `Greeting`, `DugongIntro`, `LuzonCleared`, `VisayasCleared`. These are also copied onto `PF_Sirena`.
  - `MutyaDialogueScripts.cs`.
  - `BranchSceneScripts.cs`.

## Sirena as a kind of sea folk

- **Folklore:** the Spanish-derived name replaced many local ones. In Bikol and parts of the Visayas she is the *magindara*, either a guardian of fishermen or a "sea aswang". Merfolk keep human guests in bright homes under the sea, and the guests do not drown. This is why the player can breathe (lore research).
- **In the game:** other sirena still live in the Realm of Maguayan with the syokoy, going about their day (`MaguayanResidentsBuilder`; they also float in the Credits scene). Every sirena's eyes glow. They don't speak, and they have no portraits.
- **Rank:** the lore says the Kataw rank above the sirena and the syokoy. The game doesn't use this.
