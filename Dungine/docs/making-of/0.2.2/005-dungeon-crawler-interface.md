<!-- 261206_code -->
<!-- 261206_documentation -->

# 005: The dungeon crawler's first interface

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** gameplay, UI

## The goal

The game will have several styles of play, and the owner asked for the first: a dungeon crawler in the manner of the classic first-person, grid-based games. This chapter makes a basic interface for it, shown when [CONTINUE] is pressed on the DUNGEON INTRO PLACEHOLDER screen. The card board keeps its place in the code for later.

## What we did

- **Data first.** `AppData/Dungeon/Dungeon.json` sets the whole screen in design pixels of a 1280×720 area that scales to the window: the view, the message log, the party, the compass box, the movement pad, all colours and words, and the keys. `AppData/Dungeon/Maps/Undercroft.json` is the first map, a 15×11 maze (`#` wall, `.` floor) with a name, an arrival message and a start.
- **Rules** (`src/Rules/Dungeon.cs`): `DungeonMapFile` checks a map (a rectangle of walls and floors, starting on a floor); `DungeonMap` answers whether a cell is a wall; `DungeonPosition` steps forward, back and sideways, turns a quarter turn, and is stopped by walls.
- **The view** (`src/Scenes/DungeonViewGeometry.cs`): works out, from numbers only, the walls, floor and ceiling the party sees up to four cells ahead, in perspective, furthest first, with each piece fading towards the fog colour with distance.
- **The screen** (`src/Scenes/DungeonScene.cs`): draws the view as flat-coloured shapes with dark edges, clipped to its frame; beside it the party's portraits and names (Count Vorhees and Jeffery), a box that says which way the party faces, six buttons (Turn Left, Forward, Turn Right, Step Left, Back, Step Right), and under it a log with the map's name and the latest messages. W, A, S, D, Q, E, the arrow keys and a gamepad's D-pad and shoulders move the party; a step into a wall adds "Cold stone blocks the way." to the log. Its window is resizable in the board's shape.
- **Flow:** [CONTINUE] on the dungeon intro now opens the dungeon instead of the match. Esc or Close there asks the new `leaveDungeon` question in `Game/Dialog.json` ("Leave the dungeon and return to the title screen?").
- **Tests** (`DungeonTests`): the shipped data loads and its files exist; the panels fit the design area without overlapping; bad maps are rejected; stepping, turning and bumping; the corridor view's end wall, sides, floor and ceiling; a wall right ahead fills the view's height.
- **Fixed on the way:** `TitleMenuTests.EveryButtonIsLaidOutInOneRowInsideTheWindow` still expected five title buttons; chapter 002 should have changed it to four (chapter 004 reported it failing).
- Docs: the AppData guide, the manual (a new "The dungeon" section), the series conventions, changelog, release notes, known issues and roadmap.

## Decisions and trade-offs

- **Decision:** the view is drawn by code as shaded shapes, not from wall images, so the layout and look are this game's own and there is no art to make yet. Images can replace the colours later.
- **Decision:** the party is Count Vorhees and Jeffery, the dog his data file names. It is a list in `Dungeon.json`, so it is easy to change.
- **Decision:** the dungeon window keeps the board's 16:9 shape, like the match, rather than the town's free shape, so the panels always fit.
- **Decision:** the movement buttons carry words, not arrow symbols, because the game's font may not have arrows.
- **Left for later:** doors, stairs, items, monsters, fights, an automap, health, and saving where the party is.

## Pictures and attachments

A mock of the screen at the start of the Undercroft, made outside the game by a Python script that repeats `DungeonViewGeometry` and the layout in `Dungeon.json`. The words use a stand-in font, not the game's: ![Dungeon mock](assets/005-dungeon-crawler-interface/dungeon-mock.png)

## Verification

See the report at the end of this task for whether `dotnet build` and `dotnet test` were run. The view's arithmetic was checked by the mock above. **Not seen on screen in the game:** the dungeon screen, the text sizes in the game's font, the buttons' hover, moving and turning with the mouse, keys and gamepad, the window when it is resized or full screen, and the leave question.

## What's next

The owner's next item.
