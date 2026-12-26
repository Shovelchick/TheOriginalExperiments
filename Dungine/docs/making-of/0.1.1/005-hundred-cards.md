# 005: A hundred cards

- **Date:** 2026-11-30
- **Status:** In progress
- **Area:** gameplay, data

## The goal

Turn the first set into a real one: 100 different cards, with each side drawing only on its own.

## What we did

- Filled `AppData/Set/TheWizard.json` with 10 rats, 10 zombies, 40 wizard cards and 40 knight cards. The nine cards the owner had already described keep their numbers.
- Rebuilt all four decks, still 40 cards each. The Rats and Zombies run four of each of their ten cards. Mordenhalden and Sir Roderick take a selection from their forty, with at most four of a card.
- Added `maxCopies` to `Rules.json`, so a deck with too many of a card is an error.

## Decisions and trade-offs

- **Only the two existing kinds of spell** are used: damage to an enemy creature, and extra defense for one of your own.
- **Stats follow the owner's lean scale,** where attack plus defense is a little above the cost.
- **Fireball stays at cost 4 for 2 damage,** and the other damage spells are priced upward from it (3 damage costs 5, and so on), which makes large spells expensive.
- **No two cards in a group share the same cost and numbers.**

## The decks

| Cost | 1 | 2 | 3 | 4 | 5 | 6 | Average |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Rats | 12 | 12 | 8 | 4 | 4 | 0 | 2.4 |
| Zombies | 4 | 12 | 12 | 4 | 4 | 4 | 3.1 |
| Mordenhalden | 10 | 8 | 9 | 6 | 5 | 2 | 2.9 |
| Sir Roderick | 9 | 9 | 9 | 8 | 3 | 2 | 2.8 |

## Verification

On Windows, the build had no warnings or errors and all 29 tests passed. A throwaway program played 4000 games for each pairing with the simple computer opponent on both sides. The first-named side won: Mordenhalden against the Rats 55% and the Zombies 58%, Sir Roderick against the Rats 56% and the Zombies 50%, and Mordenhalden against Sir Roderick 55%. The simple opponent plays spells poorly, so these only show that nothing is wildly lopsided. Nobody has played the new decks by hand.

## What's next

Play them, then adjust. The Zombies are meant to be the harder second fight but are about as hard as the Rats.
## Update: Fireball and Shield settled

The owner agreed Fireball was too dear: it now costs 3, down from 4. The owner also settled Shield: when it wears off, the creature survives only if it has 1 or more defense left. This replaces the earlier rule, where damage used up the bonus first. The other damage spells keep their costs.

Lance Charge, the knight card matching Fireball, then also dropped from 4 to 3.

The rules file also moved to its own folder, `AppData/Rules/Rules.json`.

## Update: rounded corners

Cards, card backs, slots and the marks and glows around them now have slightly rounded corners, set by `corners` in `GameBoard.json`. `src/RoundedShapes.cs` draws them, making the curves at their on-screen size so they stay smooth when the window is resized.

## Update: the Fireball flies

Casting Fireball now sends an animated fireball from the card's place in the hand, along an arc, to its target, where it explodes. The target stays as it was until the fireball lands, and play waits for the explosion to finish. The art is original, drawn by `tools/make-effect-art.ps1`. This is a general hook: any spell card can name an `effect` file in `AppData/Effects/`, so other spells can have their own later.

## Update: a new card face

The owner pointed to another project of theirs for how cards should look, and the style was re-created here without copying its files: dark cards with a coloured bar and type line (teal for creatures, rose for spells), the cost beside the type, the name on up to two lines in a fixed-width font, a line saying what a spell does, and attack/defense bottom left. A creature that can attack shows a teal edge and "ATTACK"; a sleeping one is darker. Cards took a 5:7 shape and 4-pixel corners. The colours, sizes and words are in `GameBoard.json`. Slots, glows and the way the hand behaves are unchanged.
