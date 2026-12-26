# The Dragon: Manual

*The Dragon* is a one-player card battle. You play Abbazagorath, an ancient Red dragon, against a ladder of opponents. Each side has a deck of 40 cards, 20 life and five slots on the board. Reduce your opponent's life to zero, or make them run out of cards to draw, to win.

This manual describes version 1.0 (2026-12-03). The rules are set by the files in `AppData/` (see its [README](../../src/AppData/README.md)), and the numbers below are what ships.

## Starting the game

1. The game opens with the Shovelchick Games intro, then the Dungine splash, then the title screen. A click, Space, Enter or the Start button skips either intro. Click Play on the title screen.
2. The intros and title show in a fixed-size window; when play begins the window can be resized. It keeps its shape (1200×700), cannot be bigger than your desktop, and snaps back to its shape when you let go of an edge.
3. Esc closes the game, except while an enlarged card is showing (then it puts the card away).

The first time a published copy runs it unpacks `AppData.pak` to an `AppData` folder beside itself. To get the original files back, or an updated game's data, delete that folder.

## The board

The top half is **The Opponent** and the bottom half is **The Player**. Along the line between them are the turn phases and the round **End Turn** button.

- **Portrait and name.** At the left of each side. A ring round the portrait shows the character's colors, and glows while it is that side's turn.
- **Life** is the curved band at the bottom of the portrait. When life changes, the change ("-3" or "+3") appears to its right, fades in, stays a couple of seconds and fades out, while the band flashes red for each point lost or green for each point gained.
- **Mana** is the curved band at the top of the portrait, shown as the Mana you have left over the size of the well (for example 3/4).
- **Deck, discard and destroyed counts** are the three small bands at the left of the ring.
- **Slots.** Five dashed boxes for each side; a creature you cast fills one.
- **Your hand** is the fan of cards along the bottom.

## A turn

The strip shows eight phases: Start, Draw, Mana, Primary, Combat, Secondary, Cleanup and End. The current one is boxed, and the box slides to the next. Primary, Combat and End are real steps; the other five are shown but the game does their work the moment a turn begins, so they are never boxed.

1. **Start of turn.** Your Mana Well rises by one (it starts at 1), your Mana is refilled to the well, and you draw a card. You start with seven cards in hand. A random side goes first, and it draws on its first turn.
2. **Primary.** Cast cards. Drag a card from your hand onto a slot to cast it. A creature goes on an empty slot on your side. A sorcery or instant is dropped on the creature it affects: damage spells on an opposing creature, shield spells on your own. A card costs its number in Mana; cards you cannot cast right now are not glowing, and their cost circle is dark red. You can only cast a sorcery or creature on your own turn with nothing waiting on the stack.
3. **Combat.** Click **End Turn** to start combat. Your creatures attack one at a time from the first slot to the last. A creature cast this turn does not attack. If the opposing slot holds a creature, it takes the damage (damage stays on it, and a creature is destroyed when its damage reaches its defense; the extra does not hit the player). If the opposing slot is empty, the attack hits that side's life directly.
4. **End.** If you hold more than seven cards, click cards in your hand to discard them, one each, until you have seven (the game says "Discard N" above your hand). Then the turn passes.

The opponent plays the same way, by itself.

## Cards

A card has a name, a **cost** (the circle at the top right), a type line, and a set icon at the right of the type bar. Its frame color shows its color: Purple, Red, White, Blue, Green or Colorless.

- **Creatures** have attack and defense, shown as attack/defense in the notch at the bottom right.
- **Sorceries** are spells cast on your turn. **Instants** can be cast at any time, even on the opponent's turn; they wait on a stack and resolve newest first. A spell does exactly one thing: damage, add defense, heal, draw or add Mana. A defense bonus lasts until your next turn.
- **Card art.** A raised or enlarged card shows its art. Cards in your hand at rest are shown without art, so more of their words fit.

### Reading your hand

At rest each card in hand shows its name (on two fixed lines), cost, type, rules text and numbers. **Hover** over a card to raise it to a larger size (270×378 pixels); **right-click** a card in your hand or on the board to enlarge it in the middle of the window, and click anywhere, or press Esc, to put it away.

### Sorting your hand

At the bottom of the screen, just left of where your hand starts, are two controls:

- **The sort name** (NAME at the start). Click it to sort by the next key: Name, Color, Cost, Type, Attack, Defense, Rarity, then back to Name. Ties are put in order by name, then by the other keys. Rarity does nothing yet, because cards have no rarity.
- **The arrow** to its right. Click it to flip between descending (pointing down, the start) and ascending (pointing up). The hand re-sorts at once.

Your hand is sorted by name when a match begins.

## Opponents and winning

You face Zombies, then Rats, then Bats (see `Match.json`). Win to meet the next; lose to restart; after the last win, the ladder restarts. A side loses when its life reaches zero, or when it must draw from an empty deck.

Abbazagorath plays a deck of 40 Red cards from the Alpha One set, at most three copies of any one card.

## Keys and mouse

| Action | Input |
| --- | --- |
| Skip an intro | Click, Space, Enter, or the Start button on a gamepad |
| Quit, or put an enlarged card away | Esc, or Back on a gamepad |
| Cast a card | Drag it from your hand to a slot |
| Start combat | Click End Turn |
| Discard (End phase) | Click a card in your hand |
| Raise a card in hand | Hover over it |
| Enlarge a card | Right-click it; click or Esc to close |
| Sort your hand | Click the sort name; click the arrow to flip direction |

## Known limits

See [Known issues](../KNOWN-ISSUES.md).
