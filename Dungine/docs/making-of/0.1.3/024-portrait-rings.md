# 024: Portrait rings

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** rendering

## The goal

Ring each portrait on the board in the colors of whoever is in it, and let a mob have more than one color, starting with the Rats (Purple and Red; their cards are unchanged).

## What we did

- `CharacterData.Color` became `Colors`, a list. Validation still names the file, and now also rejects an empty list or a repeated color. Every mob file changed from `"color"` to `"colors"`; the Rats list Purple and Red.
- `RoundedShapes.ColorRing` draws a 4 pixel ring and, outside it, a 1 pixel white ring. It is made at the size it has on screen, with smooth edges. Colors take equal arcs from the top, clockwise, and neighbouring colors are smeared where they meet.
- `style.portraitRing` in `GameBoard.json` holds the widths, the outer color, `blendFraction` (how much of an arc is smeared) and a ring color for each frame color name. The palette is a first guess at colors that read well on the board.
- The ring hugs the round picture, found from the opaque pixels of the portrait image, since the circle does not reach the image's edges.
- Tests cover the new list and that every frame color has a ring color. The README and `docs/lore/Mob-Colors.md` are updated.

## Decisions and trade-offs

- **Widths in design pixels** so the ring grows with the portrait.
- **Actors got colors from the owner:** every actor but Jeffery has a `colors` list (Mordenhalden Blue, Sir Roderick White, and so on; see `docs/lore/Mob-Colors.md`). A character with none shows only the white ring.

## Verification

On macOS (arm64): 54 of 54 tests passed. A Debug screenshot at 1200×700 shows the Rats' portrait with a purple and red ring, smeared where they meet, and Mordenhalden's, before his color was set, with the white ring only. A Release publish from a fresh copy ran from an empty folder, unpacked the new fields and drew the board. Not checked: other mobs on the board, and Windows.

## What's next

A color for Jeffery.
