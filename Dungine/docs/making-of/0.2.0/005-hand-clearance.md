<!-- 261203_code -->
<!-- 261203_documentation -->

# 005: The hand no longer overlaps the player's slots

- **Date:** 2026-12-03
- **Status:** Done in code and tests; not yet checked on screen
- **Area:** rendering, data

## The goal

The owner saw the hand's cards overlap the player's row of slots, in a window and in full screen on their Mac.

## What we found

It was not caused by the taller board (chapter 002); it was already there at the 16:9 size and the taller board made it smaller. The player's row is placed as a mirror of the opponent's around the dividing line, and the hand is placed from the bottom edge with 84% of each card showing, and nothing checked that the two leave room. Logged with `QOTD_DIAGNOSTICS`, a board 720 high had the player's slots from 351 to 590 and the resting hand from 581, 9 units over (the fan's tilted corners add a few more). By the same formulas a board 830 high leaves them 1 unit apart.

## What we did

- `layout.handClearance` (12 units) in `GameBoard.json`: the least space between the bottom of the player's slots and the top of the hand at rest. `BoardGeometry.PlayerSlotsTop` takes the mirrored place or the highest place that leaves that clearance, whichever is higher on the screen. At 720 the row moves up from 351 to 330; at 830 from 451 to 440; between them it moves less. The player's portrait lines up with the row, so it moves too.
- The layout report that `QOTD_DIAGNOSTICS` prints when the board's height changes stays: it lists the split, both rows of slots and where the hand starts.
- A test checks the placement at 720 and 830 and that the clearance holds at every height the data allows (104 tests pass; the build has no warnings).

## Decisions and trade-offs

- **Decision (the owner's choice, option 3):** a rule with the clearance in data, over lowering the hand or moving the dividing line, so it holds at every board height.
- **Trade-off:** the player's row is no longer an exact mirror of the opponent's, and the space between the two rows is a little bigger. The phase strip and End Turn button sit on the dividing line, which did not move.

## Verification

Build 0 warnings; 104 of 104 tests pass. **Not verified:** the board on screen, in a window or in full screen, including whether the player's portrait and the End Turn button still look right.

## What's next

The owner's check on screen.
