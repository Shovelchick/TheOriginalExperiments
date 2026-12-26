# The Wizard: Changelog

## Version 1.0.0.0 (2026-12-01)

> Please see the [release notes](rn/rn1.0.md) for more details.

### Added

- MonoGame DesktopGL project on .NET 11 and C# 15, set up the way *The Knight* was left: studio intro, title screen, AppData loading, tests and publishing as a self-contained executable.
- Card battle against the Rats and then the Zombies, with Mordenhalden as the player.
- Spells: damage to an enemy creature, and extra defense for one of your own until your next turn.
- A set of 100 cards in `AppData/Set/TheWizard.json`; any further set file is read automatically.
- A deck for each character and mob, held in its data file, including one for Sir Roderick, who is not in this game.
- Drag to cast, with hover and drop-target glows.
- Sleeping "Zzz" animation on new creatures.
- Cast animations for Zap, Fireball and Lightning Bolt, set by an `effect` file named on the card.
- A card face with a type bar, cost, name, summary and attack/defense, in its own font, with rounded corners.
- A resizable window with a minimum size, scaling the board evenly.
- Click to skip the studio intro, and to show the Play button early.
- A Dungine splash, with its soundtrack, between the studio intro and the title. It can be skipped and its sound pauses while the window is in the background.
- Data and art for further mobs and characters, kept for later and not yet in the game.
- The game's data is published as `AppData.pak` beside the executable, unpacked to an editable `AppData/` folder when first run.
- An error box naming the file, and the line where possible, when something fails to load.
- Sounds for the title screen and for Zap and Lightning Bolt.
- A player's manual in `docs/man/`.
- World-building documents in `docs/lore/` and a development journal in `docs/making-of/`.

### Changed from *The Knight*

- Casting spends mana until the turn ends.
- The first side is chosen at random.
- Creatures cannot attack on the turn they are cast.
- Damage carries over.
- Cards are cast by dragging instead of clicking a card and then a slot.

### Known limitations

- No music, sound settings, deck builder, saved games or way back to the title.
- A battle needs a mouse.
- Card balance has been checked only with computer-against-computer games, and the computer plays spells simply.
- Several project documents are not written yet.
- Run on Windows only; no macOS build has been tried.

---