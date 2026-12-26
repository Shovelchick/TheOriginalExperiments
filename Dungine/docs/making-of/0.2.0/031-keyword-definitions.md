<!-- 261204_code -->
<!-- 261204_documentation -->

# 031: New keyword definitions

- **Date:** 2026-12-04
- **Status:** Done in data; not yet checked on screen
- **Area:** data

## The goal

The owner gave new wording for the keyword definitions (the reminder text shown after a keyword on the larger card views and in tooltips of the keywords).

## What we did

The `reminder` of Formation, Quickstrike, Aerial, Ward, Overrun, Revive, Alert, Guardian, Intercept, Swift and Lifedrain in `Card/Keywords.json` was replaced word for word. Doublestrike keeps its wording. One test line that looked for "pay 2 Mana" in Revive's text now looks for "remove it from combat".

## Things to know

- Overrun's text reads "to a the opponent", as given; it was kept verbatim and is probably meant to be "to the opponent".
- Formation's text no longer says the group's owner divides the damage, and Revive's no longer says to pay its cost, though the game still does both: a band's side gives damage to the toughest member, and Revive still costs its number in Mana. The Revive label still shows the cost ("Revive 2"). The text and the rules now differ on those two points until one is changed.

## Verification

Build clean; 117 tests pass. **Not verified:** on screen, that the new texts fit.
