# 015: The Kobolds

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** content

## The goal

Give the dormant Kobolds a Red deck (first drafted Purple, then changed to Red on the owner's word).

## What we did

- `Mob/Kobolds/Kobolds.json` keeps its name and description and gains ten Red Kobold creatures (cost 1 to 5), a 40-card deck of four copies each, and the same `behavior` as the other mobs.
- The Kobolds are balanced and sturdy, with more defense and bigger top-end bodies.
- `src/AppData/README.md` and the shipped-data tests count the Kobolds; the library grows from 190 to 200 cards.
- `docs/lore/Kobolds.md` holds the lore, marked Proposed.

## Decisions and trade-offs

- **Not in `Match.json` yet,** pending the owner's word.

## Verification

On macOS (arm64): 52 of 52 tests passed (including unique card ids and names across the library). A Release publish from a fresh copy ran from an empty folder for 8 seconds and unpacked `AppData/Mob/Kobolds/`. Not checked: playing a Kobolds match by hand (they are not in the match), and Windows.

## What's next

Decide which of the Bats, Hags and Kobolds join the match order.
