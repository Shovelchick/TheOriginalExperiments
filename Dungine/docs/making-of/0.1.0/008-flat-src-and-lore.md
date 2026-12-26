# 008: A flat `src/` and the first lore

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** tooling, docs

## The goal

Keep the repository simple while there is only one project, and start writing down the world the cards will come from.

## What we did

**Layout.** The game project moved from `src/TheKnight/` up into `src/`. `src/TheKnight.csproj`, `Program.cs`, `KnightGame.cs` and `Content/` now sit directly there, and `TheKnight.slnx` points at the new project path. The old `src/README.md` was removed.

**Lore.** `docs/lore/` now has five documents:

| Document | What it holds |
| --- | --- |
| [Setting guide](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/docs/lore/README.md) | The premise, proposed tone and opening, and links to the rest. |
| [Canon record](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/docs/lore/canon.md) | The owner's premise, missing portrait references and open decisions. |
| [Characters](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/docs/lore/characters.md) | Sir Roderick, Abbazagorath, King Earle and two proposed supporting characters. |
| [Cravenwest and the mountain](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/docs/lore/cravenwest.md) | Geography, people and customs. |
| [Story chronology and cards](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/docs/lore/story-and-cards.md) | The order of events and sample card text. |

## Decisions and trade-offs

- **Flat `src/`.** One project does not need its own subfolder. A test project would be the time to revisit this.
- **Canon and proposals are labelled.** The lore marks what comes from the owner's premise and what is only suggested.

## Pictures and attachments

None.

## Verification

The solution builds from the repository root on Windows with zero warnings or errors. The lore documents were not reviewed for story content here.

## What's next

Settle the open story decisions in the [canon record](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/docs/lore/canon.md).
