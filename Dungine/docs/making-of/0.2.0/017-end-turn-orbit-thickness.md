<!-- 261204_code -->
<!-- 261204_documentation -->

# 017: The light around End Turn is 1 unit thick

- **Date:** 2026-12-04
- **Status:** Done in code and tests; not yet checked on screen
- **Area:** rendering, data

## The goal

The owner asked for the rotating animation around the End Turn button to be 1 pixel thick.

## What we did

- The light is a short trail of dots that fades along its length; the dots were drawn between 2 and 5 units wide, thicker at the head. They are now all `style.endTurn.orbitThickness` wide (1, in `GameBoard.json`), so the trail is the same thickness along its length and still fades. Its speed and length are unchanged.

## Verification

Build 0 warnings; 104 tests pass. **Not verified:** on screen; a 1-unit trail is thin and may look fainter than before.

## What's next

The owner's check; the thickness is one number.
