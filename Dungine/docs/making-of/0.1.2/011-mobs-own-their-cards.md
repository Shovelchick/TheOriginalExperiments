# 011: Mobs own their cards

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** content, data loading

## The goal

A mob should carry its own cards in its own file, not borrow them from a shared set.

## What we did

- A character or mob file can now hold a `cards` list. `GameData.LoadSets` reads the cards in `Set/` first, then the `cards` of each `Mob/<Name>/<Name>.json` in folder order, as one library.
- The ten rat cards moved from `Set/TheWizard.json` into `Mob/Rats/Rats.json`, and the ten zombie cards into `Mob/Zombies/Zombies.json`. The cards are the same, so the decks are the same. Before moving them, we checked that only those two mobs' decks used them.
- The Zombies' cards are `"color": "Purple"` with `"subtype": "Zombie"`, like the Rats'.
- Card ids must still be unique across the sets and the mobs, and a repeat is reported with the file it is in.
- `Set/TheWizard.json` now holds 80 cards, the wizard's and the knight's.
- `AppData/README.md` and the data conventions in `AGENT.md` say that a mob owns its cards.

## Decisions and trade-offs

- **Only mobs own cards.** Actors keep using the sets. If an actor should own cards too, the same loading can be extended.
- **The library order changed:** the sets first, then each mob's cards. The shipped-set test follows the new order.

## Verification

- All 49 tests passed, including a new one for mob cards and for a repeated id. The shipped decks of all four characters still build from the new library.
- Published for `osx-arm64`, and a fresh copy of the executable and `AppData.pak` started without an error.
- Not checked: a real match, and Windows.

## What's next

A set of cards for each remaining mob, and the player's cards if the player is to own them.
