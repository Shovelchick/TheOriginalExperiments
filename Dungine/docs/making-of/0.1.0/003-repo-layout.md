# 003: Moving repo-wide files to the repository root

- **Date:** 2026-11-30
- **Status:** Done (verified on the cloud machine, not yet on Windows or macOS)
- **Area:** tooling
- **Update:** the game project has since moved from `src/TheKnight/` up into `src/` (see [chapter 008](008-flat-src-and-lore.md)). The text below reflects that.

## The goal

Keep `src/` for game code only. The MonoGame setup in [chapter 002](002-monogame-project-setup.md) had put several repo-wide files inside `src/`, which is not where .NET developers expect them.

## What we did

We moved four files from `src/` to the repository root and added a solution file:

- `global.json`, `nuget.config`, `.config/dotnet-tools.json` and `.gitignore` now sit at the root.
- `TheKnight.slnx` is new at the root and lists `src/TheKnight.csproj`.
- `src/` now holds only the game project.

`dotnet build` now works from the repository root.

## Decisions and trade-offs

- **Root, not `src/`.** The SDK pin, package source and tool manifest apply to the whole repo, including the test projects we will add later under `tests/`. Putting them at the root means one setting covers everything.
- **A solution file.** It lets `dotnet build` and IDEs open the whole repo in one step and gives test projects a home later. We used the newer `.slnx` format that the .NET 11 SDK creates by default.
## Pictures and attachments

None.

## Verification

- `dotnet tool restore` and `dotnet build` were run from the repository root on the cloud machine: 0 warnings, 0 errors.
- Not verified: building on Windows or macOS, or launching the game window.

## What's next

Run the game locally to confirm the window, then start on the first card on screen.
