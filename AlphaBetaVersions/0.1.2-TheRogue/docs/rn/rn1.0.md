# The Rogue: Version 1.0 release notes

Version 1.0.0.0, 1 December 2026. See the [changelog](../CHANGELOG.md) for the short list.

## What this is

*The Rogue* is game 3 in a series that builds toward a complex card/RPG. It builds on *The Wizard's* engine and art. You play cards from your hand onto a board of five slots, and your creatures attack and block. You win when the opponent's life reaches zero or the opponent cannot draw a card.

## What's new

### Colors

Every card can have a color, and a colored card is drawn on its color's frame. This release has frames for Purple, Red, White, Blue, Green and Colorless. The Rats and Zombies are Purple.

### The Alpha00 set

A set of 150 cards: 50 each of White, Blue and Green, each color with 28 creatures, 12 sorceries and 10 instants. There are no keywords or abilities. A creature has a cost, attack and defense. A sorcery or instant does one thing: damage a creature, give a creature defense, heal you, draw cards or raise your Mana Well. The Knight plays an all-White deck and the Wizard an all-Blue deck. The Wizard is the player in this release.

### Instants and the stack

An instant can be cast at any time, on either turn, by dragging it onto its target. It waits on a stack, and when no new instant has been cast for a moment, the newest one resolves first. An instant whose creature is gone does nothing. The computer opponent does not cast instants.

### The board

- A round END TURN button. It is dimmed unless you have nothing else to cast, and a light goes round it whenever you can end your turn.
- Larger card slots, and the hand is centered under them.
- A card in your hand grows to 200% when you hover over it.
- The line of messages at the top of the board is gone.
- The window opens at 1200×700 once play begins.
- Text and card frames are drawn at their true size, so they stay sharp.

### Content

- Mobs hold their own cards in their own files. The Rats and Zombies do.
- Tamora, a rogue, has an actor file with a portrait and two full-body views. She has no deck, so she is not in a match.

## Known issues

See [Known issues](../KNOWN-ISSUES.md).
