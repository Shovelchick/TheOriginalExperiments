# 019: The Blue and Green Slimes

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** content

## The goal

Give the dormant Blue and Green slimes a deck each in their own color.

## What we did

- `Mob/SlimeBlue/SlimeBlue.json` (Blue) and `Mob/SlimeGreen/SlimeGreen.json` (Green) keep their names and descriptions and each gain ten Slime creatures (cost 1 to 5), a 40-card deck of four copies each, and the same `behavior` as the other mobs. Both frames were already defined.
- `src/AppData/README.md` and the shipped-data tests count them; the library grows from 230 to 250 cards.
- `docs/lore/Slimes.md` holds the lore, marked Proposed.

## Decisions and trade-offs

- **Not in `Match.json`,** as the owner asked for the opponents to be left alone.
- **One chapter for both slimes,** since they were asked together.
- **Purple, Red and Rainbow slimes** are still empty.

## Verification

On macOS (arm64): 52 of 52 tests passed. A Release publish from a fresh copy ran from an empty folder for 8 seconds and unpacked both slime folders. Not checked: playing a match by hand (they are not in the match), and Windows.

## What's next

More mob decks as the owner asks.
