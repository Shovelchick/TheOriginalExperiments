<!-- 261204_code -->
<!-- 261204_documentation -->

# 021: "VEIL / LOOM" 25% smaller on the title screen

- **Date:** 2026-12-04
- **Status:** Done in data; not yet checked on screen
- **Area:** data

## The goal

The owner asked for "VEIL / LOOM", the two header lines above the title on the title screen, to be 25% smaller.

## What we did

- The header is scaled to the smaller of two limits: a share of the window's width and a share of its height. Both were cut by a quarter in `Game/TitleScreen/TitleScreen.json`: `headerWidthFraction` 0.7 to 0.525 and `headerMaxHeightFraction` 0.27 to 0.2025, so the header is 25% smaller whichever limit applies in a given window. The title below it works out its space from the header's size, so it moves up a little and may grow slightly; the Play button follows.

## Verification

Data change only; no code or tests changed. **Not verified:** on screen, at several window shapes.

## What's next

The owner's check. Their message had an empty second bullet, so more may follow.

## Follow-up: the title centred in the window

The owner then asked for "Queen of the Darkness" to be centred vertically and horizontally. The three lines were centred across, but vertically in the space below the header, which put them lower than the window's middle. `TitleScene` now centres them on the window's height, never higher than the bottom of the header and its gap. The Play button still sits in the space under the title. Whether the three words look centred horizontally also depends on the pictures having equal space at both sides; the code centres the picture itself.

**Not verified:** on screen; the title is now higher on the window and the Play button has less room beneath it in short windows.

## Follow-up: 25% smaller again

The owner asked for "VEIL / LOOM" 25% smaller once more, on top of the first cut: `headerWidthFraction` 0.525 to 0.39375 and `headerMaxHeightFraction` 0.2025 to 0.151875 (0.75 times 0.75, so 56% of the original size). Data only; not verified on screen.
