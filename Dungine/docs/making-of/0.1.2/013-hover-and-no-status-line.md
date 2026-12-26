# 013: A bigger hovered card, and no status line

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** rendering

## The goal

Make a card in the hand easier to read when it is hovered, and take the status line off the top of the board.

## What we did

- A card in hand now grows to 200% as it rises (`layout.handHoverScale` in `GameBoard.json`), growing from its bottom edge and staying inside the window. It shrinks back as the pointer leaves, over the same time as the rise. The hovered card is drawn last, over everything else. While it is larger, the area that keeps it hovered is its larger area, so it does not flicker at its edges.
- **Sharp text:** `UiFont` now makes a font image of exactly the size on screen when the font has none, by shrinking its largest image and averaging the pixels each new one covers, so text is drawn at one pixel per pixel and stays sharp at any card size or window size. It applies to all the game's text.
- **Sharp frames:** the six frame PNGs are now 1000×1400 (they were 500×700), and a frame loads with mipmaps, so it is clean when drawn small (a slot) and large (a hovered card on a big screen).
- A card picked up by the grip keeps its grip in proportion, so it does not jump when the drag starts.
- The line at the top of the board is gone, with all of its messages ("needs X in the Mana Well", hits, whose turn it is). The words for them, `messageY` and `messageTextSize` were removed from `GameBoard.json` and the code that reads them.

## Decisions and trade-offs

- **The scale is one number** and applies to the card in the hand, not to a dragged card.
- **The messages were removed, not hidden,** so there is no dead data. A card that cannot be cast is shown dimmed, and the scene still shows hits and spells on the cards themselves.

## Pictures and attachments

![A hovered Blue card at twice its size, over the board](assets/013-hover-and-no-status-line/hover.png)
![A close-up of the hovered card, with the window at twice the size](assets/013-hover-and-no-status-line/hover-closeup-2x-window.png)

The pictures are a test board and a close-up of it with a window of 2400×1400, drawn by a throwaway program.

## Verification

- All 52 tests passed. Published for `osx-arm64`, and a fresh copy of the executable and `AppData.pak` started without an error.
- The hovered card was drawn after the animation had run, in a window of 1200×700.
- Not checked: the shrink on the way back as motion, the card at the window's left and right edges, and Windows.
