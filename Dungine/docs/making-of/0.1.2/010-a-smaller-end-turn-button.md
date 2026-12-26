# 010: A smaller End Turn button

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** rendering, content

## The goal

Replace the wide "End Turn" button with a compact ">" button, and use the room it frees to make the card slots bigger, so card text is easier to read.

## What we did

- The End Turn button is now a 56×56 ">" at the right end of the divider. While the pointer rests on it, "End turn" appears to its left. The label, tooltip and size are in `AppData/GameBoard/GameBoard.json`.
- Slots grew from 130×182 to 150×210 and the gap between them from 18 to 12. The opponent's row moved down a little, and the hand rests two pixels from the window's edge when raised, so a raised hand barely covers the player's row.
- The prompt on the player's turn now says to press `>`.
- **Update:** the how-to prompts at the top of the board (`yourTurn`, `chooseSlot`, `chooseTarget`, `chooseAlly`) are now empty in `GameBoard.json`. The line still tells what happened (a hit, a block, whose turn it is, why a card cannot be cast).
- **Update:** with that space free the slots grew again, to 158×221 with a 10-pixel gap, and the raised hand rests on the window's edge.
- **Update:** the board's window opens at 1200×700 (`windowWidth` and `windowHeight` in `AppData/Game/Game.json`). The intros and title stay at 1000×700.
- **Update:** the button is now a circle with END over TURN (the ">" and its tooltip are gone). It has three states: dimmed with no light when the turn cannot be ended (not the player's turn, or an animation is running); dimmed with a light going round it when the turn can be ended but a card can still be cast; full brightness with the light when nothing more can be cast. "Can still be cast" is `Match.CanCast` for any card in the hand. Size, text, dimming and the light's speed, length and size are in `GameBoard.json` (`layout.endTurnButton`, `style.endTurn`, `text.endTurn`).
- **Update:** the button is 25% smaller (63×63) and sits at the window's right edge. The light runs on the circle's own line. The slots grew to 171×239 with a 12-pixel gap, and a new `slotsLeft` in `GameBoard.json` sets where each row starts, since the rows are no longer centered. The opponent's row sits higher.
- **Update:** the hand is centered under the slots (the middle of the slots row, from `slotsLeft`, slot width and gap), and stays centered as cards come and go. The shift is not animated.
- The README at the root was rewritten to describe The Rogue.

## Decisions and trade-offs

- **The slots grew less than the free width allows.** Their height is limited by the board's 720 design pixels, and cards keep the frame's 5:7 shape.
- **A tooltip** gives the arrow its meaning. It is new text, `endTurnTip`, in the board's words.
- **"Instruction text" means the how-to prompts,** not the messages about what just happened. The messages about what just happened stay.
- **The hand cards stayed 100×140.** They are not part of this change.

## Pictures and attachments

![The board with larger slots and the ">" button with its tooltip](assets/010-a-smaller-end-turn-button/board.png)

The first picture is a test board drawn by a throwaway program. The second is the same board at 1200×700 after the update.

![The board at 1200x700 with bigger slots and no prompt line](assets/010-a-smaller-end-turn-button/board-1200x700.png)

The three states of the End Turn button, in order: cannot end, can end with moves left, nothing left to do.

![Cannot end the turn](assets/010-a-smaller-end-turn-button/end-turn-a.png)
![Can end, moves left](assets/010-a-smaller-end-turn-button/end-turn-b.png)
![Nothing left to do](assets/010-a-smaller-end-turn-button/end-turn-c.png)

![The board with the larger slots and the small button at the right edge](assets/010-a-smaller-end-turn-button/board-bigger-slots.png)
![A close-up of the button at full brightness with its light on the circle](assets/010-a-smaller-end-turn-button/end-turn-closeup.png)

The slots can't grow much more because of the raised hand: the player's row now ends 28 design pixels below where a raised hand begins, so a raised hand covers the bottom of those cards. Making the hand cards smaller or letting the hand rise less would free more.

## Verification

- All 48 tests passed. Published for `osx-arm64`, and a fresh copy (the executable and `AppData.pak` only) unpacked and started without an error.
- The three button states were drawn by a throwaway program from a fresh copy's data. The light was only seen as still frames, not as motion.
- Not checked: clicking the button, a real match, and Windows.

## What's next

Larger hand cards, if the owner wants them.
