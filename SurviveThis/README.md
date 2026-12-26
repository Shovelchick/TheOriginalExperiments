<div align="center">

  <h1>Survive This!</h1>

  ![Version](https://img.shields.io/badge/Version-0.0.3-teal)&nbsp;
  ![Stage](https://img.shields.io/badge/Stage-Early%20prototype-red)&nbsp;
  ![License](https://img.shields.io/badge/License-Apache%202.0-blue)

  <h3>Hold the lantern. Outlast the night.</h3>

</div>

***

<div align="center">

  <img src="docs/man/images/gameplay-fancy.jpg" alt="Survive This! in Fancy mode: a hooded keeper with a lantern on dark ground, a swarm of moths and crawlers approaching from the top right, and a banner announcing a boss.">
  <h6>Fancy mode, three minutes in, as the first boss arrives.</h6>

</div>

***

<h6 align="center">

  [MANUAL](docs/man/README.md)&nbsp;&bull;&nbsp;[CHANGELOG](docs/CHANGELOG.md)&nbsp;&bull;&nbsp;[ROADMAP](docs/ROADMAP.md)&nbsp;&bull;&nbsp;[KNOWN ISSUES](docs/KNOWN-ISSUES.md)

</h6>

***

| CONTENTS                                  |
|-------------------------------------------|
| [About Survive This!](#about-survive-this) |
| [How it works](#how-it-works)             |
| [Getting started](#getting-started)       |
| [Controls](#controls)                     |
| [Documentation](#documentation)           |
| [Status and limitations](#status-and-limitations) |
| [Built with](#built-with)                 |
| [License](#license)                       |

***

## About Survive This!

Survive This! is a survivor-style action game built with MonoGame and tested on Windows. You play the Lantern-Keeper, alone in the dark. Your weapons fire on their own, so you steer, dodge and decide what to become. Endless waves of creatures close in, and your goal is to live until dawn, ten minutes later.

It draws on the "survivor" genre popularised by games such as Vampire Survivors. The name, characters, enemies and all art and sound here are original to this project.

### Features

* **Auto-firing combat.** Move with the keyboard or a gamepad; weapons attack automatically.
* **Six weapons, up to level 8 each.** Ember Bolt, Spirit Wisps, Thorn Sweep, Frost Pulse, Storm Thread and Hearthfire. You can carry four at a time.
* **Eight charms, up to level 5 each.** Passive boosts such as damage, cooldowns, speed, health, pickup range, XP, regeneration and area. You can carry five at a time.
* **Six enemy types and a boss every three minutes.** Gloomcrawlers, Dusk Moth swarms, Rot Spitters, Hollow Wraiths, Stone Brutes and the Hollow King.
* **Level-up choices.** Every level offers three random upgrades; boss treasure caches give a free one.
* **Two graphics modes, switched live with F10.** *Procedural* is a clean, flat style. *Fancy* adds lit sprites, a textured world, special effects, a rock soundtrack and voice announcements. See [Fancy mode](docs/man/FANCY-MODE.md).
* **No asset files.** All art, music and sound effects are generated in code.

## How it works

Each run lasts ten minutes. Enemies spawn just outside the screen, faster and tougher as the clock advances. Defeated enemies drop gems; collecting them fills the experience bar, and each level-up pauses the game for you to choose an upgrade. A swarm of moths arrives at 1:10 and about every 75 seconds after that, and a boss arrives at 3:00, 6:00 and 9:00. Survive to 10:00 to win; if your health reaches zero first, the run ends.

## Getting started

There are no packaged releases yet, so the game is run from source.

### Requirements

| Requirement | Version | Notes |
|-------------|---------|-------|
| .NET SDK    | 11.0 (built and tested with 11.0.101) | The project targets `net11.0`. |
| Windows     | 11 (tested)  | The only platform tested. MonoGame DesktopGL is cross-platform and macOS has code support for voice lines, but neither has been run on a Mac. |
| Audio device | Optional    | Without one, the game runs silently. |

MonoGame 3.8.6.1 and the other dependencies are restored automatically by NuGet; no separate MonoGame tools or content pipeline are needed.

### Build and run

From the repository root, in PowerShell:

```powershell
dotnet run --project src/SurviveThis -c Release
```

To build without running:

```powershell
dotnet build src/SurviveThis.slnx -c Release
```

The first build restores packages, so it needs network access to NuGet.

## Controls

| Action | Keyboard | Gamepad |
|--------|----------|---------|
| Move | `W` `A` `S` `D` or arrow keys | Left stick |
| Start / confirm | `Enter` or `Space` | `A` |
| Pick an upgrade | `1` `2` `3`, arrow keys or `A` `D` then `Enter`, or click with the mouse | D-pad then `A` |
| Pause / resume | `Esc` or `P` | `Start` |
| Abandon run (from pause or end screens) | `Q` | n/a |
| Switch Procedural / Fancy graphics | `F10` | n/a |

Gamepad support is implemented but has not been tested with real hardware. The full guide is in the [manual](docs/man/PLAYING.md).

## Documentation

* [Manual](docs/man/README.md): how to play, the full weapon, charm and enemy reference, Fancy mode, and command-line options.
* [Development notes](docs/dev/DEVELOPMENT.md)
* [Changelog](docs/CHANGELOG.md) and [roadmap](docs/ROADMAP.md)

## Status and limitations

This is an early prototype (version 0.0.3).

* Difficulty and balance are a first pass, tuned using an automated bot rather than human playtesting.
* Fancy mode is a stylised, lit look generated in code. It is not photorealistic.
* The music and voice lines were verified by machine checks only. Voice announcements use the Windows speech engine on Windows and the `say` command on macOS; the macOS path could not be run on a Mac and is untested. On other systems the on-screen banners still appear but the voice does not.
* Nothing is saved between sessions: the graphics mode resets to Procedural, and best results are forgotten when you close the game.

See [Known issues](docs/KNOWN-ISSUES.md) for anything added later.

## Built with

* [MonoGame](https://monogame.net) 3.8.6.1 (DesktopGL): the game framework.
* [.NET](https://dotnet.microsoft.com) 11 and C# 15: language and runtime.
* [System.Speech](https://www.nuget.org/packages/System.Speech) 11.0.1: renders the Fancy-mode announcer lines on Windows. (On macOS the system `say` command is used instead.)

## License

Copyright &copy; 2026 [Shovelchick](https://github.com/Shovelchick)  
Distributed under the [Apache 2.0 License](LICENSE)  

***

<h6 align="center">

  [FAQ](docs/FAQ.md)&nbsp;&bull;&nbsp;[DEVELOPMENT](docs/dev/DEVELOPMENT.md)&nbsp;&bull;&nbsp;[SUPPORT](docs/SUPPORT.md)&nbsp;&bull;&nbsp;[NOTICES](docs/NOTICES.md)

</h6>
