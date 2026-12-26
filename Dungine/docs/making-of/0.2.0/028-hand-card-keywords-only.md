<!-- 261204_code -->
<!-- 261204_documentation -->

# 028: Hand cards show only keyword names, in 12 px text

- **Date:** 2026-12-04
- **Status:** Done; not yet checked on screen
- **Area:** code and data

## The goal

The owner asked that a card in hand with keywords show only the keywords (such as "Revive 2"), without the reminder in brackets, and that the rules text on hand cards be 12 px, still scaling with the window.

## What we did

- New `KeywordSettings.LabelsFor` gives just the labels, joined by commas ("Ward Blue, Revive 2"). The hand (compact) card uses it; the hovered and large cards still use `TextFor`, with the reminders. Spells are unchanged.
- `compact.rules` in `Card/Frames.json`: `size` 30 to 25.4 and `lineHeight` 33 to 28 (frame units). A hand card is 118 px wide on the 720-high board and the frame is 250 wide, so 25.4 units is 12 px there (30 was 14.2 px), and it scales with the window. The first line's position is unchanged.
- One test added for the labels. 115 tests pass.

## Verification

Build clean. **Not verified:** on screen, that the smaller text looks right in the hand.

## What's next

The owner's check.
