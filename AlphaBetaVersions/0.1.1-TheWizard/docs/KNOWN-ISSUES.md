# The Wizard: Known issues

Version 1.0.

## Playing

- There is no saved game, settings screen or way back to the title.
- **Escape** quits at once, without asking.
- A battle needs a mouse. A gamepad can only skip the intros and quit.
- There is no music, and the sound cannot be turned off in the game.
- A loss starts again at the Rats, even if you had reached the Zombies.

## Opponents and balance

- The computer opponent follows a simple plan and handles spells poorly.
- Card balance has been checked only with the computer playing both sides.

## Files and versions

- An existing `AppData` folder is never updated. After getting a new version, delete it.
- The game needs to write beside itself the first time, so it will not start from a folder that is read only, such as one under Program Files.
- A mistake found after a file has been read, such as a deck of the wrong size, is reported without a line number.
- `AppData.pak` is large, mostly from art for characters and mobs the game does not use yet.

## Platforms

- Only Windows has been tried. No macOS or Linux build has been run.
- The executable is not signed, so Windows may warn before running it.
