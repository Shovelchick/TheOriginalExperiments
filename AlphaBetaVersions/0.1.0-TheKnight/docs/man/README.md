# The Knight: Manual

*The Knight* is a card battle game. You play Sir Roderick against a computer opponent, the Rats.

This manual describes the game as it is built today. The cards are placeholders, and rules marked **Provisional** are first readings that may change.

## Contents

- [Installing and running](#installing-and-running)
- [Controls](#controls)
- [Starting a game](#starting-a-game)
- [The board](#the-board)
- [Taking a turn](#taking-a-turn)
- [Cards](#cards)
- [Battles](#battles)
- [Winning and losing](#winning-and-losing)
- [Your opponent](#your-opponent)
- [Provisional rules](#provisional-rules)
- [Troubleshooting](#troubleshooting)

## Installing and running

There is no installer or download yet. The game has been run on Windows only.

### If you were given the game as a single file

There is nothing to install. On Windows, double-click `TheKnight.exe`.

On a Mac, open Terminal in the file's folder, run `chmod +x TheKnight`, then `./TheKnight`. macOS may ask you to allow it under Privacy & Security. This has not been tried on a Mac.

The first start can take a few seconds longer while the game unpacks.

### From the source code

To make the single file yourself, see [Publishing](../../README.md#publishing).

You need:

- The [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)
- A copy of this repository
- An internet connection for the first build, which downloads MonoGame and its tools

From the repository's top folder, in PowerShell:

```powershell
dotnet run --project src
```

A window titled **The Knight** opens at 1280 x 720.

## Controls

| Action | Mouse | Keyboard | Gamepad |
| --- | --- | --- | --- |
| Press a button, choose a card or slot | Left click | None | None |
| Skip the studio intro | None | Space or Enter | Start |
| Quit | Close the window | Escape | Back |

A game itself needs the mouse. The game pauses while its window is in the background.

Escape quits at once, without asking, and the game in progress is not saved.

## Starting a game

The studio intro plays first. Then the title appears, and after three seconds the **Play** button. Click it to start.

![The title screen with the Play button](images/title.png)

At the start, each side shuffles its 40-card deck and draws 7 cards. Each side has 20 life. You take the first turn.

## The board

![The board at the start of a game](images/board-start.png)

- **Top half:** the Rats. Their cards in hand are face down.
- **Bottom half:** you. Your hand is along the bottom edge.
- **Slots:** five on each side, facing each other in pairs.
- **Beside each portrait:** the side's name, life, Mana Well, cards left in the deck and cards in the discard pile.
- **Middle line of text:** what to do next, or what just happened.

## Taking a turn

1. **Your Mana Well rises.** It is 1 on your first turn and goes up by 1 on each of your turns. The Rats have their own well.
2. **You draw a card.** This happens automatically.
3. **You cast cards.** Click a card in your hand, then an empty slot. You can cast as many as you can fit.
4. **You click End Turn.** Your cards attack, and then the Rats take their turn.

![A selected card, with the empty slots outlined](images/card-selected.png)

Cards you cannot cast right now are greyed out. Click one to see why: it costs more than your Mana Well, or your board is full. Click a selected card again to put it back.

**Casting does not use up mana (Provisional).** The Mana Well is a limit on each card's cost. With a well of 3 you can cast any number of cards that cost 3 or less.

A card stays in its slot until it is destroyed. You cannot move, remove or replace it. There is no limit to the number of cards in your hand.

## Cards

Each card has three numbers:

| Number | Where on the card | Colour | Meaning |
| --- | --- | --- | --- |
| Casting cost | Top left | Blue | The Mana Well you need to cast it |
| Attack | Bottom left | Red | The damage it deals |
| Defense | Bottom right | Green | The damage in one hit that destroys it |

The current cards are stand-ins. Each deck holds four of each:

| Card | Cost | Attack | Defense |
| --- | --- | --- | --- |
| Placeholder A | 1 | 1 | 1 |
| Placeholder B | 1 | 1 | 2 |
| Placeholder C | 2 | 2 | 2 |
| Placeholder D | 2 | 1 | 4 |
| Placeholder E | 3 | 3 | 2 |
| Placeholder F | 3 | 2 | 4 |
| Placeholder G | 4 | 4 | 3 |
| Placeholder H | 4 | 3 | 5 |
| Placeholder I | 5 | 5 | 5 |
| Placeholder J | 6 | 6 | 6 |

## Battles

After you click **End Turn**, each of your cards attacks in turn, from left to right. Cards cast this turn attack too (**Provisional**). Only the side whose turn it is attacks.

- **A card is opposite:** it blocks all the damage. If the attack is equal to or higher than its defense, it goes to its owner's discard pile. Otherwise nothing happens.
- **The slot opposite is empty:** the other side loses life equal to the attack. That side's portrait flashes red.

Damage does not add up from one attack to the next (**Provisional**). The attacking card is never hurt.

![An attack destroying the card opposite](images/attack.png)

## Winning and losing

A side loses when:

- its life reaches 0 or less, or
- it has to draw at the start of its turn and its deck is empty.

![The end of a lost game, with the Play Again button](images/result.png)

Click **Play Again** to start a new game with freshly shuffled decks.

## Your opponent

The Rats follow a simple plan, set in their data file. They cast their most expensive card they can, and keep going while they can cast. For each card they choose, in order of preference:

1. a slot where its attack would destroy your card opposite,
2. a slot with nothing opposite,
3. any other empty slot.

They then attack by the same rules as you.

## Provisional rules

These are waiting to be confirmed:

| Rule as built | Question still open |
| --- | --- |
| Casting does not use up mana. | Should it? |
| Each side has its own Mana Well. | Or is there one shared well? |
| You go first, and draw on your first turn. | Who goes first, and do they draw? |
| A card can attack on the turn it is cast. | Should it wait a turn? |
| Damage does not add up. | Should damaged cards stay damaged? |
| At the beginning of a turn, only the Mana Well rises before the draw. | What else happens then? |
| The opponent is the Rats. | Who should you fight? |

The numbers behind the rules are in [`src/AppData/Rules.json`](../../src/AppData/Rules.json). See the [AppData guide](../../src/AppData/README.md) for the other files that define the game.

## Troubleshooting

| Problem | What to do |
| --- | --- |
| The build says `TheKnight.exe` is being used by another process. | Close the game window, then run it again. |
| The game stops with a message naming a file in `AppData`. | That file has a missing, misspelled or badly formed setting. Correct it and run again. |
| The Play button is not there. | Wait three seconds on the title screen. |
| Clicking a card does nothing but show a message. | It cannot be cast yet. The message says why. |
