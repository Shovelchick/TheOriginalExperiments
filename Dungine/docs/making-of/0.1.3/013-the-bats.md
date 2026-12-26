# 013: The Bats

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** content

## The goal

Turn the dormant Bats into a playable Purple opponent.

## What we did

- `Mob/Bats/Bats.json` keeps its name and description and gains ten Purple Bat cards, a 40-card deck (four copies each) and a `behavior`, following the Rats and Zombies. Purple was already a defined color and frame, so no new frame was needed.
- The Bats cost 1 to 5 and lean on attack: low defense, quick to hit.
- `Match.json` lists the Bats as the third opponent.
- `src/AppData/README.md` and the shipped-data tests now count the Bats; the library grows from 170 to 180 cards.
- `docs/lore/Bats.md` holds the Bats' lore, marked Proposed.

## Decisions and trade-offs

- **Third in the order,** after the Rats and Zombies; reorder in `Match.json` if they should come sooner.
- **Card ids and names are unique** across all sets and mobs.

## Verification

On macOS (arm64): 52 of 52 tests passed. A Release publish from a fresh copy ran from an empty folder with the pak, stayed up for 8 seconds and unpacked `AppData/` with the Bats' data and portrait. Not checked: playing the Bats by hand in the window, and Windows.

## What's next

Direction on the Bats' lore and the remaining dormant mobs.
