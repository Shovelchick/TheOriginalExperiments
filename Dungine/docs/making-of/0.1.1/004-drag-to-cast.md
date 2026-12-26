# 004: Drag to cast

- **Date:** 2026-11-30
- **Status:** In progress
- **Area:** input, rendering

## The goal

Make casting feel like playing a card, and show which creatures cannot attack yet.

## What we did

- A card in hand glows when the pointer is over it.
- Casting is now a drag from the hand to a slot, replacing click-then-click. The card glows while it is dragged, and so does a slot under it that can take it.
- Fireball is dragged onto an enemy creature, which glows when it is a valid target.
- Letting go anywhere else returns the card to the hand.
- A newly cast creature shows rising "zzZZ" letters until its side's turn ends, for the opponent too.

## Decisions and trade-offs

- **The turn ends after the attacks,** so the letters stay up while the other cards attack. This shows why the new ones do not.
- **Only the slot under the card lights up.** The old outlines on every empty slot were removed.
- Glow size and strength, the letters, their size, speed and rise, and both colours are in `GameBoard.json`.

## Pictures and attachments

![Dragging Cinder Dog over a glowing empty slot](assets/004-drag-to-cast/creature-drag.png)

![A newly cast Cinder Dog with sleeping letters](assets/004-drag-to-cast/asleep.png)

## Verification

On Windows, the build had no warnings or errors and all 25 tests passed. A temporary harness fed pointer positions to the board screen to hover, drag creatures and a Fireball, and drop a card away from the slots, and the pictures were looked at. Nobody has tried it with a real mouse, and the animation has only been seen as still frames.

## What's next

Try it by hand and tune the glow and the letters.

## Update: mob decks move home

The Rats' and Zombies' decks moved into `Mob/Rats/Rats.json` and `Mob/Zombies/Zombies.json`, and their separate deck files were removed. Mordenhalden's deck is still a file in `Cards/`. The build had no warnings or errors and all 25 tests passed.

## Update: a cartoon sleep cloud

The floating letters were replaced by an animation in the middle of the card: a cloud with small puffs, on which purple "Zzz.." pops up and fades in a loop. The art is original, drawn by `tools/make-sleep-art.ps1` in the style of a reference picture the owner supplied; that picture is not used or traced. Placement and timing are in `GameBoard.json`. The cloud covers the card's name while it sleeps. The build had no warnings or errors, all 25 tests passed, and the frames below were looked at as stills.

![Eight frames of the sleep animation on a Cinder Dog card](assets/004-drag-to-cast/sleep-frames.png)

## Update: smaller and softer

At the owner's request the sleep icon is 25% smaller, partly see-through, and now fades in and out as a whole with each loop. `scale`, `opacityFraction` and `fadeFraction` in `GameBoard.json` set these. The build had no warnings or errors and all 25 tests passed. The picture above shows the earlier, larger version.

## Update: one fade in, one fade out

The icon no longer fades with every loop. It fades in once when a creature is cast and out once when that turn ends, while the "Zzz" keeps popping up in between. `fadeInSeconds` and `fadeOutSeconds` in `GameBoard.json` set the two times, replacing `fadeFraction`. The build had no warnings or errors, all 25 tests passed, and still frames of the fade in, the loop and the fade out were looked at.

## Update: black letters

The "Zzz" and its dots are now black instead of purple, with a white edge (`letterOutlineColor`) so that the letters stay distinct, changed in `SleepArt.json` and redrawn. The build had no warnings or errors and all 25 tests passed.

## Update: actors carry their decks

Mordenhalden's deck moved into `Actor/Mordenhalden/Mordenhalden.json`, so every character and mob now holds its own deck. Sir Roderick has one too (10 each of Shield, Sword Strike, Battle Dog and Squire) for when he is an opponent; no match uses it yet.

Shield is a new kind of spell: +2 defense on one of the caster's creatures until the caster's next turn. Damage uses up the bonus first, so a creature does not die just because the shield ends. That is our reading, to be confirmed. The build had no warnings or errors and all 26 tests passed, including computer games using Sir Roderick's deck. The shield was not looked at on screen.

## Update: a resizable window

The window can now be resized and maximised, down to 1200x700 (set in `Game.json`). The board scales evenly and stays centred, with its two halves reaching the window's edges, where before it would have stretched. MonoGame has no minimum-size setting, so `src/WindowLimits.cs` asks SDL, the library underneath it.

Sharper large text exposed stray marks beside some letters, fixed by padding the font images more in `tools/make-ui-font.ps1`. The published game was asked for a 700x400 window and stayed at 1200x700; board pictures at three window shapes were looked at. Dragging the window edge by hand was not tried.

## Update: card sets

Cards now come in sets, with room for themes later. `Cards/Cards.json` became `Set/TheWizard.json`. Every file in `Set/` is read into one library, so adding a set needs no other change, and a card id used twice stops the game with a message naming both files. The build had no warnings or errors and all 27 tests passed.
