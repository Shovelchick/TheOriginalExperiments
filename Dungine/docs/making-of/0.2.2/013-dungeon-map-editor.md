<!-- 261206_code -->
<!-- 261206_documentation -->

# 013: Dungeon Map Editor, first screen

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** tooling, UI

## The goal

With Design Mode on (chapter 012), the town's well should open a Dungeon Map Editor instead of the dungeon crawler. The owner described its first screen: a 32×32 grid, as tall as the game window and scaling with it, centred across the window, and to its left a button that loads a dungeon floor onto the grid, starting in the lower left.

## What we did

- **The well:** `SceneFlow.EnterDungeon` returns `MapEditorScene` when `GameData.DesignMode` is on, skipping the dungeon intro placeholder as well. Without `design.mode`, nothing changes.
- **The screen** (`src/Scenes/MapEditorScene.cs`): the grid is a square the height of the window, centred; its cells are rounded from its own size so they fill it exactly at any window size. The LOAD button is in the space left of the grid. A loaded floor draws its cells (floor, dark floor, rock, and one colour for stairs, elevator, key, pit, turn table and shoot) and its edges (walls, doors, one-way doors), its lower left cell in the grid's lower left. The floor's number and name show under the button.
- **Which floor Load picks:** the owner did not say, so each click loads the next file of `AppData/Dungeon/Floors/` in name order (Floor01, Floor02, then back to Floor01). A floor that fails its checks shows the error under the button.
- **Data:** `Dungeon/MapEditor.json` holds the grid size, the floors folder, the words, sizes and colours. `MapEditorLayout` holds the arithmetic so it is tested without a graphics device.
- **Esc:** asks the dungeon's question, `leaveDungeon` ("leave the dungeon and return to the title screen"), because no editor question exists yet.

## Decisions and trade-offs

- **Decision:** one button that steps through the floors rather than a file picker or list, to keep it simple until the owner says how they want to choose. Choosing a particular floor needs a list or a number.
- **Decision:** the window is resizable in the same shape rule as the crawler's.
- **Left out:** editing anything. The editor only shows a floor; no cells can be changed or saved yet, and the party's start and warps are not drawn.

## Verification

See the report at the end of this task for whether `dotnet build` and `dotnet test` were run. **Not seen on screen:** the editor in the game, the grid's height and centring when the window is resized or full screen, the button's place and hover, the colours, how each floor sits on the grid, and Esc.

## What's next

The owner says what the editor does next.
