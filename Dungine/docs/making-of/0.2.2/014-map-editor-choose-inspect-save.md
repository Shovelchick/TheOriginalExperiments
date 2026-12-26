<!-- 261206_code -->
<!-- 261206_documentation -->

# 014: Map editor: choose, inspect, save

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** tooling, UI

## The goal

The owner asked that Load on the Dungeon Map Editor (chapter 013) let the user choose a file to open, that pointing at a grid square show everything about it to the left of the grid, and that a Save button at the bottom left save the file, replacing it if need be.

## What we did

- **Load:** opens a chooser over the screen listing the `.json` files in `AppData/Dungeon/Floors/`, by name. Click a file to load it; Esc or a click outside the panel closes the chooser. A native file dialog was not used: the game has no file-dialog library, and a list of the floors folder is all the game's data needs for now.
- **Pointing at a cell:** the cell under the pointer is outlined, and below the Load button its facts are listed: its place on the grid, its place on the floor (counted from the floor's top left, as in the files), its kind, the edge on each of its four sides, the cell a warp sends the party to, and, for the start cell, the way the party faces. A cell the floor does not cover says so.
- **Save:** at the bottom left, writes the loaded floor to the file it came from. It writes to a temporary file and then replaces the old one, so a failed save leaves the old file whole. `DungeonFloorFile.ToJson` lays the file out as the shipped files are (their text is reproduced exactly, so saving without editing changes nothing). The result, or the reason it failed, shows under the Load button.
- **Where it saves:** the game reads and saves in its runtime `AppData/` folder (for a build from source, the build output), not the `src/AppData/` of the repository. A saved file is therefore not in git until it is copied back, and a build does not overwrite a saved file that is newer than the source.
- **Data:** the words, sizes and colours are in `Dungeon/MapEditor.json`. Testable arithmetic and the cell description are in `MapEditorLayout` and `MapEditorInfo`.

## Decisions and trade-offs

- **Decision:** an in-game list instead of the operating system's file dialog (see above). It can only open files in the floors folder.
- **Left out:** editing. Nothing on the grid can be changed yet, so Save writes back what was loaded.

## Verification

See the report at the end of this task for whether `dotnet build` and `dotnet test` were run. **Not seen on screen:** the chooser, the cell outline and information (its text size and fit in the space left of the grid), the Save button, saving into the runtime AppData folder, and Esc with the chooser open.

## What's next

The owner says what the editor does next.
