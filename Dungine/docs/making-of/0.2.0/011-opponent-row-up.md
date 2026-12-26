<!-- 261204_code -->
<!-- 261204_documentation -->

# 011: The opponent's row of slots moves up to the life counter's middle

- **Date:** 2026-12-04
- **Status:** Superseded by chapter 012 (the row now mirrors the player's around the divider)
- **Area:** rendering

## The goal

The owner asked for the opponent's card stack to move up until the bottom of its cards lines up with the vertical centre of the opponent's life counter.

## What we did

- **Reading used:** the board has no face-down opponent hand or deck pile, so "card stack" is the opponent's row of slots. Its bottom edge now sits at the middle of the opponent's life band (`LifeBandCentreY`), so the row's top is that height minus a slot's height. It was centred on the opponent's portrait.
- The portrait, counters and name stay where they were, and the divider is still worked out from the counters (chapter 010), so it does not move.

## Verification

Build 0 warnings; 104 tests pass. **Not verified:** on screen, including whether the row's top stays inside the window and clear of the opponent's name and mana band.

## What's next

The owner's check.
