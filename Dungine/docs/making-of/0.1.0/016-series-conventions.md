# 016: Planning for a series

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** docs

## The goal

*The Knight* is the first of several games building toward a complex card/RPG, each in its own repository. The conventions that should survive from one to the next needed to be written down.

## What we did

Added a "Series conventions" section to [`AGENT.md`](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/AGENT.md) covering repository layout, AppData-first design, naming, this journal and shared code. It replaces the shorter data-driven note there.

## Decisions and trade-offs

- **Rules live in the repository,** so a new project for the next game can pick them up from a file.
- **A shared engine library is deferred** until a second game needs the same code.
- **Data file naming is recorded as inconsistent** and left for the owner to settle.

## Pictures and attachments

None.

## Verification

Documentation only. The statements were checked against the current folder layout.

## What's next

When this game is finished, write its "What carries forward" chapter.
