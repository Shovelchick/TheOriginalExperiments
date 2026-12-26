<!-- 261205_code -->
<!-- 261205_documentation -->

# 005: A circle for each colour by the player's portrait

- **Date:** 2026-12-05
- **Status:** Written, not built or seen (see Verification)
- **Area:** rendering

## The goal

The owner marked six spots in an arc along the right edge of the player's portrait (a screenshot) and asked for a 20px circle for each colour there.

## What we did

- `GameBoard.json` style `shardColorCircles`: `diameter` 20, `gap` 22 outside the outer ring, `centerDegrees` -9, `stepDegrees` 16, a 1px outline (white at first, black from the update below), and the six colours in order (Purple, Red, White, Blue, Green, Colorless). The angles and gap were estimated from the screenshot.
- Each circle is filled with its colour from `portraitRing.colors`. A name with no colour there is an error naming the file.
- `GameBoardScene.DrawShardColorCircles` draws them for the player's portrait only, after the rings. New settings record `ShardColorCircles` in `Data/Settings.cs`.

## Decisions and trade-offs

- **Decision:** the circles only show the six colours; what they should show (shards of each colour, a count, which are lit) is not decided. The code and docs do not say, so I asked the owner.
- **Decision:** the opponent's portrait has none.

## Verification

Not run: `dotnet build`, `dotnet test`. Not seen on screen: the circles' position against the pink marks, and whether they clash with the pile counters or the Shardwell band.

## What's next

What the circles show.
