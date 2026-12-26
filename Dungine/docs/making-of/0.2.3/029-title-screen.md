# 029: The title screen says Dungine 0.2.3

- **Date:** 2026-12-07
- **Status:** In progress
- **Area:** content

## The goal

Make the title screen name the engine and its version: "Dungine" and "0.2.3".

## What we did

- `Game/TitleScreen/TitleScreenArt.json` and `TitleScreen.json` now list two lines, "Dungine" as the header and "0.2.3" as the title.
- New images `Dungine.png` and `Version.png` replace the five old word images. No code changed.
- At the owner's next request, `windowTitle` in `Game/Game.json` became "Dungine 0.2.3".

## Decisions and trade-offs

- **Decision:** `tools/make-title-art.ps1` needs Windows, so the images were drawn on macOS with a temporary Python script that follows its sizing and fonts. Running the tool on Windows may give slightly different pixels.
- **Decision:** the code name and the preferences folder stay `TheVampireAndHisDog`, so saved preferences are kept.

## Verification

The two images were looked at on their own. The title screen in the running game is for the owner to check.

## What's next

Check the title screen, then the torchlight.
