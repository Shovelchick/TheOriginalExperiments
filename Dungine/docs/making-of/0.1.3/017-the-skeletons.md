# 017: The Skeletons

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** content

## The goal

Give the dormant Skeletons a Purple deck.

## What we did

- `Mob/Skeletons/Skeletons.json` keeps its name and description and gains ten Purple Skeleton creatures (cost 1 to 5), a 40-card deck of four copies each, and the same `behavior` as the other mobs.
- `src/AppData/README.md` and the shipped-data tests count the Skeletons; the library grows from 210 to 220 cards.
- `docs/lore/Skeletons.md` holds the lore, marked Proposed.

## Decisions and trade-offs

- **Not in `Match.json`,** as the owner asked for the opponents to be left alone.
- **Separate from `Mob/SkeletonWarriors/`,** which is untouched.

## Verification

On macOS (arm64): 52 of 52 tests passed. A Release publish from a fresh copy ran from an empty folder for 8 seconds and unpacked `AppData/Mob/Skeletons/`. Not checked: playing a Skeletons match by hand (they are not in the match), and Windows.

## What's next

More mob decks as the owner asks.
