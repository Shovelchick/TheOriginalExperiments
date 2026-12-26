<!-- 261207_code -->
<!-- 261207_documentation -->

# 026: Flickering torches and torchlight

- **Date:** 2026-12-07
- **Status:** Done, except the checks listed under Verification
- **Area:** dungeon view

## The goal

The torches of chapter 025 must have realistic flickering flames and cast light on their surroundings.

## What we did

- **Flicker:** `TorchArt.Paint` takes how tall the flame stands (`rise`) and which way its tip leans (`sway`). The crawler paints 5 × 5 of these once (25 small pictures) and, about 15 times a second, picks one for each torch from two slowly wandering curves (a few sine waves of different speeds added, so it never settles into a pattern). Each torch has its own time, from its cell, so they do not flicker together.
- **Light on the walls:** `DungeonFloor.LightAt` adds, for each torch, a light that is full at the torch and falls off with the square of the distance to nothing at 3 cells (`LightReach`). Every wall, door, floor band and ceiling band of the view carries its light (`DungeonFace.Light`), and the crawler turns it into a warmer, brighter colour (reds and greens up, blue less), scaled by a shared flicker value that follows the flames. Floors with no torches draw as before.
- **Glow:** a wall with a torch has a warm radial glow (`TorchArt.PaintGlow`), added to the wall behind the torch, which gives the pool of light round it.
- The view is rebuilt at each flicker tick only while a torch or its light is on screen.
- Tests: the flame's height and lean follow `rise` and `sway`; the glow fades; light is full at the torch, falls off and ends at its reach; the glow comes just before the torch and light reaches the near walls and floor but not a far corridor.

## Decisions and trade-offs

- **Decision:** light is worked out for each whole wall or band, not for each pixel, and is not stopped by walls: a wall on the far side of a torch's wall is lit as if the light came through. That is cheap and looks right in a corridor; a proper light map would need a per-pixel shader.
- **Decision:** a torch does not make the dark darker anywhere else, and a dark floor (darkness cells) is not yet lit by it.
- **Not done:** no sound, no light on the party's portraits, and the glow is only on the torch's own wall.

## Verification

Build and tests are in the report. **Not seen on screen:** how fast and how natural the flicker is, how strong the warm light is on the walls (it may need tuning in `Lit`, `LightReach` or the glow's strength), and any cost to the frame rate.

## What's next
