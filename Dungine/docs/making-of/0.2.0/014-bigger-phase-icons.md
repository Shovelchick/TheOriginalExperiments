<!-- 261204_code -->
<!-- 261204_documentation -->

# 014: Larger phase icons and an outline-only indicator

- **Date:** 2026-12-04
- **Status:** Done in code and tests; not yet checked on screen
- **Area:** rendering, data

## The goal

The owner asked for larger phase icons, and for the current-phase indicator to be a 2-pixel outline with a transparent fill.

## What we did

- The icon size was a constant (26 design pixels) in the scene. It is now `style.phases.iconSize` in `GameBoard.json`, set to 32 (about 23% more; the owner gave no amount). The strip, its box and the End Turn button that follows it all scale with it.
- The indicator's gold fill is gone; it is the outline only (`boxWidth` 2, in the glow colour). The icon inside no longer turns dark for a gold background, so the current phase's icon is glow-coloured and the others dimmed, as in the text version.

## Verification

Build 0 warnings; 104 tests pass. **Not verified:** on screen, including that the wider strip still clears the End Turn button and the portraits' column.

## What's next

The owner's check; the size is one number to change.
