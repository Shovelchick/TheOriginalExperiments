<div align="center">

  <img src=".github/repo/logo/TheWizard.png" alt="TheWizard">

  <h1>The Wizard</h1>

  <h4>Dungine v0.1.1</h4>

</div>

---

<h4 align="center">

  [Manual](docs/man/README.md)&nbsp;&bull;&nbsp;[Changelog](docs/CHANGELOG.md)&nbsp;&bull;&nbsp;[Roadmap](docs/ROADMAP.md)&nbsp;&bull;&nbsp;[Known Issues](docs/KNOWN-ISSUES.md)&nbsp;&bull;&nbsp;
  [FAQ](docs/FAQ.md)&nbsp;&bull;&nbsp;[Notices](docs/NOTICES.md)

</h4>

---

> [!NOTE]
> AI was used *heavily* when developing **The Wizard**.
>
> You can read more [here](https://github.com/ShovelchickGames/TheMakingOfDungine/tree/main).

---
A card battle game built with MonoGame. You play Mordenhalden, an old wizard who defends the Necroforest, first against the Rats and then, if you win, against the Zombies. It is the second game in a series that follows [*The Knight*](https://github.com/ShovelchickGames/TheKnight) and builds toward a larger card RPG with deck building.

## Status

Version 1.0. Both battles can be played from start to finish against a computer opponent. There is no download, deck builder or saved game yet. It has been run on Windows only. The [manual](docs/man/README.md) explains how to play.

![A battle against the Rats, dragging a creature onto the board](docs/man/images/drag.png)

## Playing

With the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) installed, run this from the repository's top folder:

```powershell
dotnet run --project src
```

The Shovelchick Games intro and the Dungine splash play first; each can be skipped. Click **Play**, drag a card from your hand to cast it, and click **End Turn**.

### The rules in brief

- Each side has 20 life, a 40-card deck, a starting hand of 7 and five slots. Who goes first is chosen at random.
- Your Mana Well grows by 1 on each of your turns. Casting spends mana until your turn ends.
- Drag a creature to an empty slot. A damaging spell goes onto an enemy creature; it cannot hit the opponent.
- A new creature sleeps and cannot attack until your next turn.
- Each creature attacks straight ahead, hitting the creature opposite or, if the slot is empty, the opponent.
- Damage stays on a creature until it is destroyed.
- You lose by running out of life, or by having no card to draw.

A loss, or beating the Zombies, starts again at the Rats. The [manual](docs/man/README.md) has the full rules.

### Controls

| Action | Mouse | Keyboard | Gamepad |
| --- | --- | --- | --- |
| Skip the current intro (studio, then Dungine) | Click | Space or Enter | Start |
| Show the Play button early | Click the title screen | None | None |
| Cast a card | Drag it | None | None |
| End the turn, press a button | Click | None | None |
| Quit | Close the window | Escape | Back |

A battle needs the mouse. The window can be resized down to 1200 x 700. Escape quits at once, without asking.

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

Publishing makes a self-contained executable, with the .NET runtime inside it, and `AppData.pak`, which holds the game's data:

```powershell
dotnet publish src -c Release -r win-x64
```

The two files are written to `src/bin/Release/net11.0/win-x64/publish/`; share them together. The first time the game runs, it unpacks `AppData.pak` to an `AppData` folder beside itself and plays from those files, so they can be edited. Later runs leave the folder as it is. After updating the game, or to get the original files back, delete the folder. A mistake in one of the files brings up an error box naming it. The warning `NETSDK1244` is expected: it is about the setting that unpacks the executable's own files. The `osx-arm64` and `osx-x64` targets have not been tried for this game.

## How it is put together

The game is defined by the data in [`src/AppData/`](src/AppData/README.md): rules, cards, decks, text, layout, art and effects. The source code is the engine that reads it.

| Path | Contents |
| --- | --- |
| `src/` | The game project |
| `src/AppData/` | The data that defines the game |
| `src/Rules/` | The card battle rules, independent of MonoGame |
| `src/Scenes/` | The screens |
| `tests/` | Rules and data tests |
| `tools/` | Scripts that generate the title, font, sleep and effect images (Windows, PowerShell 7) |
| `docs/` | Development journal, lore, release notes and project documents |
| `agents/` | Instructions for AI coding agents, routed by [`AGENT.md`](AGENT.md) |

## More reading

- [Manual](docs/man/README.md): how to play
- [Release notes](docs/rn/rn1.0.md): what is in version 1.0
- [The Making of The Wizard](https://github.com/ShovelchickGames/Dungine/blob/development/docs/making-of/0.1.1/README.md): the development journal
- [Lore](docs/lore/README.md): Mordenhalden, the Necroforest and Cravenwest

## License

[Apache License 2.0](LICENSE)
