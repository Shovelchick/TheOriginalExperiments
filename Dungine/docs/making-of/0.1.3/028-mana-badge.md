# 028: The mana badge

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** rendering

## The goal

Show Mana in a circle at the top of each portrait, and move the player's name below its portrait.

## What we did

- A mana badge, the same as the life badge, sits at 12 o'clock on the ring. It shows Mana as `value/well` (`text.mana` is now `{value}/{well}`; `text.manaWell` is `{value}`). The "Mana" line beside the portrait is gone, with `panel.manaTextSize` and `gapAbovePortrait`.
- Each name now sits under its portrait, below the life badge. The player's portrait moved up so the name stays on the board; the corner margin is counted to the bottom of the name.
- At the top, the opponent's corner margin is counted to the top of the mana badge, which reaches above the ring.
- The pile badges shrank 25%, to 0.5625 of the life badge.

## Decisions and trade-offs

- **Mana shows as `1/1`** because the game has both a Mana Well and what is left in it; a mode that has no spending shows just the well.
- **The badge text shrinks to fit,** so a value such as `10/10` stays inside the circle.

## Verification

On macOS (arm64): 54 of 54 tests passed. Debug screenshots at 1200×700 and 1448×900 show both portraits with all five circles, the names below them, and equal margins. Not checked: a fresh-copy publish for this change, two-digit mana, and Windows.

## What's next

Checking the badges with two- and three-digit numbers.
