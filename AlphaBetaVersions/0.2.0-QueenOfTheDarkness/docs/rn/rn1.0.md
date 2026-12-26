<!-- 261205_documentation -->

# Queen of the Darkness: Version 1.0 release notes

Dated 2026-12-05 as version 1.0.0.0. This closes the iteration that began from *The Lich King* 1.0.0.0. The next game in the series is *TheMonk*, which has not been started.

## What this version is

A one-player card battle for Windows and macOS (MonoGame DesktopGL, .NET 11). You play Dronningen with a 40-card green deck from the Unlimited set, against Zombies, Rats and Bats in turn. See the [manual](../man/README.md) for how to play.

## Highlights

- **Magic-style combat.** A creature that is blocked fights back, and an attacking creature becomes tired. Quickstrike and Doublestrike strike first, and Formation lets creatures fight alongside their neighbours.
- **Keywords that work.** Twelve keywords run in battle, and 38 cards in each of Unlimited, Alpha and Beta carry them. Hand cards show each card's keyword labels, such as "Revive 2".
- **A Collection screen.** Click **Collection** on the title screen to browse a set's cards alphabetically, six by two to a page. The window can be made any shape, as long as it is at least 1280×720.
- **A studio logo.** The game opens on the Shovelchick Games logo for three seconds, with no music, and then the title screen.
- **Phase triangles remembered.** The phase-strip triangles start off. Turning one on or off is saved for next time.

## Changes to data and files

If you edit or mod `AppData/`:

- **`Card/Keywords.json` is new.** It names each keyword, its colour and cost, and its reminder text. A keyword the game does not run yet makes the loader refuse the set that uses it.
- **`Rules/Rules.json` gained `blockersFightBack` and `attackingTaps`.** Both are `true` here. Set either to `false` for the older rules.
- **`Game/StudioLogo/StudioLogo.json` is new** and replaces the intro in `Game/Flow.json`, which now lists `StudioLogo`, `Title` and `Board`.
- **`Game/Collection/Collection.json` and a `collectionButton` in `Game/TitleScreen/TitleScreen.json` are new.** The Collection screen's page is `columns` by `rows`.
- **The character folder is `Everwoven/`,** not `Actor/`. Its files and the paths in `Match.json` and `Pak.json` follow it.
- **A published game unpacks `AppData.pak` only once.** When updating an existing install, **delete its `AppData` folder** so the new files are unpacked.

## Changes to the game's rules

- Blockers fight back. A creature that blocks takes damage from the attacker it blocks.
- Attacking creatures become tired, so a tired creature cannot block.
- Quickstrike and Doublestrike damage is dealt before the regular damage; a creature with neither strikes at the regular time.
- Aerial creatures can be blocked only by Aerial or Intercept creatures.
- Guardian creatures cannot attack.
- Overrun deals the damage left over after a blocker is destroyed to the opponent.
- Lifedrain gains the controller the damage the creature deals.
- Revive stops the creature being destroyed, removes its damage and makes it tired.
- Ward stops damage, blocks and targets from cards of the named colour.

## Known issues

See [Known issues](../KNOWN-ISSUES.md). The main ones: the game has not been run on screen since the keyword, combat and Collection changes; Windows has not been checked for this version; the Overrun reminder text has a typo; and three Unlimited keyword groups are not yet paired with their 2ED cards.

## Credits

Fonts: Emberkeep Sans under the SIL Open Font License; see [Notices](../NOTICES.md). The keyword matches are taken from the Magic: the Gathering 2ED set.
