<!-- 261204_code -->
<!-- 261204_documentation -->

# 030: The Doublestrike keyword

- **Date:** 2026-12-04
- **Status:** Done in code, data and tests; no card uses it yet
- **Area:** code and data

## The goal

The owner asked for a new keyword, Doublestrike: "Deals both Quickstrike and regular combat damage." No cards use it yet. It follows Magic's double strike.

## What we did

- `Doublestrike` is a new keyword in `Card/Keywords.json` with that definition, and in `KeywordRule` and the engine's done list, so a card may list it.
- In combat it deals damage in the Quickstrike step and again in the regular step. In the second step it deals damage only if it is still in the fight, and a blocker that was destroyed or kept by Revive takes none; with Overrun the whole second strike then goes on to the other side. An unblocked creature with Doublestrike hits the other side twice (and Lifedrain gains twice). A blocker with Doublestrike strikes both times too.
- One test covers it: a 2-power Doublestrike creature destroys a 3-defense blocker, strikes together with a Quickstrike blocker, tramples on with the second strike, and hits an open side for double. 117 tests pass.

## Verification

Build clean, tests pass. **Not verified:** on screen; no card has it yet, so it cannot show in play until one does.

## What's next

Give it to cards when the owner wants.
