<!-- 261206_code -->
<!-- 261206_documentation -->

# 011: Mossy limestone walls

- **Date:** 2026-12-06
- **Status:** Done
- **Area:** Dungeon rendering

## The goal

Match the reference's rough gray blocks, deep joints, and sparse moss.

## What we did

The walls use an original limestone texture at `AppData/Dungeon/StoneWall.png`. The texture follows the perspective of each wall face, and mipmaps soften fine detail on distant stones. Wall sides stay darker and the masonry fades into the dungeon fog.

## Verification

The solution built with no warnings or errors. The existing dungeon and floor tests passed when invoked directly, including a check that the shipped wall texture exists. The texture was visually inspected. The result was not checked in the game window.
