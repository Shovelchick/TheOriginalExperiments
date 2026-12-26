# The Knight: Changelog

## Version 1.0.0.0 (2026-11-30)

> Please see the [release notes](rn/rn1-0.md) for more details.

### Added

- MonoGame DesktopGL project on .NET 11 and C# 15, with a solution file, SDK pin, NuGet configuration and content tools at the repository root.
- Shovelchick Games studio intro, which holds, fades out and gives way to the title screen.
- Title screen with a Play button that appears after three seconds and opens the game board.
- Card battle rules engine in `src/Rules/`, independent of MonoGame: shuffling and opening hands, a Mana Well for each side, casting into five slots, battles, discard piles, and losing by life or by an empty deck.
- Game board scene: casting by mouse, End Turn, paced attacks and opponent turns, a result screen and Play Again.
- Computer opponent (the Rats), whose card and slot choices are set in its data file.
- Placeholder cards: ten kinds, four of each, in a 40-card deck used by both sides.
- Data for Sir Roderick, the Rats and the Zombies, with their portraits.
- Data-driven design: rules, cards, decks, text, colours, layout, board styling, opponent behaviour, timing, input and the studio intro's settings are in `src/AppData/`. A missing or misspelled setting stops the game with an error that names the file.
- Scripts in `tools/` that generate the title art and the on-screen font. The font includes curly quotes, dashes and common accented letters.
- Rules and opponent tests in `tests/TheKnight.Tests/`.
- XML documentation comments throughout the source and tests.
- Player's manual, repository README, development journal, lore and series conventions.
- Publishing as a single self-contained executable for `win-x64`, `osx-arm64` and `osx-x64`.

### Known limitations

- The cards are placeholders.
- Some rules are [provisional](man/README.md#provisional-rules).
- Run on Windows only; the macOS builds have not been tried on a Mac and are not signed or packaged as an app.
- There is no installer or download.
- The Zombies cannot be fought yet.

---
