<!-- 261204_code -->
<!-- 261204_documentation -->

# 020: Tooltips on the counters and the phase icons

- **Date:** 2026-12-04
- **Status:** Done in code and tests; not yet checked on screen
- **Area:** rendering, data

## The goal

The owner asked for tooltips when the player hovers over the mana, life, deck, discard and removed counters (for the opponent and the player alike) and over the phase icons, but not the triangles between them.

## What we did

- A tip shows after the pointer has rested on its target for `style.tooltip.delaySeconds` (0.4), in a small box beside the pointer that stays inside the board, with long lines wrapped at `maxWidth`. It does not show while a card is enlarged or dragged, or after the game ends.
- **Counters:** each curved band is tested by the box that holds it (the mana band above the portrait, the life band below, and the deck, discard and removed boxes at its left), for both sides. The words are `text.tooltips` in `GameBoard.json`; the mana tip differs if the board shows the Mana Well alone. The removed counter's tip says none are removed yet, since the game has no such mechanic.
- **Phases:** each icon has a `tooltip` in `text.phases`. The triangles between the icons, which switch a phase on or off, have none.
- The curved bands are tested as the rectangle round them, so a corner of the box beside a curve may show a tip a little off the band. The pile boxes are tested only in the combined style that ships; the old three-circle style has no tips.
- The words I wrote are my reading of the rules (for example "Start: the turn begins"); the owner may want to reword them.

## Follow-up: portraits, and bold topics

The owner asked for tips on the portrait images too, and for every tip to show its topic in bold, without a colon, with the description on the next line. A tip is now a topic and a description (`{ "title": ..., "text": ... }` in `text.tooltips` and in each phase's `tooltip`); the topic is drawn in the board's bold font and the description below it in the regular one. The portrait of either side shows the character's name as the topic and its `description` from the character file below; a portrait with no description shows no tip. The counters' boxes are tested first, so the bands on the ring keep their own tips.

## Follow-up: capital letters

The first letter of each description is a capital. The phase tips in the data began in lower case ("the turn begins."), so they are fixed, and the board also capitalises the first letter of any description when it draws it, so the portraits' descriptions and future data follow the rule too.

## Follow-up: sharp at any window size

The owner asked for the tip's text to be clear and sharp at every window size. The tip was drawn with the rest of the board in design pixels, so its words landed on fractions of a screen pixel, which blurs them. It is now drawn in the pass that works in window pixels (as the enlarged card is): the text size is the design size times the window's scale, the box, padding and line heights are whole pixels, and every position is a whole pixel, so the font picture used is the one made for that size and sits exactly on the pixel grid. The pointer position the tip follows is the window's own.

## Verification

Build 0 warnings; 107 tests pass. **Not verified:** on screen, including where each tip shows and that the boxes match the bands.

## What's next

The owner's check and rewording.
