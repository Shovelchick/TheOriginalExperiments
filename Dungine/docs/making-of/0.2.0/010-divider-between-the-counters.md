<!-- 261204_code -->
<!-- 261204_documentation -->

# 010: The divider sits halfway between the two counters

- **Date:** 2026-12-04
- **Status:** Done in code and tests; not yet checked on screen
- **Area:** rendering, data

## The goal

The owner asked for the board's divider to sit vertically centred between the top of the player's mana counter and the bottom of the opponent's life counter.

## What we did

- The divider is worked out, not set: `SplitY()` takes the foot of the opponent's life band and the top of the player's mana band (each from its portrait's centre and the size of its ring and band) and puts the line halfway between them.
- `opponentFraction` is gone from `GameBoard.json`, `BoardLayout` and the AppData README, since nothing sets the line now. The opponent's components and the player's slots and portrait (chapter 009) are where they were.
- The phase strip and the End Turn button hang from the divider, so they move with it.

## Verification

Build 0 warnings; 104 tests pass. **Not verified:** on screen, including where the strip and button now sit.

## What's next

The owner's check.
