<!-- 261207_code -->
<!-- 261207_documentation -->

# 002: The code is named Dungine

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** project, code, docs

## The goal

The project had been named Dungine, but its files still said `TheVampireAndHisDog`. The owner asked for the game project to be renamed too.

## What we did

- `Dungine.slnx`, `src/Dungine.csproj`, `src/DungineGame.cs` and `tests/Dungine.Tests/` replace the old names, moved with `git mv`.
- The namespaces, assembly name, manifest identity, test project and the header of `ProjectInfo.cs` follow.
- The current documents and agent files follow.

## Decisions and trade-offs

- **Kept:** `preferencesFolder` in `Game/Game.json` stays `TheVampireAndHisDog`, so saved preferences still load.
- **Kept:** history (earlier chapters, changelog entries, release notes) keeps the names it was written with.
- **Open:** the README's logo images are still `TheVampire.png` and `HisDog.png`.

## Verification

The solution built with no warnings and all 314 tests passed (macOS). The game was started; its screen was not checked by eye.
