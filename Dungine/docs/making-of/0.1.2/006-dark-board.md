# 006: A dark board with off-white cards

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** rendering, content

## The goal

Swap the look around, as the owner asked: the board takes the cards' dark colour, and the cards become off-white.

## What we did

Only the colours in `AppData/GameBoard/GameBoard.json` changed. The board is now the old card face colour, with the opponent's half a shade darker. Cards, card backs and buttons are off-white. Text, accents and state colours were changed to read against their new backgrounds.

## Decisions and trade-offs

- **Two halves kept.** The opponent's half is slightly darker than the player's, as the two halves differed before.
- **Buttons are off-white** with dark words, since a black button would nearly vanish.
- **Spent and uncastable cards** are darker shades of off-white.
- **Unchanged:** artwork, layout, the title screen, the glow, the attack highlight and the shading at the end of a game.

## Pictures and attachments

![The board with a dark background and off-white cards, Mordenhalden against the Rats](assets/006-dark-board/board.png)

## Verification

- All 48 tests passed, and publishing on macOS worked for `osx-arm64` and `win-x64`.
- A new folder holding only the macOS executable and `AppData.pak` ran and unpacked the new colours.
- A temporary program drew a battle in progress and a defeat from that unpacked data. We looked at both.
- Not seen: the drag glow, selected, ready and boosted states, spell animations on the new colours, and Windows.

## What's next

Adjustments after the owner has played it.
