<!-- 261203_code -->
<!-- 261203_documentation -->

# 002: A taller board for taller screens

- **Date:** 2026-12-03
- **Status:** Done; checked on screen by the owner on their Mac (the green button and Ctrl+Cmd+F fill the screen); Windows not checked
- **Area:** rendering, data

## The goal

Remove the black bars above and below the board in full screen on the owner's MacBook, without changing how it looks on Windows. The bars were not a window bug: the board was a fixed 16:9, and the Mac's screen (3024×1964) is about 16:10.4, so full screen left bars. A 16:9 screen has none.

## What we did

- The board's height now follows the window's shape. `BoardGeometry.DesignHeightFor` gives the height the window asks for at the design width (1280), never less than `designHeight` (720, the 16:9 board) and never more than the new `maxDesignHeight` (830, in `GameBoard.json`). `GameBoardScene` reads it as `DesignHeight`; the dividing line, the player's rows, the hand and the buttons that hung from the design height or the bottom edge now move with it, and the positions kept for a match are worked out again when the height changes.
- The extra height goes where the layout already puts it: the dividing line sits at `opponentFraction` (0.45) of the height, so the opponent's side gets 45% of it and the player's 55%. Nothing is scaled or cropped.
- What lies outside the board in a window beyond that range (an ultrawide, or a very tall window) is the **surround**: the colour `colors.bars` (now a dark `#101A1D`, not black), or, if `GameBoard.json` names a `surroundImage`, that picture, cut to cover the window. No picture is set yet.
- In a 16:9 window nothing changes: the height is 720.
- Tests: the height rule (16:9, the Mac's screen, a mid shape, an ultrawide, an empty window) and the data check that `maxDesignHeight` is not below `designHeight`. 91 of 91 pass; the build has no warnings.

## Follow-up: the green button on macOS

The owner still saw bars, and said F11 does nothing on the Mac (the Mac's keyboard sends F11 to the system) and that they use the green button. The game never treated the green button as full screen: with the window's largest size set, macOS only zooms it, and the game answered by sizing the window to the largest 16:9 that fits, so the taller board never applied. Changes, macOS only (`OperatingSystem.IsMacOS()`), so Windows behaves as before:

- A zoomed window (the green button) now becomes the game's full screen, where the board grows to the screen's shape. The window first goes back to the play window, so leaving full screen returns to that size.
- In full screen on macOS the drawing area follows the window's real size, since the system may leave out the camera notch.
- If the system leaves full screen by itself, the game follows and restores the window.
- Full screen now has a second key, **Ctrl+Cmd+F** (macOS's own shortcut), from a new optional `chords` list in `Game/Input.json`; F11 stays. A chord needs all its keys.
- `QOTD_DIAGNOSTICS=1` in the environment prints, on stderr, the display mode, window and drawing area when full screen changes, and the board height whenever it changes.
- A test for chords (92 of 92 pass).

### Second follow-up: the green button still had bars, and the forfeit question did not answer

Ctrl+Cmd+F filled the screen; the green button did not, and the owner also found the Forfeit question unresponsive. The first fix, on a zoomed window, restored it and asked for the game's full screen straight away, and on the system's own full screen it asked the system for full screen again, which can take the window out of it; the game then followed it out and in again. That loop is the likeliest cause of the bars and of the unresponsive question (the question is drawn and answered by the game, whose loop was busy). It is a guess: it was not seen. Now, on macOS: a zoomed window goes to the game's full screen exactly as Ctrl+Cmd+F does, with no restore first; the system's own full screen is adopted as it is, with no request to the system; leaving is followed only by the game's own toggle, and a window coming back from full screen is not taken for zoomed again for 1.5 seconds. `QOTD_DIAGNOSTICS=1` also prints each of these decisions.

### What the log showed, and the fix that worked

The owner's runs, logged with `QOTD_DIAGNOSTICS=<file path>` (a path also writes the lines to that file; a state line is written each second), showed what was wrong with the green button. The game's macOS code limited the window's largest size, and with that limit macOS makes the green button *zoom* the window (to 1448×814) instead of making it full screen. The game then asked for full screen of a zoomed window: SDL reported full screen (flags 0x16A7) and the display's 1512×982 for the drawing area, but the window stayed 1448×814 and stayed maximized, so a 1512×982 picture was shown in a smaller window, and the top was cut off. Restoring the window first did not help (it stayed maximized for 1.5 seconds). The guesses in the two follow-ups above were wrong; the log was needed.

The fix that the owner confirmed: on macOS the game no longer limits the window's largest size (`LimitWindowSize`; the 16:9 sizing of a dragged window already clamps to the largest play window), so the green button gives the system's own full screen. The game accepts it (`FollowMacFullScreen`: it does not ask for full screen again) and uses the window's reported size as the drawing area, so the board grows to 1512×982's shape. The game follows the system out of full screen. Ctrl+Cmd+F, from `Game/Input.json`, also works. Windows keeps its window limit and its own full-screen code, unchanged.

The Forfeit question, which the owner found unresponsive while this was under way, answers again with this fix. No change touched the question's own code, so the likeliest cause was the game bouncing in and out of full screen; that is a reading, not something that was traced.

## Decisions and trade-offs

- **Decision:** grow the layout rather than crop or stretch, as the owner agreed. The limit 830 is the Mac's shape (831) rounded down; a wider range would make the gap between the two sides larger than the design intends, so it is in data to change.
- **Decision:** the surround colour keeps its key `bars` for now, so older data still loads; its meaning is now "the surround".
- **Trade-off:** the extra height all goes to spacing, not to bigger cards, so on a 16:10 screen the board looks airier rather than larger.
- The ultrawide question (what the side space shows) is still open; the surround colour and picture cover it for now.
- The macOS window shape (`setContentAspectRatio`) fix proposed earlier was not done, since the bars were in full screen only.
- **Not checked:** Windows, which was not changed in behaviour, and a macOS window dragged larger than the desktop (the aspect sizing clamps it, but it was not looked at).

## Verification

Build 0 warnings, 91 of 91 tests pass, on macOS. **Not verified:** the board in full screen on the Mac or on Windows; screenshots are blocked on this machine and nothing was clicked. Please check full screen (the green button, or Ctrl+Cmd+F) on the Mac, and a windowed game on both machines, and look at the gap between the two sides, the hand and the End Turn button.

## What's next

The owner's check on screen, then the next item the owner names.
