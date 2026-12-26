# 009: One-bit stonework

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** Animation

## The goal

Give the dungeon entrance a crisp black-and-white dither with colored fire, and give the SGIntro performer a more natural chest outline.

## What we did

The camera walk uses two-tone dithering on a coarse pixel grid to retain the arches, steps, and stone highlights. The orange and yellow from the previous flame treatment are preserved. Nearest-neighbor sampling keeps the dots hard at playback size. The grayscale title card and original audio are reused. The SGIntro chest contour is rounder in profile and closer to the width of the shoulders as she turns.

## Verification

Checked all entrance frames for strictly black or white neutral pixels and confirmed that the title frames match their previous versions byte for byte. Inspected representative renders of both intros outside the game window.
