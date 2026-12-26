# 008: Fire in a grayscale dungeon

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** Animation

## The goal

Make the Dungine splash monochrome while the torch flames keep their fire colors.

## What we did

We graded the stonework, stairs, and title card in grayscale. Masks follow the torch flames as the camera advances, so the yellow and orange stay with the fire. The game plays the graded frames as lossless PNGs at the original 24 frames per second with the original soundtrack.

## Verification

All 52 project tests passed. Checked that the archive contains all 204 frames in the original order and at the original resolution. Verified that the title frames are grayscale and inspected representative frames through the walk and title reveal. The preview was rendered from the playback frames outside the game window.
