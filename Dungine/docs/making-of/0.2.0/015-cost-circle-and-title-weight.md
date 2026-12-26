<!-- 261204_code -->
<!-- 261204_documentation -->

# 015: Cost circles in every view, centred digits, and a regular-weight title

- **Date:** 2026-12-04
- **Status:** Done in code and tests; not yet checked on screen
- **Area:** rendering, data

## The goal

The owner asked for the actor's title not to be bold, the cost circle to be the card's colour when the card can be cast and black when it cannot, in the hand, hovered and large views, and for the cost digits to sit centred in the circle with a 2-pixel buffer from its outline.

## What we did

- **Title:** it was drawn in the board's bold font; it now uses the regular-weight font the Mana numbers use.
- **Colour:** the full card (hovered, raised, dragged) already filled its disc with the card's colour or black. The hand card (compact) only filled black and left the card's colour to show through; it now fills the card's colour explicitly. The enlarged card from a right click never knew a card could not be cast, so it always showed the colour; it now shows black for a card of the player's hand that cannot be cast.
- **Digits:** in the full and the hand card they are centred by their ink on the circle's middle, and shrunk if needed so that they fit inside the circle's outline and `costDisc.buffer` (2 frame units in `Card/Frames.json`, scaled with the card). The old fixed drop of the digit is no longer used.
- **Reading used:** "2px" is 2 frame units, so it grows with the card, as the other frame measurements do.

## Follow-up: the fill did not change

The owner saw no change in the circles. Cause, from the frame art: the "card's colour" the code used for a castable card was sampled from the frame's header beside the cost, which is a dark grey in every frame, so a castable circle (dark grey) and an uncastable one (black) looked nearly alike. The castable fill is now the card's own colour from `costColors` in `Card/Frames.json` (one per frame colour, dark enough for the cream digits; White is a slate grey because cream digits do not read on white). The hand card and the full card both use it; a test checks every frame has one.

## Verification

Build 0 warnings; 104 tests pass. **Not verified:** on screen, in the hand, hovered and the enlarged card, with one and two digit costs.

## What's next

The owner's check.
