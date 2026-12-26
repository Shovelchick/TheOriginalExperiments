<!-- 261206_code -->
<!-- 261206_documentation -->

# 022: Messages in the dungeon

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** UI

## The goal

The owner put a message sign in a square with the map editor, saved it, and saw nothing in the game.

## Why it was not there

Two things, one of them a real gap:

- **The crawler ignored every note.** Chapter 016 said so: floor files gained `hidden` and `notes`, and `DungeonFloor` never read them, so no message could show. (The save itself worked: the file the editor wrote has the note.)
- **Saves go to the folder the game runs from, not to `src/AppData`.** A run from the published build reads and writes `AppData` beside the executable, so a message saved there is read by that build but is not in `src/AppData`; a rebuild, a new publish or a new version of the game replaces the unpacked folder (the game unpacks `AppData.pak` again when its version changes), and the message is gone. To keep an edited floor, copy it from the running AppData into `src/AppData/DungeonCrawler/DungeonMap/`.

## What we did

- `DungeonFloor` now reads the `message` notes: `MessageAt(x, y)` and `MessageWall(x, y)`, the first side (north, east, south, west) whose edge is a wall, the same rule the editor uses to draw the sign.
- `DungeonViewGeometry` draws a message's board (an edge, the wood and two lines of writing, new face kinds `SignBorder`, `Sign` and `Writing`): on the wall straight ahead when the party faces the sign's wall, or on the side wall it runs along; or, for a cell with no wall, on a signpost (`Post`) standing in the middle of the cell, facing the party. A signpost nearer than 0.3 cells is not drawn, so it is not on top of the party.
- The scene colours them from four new `view` settings in `DungeonCrawlerUI.json` (`signColor`, `signBorderColor`, `signWritingColor`, `postColor`), the same browns as the editor's.
- Stepping into a cell with a message puts the message in the log (the sign cannot show its words at this size).

## Decisions and trade-offs

- **Decision:** the sign is seen only from inside its own cell, facing its wall, since the sign is bolted to that side of the wall; from the other side of the wall there is nothing.
- **Decision:** the log line is not in the request, but a sign whose words cannot be read would be no use.
- **Left out:** the other notes (key, combat, seal, event, rotator, comment) and hidden doors are still ignored by the crawler.

## Verification

See the report at the end of this task for whether `dotnet build` and `dotnet test` were run. **Not seen on screen:** the signs and signposts in the view, their size and colour against the stone, and the log line.

## What's next

The owner's next item.
