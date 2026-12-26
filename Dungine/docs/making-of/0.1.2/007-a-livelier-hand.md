# 007: A livelier hand

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** gameplay, rendering

## The goal

Five changes to the board the owner asked for: no opponent's hand, only the top half of the player's hand, a card that rises when pointed at, rounder cards, and a dragged card that floats.

## What we did

- The opponent's hand is no longer drawn. The slots and the message moved so the top and bottom of the board balance.
- The hand sits half below the window's lower edge. The card under the pointer rises to show whole, and goes back when the pointer leaves.
- Card and slot corners went from 4 to 10 pixels.
- A dragged card grows a little, bobs, rocks and casts a shadow.

The numbers for all of this are in `AppData/GameBoard/GameBoard.json`.

## Decisions and trade-offs

- **The hand follows the window's edge,** so it stays half hidden in a window taller than 16:9.
- **The opponent's spells leave from the top centre,** since there is no card there to leave from.
- **Settings for the hidden hand were removed** (its position, card size, back colour and border).
- **The pointer keeps a card raised** anywhere from its top down to the window's edge, so it cannot flicker.

## Pictures and attachments

![A card rising from the half-hidden hand, then being dragged with a gentle float](assets/007-a-livelier-hand/hand.gif)

## Verification

- All 48 tests passed, and publishing on macOS worked for `osx-arm64` and `win-x64`.
- A new folder holding only the macOS executable and `AppData.pak` ran.
- A temporary program fed the board a pointer and drew the frames: the hand at rest, a card rising and returning, a drag, and a 1200×700 window. A pointer held at the lower edge did not make a card flicker.
- Not checked: how it feels with a real mouse, an opponent's spell from its new starting point, and Windows.

## What's next

Tuning the motion after the owner has played it.
