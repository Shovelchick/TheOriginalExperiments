# 035: End Turn in the lower right, and a split that was tried and reverted

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** layout

## The goal

Move End Turn to the window's lower right corner, and try giving the opponent 40% of the board and the player 60%.

## What we did

- `layout.endTurnButton` now holds only `width` and `height`; the button sits a `cornerMargin` (14) from the window's right and bottom edges, so it follows the corner at any window size. This stays.
- `layout.opponentFraction` in `GameBoard.json` sets where the two halves meet, so the split is data, not a hard-coded half. It was set to 0.4 with the slot rows moved to 24 and 350.
- The owner then asked to revert the split. `opponentFraction` is back to 0.5 and the slot rows to 112 and 369, as before. The setting stays, so a split can be tried again by changing one number.

## Decisions and trade-offs

- **The 40/60 split put the opponent's life badge a few pixels past the split line**, because the name above its portrait takes room at the top. That may be why it was reverted.

## Verification

On macOS (arm64): 55 of 55 tests passed. Not rechecked with a new screenshot after the revert, which restores the earlier values; not checked on Windows.
