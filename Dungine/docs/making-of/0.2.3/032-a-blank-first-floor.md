# 032: A blank first floor

- **Date:** 2026-12-07
- **Status:** Done, except the check on screen
- **Area:** gameplay, tooling

## The goal

The owner removed the old floor files. Starting the dungeon without a floor 1 must make a blank 32×32 one without walls and save it.

## What we did

- `FloorLibrary.EnsureFirst` writes the blank floor, and the dungeon calls it before loading. It saves where the map editor saves: the runtime `AppData/DungeonCrawler/DungeonMap/`.
- Its name and size are `blankFloor` in `DungeonCrawlerUI.json`.
- Tests that read the removed floors now build their own; those that only checked what was drawn on the old maps are gone.

## Decisions and trade-offs

- **Decision:** the file is `Floor01.json`, the name the editor, the stairs and the floor list use, not `Floor1.json`.
- **Decision:** the outer edge is walled, because a floor with an open outer edge is refused. There are no walls inside.
- **Not done:** the file is not written to `src/AppData/` (a later item).

## Verification

The build had 0 warnings and 0 errors and all 292 tests passed. Nothing was checked on screen.
