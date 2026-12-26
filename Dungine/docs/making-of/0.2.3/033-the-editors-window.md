# 033: The editor's window

- **Date:** 2026-12-07
- **Status:** Done, except the check on screen
- **Area:** UI, tooling

## The goal

The Dungeon Crawler Map Editor starts in its own 1440×920 window.

## What we did

- `windowWidth` and `windowHeight` in the editor's settings give the size.
- A scene can name a size of its own (`IScene.OwnWindowSize`). The game gives the window that size, in the middle of the desktop's free area, and puts back the earlier size and full screen when the editor closes.

## Decisions and trade-offs

- **Decision:** it is the game's one window resized, not a second window: MonoGame runs one window per game.
- **Decision:** the macOS green-button full screen is the player's own, and is left alone.

## Verification

Build and tests are in the report. The window and the editor's layout at this size were not checked on screen.
