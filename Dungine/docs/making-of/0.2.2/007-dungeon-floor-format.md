<!-- 261206_code -->
<!-- 261206_documentation -->

# 007: A format for dungeon floors, and Floor 1

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** data, rules

## The goal

The owner added `docs/DungeonMap.pdf`, ten 20×20 floor maps, as the design of the dungeon, and chose to start with the data format for a floor. Camp (`C` on some maps) is not to be implemented, so it is ignored.

## What we did

- **Format** (`DungeonFloorFile` in `src/Rules/DungeonFloor.cs`, documented in `src/AppData/README.md`): the PDF draws walls, doors and one-way doors *between* cells, which the existing simple maps (`Dungeon/Maps/`, where a wall is a cell) cannot say. A floor's `map` is the floor drawn at twice the size plus one, so cells sit at odd positions and the edges between them at even ones; ASCII characters give the cell kinds (floor, rock, dark, stairs, elevator, key, pit, turn table, shoot) and the edge kinds (open, wall, door, four one-way doors). `warps` list the cells that send the party elsewhere.
- **Loader and checks:** `Validate` refuses a wrong size, an unknown character, a corner that is not `+`, an open outer edge, a rock cell with a non-wall edge, and a warp off the floor or on rock, each naming the file. `DungeonFloor` answers `CellAt`, `EdgeToward`, `CanStep` (one-way doors pass one way only) and `WarpFrom`.
- **Floor 1** (`Dungeon/Floors/Floor01.json`): level 1 of the PDF, transcribed by eye from the page. It was written with a throwaway script, drawn back as a picture, and compared with the PDF; the script is not kept.
- **Tests** (`DungeonFloorTests`): Floor 1's size and marks, its edges, rock and warps; one-way doors; bad floors and bad warps.
- Coordinates count `y` from the top, like the other dungeon maps, so the PDF's row numbers (0 at the bottom) are `19 - y`.

## Decisions and trade-offs

- **Decision:** a new file type beside the simple maps, not a change to them, so the crawler keeps working. No screen reads a floor yet: walking Floor 1 would mean teaching the crawler's view to draw walls between cells, doors and one-way doors.
- **Decision:** edges are written out between cells in the file, so a map reads like the PDF and the loader can check it, at the cost of long strings.
- **Uncertain in Floor 1:** the room labelled `1` and `1'`. The PDF has a `1` in the long corridor at the left (column 5, PDF row 9) and a `1` and a `1'` in the walled chamber at the right; I made both `1` cells warp to `1'`. The one-way door in the dark hall's lower end (PDF column 10, row 13) opens north, which I could only half read from the page. Whether the closed room at the top left is meant to be reached some other way is not clear either.
- **Left for later:** Floors 2 to 10, the crawler's view of walls and doors, doors that open, stairs, the elevator, pits, turn tables, shoots, warps, darkness, keys.

## Verification

`dotnet build` succeeds with no warnings and `dotnet test` passes (208 tests). Floor 1 was drawn back from the JSON as a picture and compared by eye with the PDF; the doors, one-way doors and warps are where I read them, and **should be checked by the owner**. **Not seen on screen:** anything in the game, because no screen uses a floor yet.

## What's next

The owner's next item.
