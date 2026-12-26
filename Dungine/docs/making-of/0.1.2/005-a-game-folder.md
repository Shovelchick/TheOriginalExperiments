# 005: A Game folder in AppData

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** content, tooling

## The goal

Gather the files that set up the game as a whole into one folder, as the owner asked.

## What we did

`Flow.json`, `Game.json`, `Input.json`, `Pak.json`, `Fonts/`, `SGIntro/` and `TitleScreen/` moved from the top of `AppData/` into `AppData/Game/`. Every path that named them changed with them: the code, the data files, publishing, the art scripts and the tests.

Earlier chapters give the old paths, which were right when they were written.

While checking, we found that the build folders still held the 512-pixel portraits from the first try in chapter 002: restoring the originals kept their older dates, so builds did not copy them again. Those build folders were cleared and rebuilt. The pack was not affected, since publishing reads `src/AppData/`.

## Decisions and trade-offs

- **Folders keep their names** under `Game/`.
- **Only the listed items moved.** `Match.json`, `Dungine/`, `GameBoard/` and the content folders stay where they were.
- **An older unpacked `AppData/` folder must be deleted,** since the game now looks in `Game/`.

## Verification

- The solution built with no warnings or errors, and all 48 tests passed.
- The same recording of spell effects and seeded battles as in chapter 004 matched line for line after the move, when both ran with the same portraits.
- Publishing on macOS worked for `osx-arm64` and `win-x64`.
- A new folder holding only the macOS executable and `AppData.pak` ran, and the real game stepped through its screens using the unpacked data.
- Not checked: the art scripts, which need Windows, and anything else on Windows.

## What's next

Nothing planned.
