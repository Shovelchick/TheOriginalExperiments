<!-- 261203_code -->
<!-- 261203_documentation -->

# 004: Cost circle colours

- **Date:** 2026-12-03
- **Status:** Done in code; not yet checked on screen
- **Area:** rendering, data

## The goal

The circle behind a card's casting cost was dark red when the card could not be cast. The owner asked for black instead, and for the card's own colour when it can be cast.

## What we did

- `blockedCostColor` in `Card/Frames.json` is now `#000000` (it was `#681313`). It is used for the cost circle of a card that cannot be cast, on the full card and in the hand view.
- A card that can be cast has its cost circle in the card's own colour: on the full card the circle is now filled with the frame's plain colour beside the cost (`CardRenderer`, the same sample the hand view already used), so it matches the frame whatever the frame art's own circle looks like. The hand view already covered its circle with that colour, so only its blocked colour changed.
- The words for the setting in `Data/Settings.cs` now say so.

## Decisions and trade-offs

- **Decision:** "the colour of the card" is the frame's own plain colour, read from the frame image, so each of the six colours matches its frame without a second list of colours. A colourless card gets its frame's grey. If the owner wants other colours, they would be a new list in `Card/Frames.json`.
- The "cannot be cast" meaning is unchanged (a card shows it whenever it cannot be dragged now, as noted in *The Lich King's* known issues).

## Verification

Build 0 warnings; 103 of 103 tests pass. **Not verified:** how either circle looks on screen, in the full card or the hand view, on either machine.

## What's next

The owner's check on screen.
