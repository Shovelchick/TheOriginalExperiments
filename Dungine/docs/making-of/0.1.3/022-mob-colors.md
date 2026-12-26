# 022: Mob colors

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** content

## The goal

Give each mob type a color of its own, separate from the colors of its cards.

## What we did

- `CharacterData` gains an optional `color`, validated against the frames in `Card/Frames.json` when a deck is loaded; an unknown color is an error naming the file.
- The owner set every mob's color: Purple for the Bats, Hags, Rats, Skeletons, Skeleton Warriors, Purple Slime and Zombies; Red for the Kobolds, Ogres, Red Slime and, for now, the Rainbow Slime; Blue for the Blue Slime; Green for the Green Slime and Spiders.
- `src/AppData/README.md` explains the field; `docs/lore/Mob-Colors.md` records the list.
- A new test checks every mob's color and that a color with no frame is rejected.

## Decisions and trade-offs

- **Optional, not required,** so a future mob without a color still loads.
- **Rainbow Slime is Red "for now",** at the owner's word; its cards use five colors.
- **Nothing draws it yet;** the field is data only, so the card drawing code is untouched.

## Verification

On macOS (arm64): 53 of 53 tests passed (one new; it covers all 14 mobs). A Release publish from a fresh copy ran from an empty folder for 8 seconds and unpacked mob files with the new field. Not checked: playing a match (the Rats and Bats, which are fought, now load with a color, but nothing draws it), and Windows.

## What's next

A use for the field, and a final color for the Rainbow Slime.
