# 008: Colored cards

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** rendering, content

## The goal

Give every card a color and draw colored cards with the owner's card frame templates. The Rats' deck goes first. Its cards use the Purple frame.

## What we did

- A card's JSON can now name a `"color"` (and, for creatures, a `"subtype"`). The ten Rats cards in `AppData/Set/TheWizard.json` are `"Purple"` and `"Rat"`.
- The six blank frames (Purple, Red, White, Blue, Green, Colorless) were rendered once from SVG to 500×700 PNGs in `AppData/Card/Frames/`. The SVG sources are beside them in `Source/`.
- `AppData/Card/Frames.json` lists the frame for each color and where the words go, on the 250×350 frame: name, cost, type line (`CREATURE - RAT`), rules text, and attack/defense. The rules text wraps clear of the notch in the lower right corner.
- `GameBoardScene.DrawFramedCard` draws the frame image scaled to the card, then the words with the card font.
- A card with no color is drawn exactly as before.

## Decisions and trade-offs

- **Frames are PNGs drawn with runtime text,** not SVG. MonoGame cannot draw SVG, and a PNG plus the card font behaves the same on Windows and macOS. Rasterizing at publish or load needs an SVG library on both platforms. To change a frame, edit its SVG and render it again.
- **Black is Purple.** The owner confirmed the Rats are Purple.
- **Sleeping and uncastable cards are tinted** (`spentTint`, `dimmedTint`), since the plain face colors do not apply to a frame.
- **Creature type is `CREATURE - <SUBTYPE>`** from the card's `subtype`. Without one it shows `CREATURE`.

## Pictures and attachments

![The Rats' cards on the board, opponent side top, with the same cards on the player side and in the hand](assets/008-colored-cards/rats-board.png)

The picture is a test board: the Rats' cards on both sides plus two Purple spells, drawn by a throwaway program.

## Verification

- All 48 tests passed. Published for `osx-arm64`, and a fresh copy of the publish folder unpacked `AppData/Card/` and started without an error.
- A throwaway program drew the board with the fresh copy's AppData.
- Not checked: a real game with the Rats (the screen could not be captured or driven), Windows, the other five colors in play.
- Text is small at slot size (about 9 pixels for the name, about 6 for the type line and rules). Sizes are in `Card/Frames.json`.

## What's next

Colors for the other decks, art in the window, and a decision about text size on small cards.
