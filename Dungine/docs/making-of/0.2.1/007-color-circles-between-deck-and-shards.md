<!-- 261205_code -->
<!-- 261205_documentation -->

# 007: Colour circles between the deck and shards counters

- **Date:** 2026-12-05
- **Status:** Written, not built or seen
- **Area:** rendering

## The goal

Move chapter 006's colour circles from the right of the portrait to the left, between the Deck counter and the Shard counter, sized to fit with a 3px buffer on each side.

## What we did

- The circles now follow the picture's edge on the left, flush against it (`gap` 0), from the top of the Deck box up to the left end of the Shard band. The first colour (Purple) is nearest the Shard counter.
- `shardColorCircles.diameter` is replaced by `buffer` (3). The diameter is worked out each frame from the length of that stretch: `count * d + (count - 1) * spacing + 2 * buffer` equals the arc length at the circles' centre radius, solved for `d` and rounded to a whole pixel. The group is then centred in the stretch.
- `spacing` is 0 (was 10): the stretch is only about 65px, so 10px gaps would leave circles about 2px wide.
- Kept as they were: 1px black border, circles for the portrait's colours filled and the rest empty, white portrait rings.

## Decisions and trade-offs

- **Decision:** "3px buffer on each side" is read as 3px at each end of the row, between the first circle and the Shard band and between the last circle and the Deck box. The owner had not answered the spacing question, so 0 was used.
- Because of whole-pixel rounding, the real buffers can be off by up to about a pixel.

## Verification

Not run: `dotnet build`, `dotnet test`. Not seen on screen.

## Update: 5px outside the outer circle, with space between

The owner asked for the circles to be 5px from the *outer* portrait circle and to have some space between them. `shardColorCircles.gap` is 5, measured from the outer edge of the thin outer ring (not the picture's edge as before), and `spacing` is 3, a size I chose because none was given. The arc's two ends are now worked out at that larger radius (the deck box's top and the shards band's left end), and the diameter still fits the stretch with the 3px buffer, so the circles come out smaller. Not built or seen on screen.

## Update: white outline, 15px out, 5px buffer

The owner asked for a white outline (`borderColor` `#FFFFFF`), 15px from the outer portrait circle (`gap` 15) and the largest circles that fit with a 5px buffer at each end (`buffer` 5). The 3px `spacing` between circles is unchanged. The diameter is still worked out from the stretch, so it is as large as whole pixels allow. Not built or seen on screen.

## Update: 3px closer, 2px smaller, evenly spaced

The owner asked for the circles 3px closer to the portrait (`gap` 12), 2px smaller (`shrink` 2 takes 2px off the diameter that fitted) and evenly spaced. The circles are now spread so the buffer (5px) is at each end and the space between every neighbouring pair is the same, using what is left of the arc after the smaller circles are in. `spacing` now only decides the fitted size before the shrink. Not built or seen on screen.

## Update: centred between the two counters

The group looked off-centre because the arc's ends were measured on the picture's circle, while the circles sit further out and are round, so the space left at the Shard end and at the Deck end differed. Now the first circle's edge is `buffer` away from the Shard band's left end (straight across) and the last circle's edge is `buffer` from the top of the Deck box (straight up), so both ends have the same clearance, and the circles between are evenly spaced. The size is unchanged. Not built or seen on screen.

## Update: code-quality pass

The owner asked for a full quality pass. Because nothing here can be built or run, it was limited to the circle code and the files it touches, so that nothing unverified is changed elsewhere.

- The circle arithmetic moved out of `GameBoardScene` into `BoardGeometry.ColorCircles` (with the `ColorCircleRow` result), beside the board's other number-only layout, so it can be tested without a graphics device. The scene method only reads the settings and draws.
- Dropped the circle code's unused locals, and the lit colours are read once per frame, not once per circle.
- New `ColorCircleTests`: the 5px/3px buffer at both ends, even spacing, the first colour being the highest, `shrink`, `gap`, a one-pixel minimum, and every circle colour having a ring colour in `GameBoard.json`.
- `ShardColorCircles` and `Spacing` XML docs now describe the even spread.
- Not done: the rest of the code base (for example the 2,400-line `GameBoardScene.cs`), which needs a build and the tests to refactor safely.

Not built or run.
