# 014: The Game folder is removed

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** content

## The goal

Drop a level of nesting that [chapter 013](013-appdata-game-folder.md) added.

## What we did

Everything in `AppData/Game/` moved up into `AppData/`, and the empty `Game/` folder is gone. The code, the art script and the paths inside the JSON files follow.

## Decisions and trade-offs

- **The folder names from the renames stay:** `SGIntro/` and `TitleScreen/`.

## Pictures and attachments

```text
src/AppData/
├── game.json
├── input.json
├── SGIntro/
└── TitleScreen/
```

## Verification

- The solution built on Windows with zero warnings or errors.
- Seven frames rendered by a temporary harness were byte-identical to those from before the move.
- The art script read the new location and produced byte-identical images.

## What's next

New screens get their own folder in `AppData/`.
