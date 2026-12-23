# The Lamp of Brinewick

[![Release 0.0.3](https://img.shields.io/badge/Release%2FVersion-0.0.3-teal)](docs/CHANGELOG.md)
![Alpha](https://img.shields.io/badge/Stage-Alpha-red)
[![Apache 2.0 License](https://img.shields.io/badge/License-Apache%202.0-blue)](LICENSE)
![Platforms](https://img.shields.io/badge/Platform-Windows%20%7C%20macOS%20%7C%20Linux-lightgrey)

A small, funny point-and-click adventure about a lighthouse that has gone dark.

[Manual](docs/man/README.md) · [Changelog](docs/CHANGELOG.md) · [Roadmap](docs/ROADMAP.md) · [Known issues](docs/KNOWN-ISSUES.md)

[About](#about) · [Story beats](#story-beats) · [Screenshots](#screenshots) · [Getting started](#getting-started) · [Running the game](#running-the-game) · [Controls](#controls) · [Fancy mode](#fancy-mode) · [Self-test](#self-test) · [Project layout](#project-layout)

## About

You play Wren, an apprentice lamplighter summoned to the seaside village of Brinewick by lighthouse keeper Tamsin Pell. The last ferry drops you on the pier and disappears into the fog. The beacon has been dark for three nights, and no one in the village has seen Keeper Pell since Tuesday.

Explore six scenes across the harbor, the cove, the Drowned Bell tavern, and the lighthouse. Question the locals, inspect objects for clues, and collect, trade, or combine items to get the lamp working. The verb panel gives you six ways to interact with a scene. The inventory holds the things Wren can use or offer, and the score tracks progress toward 100 points.

The default graphics are drawn in software on a 320 × 200 canvas and scaled with crisp pixels. The game draws its own pixel font and generates its sound effects. It also ships with a textured graphics mode you can switch on during play.

## Story beats

- **The last ferry.** Wren arrives for her first assignment and learns from the ferryman that the beacon has gone dark. A notice on the quay points her toward the Drowned Bell.
- **Trouble at the cove.** Fisherman Bram Oddie is missing his favorite pipe. Down the steps, a rising tide has stranded a ginger cat named Pilchard on the rocks.
- **A favor at the Drowned Bell.** Maud has a spare lighthouse key and a flask of lamp oil. The quickest way to earn her trust is to bring Pilchard home.

<details>
<summary>Later story beats and ending spoilers</summary>

- **The keeper’s quarters.** Wren finds Tamsin resting by the stove with an injured ankle. Tamsin warns that the *Mary Alder* is due off Gannet Point by morning and could miss the rocks in the fog.
- **The beacon.** Wren supplies oil, a wick, and a spark. The beam reaches across the fog, and the *Mary Alder* answers with its horn and turns away from the rocks.

</details>

## Screenshots

![Wren on the pier near Bram, with the verb and inventory panels visible](docs/screenshots/harbor.png)

*Brinewick Harbor in the default pixel-art mode. The verb panel and inventory stay visible below the scene.*

![The rocky cove with Wren on the shore and Pilchard stranded offshore](docs/screenshots/cove-fancy.png)

*The cove in Fancy mode, with Pilchard waiting out the tide.*

![Wren outside the lighthouse at the top of the hill](docs/screenshots/lighthouse.png)

*Brinewick Light after the climb from the harbor.*

## Getting started

Install the .NET 11 SDK. The project targets `net11.0` and restores MonoGame DesktopGL 3.8.6.1 through NuGet.

Build from the repository root.

```powershell
dotnet build src/BrinewickLamp.csproj
```

## Running the game

Launch from the repository root.

```powershell
dotnet run --project src/BrinewickLamp.csproj
```

The game opens in a resizable 1280 × 800 window and scales the game frame to fit. Click the title screen or press `Space` or `Enter` to begin.

## Controls

| Input | Action |
| --- | --- |
| Left-click | Walk to a spot or take the default action on a character, object, or exit |
| Right-click | Examine a character, object, or inventory item |
| `1`–`6` or the verb panel | Choose Look, Take, Use, Open, Talk, or Give |
| Click an inventory item, then a target | Use the item on the target. Select Give first to offer it to a character. |
| Click two inventory items in succession | Try combining the items |
| `Space` / `Enter` | Advance text |
| `Esc` | Cancel the current selection or open the quit confirmation |
| `F1` | Show help |
| `F2` | Show a hint for the current situation |
| `F10` | Toggle Fancy mode |
| `F11` / `Alt+Enter` | Toggle fullscreen |

## Fancy mode

Press `F10` to toggle Fancy mode, including on the title screen. Fancy mode uses textured images at four times the base resolution for rooms, characters, and inventory items. Dialogue, controls, and puzzles work the same in both modes. Text and the interface retain their pixel styling.

The build copies the PNGs from [`assets/fancy`](assets/fancy) into the game output. If the images are missing, the game displays a message and keeps the default graphics. To regenerate the PNGs after changing the procedural art, run:

```powershell
dotnet run --project src/BrinewickLamp.csproj -- --genfancy assets/fancy
```

See the [Fancy art documentation](assets/fancy/README.md) for how the images are made and licensed.

## Self-test

The headless walkthrough uses the game's puzzle logic and renderer. It checks the full puzzle chain, including failed attempts, the 100-point ending, and Fancy mode. It prints `ok` or `FAIL` for each check and returns a nonzero exit code if a check fails.

```powershell
dotnet run --project src/BrinewickLamp.csproj -- --selftest
```

Add `--shots` to capture the same gameplay frames used in the gallery. The walkthrough writes default pixel-art PNGs and, when the Fancy assets are available, PNGs with a `-fancy` suffix.

```powershell
dotnet run --project src/BrinewickLamp.csproj -- --selftest --shots screenshots
```

## Project layout

| Path | Contents |
| --- | --- |
| [`src/Program.cs`](src/Program.cs) | Entry point for the game, self-test, and Fancy image generation |
| [`src/GameApp.cs`](src/GameApp.cs) | MonoGame window, input, and frame presentation |
| [`src/Playthrough.cs`](src/Playthrough.cs) | Headless walkthrough and screenshot capture |
| [`src/Engine/`](src/Engine) | Game state, room logic, canvas, renderer, pixel font, and sound |
| [`src/Story/`](src/Story) | Scenes, characters, inventory items, and puzzle logic |
| [`src/Fancy/`](src/Fancy) | Fancy image generation, loading, and compositing |
| [`assets/fancy/`](assets/fancy) | Pre-rendered Fancy images |
| [`docs/`](docs) | Project documentation and README screenshots |

## Built with

- [.NET](https://dotnet.microsoft.com/) for the runtime and SDK.
- [MonoGame](https://monogame.net/) for the window, input, and audio.

## License

Distributed under the [Apache 2.0 License](LICENSE).

[FAQ](docs/FAQ.md) · [Development](docs/dev/README.md) · [API](docs/api/README.md) · [Support](docs/SUPPORT.md) · [Notices](docs/NOTICES.md)
