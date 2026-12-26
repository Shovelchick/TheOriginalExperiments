# TheLight: Version 0.1 release notes

**Version 0.1.0.0, 2026-12-06.** A development build that closes TheLight's first iteration. It is not a finished game. The next iteration is *The Vampire and his Dog*.

## Highlights

- **A town to walk into.** Play on the title screen opens a painted town of eight buildings with five times of day, four seasons and eight weather states, lit windows and lanterns, a temple bell that strikes the hour, birdsong, crickets, wind, rain and thunder, and the well's glowing fog. Hover over a building to see its name.
- **Characters that talk.** No speech was recorded. A babble engine and a formant engine make speech from text; Lady Light and the zombies use the formant engine. Click a portrait on the card board to hear a line.
- **Shards instead of mana.** Each turn has a Shard phase in which a card from the hand goes into the Shardwell.
- **A five-button title screen** (Play, Deckbuilder, Collection, Settings, Quit) that asks before it exits.
- **A tidier board.** The 2,400-line board scene is now ten files, and a draw-from-an-empty-deck bug is fixed.

## Compatibility

- Needs the .NET SDK 11.0.100 or a later 11.0 feature band to build. Published builds are self-contained and unpack `AppData.pak` to `AppData/` beside the game on first run.
- Built and tested on macOS arm64 (build with no warnings, 188 tests passing). The project targets Windows as well; a Windows build was not made in this iteration.
- Player preferences are saved in the `TheLight` folder of the user's application-data folder, separate from *Queen of the Darkness*.

## Upgrading

There is no saved game to migrate. If you keep a copy of the game's `AppData/` folder beside an older build, delete it before running a new published build, so the new `AppData.pak` unpacks. In a build from source, `AppData/` is copied at build time.

## Known issues

- Play opens the town, and the town does not yet lead to a card match. The match, its forfeit question and the opponents (Zombies, Rats, Bats) are in the game's data and tests.
- Deckbuilder and Settings are placeholders.
- The town's visuals and sounds, and all voices, were checked by data, tests and published builds, not seen or heard live by the author of the code. Expect to tune them.

The full list is in [Known issues](../KNOWN-ISSUES.md); the story is in the [changelog](../CHANGELOG.md) and the [making-of](https://github.com/ShovelchickGames/Dungine/blob/development/docs/making-of/0.2.1/README.md).
