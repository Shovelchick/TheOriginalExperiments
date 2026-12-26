<!-- 261204_code -->
<!-- 261204_documentation -->

# 006: The board keeps one height; extra window height becomes margins

- **Date:** 2026-12-04
- **Status:** Done in data and tests; not yet checked on screen
- **Area:** rendering, data

## The goal

The owner saw the space between the player's and the opponent's rows widen when the window's size changed, and said it should not.

## What we found

Chapter 002 let the board grow taller (up to `maxDesignHeight` 830) in windows taller than 16:9, and the dividing line, both rows and the hand moved with it, so the extra height went into the middle band.

## What we did

- **Decision (the owner's choice, option 1):** the board always has the 16:9 layout; the extra height of a taller window becomes margins above and below, drawn as the surround (`bars` colour, or the `surroundImage` once there is art for it; the owner plans to add art later).
- `maxDesignHeight` in `GameBoard.json` is now 720, equal to `designHeight`. The mechanism from chapter 002 stays, so a later wish for a taller board is a data change.
- The hand clearance from chapter 005 stays and still keeps the hand off the player's slots.

## Verification

Tests: 104 of 104 pass. **Not verified:** on screen, in a resized window and in the Mac's full screen.

## What's next

The owner's check on screen.
