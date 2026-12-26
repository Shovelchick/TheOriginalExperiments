# 012: Alpha00, instants and the stack

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** gameplay, content

## The goal

Replace the old Wizard set with a new set of 150 cards, `AppData/Set/Alpha00.json`, in three colors, with creatures, sorceries and instants. The heroes' decks are rebuilt from it: the Knight is White, the Wizard is Blue and the Rogue is Green (her deck waits).

## What we did

- **Cards:** 50 each of White, Blue and Green, all mono-colored: 28 creatures, 12 sorceries and 10 instants. The card names and numbers are design proposals, not lore.
  - White gets small, sturdy creatures, defense spells and healing.
  - Blue gets fragile creatures with more attack, card draw and small damage spells.
  - Green gets big creatures, ramp (Mana Well) and big defense bonuses.
- **No keywords or abilities.** A creature is only cost, attack and defense. A spell has one effect: `damage`, `defenseBonus` (as before), or the new `heal`, `draw` and `mana`.
- **Instants** (`"type": "Instant"`) can be cast at any time, on either side's turn, by dragging them from the hand. They go on a stack and the newest resolves first (last in, first out, as in Magic). After `stackSeconds` without a new instant the newest one resolves. An instant whose creature is gone fizzles. The stack is drawn in the middle of the board. The computer does not cast instants yet.
- **Sorceries** are the old spells, cast on the caster's own turn. A spell with no target (heal, draw, mana) is dropped anywhere on the player's row.
- **Decks:** `SirRoderick.json` now holds a White deck and `Mordenhalden.json` a Blue one, 40 cards each. `Tamora.json` is untouched, so the Rogue has no Green deck yet.
- `Set/TheWizard.json` was removed. The Rats and Zombies keep their own cards.

## Decisions and trade-offs

- **Only instants use the stack.** Sorceries and creatures still resolve at once. Putting them on the stack would let instants answer them, and can be added later.
- **Held mana is what pays for an instant on the opponent's turn.** Mana refills at the end of a side's turn, so a side that holds cards back keeps its full well.
- **The End Turn button counts only sorceries and creatures as moves,** so holding an instant does not keep it dim.
- **The hand dims on the opponent's turn** for cards that cannot be cast then, which it did not before.

## Pictures and attachments

![A Blue hand and two instants on the stack in the middle of the board](assets/012-alpha00-and-instants/stack.png)

The picture is a test board drawn by a throwaway program.

## Verification

- All 52 tests passed, including new ones for the stack order, fizzling, heal, draw and mana, and the shipped set (150 cards, 50 per color, each hero deck one color, every card's color has a frame).
- Published for `osx-arm64`, and a fresh copy of the executable and `AppData.pak` started without an error.
- Not checked: casting an instant by hand in a real game, the computer's turn with the new cards, the balance of the numbers, and Windows.

## What's next

Tamora's Green deck, the computer casting instants, and tuning the numbers once the set has been played.
