# 035: Floors up to 24×24

- **Date:** 2026-12-07
- **Status:** Done, except the check on screen
- **Area:** content, tooling

## The goal

The largest a dungeon floor can be is 24×24.

## What we did

- `maxFloorSize` in the new `DungeonCrawler/Dungeon.json` holds the limit. The crawler and the editor refuse a larger floor, naming its file.
- The editor's grid is that size (it was 32, from `gridCells`, which is gone), and the blank floor 1 is 24×24.

## Decisions and trade-offs

- **Decision:** a file of its own, because both the crawler and the editor need the number.
- The blank 32×32 floor 1 made earlier the same day in the build output was kept aside as `Floor01.json.32x32.bak`.

## Verification

Build and tests are in the report. The editor's grid was not checked on screen.
