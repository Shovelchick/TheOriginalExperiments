# 030: A curved mana band

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** rendering

## The goal

Make the mana counter curve with the portrait ring instead of being a straight box.

## What we did

- `RoundedShapes.ArcBand` draws a band along the ring's middle line, centred at 12 o'clock, with rounded ends and the life badge's border. It is made at the size it has on screen, one pixel at a time, from each pixel's distance to the arc.
- `style.manaBadge` is now `width` (length along the ring, 100), `height` (thickness across it, 44) and `textSize` (28). `cornerRadius` is gone, since the ends are simply round. The text stays level in the middle of the band.

## Decisions and trade-offs

- **Level text** rather than text bent along the arc, which would be hard to read at this size.

## Verification

On macOS (arm64): 54 of 54 tests passed. Debug screenshots at 1200×700 and 1448×900 show the band arching over both portraits with the Mana centred. Not checked: a fresh-copy publish, longer values, and Windows.

## What's next

Checking the band with two-digit Mana.
