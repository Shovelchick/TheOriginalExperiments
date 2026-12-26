# 012: AppData grouped by screen

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** content, tooling
- **Update:** these folders now sit under `AppData/Game/` (see [chapter 013](013-appdata-game-folder.md)).

## The goal

Keep everything belonging to one screen together as `AppData/` grows.

## What we did

- `AppData/Startup/` now holds the studio intro's settings and wordmark.
- `AppData/Title/` now holds the title settings, the art settings and the three images.
- The separate `Images/` folder is gone, and the code and art script use the new paths.

## Decisions and trade-offs

- **`game.json` and `input.json` stay at the top level.** The window and the quit control apply to the whole game, not just startup.
- **Images sit beside their settings,** so one folder is everything a screen needs.

## Pictures and attachments

The layout:

```text
src/AppData/
├── game.json
├── input.json
├── Startup/
│   ├── studio-intro.json
│   └── Wordmark.png
└── Title/
    ├── title.json
    ├── title-art.json
    ├── Knight.png
    ├── PlayButton.png
    └── The.png
```

## Verification

- The solution built on Windows with zero warnings or errors.
- Seven frames rendered by a temporary harness were byte-identical to those from before the move.
- The art script read the new location and produced byte-identical images.

## What's next

New screens get their own folder.
