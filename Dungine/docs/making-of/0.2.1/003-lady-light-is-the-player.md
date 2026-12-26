<!-- 261205_code -->
<!-- 261205_documentation -->

# 003: Lady Light is the player

- **Date:** 2026-12-05
- **Status:** Done, except the checks listed under Verification
- **Area:** content

## The goal

Replace Dronningen with Lady Light as the player.

## What we did

- `src/AppData/Match.json`: the player's character and portrait are now `Everwoven/LadyLight/LadyLight.json` and `LadyLight-Portrait.png`, so she plays the White deck from chapter 002. The opponents (Zombies, Rats, Bats) are unchanged.
- Tests: the player test is now `LadyLightPlaysAWhiteUnlimitedDeck` (White, 40 cards, at most three of one, 20 to 30 creatures, an interrupt), and the computer-against-computer test expects the player named "Lady Light".
- `src/AppData/README.md` and `docs/lore/Carried-Over.md` say so.

## Decisions and trade-offs

- **Decision:** Dronningen's folder stays in the data, unused, as the other Everwoven who are not in a match; nothing was deleted.
- Lady Light's `title` is empty, so no title shows under her name on the board.

## Verification

Not run: `dotnet build`, `dotnet test` (no SDK in this shell). Not seen on screen: her portrait and name on the board, or a match with her deck.

## What's next

The owner's next item.
