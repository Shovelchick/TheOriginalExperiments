# 031: A plain title

- **Date:** 2026-12-07
- **Status:** Done, except the check on screen
- **Area:** UI

## The goal

The title screen shows only "Dungine v0.2.3", centred, in the standard font, not the special title lettering.

## What we did

- `TitleScreen.json` gives the title as text, with its font (`UiFont.json`), colour and size; `TitleScene` draws it in the middle of the screen. The buttons stay under it.
- Removed the title images of chapter 029 and the settings for stacking them.

## Decisions and trade-offs

- **Decision:** the title is drawn as text, so changing it needs no image tool.
- **Decision:** the buttons keep their own font; only the title was asked for.
- `tools/make-title-art.ps1` and `TitleScreenArt.json` remain, with no words, for the Play button image, which the game does not use at present.

## Verification

Build and tests are in the report. Nothing was checked on screen.
