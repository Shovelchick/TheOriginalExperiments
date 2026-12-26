# The Dragon: Known issues

Version 1.0.0.0 (2026-12-03).

- **Windows is untested.** Everything was built and checked on macOS (arm64). The game uses the same MonoGame DesktopGL and SDL code on Windows, including the window-size limits, but nothing has been run there.
- **Five phases are only shown.** Start, Draw, Mana, Secondary and Cleanup appear in the phase strip but are not separate steps: a turn's Mana and draw happen at once when it starts, and there is no second play step after combat. Only Primary, Combat and End light up.
- **Rarity does nothing.** It is one of the sort keys, but cards have no rarity.
- **Placeholder set icons.** The icons of Alpha One, The Rogue and The Dragon (a diamond, a triangle and a ring) are plain stand-ins.
- **Art only for Alpha One.** The Rogue's and The Dragon's cards, and mob cards, have an empty picture window. Mob cards also get no set icon.
- **Cards at rest in hand have no art.** It shows once a card is raised, enlarged, dragged or on the board.
- **"Cannot be played" is broad.** A card's cost circle is dark red whenever it cannot be dragged right now, so sorceries show red during the opponent's turn. Whether that is the intended meaning has not been confirmed.
- **Sliding phase box and life flashes** were checked only in still frames made from forced states; they have not been watched with real play.
- **Fonts on hand cards.** After the font change some rules text on a hand card wraps to a second line (for example "Deal 2 / damage").
- **Old fonts left in the folder.** Liberation Sans and Inconsolata Bold are no longer used by the game.
- **Updating an install.** A published game unpacks `AppData.pak` only the first time it runs; delete the `AppData` folder beside it to get new data.
