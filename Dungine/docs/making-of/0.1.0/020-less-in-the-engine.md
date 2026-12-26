# 020: Less in the engine

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** content, tooling

## The goal

An audit asked whether anything that defines the game was still written into the code. Three things were worth moving.

## What we did

- **Board styling** (text sizes, borders, spacing, badges and the end of game overlay) moved to the `style` section of `AppData/GameBoard/GameBoard.json`.
- **Opponent behaviour** moved into each mob's data file, as `behavior`: which card to cast first and which slot to prefer. The Rats and Zombies both start with the old behaviour.
- **The font's characters** are now listed in `AppData/Fonts/UiFontArt.json`. Curly quotes, dashes, an ellipsis and common accented letters were added to plain keyboard characters.

## Decisions and trade-offs

- **Behaviour is a ranking, not a script.** It covers different priorities between mobs without a rule language.
- **Left in code for now:** rule behaviour such as how damage works (until the rules are confirmed), where decks are found, the mouse and keyboard handling of the board, and the studio intro's drawing.

## Pictures and attachments

None. The board looks the same as before.

## Verification

- The solution's projects built with zero warnings or errors, and 17 tests passed, including new ones for opponent behaviour.
- The scripted harness played a match and captured six screens before and after. Five were identical and the opening board differed by four pixels.
- The new font characters were seen in the generated font image, not yet in text on screen.

## What's next

Different behaviour for the Zombies once they can be fought.
