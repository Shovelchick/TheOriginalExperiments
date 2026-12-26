<!-- 261204_code -->
<!-- 261204_documentation -->

# 032: A Rows button, and A-to-Z lists of the Unlimited cards

- **Date:** 2026-12-04
- **Status:** Done; the button is not yet checked on screen
- **Area:** code and documentation

## The goal

The owner asked for (1) a copy of `unlimited-2ed-side-by-side.md` with the cards listed alphabetically, (2) a text-only version that is easy to read, and (3) a "Rows" button on the Collection screen that toggles between 1, 2 and 3 rows of cards.

## What we did

- **Rows button:** in the top right of the Collection screen, labelled "Rows: 2" and so on. A click goes 1, 2, 3 and back to 1, and the cards are redrawn larger or smaller to fit; the first card on the page stays on it. The `rows` setting in `Game/Collection/Collection.json` is where it starts.
- **`docs/unlimited-2ed-side-by-side-alphabetical.md`:** the same table, one list of all 277 Unlimited cards sorted by name, with the Magic card next to each. A card whose match is uncertain shows its Magic candidates as "one of".
- **`docs/unlimited-2ed-alphabetical.txt`:** plain text, one short block per card (ours, Magic's with its full rules text, and how sure the match is), wrapped to fit a plain viewer.

Counts are unchanged: 120 certain, 1 likely, 156 uncertain.

## Verification

Build clean and tests pass. **Not verified:** the Rows button on screen.

## Follow-up: the Rows button removed

The owner asked for the Rows button to be taken off the Collection screen. It and its code are gone; the page shows `columns` by `rows` cards from `Game/Collection/Collection.json` again (6 by 2). The two A-to-Z lists stay. **Not verified:** on screen.

## Follow-up: cards listed alphabetically

The Collection now shows each set's cards in alphabetical order by name (case-insensitive) rather than file order. **Not verified:** on screen.
