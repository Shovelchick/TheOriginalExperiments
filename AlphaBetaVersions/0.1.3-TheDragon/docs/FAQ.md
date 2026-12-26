# The Dragon: Frequently Asked Questions

**What is this game?** A one-player card battle in a series of games, each built on the last. *The Dragon* is the fourth, after *The Knight*, *The Wizard* and *The Rogue*; *The Lich King* is next. See the [manual](man/README.md).

**Which platforms does it run on?** It is a MonoGame DesktopGL game for .NET 11, built and checked on macOS (arm64). Windows should work but has not been tested. See [Known issues](KNOWN-ISSUES.md).

**Where do I change card values, layout or colors?** In `src/AppData/` (the `AppData` folder beside a published game). Everything that defines the game is data there, and its [README](../src/AppData/README.md) lists every file and setting.

**Why does my change to `AppData` not show in a published game?** A published game unpacks `AppData.pak` to an `AppData` folder the first time it runs and never rewrites it, so edit that folder, or delete it to get the packed files back.

**How do I add art to a set?** Put a PNG named for the card's id (for example `ALP1-Erupt_the_Torrent.png`) in the set's folder, `Set/<Name>/`. Cards without one show an empty picture window.

**How do I give a set an icon?** Put an image in the set's folder and name it in the set's JSON, `"icon": "Icon.png"`.

**Why are cards in my hand shown without pictures?** To make their words larger and easier to read at a glance. Raise a card by hovering, or right-click to enlarge it, to see the whole card. `compactHand` in `GameBoard/GameBoard.json` turns the shorter card off.

**What do the red and green flashes on the life counter mean?** The side lost (red) or gained (green) life, once per point, with the amount shown beside the counter.

**Why is the cost circle dark red?** The card cannot be played right now.

**Who made the fonts and the art?** See [Notices](NOTICES.md) and the [making-of](https://github.com/ShovelchickGames/Dungine/blob/development/docs/making-of/0.1.3/README.md).
