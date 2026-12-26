# 041: What carries forward

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** docs

## The goal

Say what the next game in the series, *The Lich King*, should take from *The Dragon*, and what it should leave behind. Nothing about *The Lich King*'s own story, mobs or cards is decided here; that is the owner's to say.

## What carries forward

**Code and engine**

- The scene system (`IScene`, `SceneFlow`), the `AppData` loader with its strict, file-naming errors, the pak and first-run unpack, and `WindowLimits` (play window keeps its ratio, stays on the desktop, redraws while resized).
- The match rules in `src/Rules/` (Match, the turn phases Play, Battle and End, hand limit, instants and the stack) and their tests, which run without a window.
- The board's drawing: curved counter bands, the portrait rings, the fanned and sorted hand, the compact hand card built from bands of the frame image, exact-size hover and zoom, the phase strip with its sliding box, and life-change feedback.
- Text is rasterized at its on-screen size from a TrueType font (`UiFont`).

**Data formats and conventions**

- Everything that defines the game is in `src/AppData/`, as JSON where it is data, with every setting required and named in errors; list new files in `src/AppData/README.md`.
- Sets in `Set/<Name>/<Name>.json` with a name, a four-character code, an optional `icon`, and cards with ids `CODE-Card_Name`; a card name is one card in every set. A card's art is `Set/<Name>/<card id>.png`.
- Coloured card frames in `Card/Frames/<Colour>.png` (with plain type bars, no set symbol) and their SVG sources, placed by `Card/Frames.json`.
- Mobs own their cards; named characters are in `Actor/`; opponents are listed in `Match.json`.
- A chapter in the making-of for each meaningful step, and the lore marked Canon, Proposed or Open, where only what the owner said is Canon.

**Lessons**

- Ask which of two readings of a layout request is meant before moving things; several controls here moved three or four times.
- Check every change in a Release build from a fresh copy: stale `AppData` beside a build hid or caused several problems.
- Keep sizes, positions, timings and colors in `AppData` from the first version; each later tweak was then one number.
- A hand of overlapping, tilted cards needs its own draw path (supersampled, then shrunk) to look smooth.

## What to leave behind

- The three placeholder set icons (diamond, triangle, ring), which the owner has not replaced.
- The unused fonts Liberation Sans and Inconsolata Bold, still in `AppData/Game/Fonts/` after the font swap, and the sort-aware hand overlap, which is switched off (`handMinSpreadFraction` 1) and may go if it stays unused.
- Rarity in the sort list until cards have a rarity.
- Phases that are only shown (Start, Draw, Mana, Secondary, Cleanup), unless the next game gives them steps of their own.

## Verification

Written from the repository as it stands after chapter 040. Nothing was built for this chapter.

## What's next

*The Lich King*.
