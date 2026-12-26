# 003: A fixed window for the intros and title

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** gameplay, rendering

## The goal

The Shovelchick Games intro, the Dungine splash and the title screen should always look the same, in a 1000×700 window that cannot be resized.

## What we did

The game now starts in that window. When play begins, the window grows to 1280×720 and can be resized, down to 1200×700, as before. `AppData/Game.json` holds all three sizes; the new settings are `startWindowWidth` and `startWindowHeight`.

Each screen says whether its window may be resized (`ResizableWindow` in `src/Scenes/IScene.cs`). Only the game board does.

## Decisions and trade-offs

- **The board keeps its sizes.** The request covered the intros and title, so play starts at 1280×720 with the same smallest size.
- **One way only.** No screen leads from the board back to the title, so the window is never fixed again.
- **Letterboxing.** The studio intro's 16:9 picture has white bands above and below, and the 4:3 Dungine splash has narrow black bands at the sides.
- **No art changed.** A fixed window would allow only the title images to shrink, which would save less than 0.1 MB.

## Pictures and attachments

![The title screen in the 1000 by 700 window, with the Play button](assets/003-fixed-title-window/title.png)

## Verification

- The solution built with no warnings or errors, and all 37 tests passed.
- Publishing on macOS worked for `osx-arm64` and `win-x64`.
- A new folder holding only the macOS executable and `AppData.pak` opened a 1000×700 window and kept that size for 25 seconds, through both intros to the title.
- A temporary program ran the real game class with the unpacked data and switched screens itself: the intro and title were 1000×700 and not resizable, and the board was 1280×720, resizable, with a smallest size of 1200×700.
- Not checked: pressing Play by hand, dragging the window's edges, the Dungine splash frame by frame, Windows, and display scaling.

## What's next

Nothing planned.
