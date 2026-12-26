# 030: No more elevators

- **Date:** 2026-12-07
- **Status:** Done, except the check on screen
- **Area:** content, tooling

## The goal

Remove the elevators left on the floors after the editor stopped offering them (chapter 025).

## What we did

- Turned the 10 elevator cells into ordinary floor: one at column 10, row 11 on floors 1 to 4, and one at column 10, row 19 on floors 4 to 9 (counted from 0 at the top left). Floor 10 had none. Walls, doors and notes are as they were.
- Removed `DungeonCell.Elevator`, the `E` map character, the editor's tile and colours, and updated the tests.

## Decisions and trade-offs

- **Decision:** the owner chose removing them over converting them to light sources.
- **Decision:** a floor file that still has an `E` is now refused as an unknown cell. Floors saved elsewhere, such as in a published build, need the `E` replaced with a space.

## Verification

The build had 0 warnings and 0 errors and all 299 tests passed. Nothing was checked on screen.

## What's next

The map editor's scrolling level list.
