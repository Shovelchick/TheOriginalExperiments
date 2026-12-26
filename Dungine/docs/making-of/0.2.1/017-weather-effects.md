<!-- 261205_code -->
<!-- 261205_documentation -->

# 017. Weather effects

- **Date** 2026-12-05
- **Status** Done
- **Area** Rendering

## The goal

Add animated weather that can draw over any scene and can be previewed in town.

## What we did

`WeatherOverlay` draws sunlight, drifting leaves and gusts, or rain within the scene bounds it receives. Town starts clear. With debug mode on, the upper-right workshop chimney cycles Sunny, Windy and Rainy independently of the time of day.

## Verification

The macOS arm64 build was published. The town configuration and marker were checked in the build output. The weather effects still need a visual check in the game window.
