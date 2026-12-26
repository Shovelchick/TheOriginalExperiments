<!-- 261204_code -->
<!-- 261204_documentation -->

# 012: The two rows of slots are the same distance from the divider

- **Date:** 2026-12-04
- **Status:** Done in code and tests; not yet checked on screen
- **Area:** rendering

## The goal

At the 720-high board the divider was at 298, the opponent's slots ended at 263 (35 above it) and the player's began at 330 (32 below it). The owner wanted the two gaps equal.

## What we did

- The opponent's row now mirrors the player's around the divider: its bottom is as far above the divider as the player's top is below it. It is a rule, so it holds at every size. At 720 the opponent's row moves down 3 units, to 266 to 505.
- This replaces chapter 011's rule (the row's bottom at the middle of the life counter). The divider depends only on the portraits' counters, so it does not move; the player's row and portrait are unchanged.

## Verification

Build 0 warnings; 104 tests pass. **Not verified:** on screen.

## What's next

The owner's check.
