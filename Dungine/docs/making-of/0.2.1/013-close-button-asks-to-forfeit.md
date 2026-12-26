<!-- 261205_code -->
<!-- 261205_documentation -->

# 013: The Close button asks to forfeit on the board

- **Date:** 2026-12-05
- **Status:** Done
- **Area:** gameplay

## The goal

Clicking the window's Close button during a match should ask whether to forfeit and return to the title screen, not end the game or ask whether to exit.

## What we did

- In `TheLightGame.cs` the Close button used to ask only a question whose yes leaves the game, and ended the game at once for any other (so on the board it quit with no question). That special case is gone: Close now asks the screen's own question, the same as Esc.
- On the board that is `forfeit` in `Game/Dialog.json` (yes returns to the title screen, "Keep playing" returns to the match); on the title screen it is still `exit`. The words stay in AppData.
- Extended the data test in `BoardDataTests` to check the board's question offers the title screen.

## Decisions and trade-offs

- **Decision:** Close and Esc share one path, rather than a second rule for Close.

## Verification

`dotnet build` and `dotnet test` were run (see the thread for the count). The Close button itself needs a real window, so I did not click it.

## What's next

Try Close on the board and the title screen by hand.
