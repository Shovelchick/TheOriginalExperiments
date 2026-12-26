<!-- 261206_code -->
<!-- 261206_documentation -->

# 006: Stonework in the Undercroft

- **Date:** 2026-12-06
- **Status:** Done
- **Area:** Dungeon rendering

## The goal

Give the Undercroft the look of a built stone dungeon, with courses visible both straight ahead and along the corridors.

## What we did

The dungeon draws staggered courses of gray-brown blocks with dark mortar joints. The blocks pick up the existing distance fog, and the corridor sides stay darker than the walls straight ahead. `Dungeon/Dungeon.json` controls the number of courses, the block width and the mortar spacing.

## Decisions and trade-offs

- The renderer projects the joints onto each wall so they narrow with distance along a corridor. It reuses the projected triangles until the party moves or the view changes size.

## Verification

The solution built with no warnings or errors. The standard test runner was blocked by a socket permission error, so all six existing dungeon tests were run directly and passed. The wall appearance was not checked in the game window.
