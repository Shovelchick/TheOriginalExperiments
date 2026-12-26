# CLAUDE.md

Start with [AGENTS.md](AGENTS.md): it routes each kind of task to a specialist in `agents/`. Load the specialists you need, not all of them. [agents/Dungine-Series-Conventions.md](agents/Dungine-Series-Conventions.md) holds this game's conventions and is the one to read first for anything about layout, data or naming.

## Facts agents tend to miss

- The Vampire and his Dog is a C# .NET 11 MonoGame card game, the eighth in the series, set up on 2026-12-06 from TheLight 0.1.0.0; its first iteration closed at version 0.2.3.0 on 2026-12-07 and the next, Dungine: Aragorn, is version 0.2.4. The code name is `TheVampireAndHisDog`; the title people see is "The Vampire and his Dog".
- Game-specific resources, data and information go in `src/AppData/*`; engine-specific ones go in the source code. Define a feature's data first, then have the code read it.
- Keep the keyword names and rules (see the conventions file); the Everwoven are the main characters of Vielloom; the game spans many genres.
- TheLight's town, characters, opponents and mobs came across as placeholders. New Game on the title screen opens the town (see `Game/Flow.json`); voices live in `src/Audio` and `AppData/Game/Voices.json`.
- Building and testing need the .NET 11 SDK. If you cannot run `dotnet build` and `dotnet test`, say so plainly and do not claim a change works.
- Read a file back after writing it to confirm it saved, and keep its line endings.
- Follow the file header stamps (`// YYMMDD_code`, `// YYMMDD_documentation`) described in the conventions file.
- Every meaningful step gets a making-of chapter in `docs/making-of/` and a row in its README.
- Work one item at a time, and do not start the next item until the owner asks.

## Review checklist

DRY; .NET 11/C# and MonoGame best practices; performance; detailed names; formatting and maintainability; missing tests; complete XML docs; remove unused code.

<!-- 261207 -->
