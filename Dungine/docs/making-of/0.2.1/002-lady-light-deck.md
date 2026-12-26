<!-- 261205_code -->
<!-- 261205_documentation -->

# 002: A deck for Lady Light

- **Date:** 2026-12-05
- **Status:** Done, except the checks listed under Verification
- **Area:** content

## The goal

Give Lady Light (`Everwoven/LadyLight/`, White) a 40-card deck made of white cards from the Unlimited set.

## What we did

- Filled `deck` in `src/AppData/Everwoven/LadyLight/LadyLight.json` with 18 different white Unlimited cards, 40 in all, no more than three of one (Dronningen's rule in the tests; the game's own limit is four in `Rules/Rules.json`).
- **28 creatures** across the curve: Lantern Templar, Radiant Chorister, Gilded Almoner, Stalwart Paladin, Ivory Sentry (Quickstrike), Ivory Marshal and Bannered Sentry (Aerial, Guardian) at three each; Warded Steward (Aerial, Alert), Dawnlit Beacon and Vigil Vestal at two; Chaste Vestal at one.
- **12 spells:** Rally the Halo, Ward the Eclipse, Uplift the Chalice, Restore the Candle (interrupt) and Kindle Trumpet (interrupt) at two each; Soothe the Bell and Hallow the Lantern at one each.
- Added Lady Light to the shipped-decks test in `SetDataTests.cs` and noted the deck in `src/AppData/README.md`.

## Decisions and trade-offs

- **Decision:** Unlimited has only 11 white creatures and 35 white spells, and its spells are only heals and defense bonuses, so the deck leans on creatures. I chose that over filling it with spells.
- She is not in `Match.json`, so no match uses the deck yet.

## Verification

Checked by script that the 40 cards exist in Unlimited, are all White and have no more than three copies. **Not run:** `dotnet build` and `dotnet test` (no SDK here). **Not seen on screen:** the deck in a match.

## What's next

The owner's next item.
