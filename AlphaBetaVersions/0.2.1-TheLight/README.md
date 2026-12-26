<div align="center">

  <img src=".github/repo/logo/TheLight.png" alt="TheLight">

  <h1>The Light</h1>

  <h4>Dungine v0.2.1</h4>

</div>

---
<h4 align="center">

  [Manual](docs/man/README.md)&nbsp;&bull;&nbsp;[Changelog](docs/CHANGELOG.md)&nbsp;&bull;&nbsp;[Roadmap](docs/ROADMAP.md)&nbsp;&bull;&nbsp;[Known Issues](docs/KNOWN-ISSUES.md)&nbsp;&bull;&nbsp;
  [FAQ](docs/FAQ.md)&nbsp;&bull;&nbsp;[Notices](docs/NOTICES.md)

</h4>



---

# TheLight

*TheLight* is game 7 in the Dungine series from Shovelchick Games, built on the engine and content of *Queen of the Darkness* 1.0.0.0. Its story is set in Vielloom, where the Everwoven are the main characters, and it spans many genres. It is a C# .NET 11 [MonoGame](https://monogame.net/) game.

## Status

Version 0.1.0.0, a development build. This iteration is closed; the next one is *The Vampire and his Dog*.

What works today:

- **Title screen** with one row of five buttons: Play, Deckbuilder, Collection, Settings and Quit. Play opens the town and Collection opens the card collection. Deckbuilder and Settings are placeholders. Quit, Esc and the window's Close button ask before leaving.
- **The town of eight buildings** with five times of day, weather, four seasons, lanterns, chimneys, a temple bell, ambient sound and building names on hover. Its people are Donny, Treehorn, Quintana, Walter, Maude and Bunny.
- **The card game** inherited from *Queen of the Darkness*: Magic-style combat, twelve keywords, five sets and a Collection screen. Mana is now **Shards**: each side puts a card from its hand into its Shardwell in a Shard phase. Lady Light is the player, and six colour circles sit beside her deck and shards counters.
- **Speaking characters** with no recorded speech: a babble voice engine and a formant (robotic but understandable) voice engine, both in `src/Audio`, with voices in `AppData/Game/Voices.json` and a pronunciation dictionary in `AppData/Game/Pronunciations.json`.

Not finished: the Deckbuilder and Settings screens, and a route from the town into a match (the game's flow, `AppData/Game/Flow.json`, currently goes Studio logo, Title, Town). The match scene, its forfeit question and its tests are in place. Nothing has been listened to or played to completion by the author of the code; see [Known issues](docs/KNOWN-ISSUES.md).

## Build and run from source

You need the .NET SDK 11.0.100 or a later 11.0 feature band (`global.json`). Run these from the repository root.

```bash
dotnet build TheLight.slnx
dotnet test TheLight.slnx
dotnet run --project src/TheLight.csproj
```

The last verified state is a build with no warnings and no errors and 188 passing tests. `dotnet publish` makes a self-contained executable with `AppData.pak` beside it; choose the platform with `-r win-x64`, `-r osx-arm64` or `-r osx-x64`. The published game unpacks `AppData.pak` to an `AppData/` folder beside itself the first time it runs.

## Where things are

| Path | What it holds |
| --- | --- |
| `src/` | The engine (C#, MonoGame) and, in `src/AppData/`, everything that defines the game as data. See the [AppData guide](src/AppData/README.md). |
| `tests/TheLight.Tests/` | The test project. |
| `tools/` | Scripts that generate art and the program that packs images for publishing. |
| `docs/` | Everything people read: the [manual](docs/man/README.md), [lore](docs/lore/README.md), the [making-of](https://github.com/ShovelchickGames/Dungine/blob/development/docs/making-of/0.2.1/README.md) diary and release notes. |
| `agents/` | Instructions for AI coding tools, starting with [AGENTS.md](AGENTS.md). |

## Documentation

- [Manual](docs/man/README.md): playing, the town, the voices and the debug controls.
- [Changelog](docs/CHANGELOG.md) and [release notes for 0.1](docs/rn/rn0.1.md)
- [Roadmap](docs/ROADMAP.md), [Known issues](docs/KNOWN-ISSUES.md), [FAQ](docs/FAQ.md) and [Troubleshooting](docs/TROUBLESHOOTING.md)
- [Lore](docs/lore/README.md) and the [making-of](https://github.com/ShovelchickGames/Dungine/blob/development/docs/making-of/0.2.1/README.md) (chapters 001 to 063)
- [Notices](docs/NOTICES.md) and the [Apache 2.0 license](LICENSE)
