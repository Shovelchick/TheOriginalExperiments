<!-- 261204_code -->
<!-- 261204_documentation -->

# 009: The player's slots and portrait sit the clearance above the hand

- **Date:** 2026-12-04
- **Status:** Done in code and tests; not yet checked on screen
- **Area:** rendering

## The goal

The owner asked to move the player's card slots and portrait down to the least space above the hand (`handClearance`, chapter 005).

## What we did

- `BoardGeometry.PlayerSlotsTop(slotHeight, handTop, clearance)` is now simply as low as leaves the clearance. The mirror of the opponent's row is gone, so the row no longer depends on the divider.
- The player's portrait lines up with the row again.
- **This ends the equal gaps of chapter 008:** the gap from the divider to the player's mana counter is no longer held equal to the opponent's.
- Opponent components are not changed.

## Verification

Build 0 warnings; 104 tests pass (the placement test now checks the slots sit exactly the clearance above the hand at every board height). **Not verified:** on screen.

## What's next

The owner's check.
