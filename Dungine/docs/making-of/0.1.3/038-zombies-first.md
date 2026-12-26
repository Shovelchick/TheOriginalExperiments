# 038: Zombies first, in five colors

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** data

## The goal

Make the Zombies the first opponent, and give them all five colors on their portrait ring.

## What we did

- `Match.json` now lists Zombies, Rats, Bats. This reads "change the first opponent from rats to zombies" as swapping the first two, since Zombies were second; if Rats were meant to leave the match, that is a one-entry change.
- `Mob/Zombies/Zombies.json` has `colors` Purple, Red, Green, Blue, White, in that order round the ring from the top. Their cards are unchanged (still Purple).
- `docs/lore/Mob-Colors.md`, `docs/lore/Carried-Over.md`, the AppData README and the tests follow.

## Verification

On macOS (arm64): 56 of 56 tests passed. A Release screenshot at 1448×900 from a fresh copy shows Zombies first with the five-color ring. Not checked: Windows.
