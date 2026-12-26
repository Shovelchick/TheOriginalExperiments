# 029: A boxed mana counter and bigger portraits

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** rendering

## The goal

Make the mana counter a rounded box, and make the portraits and their counters 25% larger.

## What we did

- The mana counter is a rounded box (`style.manaBadge`: `width` 80, `height` 44, `cornerRadius` 12, `textSize` 28), centred on the ring's middle line at the top, wide enough for `value/well`. It keeps the life badge's colours and border.
- The portrait grew from 170 to 212 design pixels (`layout.portraitSize`, 25% more, rounded), the life badge radius from 24 to 30 and its text from 26 to 32. The pile badges follow, being a fraction of the life badge. The ring's 5 and 1 pixel widths and the 5 pixel gaps between badges stay as the owner set them.
- Corner margins now count to the mana box's top edge, so the equal spacing and no clipping still hold.

## Decisions and trade-offs

- **Ring and gap widths not scaled,** since the owner gave them in pixels.
- **The portrait column is wider,** reaching about 225 design pixels, still clear of the first slot at 265.

## Verification

On macOS (arm64): 54 of 54 tests passed. Debug screenshots at 1200×700 and 1448×900 show both portraits with the boxed mana counter, equal margins, and nothing clipped or touching the End Turn button. Not checked: a fresh-copy publish, wider mana values, and Windows.

## What's next

Looking at the board with larger numbers on every counter.
