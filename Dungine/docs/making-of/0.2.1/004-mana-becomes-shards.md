<!-- 261205_code -->
<!-- 261205_documentation -->

# 004: Mana becomes Shards

- **Date:** 2026-12-05
- **Status:** Written, not built or run (see Verification)
- **Area:** gameplay

## The goal

Mana is now called Shards, and it is no longer made every turn. In the new Shard phase each side may put one card from its hand into its Shardwell. A player does it by dragging the card to their portrait. That raises the Shardwell, and the shards to spend, by 1 (future cards may break this rule). Shards can be spent the turn they come in, and the Shardwell fills back up at the start of its side's turn.

## What we did

- **Rename:** Mana is Shards everywhere in code, data and docs (`Shards`, `ShardWell`, `ShardBadge`, `ShardFont`, the card property `"shards"`, the Shard phase, `Game/Fonts/ShardFont.json`). The "Mana Well" is the Shardwell.
- **Rules (`Rules/Rules.json`):** removed `manaWellStart`/`manaWellIncrease` growth and `manaRefills`. Added `shardWellStart` (0), `shardCardsPerPhase` (1) and `shardsPerCard` (1), so a future card can change the rule from data.
- **`Match`:** `PutInShardwell`, `CanPutInShardwell` and `EndShardPhase`. The Shardwell fills back up when a side's turn starts. A board that steps through the phases now shows the computer's Start, Draw and Shard phases every turn, not only the first.
- **The computer** (`SimpleOpponent.ChooseShard`) puts in the card it would least like to cast (an interrupt first), one step into its Shard phase, then moves on.
- **The board:** in the Shard phase a hand card dragged and let go over the player's portrait goes into the Shardwell. The phase waits while the player can still do that. Phase strip label, tooltip and the two counter tooltips are reworded.
- **Tests:** the well-growth and refill tests are replaced by Shard-phase tests; the computer-against-computer test plays the Shard phase.

## Decisions and trade-offs

- **Decision:** the card put into the Shardwell is removed from the hand and goes nowhere else (not the discard pile): it is the Shardwell's. The count is a number, not a pile of cards you can look at.
- **Decision:** no cap on the Shardwell, and the computer always puts a card in if it has one.
- **Decision:** the Cleanup phase no longer refills anything; it is now an empty marker.
- **Not done:** no flying animation to the portrait and no highlight on the portrait while dragging.

## Verification

Not run: `dotnet build` and `dotnet test` (no SDK in the shell used). Not seen on screen: the SHARD phase, dragging to the portrait, the computer's Shard phase, the counters.

## What's next

The owner's next item.
