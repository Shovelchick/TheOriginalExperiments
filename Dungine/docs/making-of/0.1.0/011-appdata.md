# 011: The game moves into AppData

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** architecture, content
- **Update:** the files were later grouped by screen (see [chapter 012](012-appdata-folders.md)).

## The goal

Define the game in data and let the source code be the engine that runs it.

## What we did

- Added [`src/AppData/`](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/src/AppData/README.md): window settings, controls, the studio intro's timing, colours and outline, the title screen layout and the Play button, all as JSON, plus the artwork.
- Added `GameData`, which reads those files. A missing or misspelled setting stops the game with an error naming the file.
- Moved the images out of the content pipeline. The game now loads the PNGs from `AppData/Images/`, and `Content.mgcb` is empty.
- Moved the title art script to [`tools/`](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/tools/make-title-art.ps1). It now reads its wording, font and colours from `title-art.json`.
- Recorded the rule in `AGENT.md`.

## Decisions and trade-offs

- **Title text stays pre-rendered.** Drawing text from JSON while the game runs needs a font library and a font we are allowed to ship. For now, editing `title-art.json` means running the script again.
- **The intro's body proportions stay in code.** Its timing, colours, wordmark and outline are data. The limb and stride numbers are tied closely to the animation logic.
- **PNGs loaded directly.** They can be swapped without a content build. Other asset types, such as sound, can still use the content pipeline.

## Pictures and attachments

None. The screens look the same as in [chapter 010](010-title-font-and-play-button.md).

## Verification

- The solution built on Windows with zero warnings or errors, and the game ran for 16 seconds and closed cleanly.
- Seven frames rendered by a temporary harness were byte-identical before and after the change.
- The art script produced byte-identical images from `title-art.json`.
- A misspelled setting stopped the harness with an error naming the file.
- Not verified: skip and quit with real key or gamepad input, or macOS.

## What's next

Card definitions and rules belong in `AppData/` as they are designed.
