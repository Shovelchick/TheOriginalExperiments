<!-- 261206_code -->
<!-- 261206_documentation -->

# 012: Design mode flag

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** tooling

## The goal

The owner asked for another mode beside debug mode, Design Mode, enabled at startup when `AppData/design.mode` exists. They have not said what it does yet, so this chapter adds only the flag.

## What we did

- `GameData.DesignMode` (`src/Data/GameData.cs`) is true when `design.mode` is in the runtime AppData folder, read once when the game loads, exactly as `DebugMode` reads `debug.mode`.
- At startup the game logs `Design mode enabled/disabled` with the marker path, beside the debug line (shown with `QOTD_DIAGNOSTICS=1`).
- Like `debug.mode`, the marker is never copied by a build and never packed (`src/TheVampireAndHisDog.csproj`).
- Documented in the AppData README, TROUBLESHOOTING and the changelog; `GameDataTests` checks the flag with and without the file.

## Decisions and trade-offs

- **Decision:** a separate flag, independent of debug mode, so either, both or neither can be on.
- **Left out:** anything Design Mode does. No screen reads the flag yet.

## Verification

See the report at the end of this task for whether `dotnet build` and `dotnet test` were run. **Not seen:** the game starting with and without the file, or the log line.

## What's next

The owner says what Design Mode does.
