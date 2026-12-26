<!-- 261204_code -->
<!-- 261204_documentation -->

# 019: The deck image goes; drawn cards fly from the portrait to the hand

- **Date:** 2026-12-04
- **Status:** Done in code and tests; not yet checked on screen
- **Area:** rendering, data

## The goal

The owner did not like the deck image (chapter 018) and asked for it to be removed, and for a card drawn from the deck to animate from the portrait to the hand.

## What we did

- **Removed:** the deck's drawing, its card-back picture (`DeckBack`), `layout.deck` and `style.deck` in `GameBoard.json`, and their types. Chapter 018 stays as the record.
- **Animation:** the board compares the ids of the cards in the player's hand with the last frame's; a card that joined the hand (drawn at the start of a turn, or returned to it) flies from the middle of the player's portrait to its place in the hand, growing from `startScale` (0.3) of its hand size, turning to its fan angle, in `seconds` (0.5), with `staggerSeconds` (0.15) between cards drawn together. While it flies its place in the hand is left empty. They are in `style.drawFlight` in `GameBoard.json`.
- **Not animated:** the opening hand of a match, and cards of the opponent (its hand is not shown). Say if either should.

## Follow-up: the card flips and tumbles

The owner asked for the card to flip and tumble realistically on the way. It now leaves the portrait face down (a drawn card back in `style.drawFlight`: `backColor`, `backEdge`, `backPattern`) and flips about its upright axis, `halfTurns` (3) half turns, slowing as it lands face up: its width shows as the cosine of the flip, and while the cosine is negative the back shows. It also swings about its middle (`tumbleDegrees` 35, dying away before it lands) and is foreshortened in height in mid-flight (`tiltFraction` 0.2) as if it pitched. The flight is longer (0.8 seconds, 0.2 between cards) so the flips can be seen. These are a two-dimensional imitation of a 3D tumble; no perspective is applied.

## Verification

Build 0 warnings; 107 tests pass. **Not verified:** on screen, including how the flight looks with several cards at once.

## What's next

The owner's check.
