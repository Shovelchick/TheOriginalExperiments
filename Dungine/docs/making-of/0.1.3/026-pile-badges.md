# 026: Pile badges

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** rendering

## The goal

Show the deck, discards and destroyed cards in circles on each portrait, beside the life badge.

## What we did

- Three circles, first 20% smaller than the life badge (0.8) and then 50% smaller (0.4), then 25% larger, then 50% larger again (0.75), then 25% smaller (`style.pileBadges.sizeFraction` 0.5625), sit on the colored ring's middle line. At the owner's word, Discarded is centred on the left side (9 o'clock, `middleDegrees` 90), with Deck 5 pixels from it on the side nearer the life badge and Destroyed 5 pixels from it on the other. This replaced the first layout, where Deck sat 10 pixels from the life badge and the others followed up the ring, so the fixed gap from the life badge no longer exists.
- The "Deck" and "Discard" lines beside the portrait are gone; their numbers live in the circles, and `text.deck`, `text.discard` and the new `text.destroyed` are just `{value}`.
- Destroyed shows 0, because destroying cards is a future mechanic.

## Decisions and trade-offs

- **Gaps are straight edge-to-edge distances** between circles, worked out round the ring (a chord, not the arc length). The two differ by under a pixel here.
- **Numbers only,** with no labels in the circles.

## Verification

On macOS (arm64): 54 of 54 tests passed. A Debug screenshot at 1200×700 shows both portraits with the four circles on the ring; at 0.5625 the pile numbers are about 10 pixels tall. Not checked: a fresh-copy publish for this change, three-digit counts, and Windows.

## What's next

Counting destroyed cards when the mechanic exists.
