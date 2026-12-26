<!-- 261205_code -->
<!-- 261205_documentation -->

# 016. Town lighting

- **Date** 2026-12-05
- **Status** Done
- **Area** Rendering

## The goal

Make the town change visibly when cycling the time of day from the debug chimney.

## What we did

Each state now draws the town artwork with its own tint from `Game/Town/Town.json`. The town opens at Dawn, then cycles through Daytime, Twilight, Dusk and Night. A click at Night returns to Daytime.

## Decisions and trade-offs

The lighting uses one source image, with a different color for each state.

## Verification

Published the macOS arm64 build and verified the new town data in both its pack and its existing unpacked AppData folder. The local debug marker was preserved. Live clicks and lighting transitions were not checked in a game window.
