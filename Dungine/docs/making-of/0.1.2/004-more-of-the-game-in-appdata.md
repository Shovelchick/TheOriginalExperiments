# 004: More of the game in AppData

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** gameplay, content, tooling

## The goal

In time the code is to be an engine, with the whole game in `AppData/`. An audit listed what was still fixed in the source, and the owner asked for the game content and tuning values to move, leaving the game behaving as before.

## What we did

- **Screen order** is in the new `Flow.json`, read by `src/Scenes/SceneFlow.cs`. Screens no longer name the one that follows.
- **Rules** gained six settings in `Rules/Rules.json`: whose creatures each kind of spell goes at, whether excess attack damage reaches the player, when mana refills, how long a defense bonus lasts and whether an empty deck loses.
- **Campaign:** `campaign` in `Match.json` says what follows a win, a loss and the final win.
- **Opponent aim:** each mob's `behavior` says which creature its spells go at.
- **Tuning:** the spell animations' numbers moved into each effect file, a few board offsets into `GameBoard.json`, and the colour of the splash's side bars into `Dungine.json`.
- **Error box:** its title now comes from `Game.json`.

## Decisions and trade-offs

- **Each new rule has a second choice that works,** so the setting means something. Only today's choices are used by the game.
- **New settings are required,** like the others. An `AppData/` folder unpacked by an older build must be deleted.
- **Left in code:** settings file names, the board's arrangement, which screen can be resized, the studio intro's walking figure and the error wording. Card types and spell effects are also still fixed: a new kind of card needs code.
- **The error box keeps a built-in name** for when `Game.json` is what cannot be read.

## Verification

- A temporary program drew every spell effect frame by frame and played 24 battles on the board with fixed random seeds, before and after the change. All 7,657 recorded lines, including a fingerprint of each drawn frame, were identical.
- The solution built with no warnings or errors, and all 48 tests passed.
- Not checked: the new rule choices on screen, Windows, and the error box's title.

## What's next

Card types and spell effects as data, when the game needs a new kind.
