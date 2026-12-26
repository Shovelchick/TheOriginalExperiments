<div align="center">

  <img src=".github/repo/logo/QueenOfTheDarkness.png" alt="QueenOfTheDarkness">

  <h1>Queen of the Darkness</h1>

  <h4>Dungine v0.2.0</h4>

</div>

---

*Queen of the Darkness* is a one-player card battle from Shovelchick Games. You play Dronningen, the Queen of Werewolves, with a deck of forty green cards from the Unlimited set, against Zombies, Rats and Bats in turn.

It is the sixth game in a series that began with *The Knight*. It builds on the engine and content of *The Lich King*, and it adds the keywords of Magic-style combat (Formation, Quickstrike, Doublestrike, Aerial, Ward, Overrun, Revive, Alert, Guardian, Intercept, Swift and Lifedrain), a studio logo before the title, a Collection screen that browses every card in a set, and the characters of Vielloom, the Everwoven.

## Status

- **Version 1.0.0.0.** See the [changelog](docs/CHANGELOG.md) and the [release notes](docs/rn/rn1.0.md).
- **Built and tested on macOS (arm64).** The build and the 117 tests pass there.
- **Not played on screen since the keyword, combat and Collection changes.** See the [known issues](docs/KNOWN-ISSUES.md) before relying on any part of the board or the Collection.
- **Windows is not yet checked** for this version.
- **No release is tagged in this repository yet**, so the way to play is to build it from source.

## Build from source

You need the .NET SDK 11.0.100 or a later 11.0 feature band. `global.json` allows preview SDKs. Run these from the repository root:

```sh
dotnet build QueenOfTheDarkness.slnx
dotnet test QueenOfTheDarkness.slnx
dotnet publish src/QueenOfTheDarkness.csproj -c Release
```

The publish output is in `src/bin/Release/net11.0/<runtime>/publish/`: the game's executable and `AppData.pak`. The first time the game runs, it unpacks `AppData.pak` to an `AppData` folder beside the executable. Delete that folder to get the original files back, or after an update.

Package versions are pinned, and each project commits a `packages.lock.json`. A CI build can restore only what the lock files say with `-p:ContinuousIntegrationBuild=true`.

## Controls

| Action | Input |
| --- | --- |
| Skip the studio logo | Click, Space, Enter, or Start on a gamepad |
| Cast a card | Drag it from your hand to a slot |
| End your turn and start combat | Click **End Turn** |
| Raise a card in hand | Hover over it |
| Enlarge a card | Right-click it |
| Sort your hand | Click the sort name; click the arrow to flip its direction |
| Ask to forfeit (in a match) or to exit (on the title screen) | Esc |
| Full screen, once play has begun | F11 |

The [manual](docs/man/README.md) describes how to play, including the turn, keywords, interrupts, the Collection and the gamepad keys.

## Documentation

- [Manual](docs/man/README.md): how to play.
- [Changelog](docs/CHANGELOG.md) and [release notes](docs/rn/rn1.0.md).
- [Known issues](docs/KNOWN-ISSUES.md) and [roadmap](docs/ROADMAP.md).
- [FAQ](docs/FAQ.md) and [troubleshooting](docs/TROUBLESHOOTING.md).
- [`src/AppData/`](src/AppData/README.md): every file and setting in the game's data.
- [Lore](docs/lore/Carried-Over.md) and [making-of](https://github.com/ShovelchickGames/Dungine/blob/development/docs/making-of/0.2.0/README.md): the story of how the game was made.

## Project layout

- `src/`: the game's engine (C#, .NET 11). Its own notes are in [`src/README.md`](src/README.md).
- `src/AppData/`: everything that defines the game, as data: rules, keywords, sets, characters, board layout, text and images.
- `tests/QueenOfTheDarkness.Tests/`: the test project, which runs without a window.
- `tools/`: `PakImages`, which shrinks the images that go into `AppData.pak`, and scripts that generate art.
- `agents/`: the instructions for the AI specialists that help build the game. [`AGENT.md`](AGENT.md) routes between them, and [`agents/Dungine-Series-Conventions.md`](agents/Dungine-Series-Conventions.md) holds the series conventions.
- `docs/`: the manual, the changelog and the other documents above.

## License and credits

*Queen of the Darkness* is licensed under the [Apache License, Version 2.0](LICENSE). Third-party fonts and packages are listed in [Notices](docs/NOTICES.md).

Made by Shovelchick Games. The series' engine and early content come from *The Knight*, *The Dragon* and *The Lich King*, and the game is built on MonoGame.
