<!-- 261206_code -->
<!-- 261206_documentation -->

# 010: Weathered dungeon stone

- **Date:** 2026-12-06
- **Status:** Done
- **Area:** Dungeon rendering

## The goal

Give the walls the look of roughly cut stone laid in mortar.

## What we did

The renderer varies the height of the stone courses and the spacing of the vertical joints. Chipped corners, lighter upper bevels, and shaded lower edges give each block depth. The mortar is a subdued gray-brown, and each wall face uses a stable pattern as the party moves.

## Verification

The solution built with no warnings or errors. The existing dungeon and dungeon-floor tests passed when invoked directly because the standard test runner could not open its local socket. The appearance was not checked in the game window.
