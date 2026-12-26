<!-- 261205_code -->
<!-- 261205_documentation -->

# 019. Weather animation and audio

- **Date** 2026-12-05
- **Status** Done
- **Area** Rendering and audio

## The goal

Make the town's sunlight and wind more animated and add wind and rain sounds.

## What we did

Sunshafts vary in width, drift slowly from left to right, and fade independently. Wind bends selected treetops using feathered copies of the town artwork. Leaves tumble across the square. Wind and rain have separate ambience loops that follow the active weather and pause when the game loses focus.

## Verification

Published the macOS arm64 build. Checked the foliage regions against the source artwork dimensions and verified both stereo WAV loops in the published pack and unpacked AppData. Live animation and playback were not checked.
