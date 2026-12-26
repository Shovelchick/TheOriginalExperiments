❰ [Back to repository main page](../../README.md)

# Survive This! Manual

This manual covers **Survive This!** version 0.0.3, an early prototype. It describes what the game does today; planned work is not included.

## Contents

| Page | What it covers |
|------|----------------|
| [Playing the game](PLAYING.md) | Installing and running, the screens, controls, a run from start to finish, tips and troubleshooting. |
| [Game reference](GAME-REFERENCE.md) | Every weapon, charm and enemy, plus the numbers behind waves, bosses, health and experience. |
| [Fancy mode](FANCY-MODE.md) | The F10 graphics mode: what changes, the soundtrack and voice announcements, and requirements. |
| [Command-line options](COMMAND-LINE.md) | Start-up switches, including the automated test modes used to verify the game. |

## At a glance

You are the Lantern-Keeper. Weapons fire on their own while you move and dodge. Gems from defeated enemies level you up, and each level offers three upgrades. Survive for ten minutes, until dawn, to win.

![A level-up screen offering three choices: a new weapon, a new charm and another new charm.](images/level-up-menu.jpg)

*The level-up screen. Pick one of three cards.*

## Quick start

From the repository root, in PowerShell (requires the .NET 11 SDK):

```powershell
dotnet run --project src/SurviveThis -c Release
```

Press `Enter` on the title screen, choose a starting weapon, and move with `W` `A` `S` `D`. Press `F10` at any time to switch between the Procedural and Fancy graphics modes.

❰ [Back to repository main page](../../README.md)
