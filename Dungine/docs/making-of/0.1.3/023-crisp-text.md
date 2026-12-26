# 023: Crisp text and dashed slots

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** rendering

## The goal

Make card and board text as sharp as possible at every window size, and draw empty card slots with a 1 pixel dashed outline.

## What we did

- Text used font images made ahead of time by a Windows-only script at three sizes (16, 24 and 48 pixels). Other sizes were shrunk from the 48 pixel one at run time, and anything larger, such as a card on a big window or a lifted card, was stretched and went soft.
- `src/UiFont.cs` now rasterizes a TrueType font at run time with StbTrueTypeSharp (a small NuGet package that is public domain and works the same on Windows and macOS). It makes each letter at the size the text really is on the screen, packs it into a small image, and caches it. Where the text is not turned, each letter is set on a whole screen pixel. A line's width comes from the font's unscaled letter widths, so wrapping and fitting come out the same at every size.
- The lifted (dragged) hand card has its own scale and tilt; its text is now made at the size it really appears.
- `Game/Fonts/UiFont.json` and `CardFont.json` now name a font file: Liberation Sans Bold for the board and Inconsolata Bold for the cards (both SIL OFL, with their licences beside them). Consolas and Segoe UI cannot be shipped. The old font images, `UiFontArt.json`, `CardFontArt.json` and `tools/make-ui-font.ps1` are removed.
- Empty slots are drawn with a dashed outline made at the slot's size on screen, one pixel thick, in `RoundedShapes.DashedOutline`. `style.slotOutline` in `GameBoard.json` sets `width`, `dash` and `gap` in screen pixels; it replaces `borders.slot`.

## Decisions and trade-offs

- **Run-time rasterizer over more baked sizes:** baked sizes can never match every window size, and the script only ran on Windows.
- **Different typefaces:** the letters look a little different from before. Inconsolata sits slightly smaller and higher than Consolas did. The font's own baseline now places text on a card frame, instead of a fixed 0.8.
- **Slot outline in screen pixels:** "1px" means one pixel on screen, so it stays thin as the board scales up.
- **Old fonts deleted:** they remain in git history.

## Verification

On macOS (arm64): 53 of 53 tests passed. Screenshots of the board in Debug at 1200×700 and at about 1450×920 show the new text and dashed slots; a Release publish from a fresh copy ran from an empty folder, unpacked the fonts, and drew the board and a framed card correctly. The window cannot be made smaller than 1200×700, and the screen was too small to try larger. Not checked: Windows, and a lifted card by eye.

## What's next

Check how it looks on Windows.
