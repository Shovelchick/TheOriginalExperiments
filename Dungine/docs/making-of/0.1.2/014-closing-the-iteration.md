# 014: Closing the iteration

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** docs

## The goal

Bring all of the documentation up to date for the end of this iteration, and give it a version.

## What we did

- The version is 1.0.0.0, in `src/TheRogue.csproj`, `src/app.manifest` and `src/ProjectInfo.cs`, and in the README badge.
- The root `README.md`, `src/AppData/README.md` and the series conventions in `AGENT.md` now describe colors and frames, the Alpha00 set, instants and the stack, mobs owning their cards, the new hero decks and the board.
- The `docs/` placeholders were filled in: `CHANGELOG.md`, the release notes (the template file `rnX.Y.md` is now `rn1.0.md`), `ROADMAP.md`, `KNOWN-ISSUES.md`, `FAQ.md`, `TROUBLESHOOTING.md`, `NOTICES.md` and the manual in `docs/man/`.
- `docs/lore/README.md` was empty. It now holds a decision log, with only what the owner said as Canon: the six colors, the Knight White, the Wizard Blue, the Rogue Green, and the Rats and Zombies Purple. Everything else is Proposed or Open.
- Chapters 008, 010 and 012 are marked Done.

## Decisions and trade-offs

- **Tamora being the Rogue is Proposed,** not Canon: the owner has not said it.
- **The characters carried over from the earlier games are Open,** since nothing in them has been confirmed for this game.
- **Nothing was written into `.github/`.** The README still shows the logo from `.github/repo/logo/`, which has the template's name.

## Verification

- All 52 tests passed. The links between the documents were read through; they were not checked by a tool.
- Not checked: that the Windows build of this release runs.

## What's next

The roadmap in `docs/ROADMAP.md`. This iteration's open items are in `docs/KNOWN-ISSUES.md`.
