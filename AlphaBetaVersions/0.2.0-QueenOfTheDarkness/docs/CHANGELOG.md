<!-- 261205_documentation -->

# Queen of the Darkness: Changelog

## Version 1.0.0.0 (2026-12-05)

> Please see the [release notes](rn/rn1.0.md) for more details.

*Queen of the Darkness* is the sixth game in the series. It builds on *The Lich King's* engine and content. You play Dronningen against Zombies, Rats and Bats. This version adds Magic-style combat and the keywords that go with it, a studio logo before the title, and a Collection screen.

### Added

- **Keywords that work in battle.** Formation, Quickstrike, Doublestrike, Aerial, Ward, Overrun, Revive, Alert, Guardian, Intercept, Swift and Lifedrain are defined in `Card/Keywords.json` with the owner's reminder text, and the game runs each one. The loader refuses a keyword the game does not do yet.
- **Keywords on cards.** The Unlimited, Alpha and Beta sets each have 38 cards with keywords, matched from the 2ED set of Magic: the Gathering. Where a card is unclear, its keywords are not applied (see [Known issues](KNOWN-ISSUES.md)).
- **Doublestrike**, a keyword that deals both Quickstrike and regular combat damage. No card uses it yet.
- **A studio logo** before the title screen: the Shovelchick Games logo for three seconds with no music, which slides off to the left as the "Powered by Dungine" image slides in.
- **A Collection button** on the title screen. It opens a screen that shows each set's cards in alphabetical order, six by two to a page, drawn with their frames and art. The screen can be resized to any shape, with a minimum of 1280×720. Buttons move between pages and sets.
- **Player preferences.** The phase-strip triangles are off by default, and changing one is saved to `preferences.json` in the player's application-data folder.
- **Data:** `Game/StudioLogo/`, `Game/Collection/`, `Rules/Rules.json` (`blockersFightBack` and `attackingTaps`), `Card/Keywords.json`, and the Collection button in `Game/TitleScreen/TitleScreen.json`.

### Changed

- **Combat follows Magic.** A creature that is blocked fights back, and an attacking creature taps, so it cannot block on the opponent's turn. Quickstrike and Doublestrike strike first. A creature with Formation can attack or block with its neighbours. Aerial creatures can only be blocked by Aerial or Intercept creatures. Overrun puts the excess damage on the opponent. Lifedrain gains life when the creature deals damage. Revive stops a creature being destroyed: its damage is removed, it leaves combat and it becomes tired.
- **The keyword reminders** are the owner's wording. Keywords have no Magic names in their reminder text.
- **Hand cards** show only the keyword labels of a card, such as "Revive 2", and their rules text is 12 px at the 720-high board (`compact.rules`).
- **The startup** is the studio logo, then the title screen. The older Shovelchick Games intro (`Game/SGIntro/`) is kept in the source, and so is the Dungine video splash (`Dungine/`), but neither is in `Game/Flow.json`.
- **The Dungine image** on the "Powered by Dungine" screen has the logo's cream background and replaces the old picture in the source.
- **`Actor` is now `Everwoven`.** The data folder that holds the main characters of Vielloom was renamed, and its files, the pak list, the tests and the documents follow it.
- **The Collection** lists cards alphabetically by name, not in the order of the set's file.

### Removed

- **The Rows button** on the Collection screen was added and then taken off again. The screen shows six by two cards, from `columns` and `rows` in `Game/Collection/Collection.json`.

### Fixed

- The Collection button no longer runs off the bottom of the title screen at 1000×700: the title's buttons are centred together and shrink if the window is short.
- The window-size limit is guarded when a free-resize window (the Collection) has no largest window to measure against.
- An attacking creature that is destroyed by its blocker is drawn as destroyed, dimmed, with a hit outline.

### Known issues

See [Known issues](KNOWN-ISSUES.md). The most important: the game has not been run on screen since the keyword, combat and Collection changes, Windows has not been checked for this version, and three of the Unlimited keyword groups are unpaired.

---
