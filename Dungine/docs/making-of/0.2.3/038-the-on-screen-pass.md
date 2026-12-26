# 038: The on-screen pass

- **Date:** 2026-12-07
- **Status:** Done; the owner's eyes are still to come
- **Area:** UI, dungeon view, tooling

## The goal

Much of the first iteration was built from numbers and tests and never looked at. Look at it: the editor's colours and legend, the signs and signposts, the torches, the Design Mode corner and the CLOSE button.

## What we did

A small harness outside the repository ran the real game on a scratch floor holding every kind of tile, walked it to a set of views and saved the frames. It also clicked the corner and CLOSE.

Found as it should be: the tile colours and symbols against chapters 017 and 019, the legend against the tiles, the teleporter line, signs and signposts, torches and the way walls stop their light, the corner (opens inside its 40 design pixels, not just outside), and CLOSE with its question (cancel, discard and save each did what they say, and the party came back to its square).

Wrong, and fixed:

- A torch on the same wall as a wide sign covered its last letters. `DungeonViewGeometry.SignPlace` now moves the sign over, and shrinks it if it must.
- The floor's outside walls could not be seen in the editor: black lines at the edge of a grid that filled the window's height, against a black window. The grid is now 6 pixels smaller on each side, with an off-white border.
- The LIGHT SOURCE row had no room for its letters. It is laid out like the door rows.

## Decisions and trade-offs

- **Decision:** matters of taste were left for the owner, and are listed in [Known issues](../../KNOWN-ISSUES.md).

## Verification

The build had no warnings and the tests passed. The fixes were looked at again in captured frames. Hidden doors were seen only in the legend, which is drawn by the same code as the grid, and the flicker only as still frames.

## What's next

An editor that saves floors to `src/AppData/`.
