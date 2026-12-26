# 006: Fireball in flight

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** Rendering

## The goal

Make Fireball look like moving flame and let the impact read clearly on the game board.

## What we did

The flame leads with a bright core and stretches back into a darker tail. The sprite follows the arc, leaving puffs that rise and fade after it lands. At impact, a brief flash gives way to an expanding fire cloud and falling embers. The art generator builds the textures from seeded clusters of soft shapes, so each run produces the same artwork.

The flight and impact still take 0.6 seconds each.

## Verification

The artwork regenerated successfully and the flame, burst, and smoke sprites were inspected. The Windows test run passed all 31 tests. The animation was not playtested in the live game.
