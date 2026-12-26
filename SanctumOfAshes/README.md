# Sanctum of Ashes

A playable prototype of a 3D isometric action RPG inspired by *Diablo* and *Path of Exile*. Set out from the fortified town of Ashehaven, fight through the Outer Wilds, and confront Malakor, the Crypt Warden, in the Ruined Cathedral.

**Version 0.0.6 · Playable prototype**

## From Ashehaven to the cathedral

- **Ashehaven.** Start at the waypoint in the town square. Healer Lyra restores health, mana, and flasks. Blacksmith Goren forges a piece of gear for 100 gold, and Elder Veyn points you toward the surrounding regions.
- **The Outer Wilds.** Head north through the Ashen Moors, east into the Whispering Woods, or west into the Sunken Graveyard. The routes lead to camps of Skeletal Warriors, Cultist Warlocks, and Abyssal Brutes, including tougher elite enemies. Fight for experience, gold, and equipment, then use Town Portal to return to Ashehaven when you need supplies.
- **The Ruined Cathedral.** Follow the northern road beyond the moors to Malakor's sanctum. Watch for attack markers around the raised rune circle and time your dodges as the Warden and his skeletal guards close in.

## Combat and loot

Click to move or strike a target, or steer directly with WASD or the arrow keys. Use Cleave against enemies in front of you, channel Whirlwind in a crowd, aim Meteor Strike at the cursor, or slow nearby enemies with Frost Nova. Evade Dash has two rechargeable charges. The HUD tracks health, mana, cooldowns, and nearby enemies on the minimap.

Click equipment drops to pick them up. Rarity colors distinguish Common, Magic, Rare, and Legendary loot, and higher-power gear equips automatically. Open the Character Sheet and Backpack to compare or swap weapons, armor, and amulets. Health Globes restore health in the field, and the waypoint in Ashehaven refills your flasks.

## Screenshots

![The hero standing on the illuminated waypoint in Ashehaven's town square](docs/screenshots/ashehaven-fancy.png)

*Ashehaven's waypoint in Fancy mode.*

![Frost Nova spreading around the hero as enemies close in at a Whispering Woods camp](docs/screenshots/whispering-woods-procedural.png)

*Frost Nova and a level-up in the Whispering Woods, rendered in Procedural mode.*

![The hero fighting Malakor and skeletal guards on the Ruined Cathedral's rune circle](docs/screenshots/cathedral-frost-fancy.png)

*The Crypt Warden encounter in Fancy mode.*

## Build from source

Install the [.NET 11 SDK](https://dotnet.microsoft.com/) and use a desktop with an OpenGL-capable driver. The project targets `net11.0` with C# 15 and restores MonoGame DesktopGL 3.8.6.1 through NuGet.

Run these commands from the repository root.

```sh
dotnet restore SanctumOfAshes.slnx
dotnet build SanctumOfAshes.slnx
dotnet run --project src/SanctumOfAshes.csproj
```

Press `Enter` or `Space` on the title screen to begin.

## Controls

| Input | Action |
| --- | --- |
| Left click or hold | Move or attack the enemy under the cursor. Click loot to collect it or an NPC to interact. |
| `WASD` / arrow keys | Move directly |
| Right click or `1` | Cleave |
| Hold `2` or `Q` | Channel Whirlwind |
| `3` or `E` | Cast Meteor Strike at the cursor |
| `4` or `C` | Cast Frost Nova around the hero |
| `Space` | Evade Dash |
| `R` or `F` | Use a Health Flask |
| `T` | Return to the Ashehaven waypoint |
| `Tab` or `I` | Toggle the Character Sheet and Backpack |
| Hold `Alt` | Show ground loot labels |
| Mouse wheel | Zoom the isometric camera |
| `O` | Open or close Settings |
| `Esc` | Pause or resume play, or close Settings |

## Graphics and settings

Press `O` and select **Graphics Style** in the Graphics settings to switch between **Procedural** and **Fancy** during play. Procedural mode generates geometry, textures, and bitmap text at runtime. Fancy mode uses the bundled [textures and skill icons](Assets/Fancy), with procedural textures as a fallback. Both modes use the same 3D geometry and synthesized sound effects. The game builds without a separate MonoGame Content Builder (MGCB) step.

Settings also include display mode, resolution, VSync, brightness, fog, volume, screen shake, camera zoom speed, and HUD visibility options.

## Project structure

| Path | Contents |
| --- | --- |
| [`SanctumOfAshes.slnx`](SanctumOfAshes.slnx) | Solution and build entry point |
| [`src/Core/`](src/Core) | Input, settings, screen states, and audio synthesis |
| [`src/World/`](src/World) | The overworld, town services, encounter layouts, and collision geometry |
| [`src/Gameplay/`](src/Gameplay) | Hero stats, skills, enemy AI, and loot generation |
| [`src/Graphics/`](src/Graphics) | Camera, meshes, textures, world rendering, and HUD |
| [`Assets/Fancy/`](Assets/Fancy) | Optional textures and skill icons |
