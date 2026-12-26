# 012: A leaner pack

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** tooling

## The goal

Keep `AppData.pak` small by leaving out images the game does not use yet.

## What we did

- `Game/Pak.json` gains an optional `exclude` list, which `tools/PakImages` applies to the staged copy before it resizes: the actors' front and side views and the mobs' front views.
- `AppData/` in the repository is unchanged, so every full-resolution original is still there.

## Decisions and trade-offs

- **An exclude pattern that matches nothing is an error,** like a resize rule, so a typo cannot silently leave files in the pack. For that reason there is no pattern for mob side views, which do not exist.
- **To use a view in the game later,** remove its pattern from `exclude`.

## Verification

On macOS (arm64), from a fresh copy: 52 of 52 tests passed, and publishing made a 13 MB `AppData.pak`, down from 100 MB. The executable ran from an empty folder with the pak and unpacked `AppData/` with no front or side views in it. Not checked: Windows.

## What's next

Direction on the story, opponents, colors and mechanics.
