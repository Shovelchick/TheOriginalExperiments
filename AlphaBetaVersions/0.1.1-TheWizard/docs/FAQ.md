# The Wizard: Frequently Asked Questions

## What is The Wizard?

A card battle game. You play Mordenhalden, an old wizard who defends the Necroforest, against the Rats and then the Zombies. It is the second game in a series that began with [*The Knight*](https://github.com/ShovelchickGames/TheKnight).

## How do I play?

Drag a card from your hand onto the board, then click **End Turn**. The [manual](man/README.md) has all the rules.

## Which files do I need?

`TheWizard.exe` and `AppData.pak`, in the same folder. Nothing else needs installing.

## What is the AppData folder?

The game unpacks `AppData.pak` into it the first time it runs, and plays from those files. You can [change them](man/README.md#changing-the-game).

## I got a new version. Why has nothing changed?

The game never writes over an existing `AppData` folder. Delete the folder and start the game again.

## Can I delete AppData.pak?

Yes, once the `AppData` folder exists. Keep it if you might want the original files back.

## Does it save my progress?

No. Closing the game ends the run.

## Can I build my own deck?

Not in the game. You can edit the deck in `AppData/Actor/Mordenhalden/Mordenhalden.json`: 40 cards, no more than 4 of any one.

## Where is Sir Roderick?

He is not in this game. His data and a deck are kept for a later time.

## Does it run on macOS or Linux?

Only Windows has been tried.

## Why can't my new creature attack?

A creature sleeps on the turn it is cast. It can attack from your next turn.

## Can a spell hit my opponent directly?

No. Damaging spells hit creatures only.
