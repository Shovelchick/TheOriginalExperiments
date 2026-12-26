<!-- 261204_code -->
<!-- 261204_documentation -->

# 008: Equal gaps from the divider to the two portraits

- **Date:** 2026-12-04
- **Status:** Superseded by chapter 009 (the player's portrait lines up with its slots again, which ends the equal gaps)
- **Area:** rendering

## The goal

The owner asked for the same space between the top of the player's mana counter and the divider as between the bottom of the opponent's life counter and the divider.

## What we did

- The player's portrait is no longer lined up with its row of slots. Its centre is now worked out from the opponent's: the opponent's life band's foot is some distance above the divider, and the player's mana band's top is that same distance below it. It follows the divider, the portrait sizes and the band sizes, so it holds at every layout setting in data.
- The layout report from `QOTD_DIAGNOSTICS` also lists both portrait centres.

## Decisions and trade-offs

- The player's row of slots keeps its own rule (chapter 005) and no longer shares a centre with the player's portrait, so the two may not line up exactly.

## Verification

Build 0 warnings; tests pass. **Not verified:** on screen.

## What's next

The owner's check, including whether the slots and the portrait need to line up again.
