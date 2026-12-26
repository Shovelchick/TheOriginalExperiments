<!-- 261206_code -->
<!-- 261206_documentation -->

# 021: Floors 3 to 10 of the dungeon

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** data

## The goal

The owner asked for floors 3 to 10 of the dungeon, as drawn on pages 3 to 10 of `docs/DungeonMap.pdf`, so that all ten floors of the design are in the game's data. Camp (`C` in the PDF) is not used.

## What we did

- `DungeonCrawler/DungeonMap/Floor03.json` to `Floor10.json`, in the floor format of chapter 007, each transcribed from its page of the PDF. Each was written with a throwaway script (kept outside the repository), drawn back as a picture and compared with the PDF's overview page. For the densest pages (7 and 8) the wall segments were read off the page as pixel positions and snapped to the grid by the script.
- What each floor has (cells are written as `x, y` from the top left, as in the data):
  - **3:** sixteen four-by-three rooms with doors, separated by corridors; a down stair at (1, 11) in a room with a loop of one-way doors, an up stair at (15, 8), an elevator at (10, 11), a central block of doors and one-way doors, five pits and two turn tables.
  - **4:** mostly rock: a corridor round the top and right, a ring of doors on the left, a key cell reached through a one-way door, two elevators, an up stair at (10, 1) and a down stair at (17, 12) at the end of a ring of door-lined corridors.
  - **5:** a dense floor of small rooms, a dark corridor and a T-shaped rock block; an up stair at (0, 19), a down stair at (8, 11), an elevator at (10, 19) and a turn table.
  - **6:** a crossroads of dark corridors, two pits and a down stair at (8, 3), an elevator, and two warp pairs (the numbered cells 1 and 2).
  - **7:** a diamond of diagonal walls round a room of six pits, an up stair at (10, 9), a down stair at (18, 10), an elevator and two warp pairs.
  - **8:** the central block with the up stair at (9, 8) and the numbered cells 1 to 4 round it, a four-way one-way pinwheel, dark caves, an elevator and twelve warp pairs (the cell "10" appears twice and both warp to 10').
  - **9:** a ring corridor round a block of rock, a shoot at (8, 17) and an elevator at (10, 19), with sealed pockets.
  - **10:** a cave-like maze of winding passages, with six warp pairs and five doors; no stairs.
- The party starts on the up stair on Floors 3, 4, 5, 7 and 8. Floors 6 and 9 have no up stair, so they start on the elevator at (10, 19), which the elevator of the floor above leads to; Floor 10 starts at (0, 19), the shoot's arrival `S'` on its page.
- Tests: `AllTenFloorsLoadAndStartSomewhereWalkable` (each loads, validates, is 20 by 20, and the party can step somewhere from the start) and `LaterFloorsHaveTheirMarksAndWarps`.
- Docs: the AppData guide.

## Decisions and trade-offs

- **Decision:** the PDF's open outer edges and undrawn edges are walls in the data, as on Floors 1 and 2.
- **Decision:** a numbered warp cell stays a plain floor in the map and is listed under `warps`, since a cell has one character. Floors 6 and 7 each have the pairs 1/1' and 2/2'; Floor 8 has 1 to 12, with 10 twice; Floor 10 has 1 to 6. `S'` on Floor 10 is a shoot's arrival and is a plain floor.
- **Not done:** the agents that were started to do these floors in parallel could not run commands or write files, so none of their work was used; everything here was done in the main session.
- **Left for later:** stairs, elevators, shoots, warps, pits, turn tables, darkness and keys do nothing in the game yet; the crawler plays one floor, named in `DungeonCrawlerUI.json`.

## Verification

`dotnet build` succeeds with no warnings and `dotnet test` passes (271 tests). Every floor was drawn back from the JSON as a picture and compared by eye with the PDF's overview and its enlarged quarters; thin wall stubs, door positions, and which edges the PDF leaves open are where I read them, and **should be checked by the owner**, especially Floors 5 to 8, which are the densest. **Not seen on screen:** any of these floors in the game.

## What's next

The owner's next item.
