<div align="center">

  <img src=".github/repo/logo/TheVampire.png" alt="TheVampire">
  <img src=".github/repo/logo/HisDog.png" alt="HisDog">

  <h1>Dungine</h1>

  <h4>Dungine v0.3.0</h4>

</div>

---

<h4 align="center">

  [Manual](docs/man/README.md)&nbsp;&bull;&nbsp;[Changelog](docs/CHANGELOG.md)&nbsp;&bull;&nbsp;[Roadmap](docs/ROADMAP.md)&nbsp;&bull;&nbsp;[Known Issues](docs/KNOWN-ISSUES.md)&nbsp;&bull;&nbsp;
  [FAQ](docs/FAQ.md)&nbsp;&bull;&nbsp;[Notices](docs/NOTICES.md)

</h4>



---

# Dungine

Dungine is a game from Shovelchick Games, grown from *The Vampire and his Dog*, game 8 in its series, and built on the engine and content of *TheLight* 0.1.0.0. Its story is set in Vielloom, where the Everwoven are the main characters, and it spans many genres. It is a C# .NET 11 [MonoGame](https://monogame.net/) game.

## Status

Version 0.2.3.0, the first iteration, closed on 2026-12-07. Dungine 0.3.0 is in development in this repository. The game does not have its own story, characters or mechanics yet; what it has is *TheLight*'s engine and content under the new name, and the first game style, a dungeon crawler, with the tools to make its floors.

What is new in this game:

- **The dungeon crawler.** The town's well leads to a first-person, grid-based dungeon (a blank 24×24 floor is made to start with; floors can be no larger) with textured stone walls, doors, one-way doors and stairs. Count Vorhees and Jeffery walk it with the keys or a gamepad. Messages show on worn wooden signs and signposts, and torches on the walls flicker and light the stone round them. There is nothing to find or fight yet.
- **The Dungeon Crawler Map Editor**, in Design Mode (an empty `design.mode` file in the runtime `AppData/` folder): click the upper-left corner of the dungeon view to open it, and its CLOSE button to go back. It edits the floor files: doors, stairs, light sources, messages, keys, combats, teleporters and more.
- **Title screen buttons:** NEW GAME, LOAD GAME, SETTINGS and QUIT. New Game shows an intro placeholder and then the town; Load Game and Settings are placeholders. Quit, Esc and the window's Close button ask before leaving.
- **Count Vorhees is the player,** purple and white, with a 40-card Purple and White deck.

What it carries from *TheLight*:

- **The Shovelchick Games logo, then "Powered by Dungine"**, then the title screen, which shows "Dungine v0.3.0" centred in the standard UI font, with the menu buttons below it in the same font.
- **The card game:** Magic-style combat, the twelve keywords, the card sets in `src/AppData/Set/` and Shards. During a match, Esc and Close ask whether to forfeit. The town does not lead to a match yet.
- **Speaking characters** with no recorded speech: the babble and formant voice engines in `src/Audio`, with voices in `src/AppData/Game/Voices.json`.
- **TheLight's town**, as a placeholder: the intro placeholder opens it. Whether this game keeps it is open.

## Build and run from source

You need the .NET SDK 11.0.100 or a later 11.0 feature band (`global.json`). Run these from the repository root.

```bash
dotnet build Dungine.slnx
dotnet test Dungine.slnx
dotnet run --project src/Dungine.csproj
```

On 2026-12-07 the build had no warnings and all 296 tests passed (on macOS arm64); see the [making-of](docs/making-of/README.md) for the story. `dotnet publish` makes a self-contained executable with `AppData.pak` beside it; choose the platform with `-r win-x64`, `-r osx-arm64` or `-r osx-x64`.

## Where things are

| Path | What it holds |
| --- | --- |
| `src/` | The engine (C#, MonoGame) and, in `src/AppData/`, everything that defines the game as data. See the [AppData guide](src/AppData/README.md). |
| `tests/Dungine.Tests/` | The test project. |
| `tools/` | Scripts that generate art and the program that packs images for publishing. |
| `docs/` | Everything people read: the [manual](docs/man/README.md), [lore](docs/lore/README.md), the [making-of](docs/making-of/README.md) diary and release notes. |
| `agents/` | Instructions for AI coding tools, starting with [AGENTS.md](AGENTS.md). |

## Documentation

- [Manual](docs/man/README.md)
- [Changelog](docs/CHANGELOG.md) and release notes for [0.3](docs/rn/rn0.3.md) and [0.2](docs/rn/rn0.2.md)
- [Roadmap](docs/ROADMAP.md), [Known issues](docs/KNOWN-ISSUES.md), [FAQ](docs/FAQ.md) and [Troubleshooting](docs/TROUBLESHOOTING.md)
- [Lore](docs/lore/README.md) and the [making-of](docs/making-of/README.md)
- [Notices](docs/NOTICES.md) and the [Apache 2.0 license](LICENSE)
