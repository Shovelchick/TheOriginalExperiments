# 002: New rules and a new hero

- **Date:** 2026-11-30
- **Status:** In progress
- **Area:** gameplay, rendering, data

## The goal

Make *The Wizard* play differently from *The Knight*, with Mordenhalden as the hero.

## What we did

- Brought over *The Knight*'s rules engine, board screen, placeholder cards and tests. **Play** now opens the board.
- Changed the rules:
  - Casting takes the cost out of the Mana Well until the turn ends.
  - The side going first is chosen at random.
  - Cards do not attack on the turn they are cast.
  - Damage stays on a card. Its defense badge shows what is left, in orange once damaged.
- Added Mordenhalden in `AppData/Actor/Mordenhalden/`, with a stand-in portrait.
- `Match.json` now lists opponents in order. Beating the Rats leads to the Zombies.

## Decisions and trade-offs

These are first readings, to be confirmed:

- A loss, or beating the Zombies, starts again from the Rats.
- Each battle starts fresh: full life, a new deck and a Mana Well of zero.
- The side going first still draws on its first turn.
- The attacking card is still never hurt.
- Every side uses the placeholder deck until the real decks are described.
- Mordenhalden's description is only "A wizard."

The new rules are settings in `Rules.json`, apart from carrying a battle's result to the next opponent.

## Pictures and attachments

![A battle against the Rats, with damaged cards showing orange defense badges](assets/002-new-rules/damaged.png)

![The Victory screen with a Next Battle button](assets/002-new-rules/won-rats.png)

## Verification

On Windows, the build had no warnings or errors and all 22 tests passed, including computer-against-computer matches against both mobs with the shipped data. A temporary harness drove the board screen with the computer playing both sides, and its pictures above were looked at, as was the start of the Zombies battle. Nobody has played it by hand.

## What's next

The decks for Mordenhalden, the Rats, the Zombies and Sir Roderick.

## Update: the stand-ins replaced real files

The owner had already added Mordenhalden's folder, with a data file and a portrait, while this work was under way. The script that made the stand-ins did not check first and wrote over both. No copy of the originals was found, so they need to be added again. The front and side views were not touched. The "M" portrait in the pictures above is the stand-in.

Sir Roderick is not in this game, so no deck is needed for him. His data stays in `AppData/Actor/`.

## Update: the originals are back

The owner restored Mordenhalden's data file and portrait. Both are used as supplied. The build had no warnings or errors, all 22 tests passed, and the portrait was seen on the board. Stale stand-in copies had to be deleted from the build folders first, because the build only copies a file that is newer than the one already there, and the original portrait is older than the stand-in.
