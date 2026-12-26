<!-- 261205_code -->
<!-- 261205_documentation -->

# 006: Smaller colour circles that follow the bands

- **Date:** 2026-12-05
- **Status:** Written, not built or seen
- **Area:** rendering

## The goal

Make chapter 005's colour circles 15px and centre them along the ring between the right side of the shard counter box and the right side of the life counter box.

## What we did

- `shardColorCircles.diameter` is 15. `centerDegrees` and `stepDegrees` are removed.
- The arc's two ends are worked out each frame from the bands: where each band's right edge meets the picture, from the band's length (`acos(half length / picture radius)`, up at the top, down at the bottom). Each circle sits in the middle of an equal share of that arc, so they are evenly spread and centred on it. The `gap` outside the outer ring is unchanged (22).

## Decisions and trade-offs

- **Decision:** circles sit at the middles of equal shares, so the first and last do not touch the band edges. Putting the first and last on the edges is a one-line change if wanted.

## Verification

Not run: `dotnet build`, `dotnet test`. Not seen on screen.

## What's next

What the circles show is still open.

## Update: fixed spacing

The owner then asked for the circles to be 10px apart and still centred between the counters. `shardColorCircles.spacing` (10) is the edge-to-edge space, so neighbouring centres are 25 design pixels apart along the circle they follow (`gap` 22 outside the outer ring is unchanged). The group is centred on the middle of the arc between the two bands' right edges, so the equal shares of the first version are gone. Not built or seen on screen; the six circles may not span the whole arc between the counters any more.

## Update: touching the ring

The owner asked for the circles' inner edge to touch the portrait's "inner circle". I read that as the portrait's rings, so `gap` is 0 and each circle's inner edge touches the outer edge of the thin white outer ring, outside the coloured ring. The other reading, the picture's own edge under the rings (which the code's comments also call the inner circle), would put the circles over the coloured ring. Spacing and centring are unchanged. Not seen on screen; the glow round the active portrait (12 wide, on the player's turn) is drawn under the circles' place and may overlap them.

## Update: flush against the inner circle

The owner clarified that the circles sit flush against the *inner* circle, the picture's own edge that the shards and life bands also sit on. The circles' centre radius is now the picture's radius plus `gap` (0) plus half the diameter, so they cover the coloured and outer rings on the right. The earlier "touching the outer ring" reading is replaced. Not built or seen on screen.

## Update: 20px again

The owner asked for the circles to be 20px. `shardColorCircles.diameter` is 20; flush placement, 10px spacing and centring are unchanged. Not built or seen on screen.

## Update: circles start dimmed

Every circle starts 75% dimmed: `shardColorCircles.dimFraction` (0.75) draws it, fill and outline, at a quarter of its brightness. Whether a circle is lit is `PlayerState.LitShardColors` (empty at the start); the board draws a colour at full brightness once it is in that set. Nothing adds to it yet, because how a circle lights up has not been decided. Not built or seen on screen.

## Update: the portrait's colours start lit

At the start of a match the board puts the colours in each side's character file (`colors`) into its `LitShardColors`, so Lady Light starts with White lit and a character with two colours starts with two circles lit. The rest stay dimmed. Not built or seen on screen.

## Update: black outline, and a drag bug

- The circles' outline is 1px black (`borderColor` `#000000`), not white.
- **Bug found by the owner: no card could be dragged to the Shardwell in the Shard phase.** Cause: in `CanDrag`, the new Shard condition was joined with `||` in front of the existing `interrupt ? ... : ...` choice without brackets, so C# read it as `(shard || isInterrupt) ? canCastInterrupt : ...` and returned the interrupt test (false for an ordinary card) exactly when the card could go in the Shardwell. The Shard condition and the choice are now bracketed separately. Not built or seen on screen after the fix.

## Update: darker, not dimmed; black outer ring

- An unlit circle is no longer see-through: it is filled with a much darker shade of its colour (`unlitBrightness` 0.25 replaces `dimFraction`; the red, green and blue values are multiplied by it and the alpha stays full). A lit circle uses its colour as it is. The 1px black border is at full strength either way.
- The owner asked for "the outer/inner circles" to be a black border instead of white. I read that as the portrait's thin outer ring: `portraitRing.outerColor` is now `#000000`. The white borders of the shards, life and pile bands are unchanged, and so is the coloured ring itself (Lady Light's White is `#F2F2F2`). Not built or seen on screen.

## Update: unlit circles have no fill

At the start of a match only the circles that match the portrait's colours are filled; the others show just their 1px black border. `unlitBrightness` is now 0, which means no fill. The dark-shade fill from the last update is kept as a setting: put 0.25 back in `unlitBrightness` to fill an unlit circle with a much darker shade of its colour. Not built or seen on screen.

## Update: outer ring white again

The owner asked for the portrait's rings to be white again: `portraitRing.outerColor` is back to `#FFFFFF`. The colour circles' black borders stay. Not seen on screen.
