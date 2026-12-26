# The Dragon: Changelog

## Version 1.0.0.0 (2026-12-03)

> Please see the [release notes](rn/rn1.0.md) for more details.

*The Dragon* is the fourth game in the series. It began as *The Rogue's* engine and content under a new name and ends as a Red-dragon card battle with sets, art, a fanned hand and a phase strip.

### Added

- **Red** cards, and **Abbazagorath** as the player, with a 40-card Red deck from Alpha One.
- Sets in `AppData/Set/<Name>/`: The Rogue (`RGUE`, 150 cards), The Dragon (`DRGN`, 200 cards) and Alpha One (`ALP1`, 276 cards), with cards identified as `CODE-Card_Name`.
- Card art: all 276 Alpha One cards have a picture, shown in the full card's picture window, and a per-set icon at the right of the type bar (placeholders for now).
- Mobs with ten cards and a deck of their own: Bats, Hags, Kobolds, Ogres, Skeletons, Skeleton Warriors, five Slimes, Spiders and Zombies (and the Rats); the ladder in a match is Zombies, Rats, Bats.
- Mob and actor colors, shown as a ring round each portrait, with a glow on the side whose turn it is.
- Curved life, mana and pile-count bands on each portrait ring.
- The turn-phase strip (Start, Draw, Mana, Primary, Combat, Secondary, Cleanup, End), with ">" between phases and a rounded box that slides to the current phase; End Turn sits after it.
- A seven-card hand limit and a real End phase in which a side discards down to it.
- A fanned hand sized to the five slots, with smooth tilted cards, a plain "compact" card shape at rest, a 270×378 raised card and a right-click enlarged card.
- Hand sorting by Name, Color, Cost, Type, Attack, Defense and Rarity, ascending or descending.
- A dark red cost circle on a card that cannot be played now.
- Life-change feedback: a fading "-X" or "+X" beside the life band and a red or green flash for each point.

### Changed

- Sets moved into their own folders (`Set/AlphaOne/AlphaOne.json` and so on); a set may name an icon, and a card's art sits beside its set file.
- The set symbol is no longer painted into the card frames.
- Text is rasterized at its on-screen size from TrueType fonts, and empty slots have a dashed outline.
- The play window keeps its 1200×700 shape and stays within the desktop.
- Fonts changed (by ChatGPT) to Emberkeep Sans, a renamed Liberation Sans, for the board, Mana numbers and cards.
- The published `AppData.pak` leaves out unused front and side views (about 100 MB down to 13 MB; it is larger now with card art).

### Fixed

- Cards at the ends of the fanned hand are no longer cut off by the window's bottom edge.
- A card with no attack and defense no longer shows the notch for them.

### Known issues

See [Known issues](KNOWN-ISSUES.md).

---
