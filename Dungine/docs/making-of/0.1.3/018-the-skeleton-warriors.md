# 018: The Skeleton Warriors

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** content

## The goal

Give the dormant Skeleton Warriors a deck of Purple and Red cards.

## What we did

- `Mob/SkeletonWarriors/SkeletonWarriors.json` keeps its name and description and gains ten creatures (five Purple, five Red, cost 1 to 5), a 40-card deck of four copies each, and the same `behavior` as the other mobs.
- `src/AppData/README.md` and the shipped-data tests count them; the library grows from 220 to 230 cards.
- `docs/lore/SkeletonWarriors.md` holds the lore, marked Proposed.

## Decisions and trade-offs

- **Not in `Match.json`,** as the owner asked for the opponents to be left alone.
- **Armed counterpart to the Skeletons,** with more attack and Red strikers.

## Verification

On macOS (arm64): 52 of 52 tests passed. A Release publish from a fresh copy ran from an empty folder for 8 seconds and unpacked `AppData/Mob/SkeletonWarriors/`. Not checked: playing a match by hand (they are not in the match), and Windows.

## What's next

More mob decks as the owner asks.
