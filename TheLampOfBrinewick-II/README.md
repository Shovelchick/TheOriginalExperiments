<div align="center">

![](TheLampOfBrinewick-II.jpeg)

[![Release 0.0.2](https://img.shields.io/badge/Version-0.0.2-teal)](docs/CHANGELOG.md)
[![Apache 2.0 License](https://img.shields.io/badge/License-Apache%202.0-blue)](LICENSE)

</div>

A point-and-click mystery about a false beacon, a stolen bell, and a storm closing in on the coast.

**Source version 0.0.2**

[Changelog](docs/CHANGELOG.md) · [Known issues](docs/KNOWN-ISSUES.md) · [Support](docs/SUPPORT.md)

## About

A month after Wren relit the lighthouse in *The Lamp of Brinewick*, the fishing boat *Gannet* strikes Wreck Reef even though the beacon is burning. The skipper swears he followed a steady white light out by Gannet Point. Keeper Tamsin Pell sends Wren to find out who lit it before the next ship comes through.

The sequel spans one day across three acts, with 15 rooms and 24 inventory items. Use the verb panel to question villagers, examine clues, and combine or trade items. Falling water opens routes that are blocked in the morning, and Wren eventually has to signal a ship with short and long flashes in a Morse mini-game. Check the journal for your current objectives or ask for a hint when you get stuck.

## Story beats

- **Act I · A False Light.** At high tide, Wren follows the skipper's account from the lighthouse down to the harbor. An odd visitor and a room above the Drowned Bell give her a lead on the false beacon.
- **Act II · Low Water.** As the tide recedes, a cave opens in the cove. Wren can search the newly exposed shore, make Bram's dinghy seaworthy, and learn how to signal a ship from Old Marrow at Seal Rocks.
- **Act III · The Wrecker's Tide.** In the storm, Wren rows to Gannet Point. She has to put out the false beacon and get the Old Light working before the *Mary Alder* reaches the reef.

<details>
<summary>The wrecker and the two endings</summary>

Silas Crake's ledger ties him to the wreck and names the *Mary Alder* as his next target. Wren rings the Brinewick Bell and flashes a Morse signal from the Old Light to guide the ship into the safe channel. The final encounter with Crake leads to either a justice or a mercy ending. Only mercy can earn the full 350 points.

</details>

## Screenshots

![Wren at Brinewick Harbor at high tide, with the verb panel and inventory below the scene](docs/screenshots/harbor-fancy.png)

*High tide at Brinewick Harbor in Fancy mode.*

![Wren on the beach at low tide, with the cave entrance and exposed rocks visible](docs/screenshots/cove-low-tide.png)

*Low tide exposes the cove's cave entrance in Procedural mode.*

![Wren below the Old Light at Gannet Point during the night storm](docs/screenshots/gannet-point-fancy.png)

*Gannet Point in the storm, shown in Fancy mode.*

## Run

Install the .NET 11 SDK. The project targets `net11.0`, uses C# 15, and restores MonoGame DesktopGL 3.8.6.1 through NuGet. Run from the repository root.

```powershell
dotnet run --project src/BrinewickLamp2
```

The game opens in a resizable 1280 × 800 window. Click the title screen or press `Space` or `Enter` to start.

## Controls

| Input | Action |
| --- | --- |
| Left-click | Walk, choose a dialogue option, or perform the default action on a target |
| Right-click | Examine a target or inventory item |
| `1`–`6` or the verb panel | Select Look, Take, Use, Open, Talk, or Give |
| Click an inventory item, then a target | Use the item on the target. Select Give first to offer it to a character. |
| Click two inventory items in succession | Try combining them |
| `Space` / `Enter` | Advance dialogue or narration |
| `Esc` | Clear the current selection or open the quit confirmation |
| `F1` | Show help |
| `F2` | Show a hint for the current situation |
| `F3` | Open the journal for the current act |
| `F5` / `F9` | Save to or load from the single local save slot. Save between actions and conversations. |
| `F10` | Switch between Fancy and Procedural graphics |
| `F11` / `Alt+Enter` | Toggle fullscreen |

## Graphics and sound

The game starts in **Procedural** mode, which draws the scene on a 320 × 200 pixel canvas. **Fancy** mode adds textured scenery and higher-resolution character and inventory art. Press `F10` on the title screen or during play to switch modes. The build copies the bundled [Fancy artwork](src/BrinewickLamp2/Art/Fancy) into the game output. Sound effects are generated in code.

## Self-test

The headless walkthrough exercises the puzzle chain, save and load, both endings, and both renderers. It prints `SELFTEST PASSED` when every check succeeds.

```powershell
dotnet run --project src/BrinewickLamp2 -- --selftest
```

Add `--shots` to write Procedural screenshots to the chosen folder and Fancy screenshots to its `fancy/` subdirectory.

```powershell
dotnet run --project src/BrinewickLamp2 -- --selftest --shots screenshots
```

The gallery uses frames captured by the walkthrough. The source for the walkthrough is in [`Playthrough.cs`](src/BrinewickLamp2/Playthrough.cs).

## License

Distributed under the [Apache 2.0 License](LICENSE).
