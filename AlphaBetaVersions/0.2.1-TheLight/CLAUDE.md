# CLAUDE.md

Start with [AGENTS.md](AGENTS.md): it routes each kind of task to a specialist in `agents/`. Load the specialists you need, not all of them. [agents/Dungine-Series-Conventions.md](agents/Dungine-Series-Conventions.md) holds this game's conventions and is the one to read first for anything about layout, data or naming.

## Facts agents tend to miss

- TheLight is a C# .NET 11 MonoGame card game, the seventh in the series. Mana is now Shards; the board's code is split into partial files (see the conventions file).
- Game-specific resources, data and information go in `src/AppData/*`; engine-specific ones go in the source code. Define a feature's data first, then have the code read it.
- The first iteration closed on 2026-12-06 at version 0.1.0.0; the next game is *The Vampire and his Dog*. Play opens the town, not a match (see Flow.json); voices live in `src/Audio` and `AppData/Game/Voices.json`.
- Building and testing need the .NET 11 SDK. If you cannot run `dotnet build` and `dotnet test`, say so plainly and do not claim a change works.
- Read a file back after writing it to confirm it saved, and keep its line endings (these files use CRLF).
- Follow the file header stamps (`// YYMMDD_code`, `// YYMMDD_documentation`) described in the conventions file.
- Every meaningful step gets a making-of chapter in `docs/making-of/` and a row in its README.

## Review checklist

DRY; .NET 11/C# and MonoGame best practices; performance; detailed names; formatting and maintainability; missing tests; complete XML docs; remove unused code.

<!-- 261205 -->
