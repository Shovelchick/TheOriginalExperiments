<!-- 261205_code -->
<!-- 261205_documentation -->

# 035: What carries forward

- **Date:** 2026-12-05
- **Status:** Done
- **Area:** docs

## The goal

Say what *TheMonk*, the next game in the series, should take from *Queen of the Darkness*, and what it should leave behind. Nothing about *TheMonk*'s own story, characters or cards is decided here.

## What carries forward

**Code and engine**

- The scene system (`IScene`, `SceneFlow`), with the studio logo, title, board and Collection as scenes, each named in `Game/Flow.json`.
- The question system (`Game/Flow.json` names each screen's question, `Game/Dialog.json` says what yes does), and the `AppData` loader with its strict, file-naming errors.
- The keyword system: `Card/Keywords.json` holds the names, colours, costs and reminder texts; `Rules/Keywords.cs` says which keywords the game does, and a keyword that is not done is refused at load.
- Combat in `Rules/Match.cs`: lanes (attacker slot against defender slot), the two-way combat, tired creatures that cannot block, and the strike order of Quickstrike and Doublestrike. The rules are switches in `Rules/Rules.json`.
- `PlayerPreferences` (`src/Data/PlayerPreferences.cs`), which saves a player's choice in a file in the application-data folder and reads it back with defaults.
- The Collection (`src/Scenes/CollectionScene.cs`), a free-size window (`FreeWindow` in `IScene`), and the window limits, which can hold a shape or not.
- The pak and first-run unpack, and the tests, which run without a window.

**Data formats and conventions**

- Everything that defines the game is in `src/AppData/`, as JSON where it is data. List new files in `src/AppData/README.md`.
- Sets in `Set/<Name>/<Name>.json` with a name, a four-character code and cards with ids `CODE-Card_Name`. A card name is one card in every set; the loader checks that same-named cards agree.
- Characters in `Everwoven/<Name>/` and monsters in `Mob/<Type>/`. The main characters of Vielloom are the Everwoven.
- Each new screen has its own folder of settings, such as `Game/Collection/` and `Game/StudioLogo/`.
- The series conventions in [`agents/Dungine-Series-Conventions.md`](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.2.0-QueenOfTheDarkness/agents/Dungine-Series-Conventions.md), with the agent files routed from [`AGENT.md`](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.2.0-QueenOfTheDarkness/AGENT.md).

**Lessons**

- The on-screen check is the step that gets skipped. The on-screen checks for chapters 023 to 033 are still owed: they were checked by tests, by reading the code and by still images, not by watching play. Put the on-screen check in the plan for every iteration, not only the last.
- Two sources of the same word drift apart. The `Actor` folder, the agent files and the documents all said different things for a day. Search every file for a renamed word before calling a rename done.
- Keep a mapping honest about its uncertainty. The keywords were applied only where a card's match was certain, and the uncertain groups are listed for the owner; an uncertain match shows as one of its candidates, not as a fact.
- Do not describe files that are not in the repository. Two alphabetical mapping lists were described in chapter 032 and then removed; the docs now say so.

## What to leave behind

- The Rows button, which was added and taken off again.
- The Dungine video and the old Shovelchick Games intro in the source. They are kept for later and are not in the flow.
- The placeholder set icons of The Rogue and The Dragon, and the empty picture windows of their cards and the mobs' cards, until the owner replaces them.
- The destroyed count, always 0, until it has a mechanic.
- The computer's interrupts, which it discards instead of casting.
- The Close button ending a match without a question, unless the owner wants it to ask.
- The `NETSDK1244` warning from `IncludeAllContentForSelfExtract`, until the publish mode is decided.

## Verification

Written from the repository as it stands after chapter 034. The build and the 117 tests were run on macOS before this chapter; nothing was published from this chapter, and the game has not been played on screen since the keyword and Collection changes.

## What's next

*TheMonk*, once the owner says it starts, and sets its story, characters, opponents, colours and mechanics.
