<!-- 261206_code -->
<!-- 261207_documentation -->

# The Vampire and his Dog: Version 0.2 release notes

The notes for the 0.2 versions: 0.2.3 (the first iteration, closed 2026-12-07) and, after it, 0.2.4, *Dungine: Aragorn*, which is in development.

## Version 0.2.3.0 (closed 2026-12-07)

This iteration set the game up from *TheLight* and built the first game style, a dungeon crawler, with the tools to make its floors. It began as version 0.1.0.0 and became 0.2.3.0 when it closed.

### Where it starts

*The Vampire and his Dog* is game 8 in the Dungine series. It starts from *TheLight* 0.1.0.0 and keeps:

- the engine in `src/`, and the card sets, rarities, card types and colours in `src/AppData/`;
- the twelve keywords with their names and rules: Formation, Quickstrike, Aerial, Ward, Overrun, Revive, Alert, Guardian, Intercept, Swift, Lifedrain and Doublestrike;
- Magic-style combat with Shards;
- the Shovelchick Games logo sliding into "Powered by Dungine";
- the title screen's row of buttons, the question before quitting, and the question to forfeit when a match's window is closed;
- the babble and formant voice engines, with `Game/Voices.json` and `Game/Pronunciations.json`.

The Everwoven are still the main characters of Vielloom, and the game still spans many genres.

### What is new

- **The name.** The project, solution, namespace, window title and preferences folder are The Vampire and his Dog (`TheVampireAndHisDog` in code). The title screen reads "THE / VAMPIRE / AND HIS DOG" under VEIL / LOOM.
- **The title screen buttons** are NEW GAME, LOAD GAME, SETTINGS and QUIT. New Game shows an intro placeholder and then the town; Load Game and Settings do nothing yet.
- **Count Vorhees**, purple and white, is the player, with a 40-card Purple and White deck from Unlimited. Lady Light stays in the data but is not in a match.
- **The dungeon crawler.** The town's well leads, through a placeholder intro, to a first-person, grid-based dungeon: ten floors of 20×20 cells with textured stone walls, doors, one-way doors and stairs. The party (Count Vorhees and Jeffery) walks it cell by cell with the keys or a gamepad; stairs take it between floors, and the up stair of Floor 1 leads back to the town. Messages on cells appear as worn wooden signs on a wall, or on a signpost, and in the log. Cells can have torches on their walls, with flickering flames that light the walls, floor and ceiling nearby.
- **Design Mode and the Dungeon Crawler Map Editor.** With an empty `design.mode` file in the runtime `AppData/` folder, a click in the upper-left corner of the dungeon view opens an editor for the floors: a 32×32 grid, a list of floors you can insert, remove, load and save, a legend, and options for every cell (doors, stairs, light sources, pits, rotators, messages, keys, combats, teleporters and more). Its CLOSE button returns to the game.
- **AppData folders** were reorganised: characters under `Actor/`, the dungeon crawler under `DungeonCrawler/`.

### What was removed

- The Collection screen and its button. Deckbuilder is off the menu.
- The editor's elevator option (elevator cells remain in the floors).

### What is not done

- The game's own story, characters and mechanics. *TheLight*'s town and opponents stand in for now, and the town does not lead to a match.
- Most of what a dungeon cell can hold does nothing in the crawler yet: elevators, pits, chutes, turn tables, warps, keys, seals, hidden doors (they act as ordinary doors), combats and special events. The editor can set them and saves them in the floor files.
- Saving the game, Load Game and Settings.
- Checks on screen: see [Known issues](../KNOWN-ISSUES.md).

The full story is in the [making-of](https://github.com/ShovelchickGames/Dungine/blob/development/docs/making-of/0.2.2/README.md), starting with [chapter 001](https://github.com/ShovelchickGames/Dungine/blob/development/docs/making-of/0.2.2/001-setup.md); the list of changes is in the [changelog](../CHANGELOG.md).

## Version 0.2.4.0, Dungine: Aragorn (in development)

Started 2026-12-07; the version is 0.2.4.0. Nothing else is done yet. Planned, in order, each checked on screen before the next: walls that block torchlight and torches that light Darkness cells; converting or removing the old Elevator cells; a scrolling level list in the map editor; an on-screen pass over the unchecked 0.2.3 work; and an editor that saves floors to `src/AppData/`. More is in the [roadmap](../ROADMAP.md). These notes grow as the iteration goes on.
