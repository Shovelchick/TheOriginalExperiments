<!-- 261206_code -->
<!-- 261206_documentation -->

# 009: The crawler plays Floor 1

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** gameplay, data

## The goal

The owner saw that not all of Floor 1 was in the game. They were right: chapter 007 made the floor's data, but the crawler still played the small Undercroft map, and nothing read `Floor01.json`.

## What we did

- **The crawler plays a floor.** `Dungeon/Dungeon.json` names a `floor` (Floor 1) instead of a `map`. The floor file now holds the party's `start` (on the up stair, facing north) and the `entryMessage`.
- **Movement** (`DungeonPosition.Apply`): a step needs `DungeonFloor.CanStep`, so walls, rock and the one-way doors stop the party, and doors and open edges let it through.
- **The view** (`DungeonViewGeometry`): walls and doors are drawn on the edges between cells, not as blocks. Doors have their own face kinds, `Door` and `SideDoor`, painted in `view.doorColor`; stone is drawn on walls only.
- **The debug map:** it draws the whole 20×20 floor, with its walls, doors (orange) and one-way doors (blue) on the cell edges, so the transcription can be checked against the PDF while walking.
- **Removed:** the simple map type (`DungeonMapFile`, `DungeonMap`) and `Dungeon/Maps/Undercroft.json`, which nothing used any more, and the tests for them.
- **Tests:** the corridor, movement and view tests now use a floor; new ones for doors in the view and the start on the up stair.

## Decisions and trade-offs

- **Decision:** replace the simple map instead of keeping two map types, so there is one way to describe a level. The Undercroft is in the git history if it is wanted back.
- **Left for later:** what the cells do (stairs, elevator, keys, pits, turn tables, shoots, warps), darkness, doors that open, and Floors 2 to 10. Rock cells are not drawn from inside; they only show as walls.

## Verification

`dotnet build` succeeds with no warnings and `dotnet test` passes (210 tests). **Not seen on screen:** the first-person view of Floor 1's walls and doors, the door colours, the debug map at 20×20, and walking the floor with keys. The view's edge-based drawing was checked only by the tests' corridor and door cases.

## What's next

The owner's next item.
