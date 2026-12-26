# TheLight: Changelog

Newest first. Each entry points to the making-of chapters that tell the story; the full list is in the [making-of index](https://github.com/ShovelchickGames/Dungine/blob/development/docs/making-of/0.2.1/README.md).

## Version 0.1.0.0 (2026-12-04 to 2026-12-06)

> The first iteration of TheLight, closed on 2026-12-06. The next iteration is *The Vampire and his Dog*. See the [release notes](rn/rn0.1.md) and [chapter 063](https://github.com/ShovelchickGames/Dungine/blob/development/docs/making-of/0.2.1/063-what-carries-forward.md) for what carries forward.

### Added

- **Started from *Queen of the Darkness* 1.0.0.0** (engine, card sets, keywords, combat, Collection screen, the Shovelchick Games → Powered by Dungine intro), renamed TheLight, with "THE" over "LIGHT" on the title screen (chapter 001).
- **Lady Light is the player**, with a 40-card White deck from the Unlimited set (chapters 002 and 003).
- **Shards.** Mana is now Shards. In a Shard phase each side puts one card from its hand into its Shardwell, which raises its shards by 1; the well refills at the start of the side's turn. The values are in `Rules/Rules.json` (chapter 004).
- **Shard colour circles** beside the player's deck and shards counters, fitted between them and dimmed until lit (chapters 005 to 007).
- **Voices.** Characters speak without recorded speech. Click a portrait on the board to hear its line and see a caption. A *babble* engine (one blip per letter) and a *formant* engine (spelling rules, a pronunciation dictionary, a glottal pulse, stress, melody and rhythm) live in `src/Audio`; each voice in `AppData/Game/Voices.json` picks one. The Zombie voice is the improved formant voice, Lady Light's LadyLight voice is derived from it at a higher pitch, and the "s" and "t" sounds were softened (chapters 009 to 011).
- **Title screen buttons.** Play, Deckbuilder, Collection, Settings and Quit in one row, defined in `Game/TitleScreen/TitleScreen.json`. Quit asks to confirm exit (chapter 012).
- **The town.** Play opens an eight-building town (chapter 014) with:
  - five times of day (Dawn, Daytime, Twilight, Dusk, Night), lit and unlit artwork, random light patches at Dawn and Twilight, flickering lanterns and a changing lantern design for Maude's door (chapters 015, 016, 032 to 034, 048);
  - weather: None, Sunny, Windy, Rainy and Thunderstorm, plus Snow and Blizzard in Winter, with swaying treetops, drifting leaves, sunshafts that vary from ray to ray, wind, rain and thunder (chapters 017, 019, 020, 038, 055, 062);
  - four seasons (Summer, Spring, Fall, Winter) with flowers, autumn branches and pumpkins, snow on roofs and cobblestones, and flickering Christmas lights in Winter (chapters 055 to 058, 060);
  - sound: birdsong, crickets, a temple bell that strikes the local hour and chimes at Dawn and Twilight, and chimney smoke (chapters 024, 034, 037, 054);
  - the well's fog and mist, which glows more as the day darkens (chapters 049 to 053);
  - signs, painted door emblems and name tooltips on hover for all eight buildings, and portraits of Donny, Treehorn, Quintana, Walter, Maude and Bunny (chapters 021 to 031, 035 to 047, 059 to 062).
- **Debug mode** for the town: an empty `debug.mode` file in the runtime AppData folder turns four chimneys into controls for the time of day, weather and season (chapters 015, 017, 018, 056).

### Changed

- **Closing the window** asks the screen's own question: whether to forfeit and return to the title screen during a match, or whether to exit on the title screen; in the town, whether to leave town (chapter 013).
- **The board's code** is a partial class split across files by concern, with repeated code removed and 17 missing XML parameter docs added (chapter 008).
- **Game data moved out of the source** into `AppData`: button labels, colours and phase-strip tuning (chapter 008).
- Repository guidance for AI coding tools added (`AGENTS.md`, `CLAUDE.md`, `agents/`).

### Fixed

- A side that could not draw at the start of its turn lost the game, but the turn then carried on and the lost game could still be played (chapter 008).
- The title screen's Play button was covered by the new row of buttons (chapter 012).

### Known gaps

See [Known issues](KNOWN-ISSUES.md). In short: the town is not yet connected to a match, Deckbuilder and Settings do nothing, and most visual and audio work has been checked by data and tests but not by eye or ear.
