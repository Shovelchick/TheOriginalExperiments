<div align="center">

  <img src=".github/repo/logo/TheKnight.png" alt="TheKnight">

  <h1>THE KNIGHT</h1>

  <h4>Dungine v0.1.0</h4>

</div>

---

<h4 align="center">

  [Manual](docs/man/README.md)&nbsp;&bull;&nbsp;[Changelog](docs/CHANGELOG.md)&nbsp;&bull;&nbsp;[Roadmap](docs/ROADMAP.md)&nbsp;&bull;&nbsp;[Known Issues](docs/KNOWN-ISSUES.md)&nbsp;&bull;&nbsp;
  [FAQ](docs/FAQ.md)&nbsp;&bull;&nbsp;[Notices](docs/NOTICES.md)

</h4>

---

> [!NOTE]
> AI was used *heavily* when developing **The Knight**.
>
> You can read more [here](https://github.com/ShovelchickGames/TheMakingOfDungine/tree/main).

---

A card battle game built with MonoGame. You play Sir Roderick the Fearless, knight of the Kingdom of Cravenwest, in a battle of cards across five slots. It is the first in a series of games that builds toward a larger card RPG.

![The game board, with five slots on each side and the player's hand along the bottom](docs/man/images/card-selected.png)

## Status

Playable prototype. A full game against a computer opponent (the Rats) runs from start to finish. The cards are placeholders, and some rules are [still provisional](docs/man/README.md#provisional-rules). It has been run on Windows only. It also publishes for macOS, but that has not been tried on a Mac.

## Playing

There is no download yet. With the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) installed, run this from the repository's top folder:

```powershell
dotnet run --project src
```

Click **Play**, click a card and then an empty slot, and click **End Turn**. Escape quits. The [manual](docs/man/README.md) has the full rules and controls.

## Developing

The game uses C# 15 on .NET 11 with MonoGame 3.8 (DesktopGL). From the top folder:

```powershell
dotnet build
```

```powershell
dotnet test
```

The first build downloads packages from nuget.org and restores MonoGame's content tools.

### Publishing

Publishing makes one self-contained executable. The player needs nothing else installed. Run the line for the platform you want:

```powershell
dotnet publish src -c Release -r win-x64
```

```powershell
dotnet publish src -c Release -r osx-arm64
```

```powershell
dotnet publish src -c Release -r osx-x64
```

The file (`TheKnight.exe`, or `TheKnight` for macOS) is written to `src/bin/Release/net11.0/<platform>/publish/`. Use `osx-arm64` for Macs with Apple silicon and `osx-x64` for Intel Macs.

`AppData/` and the runtime are inside the file and are unpacked to a temporary folder when the game starts, so changing the game's data means publishing again. While developing, builds still read `AppData/` as ordinary files.

The publish shows warning `NETSDK1244`. It is expected: it is about the setting that puts `AppData/` inside the file.

A macOS file made on Windows loses its "executable" permission. On the Mac, run `chmod +x TheKnight` first. It is not signed by a registered developer, so macOS may ask you to allow it under Privacy & Security.

The game is defined by the data in [`src/AppData/`](src/AppData/README.md): rules, cards, text, layout and art. The source code is the engine that reads it.

| Path | Contents |
| --- | --- |
| `src/` | The game project |
| `src/AppData/` | The data that defines the game |
| `src/Rules/` | The card battle rules, independent of MonoGame |
| `src/Scenes/` | The screens |
| `tests/` | Rules tests |
| `tools/` | Scripts that generate the title art and font images (Windows, PowerShell 7) |
| `docs/` | Manual, development journal, lore and project documents |
| `agents/` | Instructions for AI coding agents, routed by [`AGENT.md`](AGENT.md) |

## More reading

- [Manual](docs/man/README.md): how to play
- [The Making of The Knight](docs/making-of/README.md): the development journal
- [Lore](docs/lore/README.md): Cravenwest, its people and the dragon

## License

[Apache License 2.0](LICENSE)
