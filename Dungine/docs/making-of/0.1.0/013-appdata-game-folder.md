# 013: A Game folder in AppData

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** content
- **Update:** the `Game/` folder was later removed (see [chapter 014](014-appdata-flat.md)).

## The goal

Group the game's own definition under one folder in `AppData/`.

## What we did

`Startup/`, `Title/` and `game.json` moved into `AppData/Game/`. The code, the art script and the paths inside the JSON files follow.

## Decisions and trade-offs

- **`input.json` stays at the top level.** It was not part of the requested move.
- **Paths inside JSON stay relative to `AppData/`,** so they now begin with `Game/`.

## Pictures and attachments

```text
src/AppData/
├── input.json
└── Game/
    ├── game.json
    ├── Startup/
    └── Title/
```

## Verification

- The solution built on Windows with zero warnings or errors.
- Seven frames rendered by a temporary harness were byte-identical to those from before the move.
- The art script read the new location and produced byte-identical images.

## What's next

New screens get their own folder under `Game/`.

## Update: the intro files were renamed

Later the same day, `Game/Startup/` became `Game/SGIntro/`, `studio-intro.json` became `SGIntro.json` and `Wordmark.png` became `ShovelchickGames.png`. The solution built with zero warnings or errors, and the same seven harness frames were byte-identical.

## Update: the title screen files were renamed

`Game/Title/` became `Game/TitleScreen/`, `title.json` became `titleScreen.json` and `title-art.json` became `titleScreenArt.json`. The solution built with zero warnings or errors, the art script produced identical images and the same seven harness frames were byte-identical.
