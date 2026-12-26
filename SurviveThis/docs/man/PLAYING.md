❰ [Manual contents](README.md)

# Playing the game

## Contents

* [Before you begin](#before-you-begin)
* [Running the game](#running-the-game)
* [Controls](#controls)
* [A run from start to finish](#a-run-from-start-to-finish)
* [Reading the screen](#reading-the-screen)
* [Tips](#tips)
* [Troubleshooting](#troubleshooting)

## Before you begin

There are no packaged releases yet, so you run the game from source.

| Requirement | Details |
|-------------|---------|
| .NET SDK 11 | Built and tested with 11.0.101. Check with `dotnet --version`. |
| Windows | Windows 11 is the only tested platform. macOS is supported in code for voice lines but has not been run on a Mac. |
| Network access (first build only) | NuGet restores MonoGame 3.8.6.1 and System.Speech 11.0.1. |
| Audio device (optional) | Without one the game is silent; nothing else changes. |

No separate MonoGame tools, content pipeline or asset downloads are required.

## Running the game

Open PowerShell in the repository root and run:

```powershell
dotnet run --project src/SurviveThis -c Release
```

A 1280 by 720 window titled **Survive This!** opens on the title screen. The window is a fixed size.

To build without running, use:

```powershell
dotnet build src/SurviveThis.slnx -c Release
```

The built game is `src/SurviveThis/bin/Release/net11.0/SurviveThis.exe`. See [Command-line options](COMMAND-LINE.md) for start-up switches.

## Controls

| Action | Keyboard | Gamepad |
|--------|----------|---------|
| Move | `W` `A` `S` `D` or arrow keys | Left stick |
| Start / confirm | `Enter` or `Space` | `A` |
| Choose an upgrade card | `1` `2` `3`; or arrow keys / `A` `D` to highlight, then `Enter`; or click a card | D-pad to highlight, then `A` |
| Pause / resume | `Esc` or `P` | `Start` |
| Abandon the run | `Q` while paused, or on the game-over / victory screen | n/a |
| Try again after a run | `Enter` or `Space` | `A` |
| Switch Procedural / Fancy | `F10` | n/a |

Your weapons aim and fire by themselves. You only move.

Gamepad input is implemented but has not been tested with a real controller.

## A run from start to finish

1. **Title screen.** Press `Enter`. The title screen shows the current graphics mode and your best time and kill count for this session.
2. **Choose your first gift.** Pick one of three starting weapons: Ember Bolt, Spirit Wisps or Thorn Sweep.
3. **Survive.** Enemies approach from just outside the screen. Move to stay alive and to collect the green gems they drop.
4. **Level up.** When the experience bar fills, the game pauses and offers three upgrades. Pick one and play continues.
5. **Swarms and bosses.** A swarm of Dusk Moths arrives at 1:10 and about every 75 seconds after that. The Hollow King arrives at 3:00, 6:00 and 9:00; defeating one drops a treasure cache and a heart.
6. **Dawn or defeat.** At 10:00 the enemies burn away and you win. If your health reaches zero first, the run ends.
7. **End screen.** Shows time survived, level reached and enemies defeated. Press `Enter` to start again.

Nothing is saved between sessions. "Best" results on the title screen last only until you close the game.

## Reading the screen

![Procedural mode gameplay: a hooded keeper on a dark tiled floor, a boss health bar and the banner "The Hollow King rises" at the top, and a swarm of enemies nearby.](images/gameplay-procedural.jpg)

*Procedural mode at 3:00, as the first boss arrives.*

| Element | Where | Meaning |
|---------|-------|---------|
| Experience bar and `LV` | Top edge | Progress towards the next level, and your current level. |
| Clock and "Dawn in" | Top centre | Time survived and time remaining until 10:00. |
| Health bar | Top left | Current and maximum health. The screen edges pulse red when health is low. |
| Kills | Top right | Enemies defeated this run. |
| Boss bar | Under the clock | Appears while a boss is alive. |
| Weapon list | Bottom left | Your weapons and their levels. `MAX` means level 8. |
| Charm list | Bottom right | Your charms and their levels (maximum 5). |
| Banners | Upper middle | Events such as swarms, bosses and, in Fancy mode, announcements. |

### Pickups

| Pickup | Effect |
|--------|--------|
| Green gem | Experience. Larger gems are worth more. Gems fly to you once you are within pickup range. |
| Red heart | Restores health. Dropped rarely by ordinary enemies and reliably by bosses. |
| Treasure cache | Dropped by bosses. Grants one free level-up choice. |

## Tips

* Keep moving. Standing still lets enemies surround you; contact damage is the main threat early on.
* Pick up gems between waves rather than diving into a crowd for them.
* Concentrating on a few weapons to level 8 is stronger than spreading upgrades thinly.
* Spirit Wisps destroy enemy projectiles, which makes them good against Rot Spitters.
* Frost Pulse slows enemies, giving you room to escape.
* Hardy Heart, Mending Moss and a good regeneration build help most against bosses.

## Troubleshooting

| Problem | What to try |
|---------|-------------|
| `dotnet run` says the target framework is not supported | Install the .NET 11 SDK and check `dotnet --version` shows 11.x. |
| The first build fails to restore packages | The first build needs network access to NuGet. Check your connection and any proxy or feed settings, then run it again. |
| No sound at all | Check that an audio output device is available. The game runs silently if none is found. |
| Fancy mode has music but no voice | Voice lines are rendered on a background thread after you first switch to Fancy, so they appear a few seconds later. They also need a speech engine: System.Speech on Windows, or the `say` command on macOS (the macOS path is untested on real hardware). On other systems only the on-screen banners appear. |
| The game feels slow in late waves | Fancy mode draws more effects than Procedural. Press `F10` to go back to Procedural. |
| `F10` does nothing | The window must be focused. The game ignores input while it is in the background. |

❰ [Manual contents](README.md)
