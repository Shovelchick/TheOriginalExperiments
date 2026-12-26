# The Wizard: Manual

*The Wizard* is a card battle game. You play Mordenhalden, an old wizard who defends the Necroforest. You fight the Rats, and if you win, the Zombies.

This manual describes version 1.0.

## Contents

- [Installing and running](#installing-and-running)
- [Controls](#controls)
- [Starting a game](#starting-a-game)
- [The board](#the-board)
- [Taking a turn](#taking-a-turn)
- [Cards](#cards)
- [Spells](#spells)
- [Battles](#battles)
- [Winning and losing](#winning-and-losing)
- [Your opponents](#your-opponents)
- [Your deck](#your-deck)
- [Changing the game](#changing-the-game)
- [Troubleshooting](#troubleshooting)

## Installing and running

There is no installer or download yet. The game has been run on Windows only.

### If you were given the game

You need two files, kept in the same folder:

- `TheWizard.exe`
- `AppData.pak`

Double-click `TheWizard.exe`. There is nothing else to install. The first start takes a little longer while the game unpacks its files into an `AppData` folder beside it, so put the game somewhere you can write to, such as your Documents folder rather than Program Files.

### From the source code

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0), a copy of this repository and, for the first build, an internet connection. From the repository's top folder, in PowerShell:

```powershell
dotnet run --project src
```

To make the two files above, see [Publishing](../../README.md#publishing).

## Controls

| Action | Mouse | Keyboard | Gamepad |
| --- | --- | --- | --- |
| Skip the current intro | Click | Space or Enter | Start |
| Show the Play button early | Click the title screen | None | None |
| Cast a card | Drag it from your hand | None | None |
| End the turn, press a button | Click | None | None |
| Quit | Close the window | Escape | Back |

A battle needs the mouse. The game pauses while its window is in the background. You can resize or maximise the window, down to 1200 x 700.

**Escape quits at once,** without asking, and the game in progress is not saved.

## Starting a game

The Shovelchick Games intro plays first, followed by the Dungine splash. The title then appears with a clunk, and the **Play** button appears three seconds later. A click brings the button up sooner. Click it to start.

![The title screen with the Play button](images/title.png)

Each side shuffles its 40-card deck and draws 7 cards. Each side has 20 life. Who takes the first turn is chosen at random.

## The board

![The board at the start of a battle](images/board-start.png)

- **Top half:** your opponent, whose cards in hand are face down.
- **Bottom half:** you. Your hand is along the bottom edge.
- **Slots:** five on each side, facing each other in pairs.
- **Beside each portrait:** the name, life, mana, cards left in the deck and cards in the discard pile. `Mana 2 / 3` means 2 left to spend from a Mana Well of 3.
- **Line of text above the middle:** what to do next, or what just happened.

## Taking a turn

1. **Your Mana Well grows.** It is 1 on your first turn and goes up by 1 on each of your turns. Each side has its own.
2. **You draw a card.** This happens automatically, even on the very first turn.
3. **You cast cards.** Drag a card from your hand onto the board. You can cast as many as your mana and slots allow.
4. **You click End Turn.** Your creatures attack, and then your opponent takes a turn.

**Casting spends mana.** A card's cost comes out of your Mana Well until the end of your turn, when the well is full again.

![Dragging a creature onto a glowing slot](images/drag.png)

A card glows when the pointer is over it and while you drag it. A slot that can take the card glows when you drag over it. Let go anywhere else and the card goes back to your hand.

A dimmed card cannot be cast right now. Press on it to see why: it costs more mana than you have, your board is full, or it is a damaging spell with nothing to hit.

## Cards

Every card shows its type and cost at the top (`CREATURE 3`, `SPELL 1`) and its name below.

**Creatures** show two numbers at the bottom left, as `attack/defense`. Attack is the damage it deals. Defense is the damage it takes to destroy it.

- A creature stays in its slot until it is destroyed. You cannot move or replace it.
- **A new creature sleeps.** A "Zzz" shows over it, and it cannot attack until your next turn.
- A creature that can attack this turn has a teal edge and the word **ATTACK**.
- **Damage stays.** The defense number turns orange and shows what is left.

![A newly cast creature, asleep](images/asleep.png)

There is no limit to the number of cards in your hand.

## Spells

A spell acts once and goes to your discard pile.

![Dragging Zap onto an enemy creature](images/spell.png)

**A damaging spell** is dragged onto an enemy creature. It can only hit creatures, never your opponent. Its damage stays on the creature like any other.

**A defensive spell** is dragged onto one of your own creatures and adds defense until your next turn. Damage taken meanwhile stays. If the creature has no defense left when the spell ends, it is destroyed. Mordenhalden's deck has no defensive spells; the knight cards do, for a later time.

## Battles

After you click **End Turn**, each of your creatures that is awake attacks in turn, from left to right. Only the side whose turn it is attacks.

- **A creature is opposite:** it takes all the damage. If that uses up its defense, it goes to its owner's discard pile.
- **The slot opposite is empty:** the other side loses life equal to the attack, and its portrait flashes red.

The attacking creature is not hurt.

## Winning and losing

A side loses when:

- its life reaches 0 or less, or
- it has to draw at the start of its turn and its deck is empty.

![A victory over the Rats, with the Next Battle button](images/result.png)

Beat the Rats and click **Next Battle** to face the Zombies. Each battle starts fresh. If you lose, or after beating the Zombies, **Play Again** starts over with the Rats.

## Your opponents

The Rats and the Zombies play the same simple way. They cast their most expensive card they can, and keep going while they can cast. For each creature they choose, in order of preference:

1. a slot where its attack would destroy your creature opposite,
2. a slot with nothing opposite,
3. any other empty slot.

Their decks hold four of each of ten creatures, and no spells. The Zombies cost more and are sturdier on the whole.

## Your deck

Mordenhalden's 40 cards:

| Card | Cost | Does | Copies |
| --- | --- | --- | --- |
| Mist Sprite | 1 | 1/2 | 4 |
| Ember Imp | 1 | 2/1 | 3 |
| Zap | 1 | 1 damage | 3 |
| Storm Raven | 2 | 2/2 | 4 |
| Cinder Dog | 2 | 1/2 | 2 |
| Mud Golem | 2 | 1/3 | 2 |
| Frost Lynx | 3 | 3/2 | 4 |
| Tide Elemental | 3 | 2/3 | 3 |
| Fire Elemental | 3 | 2/2 | 2 |
| Fireball | 3 | 2 damage | 2 |
| Shadow Panther | 4 | 3/3 | 4 |
| Frost Wolf | 5 | 4/4 | 3 |
| Lightning Bolt | 5 | 3 damage | 2 |
| Storm Drake | 6 | 5/4 | 2 |

There is no deck builder yet.

## Changing the game

After the first run, everything that defines the game is in the `AppData` folder beside it: rules, cards, decks, words, layout, colours, art and sounds. The [AppData guide](../../src/AppData/README.md) lists the files.

- Change a file and start the game again.
- A deck holds exactly 40 cards, with no more than 4 of any one. Both numbers are in `Rules/Rules.json`.
- A new file of cards in `Set/` is picked up automatically. Card ids must be different from one another.
- To get the original files back, delete the whole `AppData` folder. Keep `AppData.pak` for this.

**After you get a new version of the game, delete `AppData`.** Otherwise the game keeps using the old files.

## Troubleshooting

| Problem | What to do |
| --- | --- |
| An error box names a file in `AppData`. | That file has a mistake. Fix it, using the line number if one is given, or delete the `AppData` folder to get the originals back. |
| An error box says `AppData.pak` is missing. | Put `AppData.pak` in the same folder as `TheWizard.exe`. |
| An error box says the pack could not be unpacked. | Move the game to a folder you can write to. |
| Changes after an update do not appear, or an error follows an update. | Delete the `AppData` folder and start the game again. |
| The Play button is not there. | Wait three seconds, or click the title screen. |
| A card will not drag. | It cannot be cast yet. The message says why. |
| There is no sound. | The game plays without sound if the computer has no audio device. There are no sound settings. |
| The build says `TheWizard.exe` is being used by another process. | Close the game window, then build again. |
