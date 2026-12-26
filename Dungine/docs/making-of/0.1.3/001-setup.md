# 001: Setting up from The Rogue

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** tooling

## The goal

Start *The Dragon*, game 4 in the series, from *The Rogue's* engine and content, so that it builds, publishes and runs before anything new is added.

## What we did

- Copied *The Rogue's* repo-wide files (`global.json`, `nuget.config`, `.config/dotnet-tools.json`, the solution), `src/` (engine and `AppData/`), `tests/` and `tools/` into this repo, and left out `bin/`, `obj/`, `.github/`, and *The Rogue's* docs, README and release notes.
- Renamed the project: `TheDragon.slnx`, `src/TheDragon.csproj`, namespace `TheDragon`, `DragonGame`, `TheDragon.Tests`, the assembly and manifest name, and the window title ("The Dragon").
- Kept every file that was already here (README, AGENT.md, LICENSE, `.gitignore`, `docs/` placeholders, `agents/`, `.github/`) exactly as it was.
- Made a new title word image, `Game/TitleScreen/Dragon.png` ("DRAGON", Arial Black, 2304 px wide, black on transparent), and pointed `TitleScreen.json` and `TitleScreenArt.json` at it. It was drawn with a one-off script on macOS, because `tools/make-title-art.ps1` needs Windows.
- Added this journal and `.github/agents/Dungine-Series-Conventions.md`, a copy of *The Rogue's* series conventions, because `AGENT.md` here does not contain them.

## Decisions and trade-offs

- **All of The Rogue's content came across** (actors, mobs, Alpha00, frames, rules, art) as the starting point. Nothing in it has been confirmed for *The Dragon*; lore status is Open until the owner says.
- **The version is still 1.0.0.0** in the csproj, manifest and `ProjectInfo.cs`, as in *The Rogue*. The README badge says 0.0. Neither was changed.

## Verification

On macOS (arm64), from a fresh copy of the repo: restore, build with no warnings, 52 of 52 tests passed, `dotnet publish -r osx-arm64` made a 41 MB executable and a 100 MB `AppData.pak`, and the executable, copied alone with the pak into an empty folder, ran, and unpacked `AppData/` on first run.

Not checked: Windows build, publish and run (this machine is a Mac), and what the screens look like.

## What's next

The dragon's story, opponents, colors and new mechanics, as the owner directs.
