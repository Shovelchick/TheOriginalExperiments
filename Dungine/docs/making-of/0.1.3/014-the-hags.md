# 014: The Hags

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** content

## The goal

Give the dormant Hags a deck of Red and Purple cards.

## What we did

- `Mob/Hags/Hags.json` keeps its name and description and gains ten Hag creatures (five Purple, five Red, cost 1 to 5), a 40-card deck of four copies each, and the same `behavior` as the other mobs. Red was already a defined frame.
- `src/AppData/README.md` and the shipped-data tests now count the Hags; the library grows from 180 to 190 cards, and the Hags' deck check accepts either of its two colors.
- `docs/lore/Hags.md` holds the Hags' lore, marked Proposed.

## Decisions and trade-offs

- **Not in `Match.json` yet.** The Hags have a deck but are not fought until the owner says where they belong.
- **Creatures only,** like the other mobs, so the computer opponent plays them without new rules.

## Verification

On macOS (arm64): 52 of 52 tests passed (including unique card ids and names across the library). A Release publish from a fresh copy ran from an empty folder for 8 seconds and unpacked `AppData/Mob/Hags/`. Not checked: playing a Hags match by hand (they are not in the match), and Windows.

## What's next

Decide whether the Hags and Bats join the match order.
