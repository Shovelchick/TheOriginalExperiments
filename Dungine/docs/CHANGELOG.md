<!-- 261206_code -->
<!-- 261207_documentation -->

# Dungine: Changelog

Newest first. Each entry points to the making-of chapters that tell the story; the full list is in the [making-of index](making-of/README.md).

## Version 0.3.0.0, in development

> Started 2026-12-07 in the `Dungine-0.2.3` repository from a copy of *TheVampireAndHisDog*; it was numbered 0.2.3.0 at first and became 0.3.0.0 on 2026-12-07, in `src/Dungine.csproj`, `src/app.manifest` and `src/ProjectInfo.cs`. Items are done one at a time and each is checked on screen before the next; see the [roadmap](ROADMAP.md) for the plan and the [release notes](rn/rn0.3.md).

### Added

- The map editor's floor list scrolls when the floors do not all fit (more than 24): the mouse wheel over the list, or its scroll bar. The floor on the grid stays in view when floors are inserted or removed ([chapter 037](making-of/0.2.3/037-a-scrolling-floor-list.md)).
- A blank 24×24 floor 1 is made and saved when the dungeon starts without one; its name and size are `blankFloor` in `DungeonCrawlerUI.json` ([chapter 032](making-of/0.2.3/032-a-blank-first-floor.md)).

### Changed

- The project is named Dungine in code and files too: `Dungine.slnx`, `src/Dungine.csproj`, the `Dungine` namespace and executable, and `tests/Dungine.Tests/`. Preferences stay in the `TheVampireAndHisDog` folder ([0.3.0 chapter 002](making-of/0.3.0/002-the-code-is-named-dungine.md)).
- Doors in the dungeon are doorways: an arch of dressed stone in the wall round a plank door with iron strap hinges and a ring, tinted and lit like the walls (`doorColor`, `doorIronColor` and `doorFrameColor`; [chapter 039](making-of/0.2.3/039-real-doors.md)).
- A torch on a side wall is turned toward the party, and stands at the further end when the wall also has a sign (chapter 039).
- A sign's plank gaps, crack and scratches keep clear of its words (chapter 039).
- The map editor saves floors to `src/AppData/DungeonCrawler/DungeonMap/`, and the dungeon plays them from there, whenever the game runs from a build or publish inside the source tree; otherwise it uses its own `AppData/` and says so ([chapter 040](making-of/0.2.3/040-floors-in-the-source.md)).
- The title screen's menu buttons are in the standard UI font ([chapter 036](making-of/0.2.3/036-standard-font-buttons.md)).
- The "+" and "-" of the editor's floor list are narrower, so the floor names can be read ([chapter 037](making-of/0.2.3/037-a-scrolling-floor-list.md)).
- A floor can be at most 24×24 (`maxFloorSize` in `DungeonCrawler/Dungeon.json`), and the map editor's grid is that size ([chapter 035](making-of/0.2.3/035-floors-up-to-24.md)).
- The map editor opens in a 1440×920 window (`windowWidth` and `windowHeight` in its settings) that cannot be resized; closing it puts the window back as it was (chapters [033](making-of/0.2.3/033-the-editors-window.md) and [034](making-of/0.2.3/034-a-fixed-editor-window.md)).
- Walls, doors and rock block torchlight; Darkness cells, and signs and signposts in them, show only what torches light; the floor and ceiling are drawn cell by cell ([chapter 028](making-of/0.2.3/028-aragorn-starts.md)).
- The version is 0.3.0.0 ([0.3.0 chapter 001](making-of/0.3.0/001-version-0-3-0.md)).
- The title screen shows "Dungine v0.3.0" as one centred line of text in the standard UI font, in place of the title images, and the window's title bar reads "Dungine 0.3.0" (chapters [029](making-of/0.2.3/029-title-screen.md) and [031](making-of/0.2.3/031-plain-title.md)).

### Fixed

- A sign and a torch on the same wall no longer overlap: the sign moves aside, shrinking if it must ([chapter 038](making-of/0.2.3/038-the-on-screen-pass.md)).
- The editor shows a floor's outside walls: they were black against the black window, and the grid now has an off-white border (chapter 038).
- The LIGHT SOURCE tick boxes have their own line, so their N, E, S and W can be read (chapter 038).

### Removed

- The ten floors carried over from the first iteration.
- Elevators: the elevator cells on floors 1 to 9 are ordinary floor, and the `E` cell kind is gone from the floor format and the map editor ([chapter 030](making-of/0.2.3/030-no-more-elevators.md)).

### Planned, in order

Done: walls block torchlight and torches light Darkness cells (confirmed on screen by the owner), the old Elevator cells are removed, the floor list scrolls, the unchecked 0.2.3 work has had its on-screen pass, and the editor saves floors to `src/AppData/`. All five planned items are done.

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
