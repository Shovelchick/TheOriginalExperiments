# 016: The Ogres

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** content

## The goal

Give the dormant Ogres a deck of Purple and Green cards.

## What we did

- `Mob/Ogres/Ogres.json` keeps its name and description and gains ten Ogre creatures (five Green, five Purple, cost 1 to 7), a 40-card deck of four copies each, and the same `behavior` as the other mobs. Green was already a defined frame.
- Green Ogres lean on defense, Purple ones on attack.
- `src/AppData/README.md` and the shipped-data tests count the Ogres; the library grows from 200 to 210 cards.
- `docs/lore/Ogres.md` holds the lore, marked Proposed.

## Decisions and trade-offs

- **Not in `Match.json` yet,** pending the owner's word.

## Verification

On macOS (arm64): 52 of 52 tests passed. A Release publish from a fresh copy ran from an empty folder for 8 seconds and unpacked `AppData/Mob/Ogres/`. Not checked: playing a Ogres match by hand (they are not in the match), and Windows.

## What's next

Decide which of the Bats, Hags, Kobolds and Ogres join the match order.
