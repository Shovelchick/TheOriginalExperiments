<!-- 261205_code -->
<!-- 261205_documentation -->

# 020. Thunderstorms

- **Date** 2026-12-05
- **Status** Done
- **Area** Rendering and audio

## The goal

Give sunshafts more distinct widths and slower movement, increase wind activity, and add a thunderstorm.

## What we did

Sunny weather now uses seven distinct shaft widths and takes roughly three times as long to drift across the scene. Wind moves foliage in sixteen regions and sends more leaves over the square. The weather debug chimney now selects Thunderstorm after Rainy. Storms use the swaying foliage, denser rain, a lightning flash and a thunder sound about a second later.

## Verification

Published the macOS arm64 build and checked the packaged storm sound, town configuration, and bounds of all sixteen foliage regions. Live rendering and audio playback were not verified.
