# 003: Real decks and the first spell

- **Date:** 2026-11-30
- **Status:** In progress
- **Area:** gameplay, data, rendering

## The goal

Give each side its own cards, as a first step toward a deck-building game.

## What we did

- Put every real card in one library, `AppData/Cards/Cards.json`. A deck file lists cards from it.
- The Rats play 40 Rats (cost 1, 1/1). The Zombies play 40 Zombies (cost 2, 2/2).
- Added Fire Elemental (cost 3, 2/2) and Cinder Dog (cost 2, 1/2) to the library.
- Added spells to the engine. A spell damages one opposing creature and goes to its caster's discard pile. It needs a target, but no empty slot.

## Decisions and trade-offs

- **Spells hit creatures only,** not the opponent's life. The owner confirmed this.
- **Waiting on Fireball's cost.** Mordenhalden's deck is half Fireballs, so Mordenhalden still uses the placeholder deck until the cost is known.

## Pictures and attachments

![Choosing a target for Fireball. The cost of 1 shown here was made up for this test picture.](assets/003-decks-and-spells/spell-selected.png)

## Verification

On Windows, the build had no warnings or errors and all 24 tests passed. A temporary harness cast a Fireball on the board using scratch data with a made-up cost, and the pictures were looked at. Nobody has played it by hand.

## What's next

Add Fireball and Mordenhalden's deck once its cost is known.

## Update: Fireball costs 4

With the cost known, Fireball joined the card library and Mordenhalden got the real deck: 10 Fire Elemental, 10 Cinder Dog and 20 Fireball. The placeholder card files were removed. A click during the studio intro now skips to the title. The build had no warnings or errors and all 24 tests passed. The click was not tried by hand.

## Update: skipping the title wait

A click on the title screen before **Play** has appeared now shows it at once. That click does not also press the button. The build had no warnings or errors and all 24 tests passed. The click was not tried by hand.
