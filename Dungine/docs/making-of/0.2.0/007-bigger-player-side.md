<!-- 261204_code -->
<!-- 261204_documentation -->

# 007: The player's side of the board is 5% larger

- **Date:** 2026-12-04
- **Status:** Done in data and tests; not yet checked on screen
- **Area:** rendering, data

## The goal

The owner asked for the player's side of the board to be 5% larger.

## What we did

- **Reading used:** the player's half gets 5% more of the board's height. It had 55%; it now has 57.75%, so `opponentFraction` in `GameBoard.json` went from 0.45 to 0.4225 (the opponent's half shrinks to match). Cards, slots and the hand keep their sizes.
- The dividing line, both portraits, the phase strip and the End Turn button move up with it; the player's row of slots keeps the clearance from chapter 005.

## Second step: 3% more, then reverted

The owner asked for 3% more on top (`opponentFraction` 0.4052), then asked to revert that step. The value is back at 0.4225.

## Third step: 60% and a smaller opponent portrait

The owner asked for the player's side to be exactly 60%, so `opponentFraction` is 0.4, and the opponent's portrait 6% smaller. Its size was 0.9 of the player's, fixed in code; it is now `opponentPortraitFraction` in `GameBoard.json`, 0.846 (0.9 times 0.94).

## Fourth step: 55/45, reverted, then set again

The owner asked for the board split 55/45 (`opponentFraction` 0.45), then asked to revert it. The value went back to 0.4 (the player has 60%), and then the owner asked for 55/45 again, so it is 0.45 now. The smaller opponent portrait (0.846) and the equal divider gaps of chapter 008 stay.

## Fifth step: 60/40 again, opponent unmoved

The owner asked for 60/40 once more with every opponent component staying where it is at 55/45. The opponent's portrait, counters, name and row of slots are placed from the window's top edge and do not use the dividing line, so only the divider (`opponentFraction` 0.4) and what is placed from it (the phase strip, End Turn button and the player's portrait, by the equal-gap rule of chapter 008) move. **Watch for:** at 720 the divider is at 288 while the opponent's slots reach about 297, so the divider may cross their lower edge.

## Verification

Build and tests pass. **Not verified:** on screen, including whether the opponent's row, the portraits and the phase strip still look right at the higher line.

## What's next

The owner's check. If they meant bigger cards or slots instead, that is a different change.
