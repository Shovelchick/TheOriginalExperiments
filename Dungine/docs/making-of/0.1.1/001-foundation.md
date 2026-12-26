# 001: The foundation

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** setup, tooling, docs

## The goal

*The Wizard* is the second game in the series. Before designing how it plays, set up the project the way *The Knight* was left, following its "What carries forward" chapter.

## What we did

- Added the repo-wide files (`global.json`, `nuget.config`, `.config/dotnet-tools.json`, `TheWizard.slnx`) and a .NET 11 / C# 15 MonoGame DesktopGL project in `src/`.
- Carried over the scene system, the `AppData` loader, input bindings, the studio intro, the title screen, on-screen text, the two art scripts and the single-file publish settings.
- Made new title images reading "THE WIZARD".
- Added a placeholder screen behind **Play**, with its words in `AppData/Placeholder/`. A click or skip returns to the title.
- Added a test that loads the shipped data files and checks that their images exist.
- Copied the "Making-of journal" and "Series conventions" sections into `AGENT.md`.

## Decisions and trade-offs

- **Decision:** leave behind the card battle rules, the board screen, the cards, the characters and the opponent. This game's play is not designed yet, and *The Knight* remains available as reference.
- **Decision:** copy the shared code rather than make an engine library. The conventions suggest one once a second game needs the code, and what this game needs will be clearer after its design.
- **Decision:** the title screen keeps the first game's look until the new game has its own.

## Pictures and attachments

None yet.

## Verification

On Windows: `dotnet build` finished with no warnings or errors, and the one test passed. `dotnet publish src -c Release -r win-x64` made a single `TheWizard.exe`, with the expected warning `NETSDK1244`. The published game opened a window titled "The Wizard", was still running after 15 seconds and closed cleanly.

The screens were not looked at while running, and clicking **Play** and the placeholder screen were not tried. macOS was not tried.

## What's next

Design how *The Wizard* plays.

## Update: the characters come across

The same day, `AppData/Actor/` (Sir Roderick) and `AppData/Mob/` (Rats and Zombies) were copied unchanged from *The Knight*, replacing the earlier decision to leave the characters behind. Nothing reads them yet, including the mobs' `behavior` settings, and the data test does not check them. After the copy, the build had no warnings or errors and the test passed.
