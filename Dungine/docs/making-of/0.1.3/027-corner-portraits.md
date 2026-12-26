# 027: Portraits in the corners

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** rendering

## The goal

Move the portraits into the window's corners with even spacing, put the End Turn button on the left, and enlarge the pile badges.

## What we did

- The opponent's portrait is in the top left corner and the player's in the bottom left. `style.panel.cornerMargin` is the space from the window's edges to the nearest ring or badge: the left edge for both (the Discarded circle sticks out farthest), the top edge for the opponent (the ring), and the bottom edge for the player (the life badge). The corners follow the window, not the board, so they stay put when the window is a different shape.
- Name and Mana lines are centred under the same column. `layout.sidePanelX` is gone, and `edgeMargin` became `cornerMargin`.
- The End Turn button is centred on that column, on the board's middle. `layout.endTurnButton` keeps `y`, `width` and `height`; its `x` is gone.
- The pile badges grew to 0.75 of the life badge.

## Decisions and trade-offs

- **One margin for every edge,** measured to the farthest ring or badge, so nothing clips.
- **Shared column:** both portraits use the farther reach of the two, so they line up even if their pictures differ.

## Verification

On macOS (arm64): 54 of 54 tests passed. Debug screenshots at 1200×700 and 1448×900 show both portraits in their corners with equal spacing, and the End Turn button at the left. Not checked: a fresh-copy publish for this change, other window shapes, and Windows.

## What's next

Checking the layout when the window is much wider than the board.
