<!-- 261204_code -->
<!-- 261204_documentation -->

# 022: Phase triangles default to off and are remembered

- **Date:** 2026-12-04
- **Status:** Done; not yet checked on screen
- **Area:** code

## The goal

The owner asked that the triangles between the phase icons be "off" by default, that this be saved in a config file, and that clicking a triangle updates the file so the choice is remembered.

## What we did

- Added `src/Data/PlayerPreferences.cs`: a small JSON file, `preferences.json`, in the player's own application-data folder (`%APPDATA%\QueenOfTheDarkness` on Windows, `~/Library/Application Support/QueenOfTheDarkness` on macOS). It is outside the game folder so it survives updates and `AppData.pak` unpacking.
- With no file (or a damaged one) every triangle is off. The board loads the file when a match starts and saves it each time a triangle is clicked. A file that cannot be written is ignored; a lost preference never stops a game.
- The file holds `autoAdvancePhase`, one true/false per triangle. If the number of phases changes, extra entries are dropped and new ones start off.

## Verification

Two new tests: default off and save/load round trip (including a different triangle count), and a damaged file falling back to off. **Not verified:** clicking a triangle on screen and restarting the game.

## What's next

The owner's check.
