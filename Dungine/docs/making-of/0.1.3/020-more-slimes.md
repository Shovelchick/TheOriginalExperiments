# 020: The Purple, Red and Rainbow Slimes

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** content

## The goal

Finish the slimes: a deck for the Purple, Red and Rainbow slimes.

## What we did

- `Mob/SlimePurple/SlimePurple.json` (Purple), `Mob/SlimeRed/SlimeRed.json` (Red) and `Mob/SlimeRainbow/SlimeRainbow.json` keep their names and descriptions and each gain ten Slime creatures (cost 1 to 5), a 40-card deck of four copies each, and the same `behavior` as the other mobs.
- The Rainbow Slimes hold two cards of each of Purple, Red, White, Blue and Green; Colorless is left out. All those frames were already defined.
- `src/AppData/README.md` and the shipped-data tests count them; the library grows from 250 to 280 cards.
- `docs/lore/Slimes.md` gains the new slimes, marked Proposed.

## Decisions and trade-offs

- **Not in `Match.json`,** as the owner asked for the opponents to be left alone.
- **Rainbow cards are creatures only,** so a mixed-color deck needs no new rules.

## Verification

On macOS (arm64): 52 of 52 tests passed and a Release publish from a fresh copy ran from an empty folder for 8 seconds and unpacked all three folders, run after the data and tests were in place. Not checked: playing a match by hand (they are not in the match), and Windows.

## What's next

More mob decks as the owner asks.
