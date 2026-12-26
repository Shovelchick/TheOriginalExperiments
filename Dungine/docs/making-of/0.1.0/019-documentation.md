# 019: A manual, a front page and code comments

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** docs

## The goal

With a game to play, make it possible for someone new to run it, understand its rules and read its code.

## What we did

- **Code comments.** XML documentation comments were added or updated across `src/` and `tests/`. The one-line `Side` and `TurnPhase` enums were split so each value could have its own.
- **A player's manual** in [`docs/man/`](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/docs/man/README.md): running the game, controls, the rules as built and screenshots.
- **The repository's front page.** The existing header and logo stay, with an overview, how to run and build, the layout and links added beneath.
- **The journal.** The portrait frame fix is recorded as an update to [chapter 018](018-game-board.md).

## Decisions and trade-offs

- **The manual describes what the game does now.** Rules not yet confirmed are marked "Provisional" and listed together, so they are easy to revisit.
- **Manual pictures are kept apart** from the journal's, in `docs/man/images/`, so they can be replaced as the game changes while the journal keeps its history.

## Pictures and attachments

None. The new screenshots are in the [manual](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/docs/man/README.md).

## Verification

- A build with documentation generation on had no warnings or errors (missing-comment warnings for public members were turned off for that check), and the 14 tests passed.
- Every relative link and image in the manual, the front page and this chapter points to a file that exists.
- The rules in the manual were written from the code and data files. The screenshots come from the scripted harness described in chapter 018.
- Not verified: how the pages look on GitHub, or the steps on a computer without the repository already set up.

## What's next

Update the manual when the real cards arrive and the provisional rules are settled.
