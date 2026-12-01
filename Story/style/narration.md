# Narration and Voice Rules

## The narration template (same as the cutscene)

Every narration line is an ordinary `DialogueLine` with `isNarration = true` and no `speakerName`. The dialogue system already draws it in the cutscene's narration look: no box or name, large white text over a long soft shadow, and the white ▼ when it has finished typing (`DialogueManager`, "Narration look"). So narration can sit **in the middle of any conversation**, in any scene, with no new UI.

In code, next to the existing `N()` and `P()` helpers, add one:

```csharp
private static DialogueLine L(string text) => new DialogueLine { text = text, isNarration = true }; // Lola
```

## Who the narrator is (the twist)

- The narrator is **Lola**, the player in old age. The player must not be able to work that out before the ending.
- **Write narration in the third person, past tense, all game long**: "she", "{player}", never "I" or "my". A storyteller telling a tale about a girl.
- The only time narration says "I" is the ending's reveal line.
- **`INTRO_01_01` (changed 2026-11-12).** The old line ("I was young then, sailing home. I did not yet know the sea had begun to call my name.") gave the twist away two shots before the sea whispers her name. It now reads: "That year, a young woman sailed home across these waters. She did not know the sea had already begun to call her name."
- **"She" all game long (decided).** Narration calls the player "she" and uses "{player}" where a name reads better. Characters in dialogue may still avoid gendered words, as the intro does with *anak*.

## Philippine-language words are italic

Every Tagalog, Visayan or other Philippine-language word or phrase is written in italics: in this bible with `*…*`, and in game lines with TextMeshPro tags, `<i>salamat po</i>`. That covers single words (*anak*, *lola*, *apo*, *banca*, *pawikan*, *pagi*, *taklobo*, *sinaya*), phrases (*Kasumpâ akó*, *Salamat po*), and nicknames used as words (*Tatay*, *Nanay*, *Kapitan*, *Lolo Kataw*).

Not italic: proper names of people, gods and places (Amansinaya, Bakunawa, Maguayan, Bani), and the player's name. English loanwords in Filipino speech stay plain.
- Lola may hint as storytellers do ("She would remember that sound for the rest of her life"), but no more than once an act.

## When to use narration

| Use it for | Example |
|---|---|
| Opening a scene (1–2 lines): place, light, how she feels | *"Coron's water was clear enough to count the scales on a fish, and still something in it made her skin crawl."* |
| A beat between lines, where a visual novel would describe a look or a silence | *"Neguno said nothing for a long time. Somewhere above, a boat engine passed and faded."* |
| What the camera cannot show: memory, the sea's breath, what she doesn't say | *"She thought of Kapitan Ariston's hand on the rail. Salamat po."* |
| Closing a scene (1 line) | *"Behind her, the shallows breathed out."* |

Don't use it for:
- Repeating what a character just said or what is plainly on screen.
- Controls, tutorials or quest instructions (those stay with the characters and the HUD).
- More than **three narration lines in a row** outside cutscenes and branch scenes.

## Lola's voice

- Warm, plain, a little dry. Short sentences mixed with one longer one.
- Concrete and physical: sand, cold, light, taste, the weight of water. No abstract nouns piled up.
- Filipino words where a Filipino grandmother would use them (*salamat po, anak, pawikan, banca*), unexplained when the context makes them clear.
- She does not explain the myths like a textbook. She tells them like family stories.
- Each line under about **170 characters** (the existing dialogue-box limit on phones).

## Character voices (keep them distinct)

The current scripts give almost every spirit the same habits: "little diver" (Amansinaya, the Kataw, Tambanokano), "Do you feel it?" (Amansinaya twice, Yúmud), "Take this… Keep it close", and closings that all end with "Go, {player}." The rewrite gives each speaker a fingerprint:

| Speaker | Voice | Calls the player |
|---|---|---|
| Lola (narration) | Warm storyteller, third person, past tense | "she", "{player}" |
| {player} | Curious, scientific, a little stubborn; notices species, pH and temperature like a student; gets braver over the game | — |
| Sirena | Gentle, patient, hides sadness; sometimes slips into human habits | "{player}", later "kapatid" |
| Amansinaya | Old, tired, motherly; talks in tides and breath; the voice from the storm | "child of the shore" |
| Haik | A navigator: sky, stars, bearings, true and false courses | "traveller" |
| Neguno | Stern, tests people, talks in judgments and stories | "child of the land" |
| Manunubo | Soft, few words, formless; talks in light and moonlight | "little light" |
| Tatay Jose (the Kataw Elder) | A village grandfather (old, bearded): practical, proud of his people; their grandmothers lived in the Realm of Maguayan | "*apo*" |
| Kataw teachers | Each with one habit: Roderick brisk, Camila sharp-eyed, Nanay Emcy slow; Enriko, the youngest, watches the test pool | varies |
| Bakunawa | Grand, bitter, wounded rather than evil | "little one" (contempt, softening later) |
| Bulalakaw | Wary, clipped, threatening | "surface-child" |
| Yúmud | Still, watchful, very few words | (by name, rarely) |
| Tambanokano | Sleepy, huge, slow, ancient humour | "little crab" |

## Writing pass order (for the rewrite step)

1. Draft against the story bible (book-bible / novel-writing skills).
2. Copy-editing pass: tighten every line, keep the 170-character limit.
3. Humanizer pass: strip AI tells (staged contrasts, forced triads, dashes everywhere, stock phrases, every line ending on a neat closer).
4. Proofread pass: grammar, spelling, Filipino diacritics (*Kasumpâ*, *Yúmud*).
