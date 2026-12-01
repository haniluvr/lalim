# LALIM Story Bible

Reference for rewriting the game's dialogue and narration from the intro cutscene to the end. Check it before writing any line (book-bible rule: read first, flag contradictions, never change established facts without approval).

| File | What's in it |
|---|---|
| [plot-outline.md](plot-outline.md) | The pact, Sirena's quest and secret, scene order, Act III title, where the branch scenes go, the 3 branch scenes, the 7 endings, the Lola reveal |
| [style/narration.md](style/narration.md) | The narration template (`isNarration`), rules that keep the twist hidden, Lola's voice, a voice for every character |
| [world/lore-research.md](world/lore-research.md) | Philippine sea myths and places behind each character, with sources |
| [continuity-check.md](continuity-check.md) | Contradictions and gaps found in the current lines |
| [characters/](characters/) | One file per named character (the crew, the Kataw, the Sirena, the nine guardians, the syokoy): look, voice, background, scenes, portrait; renames are noted at the top |

## Where the lines live in the project

| Part | Source of the lines |
|---|---|
| Intro cutscene | `INTRO_CUTSCENE_SHOT_LIST.md` (Dialogue Script) and the director fields in `Scenes/Cutscene/01_Cutscene.unity` |
| Tutorial | `Assets/Lalim/Scripts/Tutorial/TutorialScript.cs` (coach lines + `Waking`, `Meeting`, `KitGift`, `Farewell`, `FollowMe`) |
| Hub / Sirena | `Assets/Lalim/Scripts/Mechanics/Quest/SirenaDialogueScripts.cs` (copied onto `SirenaGuide` in the scene) |
| Level 1 | `Assets/Lalim/Scripts/Mechanics/Quest/Level1DialogueScripts.cs` |
| Level 2 | `Assets/Lalim/Scripts/Mechanics/Quest/Level2DialogueScripts.cs` (header says placeholder), plus Kataw villager barks in `Mechanics/KatawVillager.cs` |
| Level 3 | `Assets/Lalim/Scripts/Mechanics/Quest/Level3DialogueScripts.cs` (draft) |

The scene builders copy these scripts onto each statue router and guide **only when the scene's list is empty** (`EditorFillIfEmpty`). Rewritten lines will need those scene lists cleared or refilled before they show up in the game.
