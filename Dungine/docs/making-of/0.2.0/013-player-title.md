<!-- 261204_code -->
<!-- 261204_documentation -->

# 013: The player's title under their name

- **Date:** 2026-12-04
- **Status:** Done in code and tests; not yet checked on screen
- **Area:** rendering, data

## The goal

The owner asked that, if the player's actor has a title, it shows under their name at half the name's size.

## What we did

- `Title` was already in the character files (for example "Queen of The Darkness" in `Actor/Dronningen`). The board now draws it under the player's name when it is not empty.
- `style.panel.titleScale` (0.5) and `titleGap` (6 design pixels) in `GameBoard.json` set its size, as a fraction of the name's, and its distance from the name.
- **Reading used:** "player actor" is the player's character. Only the player's name gets a title: the opponent's name is above its portrait, where a title below it would run into the mana band. Say if the opponent should show one too.

## Follow-up

The owner asked for the title 25% larger and moved down: `titleScale` 0.5 to 0.625, and `titleGap` 6 to 11 (read "5x down" as 5 more design pixels). From the layout (portrait centre about 450 of 720, name under the life band) the title still ends well above the bottom edge.

## Verification

Build 0 warnings; 104 tests pass. **Not verified:** on screen, including that the title stays inside the window under the name.

## What's next

The owner's check.
