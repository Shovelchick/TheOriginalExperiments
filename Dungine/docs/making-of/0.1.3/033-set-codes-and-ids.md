# 033: Set names, set codes and card ids

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** data

## The goal

Let two sets hold a card of the same name, and say in writing that a card name is one card in every set.

## What we did

- `Set/D003.json` became `Set/TheRogue.json` and `Set/D004.json` became `Set/TheDragon.json`. Each file now has a set `name` ("The Rogue", "The Dragon") and a four-capital `code` (`RGUE`, `DRGN`).
- Card ids became `CODE-Card_Name` (`DRGN-Flint_Urchin`). Every deck reference was changed; Abbazagorath's deck uses `DRGN-` ids and Sir Roderick's and Mordenhalden's use `RGUE-`.
- The Dragon now holds real reprints of The Rogue's 150 cards plus its 50 new Red cards (200). `includes` and `GameData.LoadSet` are gone. The library is 490 cards.
- The loader checks that a code is four capitals and unique, that each id is `CODE-Card_Name`, and that same-named cards across sets have the same cost, type, attack, defense, damage, defense bonus, heal, draw, mana, color and subtype. A mismatch stops the game with an error naming the file, the cards and the field.
- The rule is written down in `.github/agents/Dungine-Series-Conventions.md`, `src/AppData/README.md` and `docs/lore/Carried-Over.md`.

## Decisions and trade-offs

- **Reprints are copies of the card data**, so the check, not a reference, keeps them equal. A flavor text or art path may differ; `effect` may differ as it is a look.
- **Mob cards keep their old ids and stay out of the set scheme.** The owner said to leave mobs alone for now; eventually mobs will use cards from sets, but that is a long way off.

## Verification

On macOS (arm64): 55 of 55 tests passed, including temporary-folder tests for reprints, a differing reprint, a wrong id, a bad code and a repeated code. Not checked: Windows.

## What's next

Nothing planned. Mobs using cards from sets is a later change.
