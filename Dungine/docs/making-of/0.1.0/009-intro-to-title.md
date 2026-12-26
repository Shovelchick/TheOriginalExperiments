# 009: From studio intro to title screen

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** gameplay, rendering
- **Update:** the title font has since changed (see [chapter 010](010-title-font-and-play-button.md)).

## The goal

Open the game properly: the Shovelchick Games intro, a three second pause, a fade to white, then the title appearing at once in black on white.

## What we did

- Added a small scene system in `src/Scenes/`. `KnightGame` runs one `IScene` at a time, and each scene's `Update` returns the scene to show next. A new screen is a new class.
- `StudioIntroScene` plays the intro, holds the final frame for 3 seconds after the figure comes to rest, then fades to white over 1 second.
- `TitleScene` shows "THE" centred above "KNIGHT". "KNIGHT" is 90% of the window width.
- Space, Enter or gamepad Start skips from the intro to the title. Escape still quits.

## Decisions and trade-offs

- **"After it ends"** means after the figure stops moving, at about 6.2 seconds. The title appears about 10.2 seconds after launch.
- **"70% smaller"** means "THE" is drawn at 30% of the size of "KNIGHT".
- **Title as images, not a sprite font.** Two PNGs trimmed to the letters make the 90% width exact and build the same on any machine. Changing the wording or font means regenerating them with [make-title-art.ps1](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/tools/make-title-art.ps1).
- **Georgia,** a serif that matches the look of the studio wordmark.

## Pictures and attachments

![The studio intro's final frame partway through fading to white.](assets/009-intro-to-title/fade.png)

![The title screen: a small THE centred above a very wide KNIGHT, black on white.](assets/009-intro-to-title/title.png)

## Verification

- The solution built on Windows with zero warnings or errors.
- The game was run on Windows. A capture of its window after 14 seconds showed the title, and it closed cleanly.
- A temporary harness stepped the scenes at 60 updates per second: the fade runs from about 9.2 to 10.2 seconds, the title's lettering spans 1152 of 1280 pixels, and skipping goes to the title.
- Not verified: macOS, the keyboard and gamepad skip with real input, and watching the sequence by eye in real time.

## What's next

A way forward from the title screen.
