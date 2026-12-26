# The Dragon: Version 1.0 release notes

Released 2026-12-03 as version 1.0.0.0. This closes the *The Dragon* iteration; the next game in the series is *The Lich King*.

## What this version is

A one-player card battle for Windows and macOS (MonoGame DesktopGL, .NET 11). You play Abbazagorath, a Red dragon with a 40-card deck from the Alpha One set, against Zombies, Rats and Bats in turn. See the [manual](../man/README.md) for how to play.

## Highlights

- **A fuller board.** A strip of eight turn phases between the two sides, with the current phase in a box that slides to the next; End Turn follows it. Primary, Combat and End are real steps, and a side holds at most seven cards, discarding down to that at the end of its turn.
- **A better hand.** Cards fan along the bottom, sized to the slots, shown without art at rest so their words are larger, and raised or right-click enlarged to the whole card. Sort the hand by Name, Color, Cost, Type, Attack, Defense or Rarity, either direction, with the two controls just left of the hand.
- **Sets, art and icons.** Three sets, each in its own folder: Alpha One (276 cards, every one with art), The Rogue (150) and The Dragon (200). Each set can have an icon, shown on the card's type bar; the three icons are placeholders.
- **Feedback.** A fading "-X" or "+X" and a red or green flash on the life band whenever life changes; a dark red cost circle on cards you cannot play right now.
- **Look.** Portrait rings in each character's colors, curved life, mana and pile bands, crisp text, and new fonts (Emberkeep Sans, by ChatGPT).

## Changes to data and files

If you edit or mod `AppData/`:

- Set files moved to `Set/<Name>/<Name>.json`. Flat files such as `Set/AlphaOne.json` are no longer read.
- A set may have `"icon": "Icon.png"`; a card's art is `Set/<Name>/<card id>.png`; `Card/Frames.json` gained `artWindow` and `setIcon`.
- New board settings: `handSortButton` (with `bottomMargin`), `compactHand`, `handMinSpreadFraction`, `handVisiblePadding`, `style.lifeChange`, and more `style.phases` fields plus the `phaseSeparator` text. The full list is in the [AppData README](../../src/AppData/README.md).
- A published game unpacks `AppData.pak` only once. **When updating an existing install, delete its `AppData` folder** so the new files are unpacked.

## Known issues

See [Known issues](../KNOWN-ISSUES.md). The main ones: only Primary, Combat and End are separate game steps, Rarity has no data, and Windows has not been tested.

## Credits

Fonts: Liberation Sans, Inconsolata and Emberkeep Sans (a renamed Liberation Sans) under the SIL Open Font License; see [Notices](../NOTICES.md). The font change was made by ChatGPT.
