# 034: A squarer mana band, and the opponent's name above

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** rendering

## The goal

Make the mana band's corners less rounded, and put the opponent's name above its portrait.

## What we did

- `style.manaBadge.cornerRadius` in `GameBoard.json` (design pixels) sets the band's corner radius. The band was fully round-ended (a radius of half its height, 22); it is now 10, the same as the cards and slots. `RoundedShapes.ArcBand` draws a rounded box bent along the ring, with the same total length as before.
- The opponent's name sits above the mana band, and the player's stays below the life badge. Each portrait still has equal margins to the window's edges, with the name counted in that margin.

## Decisions and trade-offs

- **10 is a first guess.** It matches the card corners; change `cornerRadius` to taste.

## Verification

On macOS (arm64): 55 of 55 tests passed. Release screenshots from a fresh copy at 1200×700 and 1448×900 show the squarer band and both names unclipped. Not checked: Windows.
