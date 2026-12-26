<!-- 261206_code -->
<!-- 261207_documentation -->

# The Vampire and his Dog: Changelog

Newest first. Each entry points to the making-of chapters that tell the story; the full list is in the [making-of index](https://github.com/ShovelchickGames/Dungine/blob/development/docs/making-of/0.2.2/README.md).

## Version 0.2.4.0 (Dungine: Aragorn), in development

> Started 2026-12-07 with the version raised to 0.2.4.0 in `src/TheVampireAndHisDog.csproj`, `src/app.manifest` and `src/ProjectInfo.cs`. Items are done one at a time and each is checked on screen before the next; see the [roadmap](ROADMAP.md) for the plan and the [release notes](rn/rn0.2.md).

### Planned, in order

1. Walls block torchlight, and torches light Darkness cells.
2. The old Elevator cells on existing floors become Light Source or are removed.
3. The map editor's level list scrolls when there are more floors than fit.
4. An on-screen pass over the unchecked 0.2.3 work (editor colours, legend, signs, torches, Design Mode corner click, CLOSE button), fixing what is wrong.
5. The map editor saves floors to `src/AppData/` so a publish does not overwrite them.

## Version 0.2.3.0 (first iteration, closed 2026-12-07)

> Started 2026-12-06 as version 0.1.0.0 from *TheLight* 0.1.0.0; the version became 0.2.3.0 on 2026-12-07. See the [release notes](rn/rn0.2.md). The build had no warnings and 296 tests passed on 2026-12-07; none of the new screens has been confirmed on screen by the assistant who built them, and [Known issues](KNOWN-ISSUES.md) lists what is unchecked.

### Added

- **Started from *TheLight* 0.1.0.0** (engine, card sets, keywords, Magic-style combat, Shards, the Shovelchick Games → Powered by Dungine intro, the title screen buttons, the exit and forfeit questions, and the babble and formant voice engines with `Voices.json`), renamed The Vampire and his Dog, with "THE / VAMPIRE / AND HIS DOG" on the title screen (chapter 001).
- **Intro and dungeon intro placeholders.** New Game shows an INTRO PLACEHOLDER screen before the town; the town's well shows a DUNGEON INTRO PLACEHOLDER screen; each has a [CONTINUE] button (chapter 004).
- **The dungeon crawler**, the first of the game's styles: a first-person view of a grid dungeon drawn in perspective, with the party's portraits (Count Vorhees and Jeffery), a compass, a message log, and movement by keys and gamepad (chapter 005). The walls are textured stone that follows the perspective (chapters 006, 010 and 011), and walls, doors and one-way doors are drawn on the edges between cells.
- **Dungeon floors.** A floor file format with walls, doors, one-way doors, warps and marks (chapter 007) and all ten floors of the dungeon design, "The Undercroft" (chapters 009, 010 and 021). The party walks them cell by cell; stepping onto a down or up stair loads the floor below or above and puts the party on the matching stair, and the up stair of Floor 1 leads back to the town (chapter 022). Floors 6 and 9 have no up stair, so the party arrives at the floor's start.
- **A debug map.** With `debug.mode` on, a top-down map of the level shows the party's cell and the way it faces (chapter 008).
- **Design Mode and the Dungeon Crawler Map Editor.** An empty `design.mode` file in the runtime `AppData/` folder turns on Design Mode (chapter 012). In it, a click in the upper-left corner of the dungeon view (40 design pixels, `editorCorner`) opens the editor, and its CLOSE button returns to the dungeon on the same floor and square, asking first about unsaved edits (chapter 024). The editor:
  - shows a 32×32 grid as tall as the window, with each floor centred on it, the floors of `AppData/DungeonCrawler/DungeonMap/` in a two-column "LEVEL #" list with "+" (insert a blank 20×20 floor below) and "-" (remove), each asking first, SAVE above a legend of the map's colours and icons, and a cell's details to the right of the grid on hover (chapters 013 to 015, 019 and 020);
  - lets a click on a cell set its options: four kinds of door (visible or hidden, two-way or one-way) on each side, stairs, light source, darkness, magic seal, inaccessible, pit, chute, rotator, message, comment, key, combat (with a drop-down of RANDOM and every mob) and special event, and teleporter start and end (chapters 016 and 023);
  - draws the grid as specified: off-white, black walls with 2-pixel outer walls, doors with arrows, a tile and symbol for each kind of cell (chapters 017 and 019), a 2-pixel dark green line from a selected teleporter to the other end, and a wall sign or signpost for a message (chapter 021);
  - saves floors to the runtime `AppData/` folder only; edited floors must be copied back to `src/AppData/DungeonCrawler/DungeonMap/` to keep them.
- **Messages in the dungeon.** A cell's message shows as a sign on its first wall (north, east, south, west) or a signpost in a cell with no wall, and goes to the log when the party steps in (chapter 022). The board is painted as old wood (grain, knots, plank gaps, scratches, a crack, weathering, bolts) with the message written on it, sized to fit up to five lines of fourteen letters (chapter `023-worn-wood-signs`).
- **Light sources and torches.** The editor's ELEVATOR option became LIGHT SOURCE with N, E, S and W tick boxes, any number together, saved as `torches` (such as `"NE"`) in a cell's `notes`. The editor draws a small torch on each ticked side; the crawler hangs a painted torch (iron plate, wooden handle with bands, pitch-wrapped head, flame and glow) on each of those walls (chapter 025).
- **Flickering torches and torchlight.** Each torch's flame changes height and lean about 15 times a second, each on its own time; torches add a warm glow to their wall and a warm brightening, fading to nothing three cells away, to nearby walls, doors, floor and ceiling (chapter 026).

### Changed

- **Title screen buttons** are NEW GAME (which was Play), LOAD GAME (new, a placeholder that does nothing yet), SETTINGS and QUIT. Deckbuilder is off the menu (chapter 002).
- **Count Vorhees is the player** instead of Lady Light. He is purple and white and plays a 40-card Purple and White deck from Unlimited (chapter 003).
- **AppData folders reorganised.** Characters are under `Actor/` (`Boss/`, `Everwoven/`, `Mob/`); the dungeon crawler is under `DungeonCrawler/` (`UI/DungeonCrawlerUI.json`, `MapEditor/DungeonCrawlerMapEditor.json`, `DungeonMap/Floor<NN>.json`, `Asset/StoneWall.png` and `Town/`). `Card/Library.json` lists `Actor/Mob` (chapter 018).
- **The town's well always starts the dungeon**, in Design Mode too (before, Design Mode sent it straight to the editor; chapter 024).
- **The dungeon's six movement buttons are gone**; the party moves by keys and gamepad (chapter 008).
- **Going from the dungeon to the town** now switches the window's shape (chapter 022).
- **Version** 0.2.3.0, in `src/TheVampireAndHisDog.csproj`, `src/app.manifest` and `src/ProjectInfo.cs`.

### Removed

- **The Collection screen** and its button, data and tests (chapter 002).
- **The simple dungeon map type** and the Undercroft map file, which the floors replaced (chapter 009).
- **The elevator option in the map editor.** Elevator cells (`E`) are still in the floor files and still load and draw in the editor, but the editor no longer offers them (chapter 025).

---
