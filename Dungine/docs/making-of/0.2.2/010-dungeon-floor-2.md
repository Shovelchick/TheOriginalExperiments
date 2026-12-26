<!-- 261206_code -->
<!-- 261206_documentation -->

# 010: Floor 2 of the dungeon

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** data

## The goal

The owner asked for the second floor of the dungeon, as drawn on page 2 of `docs/DungeonMap.pdf`.

## What we did

- `Dungeon/Floors/Floor02.json`, in the format of chapter 007, transcribed from the PDF's second page the same way as Floor 1: written with a throwaway script, drawn back as a picture and compared with the PDF. The script is not kept.
- What the floor has: a dark room at the top left with a U-shaped wall and a key closet inside; a spiral around the down stair at the top right, entered from the ring that the one-way door at the top (column 16) leads into; the elevator in a closed block of closets in the middle; the up stair and a pit; a large room below with another two keys; tall two-cell rooms with doors down the right; and a one-way door out at the bottom (column 16). Camp is not used.
- The party starts on the up stair, facing west, with its own arrival message.
- Test: `FloorTwoHasItsMarks` (stairs, elevator, pit, three keys, the dark room, the one-way doors, a door).
- Docs: the AppData guide.

## Decisions and trade-offs

- **Decision:** only the data, as asked. `Dungeon.json`'s `floor` still names Floor 1, so the crawler plays Floor 2 only when that setting is changed; the stairs do not take the party between floors yet.
- **Where the PDF leaves the floor's outer edge open** (the left wall beside the two pocket rooms on rows 2 and 3, and the right wall on rows 2, 3 and 10), the format needs a wall, so I drew walls there. If those are meant as exits, the format needs a kind of edge for them.
- **Noted:** the room at the top left is dark, but its key closet is drawn as a plain cell so that the `K` can show; a cell has one character.
- **Uncertain:** the elevator block in the middle is closed on every side in the drawing (its closets open only into each other), so the party cannot reach the elevator by walking. That may be intended, or I may have missed a door. The same goes for the pocket at the bottom right (columns 14 and 15, rows 0 and 1), which only a door at its left leads into.

## Verification

`dotnet build` succeeds with no warnings and `dotnet test` passes (212 tests). The floor was drawn back from the JSON as a picture and compared by eye with the PDF's second page; the doors and the thin wall stubs inside the big room are where I read them and **should be checked by the owner**. **Not seen on screen:** the floor in the game.

## What's next

The owner's next item.
