# 040: Closing The Dragon: phases, hand, sets, art and life feedback

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** gameplay, rendering, content, docs

## The goal

Finish *The Dragon*'s iteration and record where it ended up. Chapter [039](039-hover-zoom-bands-deck.md) grew by a paragraph for nearly every request on the last day, so this chapter gathers the whole second half of the game's work in one place, in the order it happened, and says what the game is now. Details and the exact values stay in 039 and in [`src/AppData/README.md`](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.3-TheDragon/src/AppData/README.md).

## What we did

The game began as *The Rogue's* engine and content under a new name (chapter [001](001-setup.md)), grew a Red color, new sets and an opponent ladder (chapters 013 to 038), and then, on 2026-12-03:

- **Window and board.** The play window keeps its 1200×700 shape, stays on the desktop and redraws while it is resized. The board is 45% the opponent's side and 55% the player's, with each side's slots centred between the portraits and the window's right side.
- **Turn phases.** A strip of eight phases (Start, Draw, Mana, Primary, Combat, Secondary, Cleanup, End) sits on the line between the two sides, with End Turn just after it. Primary, Combat and End are real game steps; the other five are shown, not yet separate steps. Later the text was made larger, a ">" was put between the phases, and the current phase got a rounded box in the glow color that slides smoothly to the next one.
- **Hand limit.** A side may keep seven cards (`maxHandSize`). After combat a side with more discards down to it: the player by clicking cards (with "Discard N" above the hand), the computer by giving up the card it would least like to cast. That is the real End phase.
- **The hand.** Cards in hand are sized so eight fill the width of the five slots, and are fanned (2.5 degrees a card, dropping 2 design pixels times the square of the distance from the middle), drawn at four times their size and shrunk for smooth edges. A raised card grows to 270×378 screen pixels, and a right click enlarges a card to the middle of the window. The hand sits so the end cards still show their numbers (`handShownFraction` 0.84).
- **The compact hand card.** At rest a card in hand is shown as a normal card without its picture window (the frame image is cut into bands and the picture band left out), with a larger name on two fixed lines, a larger cost, type, rules text and numbers. Creatures keep the notch for attack and defense; spells fill it in. A card that cannot be played has a dark red cost circle (#681313) instead of being dimmed. A raised, dragged or enlarged card shows the whole card.
- **Sorting the hand.** Two plain controls at the bottom of the screen, just left of where the hand starts: the current sort's name (NAME at the start, then Color, Cost, Type, Attack, Defense, Rarity on each click) and a white arrow that flips between descending (the start) and ascending. Rarity has no card data yet. The code also knows how to let a sort tighten the hand's overlap, but `handMinSpreadFraction` is 1, so a hand of eight or fewer always spans its full width.
- **Sets in folders, with icons and art.** Every set lives in `Set/<Name>/<Name>.json` (AlphaOne, TheRogue, TheDragon), beside its own files. A set may name an `icon` (an image in its folder, drawn at the right of the type bar on a full card; the three icons are plain placeholders, a diamond, a triangle and a ring), and a card's art is the PNG named for its id in its set's folder. All 276 AlphaOne cards have art (510×360, drawn in the frame's picture window and cut a little at the sides). The set symbol that used to be painted into the frame images is gone.
- **Abbazagorath's deck** is 40 Red cards from Alpha One, and Zombies, Rats and Bats are the opponents in that order.
- **Life feedback.** When a side's life changes, "-X" or "+X" appears right of its life band, fading in over 0.5 seconds, staying 2 and fading out over 0.5, while the band flashes red or green once for each point (sped up to no less than 0.2 seconds a flash, at most 15 flashes, so a big change stays readable). It works for any source because it compares life from frame to frame.
- **Fonts, by ChatGPT.** ChatGPT, not Claude, swapped the on-screen fonts: the board and Mana numbers and the cards now use Emberkeep Sans (Liberation Sans under another family name, under the SIL Open Font License) in place of Liberation Sans and Inconsolata Bold. The cards therefore now use a proportional sans-serif instead of a monospaced one, and some rules text on a hand card wraps to a second line.

## Decisions and trade-offs

- **Decision:** the fan stayed as it began (2.5 degrees, drop 2). A flatter fan kept the end cards on screen, but the owner wanted the original; raising the hand fixed it instead, at the cost of about 20 pixels of board height.
- **Decision:** the "cannot be played" red cost circle means the card cannot be dragged now (not the player's turn, no room or Mana, no target), so a sorcery shows red on the opponent's turn. Not confirmed as the owner's meaning.
- **Decision:** colors for the life flashes (#E5484D, #3DAE5C) are the portrait ring's red and green, picked by Claude; the owner has not chosen others.
- **Trade-off:** the hand shows the picture-less card only at rest, so art appears when a card is raised, enlarged, dragged or on the board.

## Verification

On macOS (arm64): 62 of 62 tests passed, and each step was checked in a Release build published from a fresh copy of the repository, with screenshots at 1200×700. Not checked: Windows; clicking the sort controls with a real mouse; watching the phase box slide between phases, or a life change caused by a real spell or attack (the screenshots forced those states); a card with art on the board at small sizes.

## What's next

*The Lich King* is the next game in the series. See [041](041-what-carries-forward.md) for what it takes from this one.
