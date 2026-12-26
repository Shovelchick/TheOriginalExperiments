# 025: The life badge

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** rendering

## The goal

Move each side's life into a circle at the bottom of its portrait, thicken the portrait ring, and remove the line across the middle of the board.

## What we did

- The ring is 5 pixels wide (`style.portraitRing.width`).
- `style.lifeBadge` in `GameBoard.json` sets a life badge: radius, fill, 1 pixel border, text size and colour. Its centre sits on the ring's middle line at the bottom of the portrait, and the life total is centred in it, both across and by the height of its digits (`UiFont.DrawMiddle`).
- The "Life" line beside the portrait is gone, and `text.life` is now just `{value}`. The opponent's lines start below the badge; the player's portrait moves up so the badge stays on the board.
- The divider line is removed, with its `divider` colour and `dividerThickness` setting. The two halves keep their own shades.

## Decisions and trade-offs

- **The ring's middle line, not its outer edge,** is where the badge is centred, as asked.
- **Badge text uses the board font,** not the card font.
- **Settings removed, not zeroed:** they would have been dead data.

## Verification

On macOS (arm64): 54 of 54 tests passed. A Debug screenshot at 1200×700 shows both badges with 20 centred, the 5 pixel rings, and no middle line. Not checked: a fresh-copy publish for this change, large totals such as 100, and Windows.

## What's next

Showing damage on the badge.
