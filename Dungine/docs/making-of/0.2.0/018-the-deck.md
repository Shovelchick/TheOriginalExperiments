<!-- 261204_code -->
<!-- 261204_documentation -->

# 018: A deck of cards on the player's side

- **Date:** 2026-12-04
- **Status:** Removed at the owner's request (chapter 019); kept here as the record
- **Area:** rendering, data

## The goal

The owner asked for a "Deck" at the spot they marked with a pink outline in a screenshot: right of the player's portrait and name, below the life counter's level, left of the row of slots, about the size of a card. It should look like a deck of cards.

## What we did

- **Place:** `layout.deck` in `GameBoard.json` (76 by 106 design pixels, 9 units left of the first slot, its top 236 units under the top of the player's slots). The numbers were read from the screenshot against the slot row, so it sits where the outline was.
- **Look:** a pile of face-down card backs, each under the one above shifted 2 units up and to the left, with up to 5 layers (a deck of fewer cards shows fewer). The top card has an outline, an inner border and a round emblem holding the number of cards left. An empty deck shows a dashed outline like an empty slot. `style.deck` holds the colours and sizes.
- **Reading used:** the player's deck only; the opponent has no deck on the board. There is no card-back image yet, so the back is drawn from the board's own colours; an image can replace it later.

## Follow-up: smaller and jumbled

The owner asked for the deck 50% smaller and more jumbled. It is now 38 by 53 (half each way), keeping the same centre (gap 28, top 263). The cards of the pile are at slightly different angles: `style.deck.layerDegrees` lists them top card first (0, -5, 4, -3, 6; the top card is level so its number reads straight), each shifted `layerStep` (1) up and to the left. A card's back is made once as a picture (`DeckBack`, drawn in code at six times the size so it stays sharp when turned), because the board's rounded shapes cannot be rotated. `layers` is replaced by that list.

## Follow-up: 25% larger, beside the portrait

The owner asked for the deck 25% larger, its bottom level with the bottom of the player's life counter and 10 units right of the portrait. It is 48 by 66 (from 38 by 53, 25% larger). Its left edge is `layout.deck.gap` (10) right of the portrait's outer ring, and its bottom edge is the bottom of the life band, worked out from the portrait, ring and band sizes, so it follows them. `layout.deck.top` is gone. The deck is now above the name, level with the life counter; it also clears the first slot (about 8 units spare at 720 high, from the screenshot).

## Follow-up: 5 units from the ring, no emblem

The owner asked for the deck's nearest point to be 5 units from the portrait's outer circle, and for the circle round the card count to go. `layout.deck.gap` is now 5 and means the clearance to the ring: the ring curves away below the portrait's middle, so the deck's left edge is placed at the distance where its nearest point (its upper left corner, or its left edge if the portrait's middle is level with it) is exactly 5 from the ring. Its bottom stays level with the life counter. The round emblem is gone (`emblemFraction` removed); the count is centred on the card inside its inner border, at `textSize` 18, shrinking to fit.

## Follow-up: 25% smaller, 10 units from the ring

The owner asked for the deck 25% smaller and 10 units from the ring, measured as before. It is 36 by 50 (from 48 by 66; 49.5 rounded up) and `layout.deck.gap` is 10. The bottom is still level with the life counter.

## Verification

Build 0 warnings; tests pass. **Not verified:** on screen, including that the pile clears the name, the title and the hand's sort button.

## What's next

The owner's check.
