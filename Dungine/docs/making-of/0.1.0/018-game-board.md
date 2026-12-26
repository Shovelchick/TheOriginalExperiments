# 018: The game board

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** gameplay, content, tooling

## The goal

Make the Play button start a game: the first set of card battle rules, playable from start to finish against a computer opponent.

## What we did

- **Rules as data.** `AppData/Rules.json` holds the numbers: 20 life, 5 slots, a 7-card opening hand, a 40-card deck and a Mana Well that starts at 1 and rises by 1.
- **A rules engine** in `src/Rules/` that does not depend on MonoGame, so it can be tested on its own.
- **The board** (`src/Scenes/GameBoardScene.cs`), with the opponent on top and Sir Roderick below. Click a card, then an empty slot, then **End Turn**. Layout, colours, timing and words are in `AppData/GameBoard/GameBoard.json`.
- **An opponent.** The Rats cast their most expensive card they can, preferring a slot where it destroys the card opposite.
- **Placeholder cards.** Ten stand-ins named "Placeholder A" to "J", four of each. Both sides use the same deck until the real cards are designed.
- **Text on screen.** `tools/make-ui-font.ps1` turns a font into images in `AppData/Fonts/`, following the title art.
- **Tests** in `tests/TheKnight.Tests/` (`dotnet test`).

## Decisions and trade-offs

These are first readings of the rules, still to be confirmed.

| Question | Current reading | Setting in `Rules.json` |
| --- | --- | --- |
| Is mana spent? | No. The well is a limit on each card's cost, so any number of cheap cards can be cast. | `castingSpendsMana` |
| One well or two? | Each side has its own, rising on its own turns. | None |
| Who goes first, and do they draw? | The player, and yes. | `firstSide`, `firstSideDrawsOnFirstTurn` |
| Can a new card attack at once? | Yes. | `newCardsCanAttack` |
| Does damage add up? | No. A blocker is discarded only if one attack reaches its defense. The attacker is never hurt. | None |
| In what order do cards attack? | All of them, left to right. | None |

The rules line "At the beginning of every turn," was unfinished. For now the well rises there.

## Pictures and attachments

![The board with a card selected, empty slots outlined and the End Turn button](assets/018-game-board/card-selected.png)

![A blocker being destroyed during the battle](assets/018-game-board/attack.png)

![The defeat screen with a Play Again button](assets/018-game-board/result.png)

## Verification

- The solution built on Windows with zero warnings or errors, and 14 tests passed, including 50 seeded games played computer against computer to the end.
- A temporary harness drove the title and board with simulated clicks through a whole match and Play Again, and captured the pictures above.
- The game was launched and was still running after 20 seconds. It has not been played by hand with a real mouse.

## What's next

The real cards and decks, and any changes to the rules above.

## Update: portrait frames

The black square around each portrait was removed. The red flash when a side takes a direct hit stays. The hand also got a little wider, so eight cards no longer overlap.

![The opening board, with unframed portraits](assets/018-game-board/board-without-frames.png)
