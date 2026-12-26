<div align="center">

  <img src=".github/repo/logo/TheDragon.png" alt="TheDragon">

  <h1>The Dragon</h1>

  <h4>Dungine v0.1.4</h4>

</div>

---

<h4 align="center">

  [Manual](docs/man/README.md)&nbsp;&bull;&nbsp;[Changelog](docs/CHANGELOG.md)&nbsp;&bull;&nbsp;[Roadmap](docs/ROADMAP.md)&nbsp;&bull;&nbsp;[Known Issues](docs/KNOWN-ISSUES.md)&nbsp;&bull;&nbsp;
  [FAQ](docs/FAQ.md)&nbsp;&bull;&nbsp;[Notices](docs/NOTICES.md)

</h4>

**The Dragon** is a one-player card battle, the fourth game in a series that builds toward a card/RPG. You play Abbazagorath, an ancient Red dragon, with a 40-card deck from the Alpha One set against a ladder of opponents (Zombies, Rats, Bats). It is a MonoGame DesktopGL game on .NET 11.

Version 1.0 (2026-12-03) closes this iteration; the next game in the series is *The Lich King*.

---

## What is in it

- A turn of eight phases (Start, Draw, Mana, Primary, Combat, Secondary, Cleanup, End), a seven-card hand limit, instants on a stack, and five slots a side.
- A fanned, sortable hand, a larger card on hover and an enlarged card on right-click.
- Three card sets, each in its own folder with its own icon: Alpha One (276 cards, all with art), The Rogue (150) and The Dragon (200).
- Mobs, each with a deck of ten cards; portraits ringed in their colors; life, Mana and pile counts in curved bands; feedback when life changes.
- A game defined by data: everything that sets what the game is lives in [`src/AppData/`](src/AppData/README.md), and the code is the engine that reads it.

## Run it

You need the .NET SDK named in `global.json` (11.0.100 or a later feature band). From the repository root:

```sh
dotnet run --project src/TheDragon.csproj
```

Run the tests:

```sh
dotnet test
```

Publish a single-file game with `AppData.pak` beside it:

```sh
dotnet publish src/TheDragon.csproj -c Release
```

It has been built and checked on macOS (arm64); Windows has not been tested. See [How to play](docs/man/README.md).

## Repository layout

| Folder | What is in it |
| --- | --- |
| `src/` | The game: scenes in `Scenes/`, the rules in `Rules/`, the `AppData` loader in `Data/`, and `AppData/` itself |
| `tests/` | Tests of the rules and the data loader |
| `tools/` | Scripts that generate art and the program that packs images for publishing |
| `docs/` | The manual, changelog, release notes, lore and the making-of journal |

## Documentation

[Manual](docs/man/README.md) &bull; [Changelog](docs/CHANGELOG.md) &bull; [Release notes](docs/rn/rn1.0.md) &bull; [Making of](https://github.com/ShovelchickGames/Dungine/blob/development/docs/making-of/0.1.3/README.md) &bull; [Lore](docs/lore/README.md) &bull; [Roadmap](docs/ROADMAP.md) &bull; [Known issues](docs/KNOWN-ISSUES.md) &bull; [Troubleshooting](docs/TROUBLESHOOTING.md) &bull; [Notices](docs/NOTICES.md)

## License

Apache License 2.0. See [LICENSE](LICENSE) and [Notices](docs/NOTICES.md).
