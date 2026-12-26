<!-- 261206_code -->
<!-- 261206_documentation -->

# 008: Debug map instead of dungeon buttons

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** UI, tooling

## The goal

The owner asked to remove the directional buttons from the dungeon crawler and, when debug mode is on, to show the level's map where they were. Keyboard and gamepad movement stay.

## What we did

- **Buttons removed:** the six buttons, their click handling, their hover colours, their words (`turnLeft`, `forward` and the rest of `text`) and `DungeonLayout.MoveButtons` are gone. `movePad` in `Dungeon/Dungeon.json` is now `debugMap`.
- **Debug mode:** the engine already had it: an empty `debug.mode` file in the runtime `AppData/` folder, read as `GameData.DebugMode` (the town uses it for its chimneys). Nothing new was added; `DungeonScene` reads the same flag when it is made, so the map shows or not for the whole visit.
- **The map** (`DungeonScene.DrawDebugMap`, in the area the buttons had): one square per cell, wall cells dark and floors lighter, as large as fit the area (`DungeonLayout.MapCells`), the party's cell as a gold square, and a pale square on the edge of that cell that it faces (`DungeonLayout.FacingMark`). The colours, area and `padding` are in `debugMap`. With debug mode off the area is empty.
- **Docs:** the AppData guide, the manual (dungeon and debug mode sections), the changelog and known issues.

## Decisions and trade-offs

- **Decision:** the facing is a small square on the cell's edge, not an arrow, because drawing a triangle would need a second drawing pass; the compass box still names the direction in words.
- **Decision:** the map draws the simple `Maps/` file the crawler uses now, not the new floor format of chapter 007, which no screen reads yet.
- **Left out:** mouse movement. With the buttons gone, the dungeon can only be walked with keys or a gamepad.

## Verification

Not built or run: the session had no .NET SDK. `DungeonTests` was changed to match (the button checks are replaced by one for the map's fit and marks). **Not seen on screen:** the dungeon without buttons, the debug map's look and fit, the facing mark on each side, and the screen with `debug.mode` absent.

## What's next

The owner's next item.
