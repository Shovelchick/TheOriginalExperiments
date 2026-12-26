# Sanctum of Ashes: The Cinder Crown

The sequel to *Sanctum of Ashes*, a 3D isometric action RPG built on MonoGame DesktopGL.

## The goal

Three lieutenants of the Cinder Tyrant each hold a shard of the Cinder Crown. Claim all three to break the seal on the Cinder Throne, then slay the Tyrant.

| Realm | Direction from Ashehaven | Boss |
| --- | --- | --- |
| Frostfell Reach | Northwest | Vhal, the Rimebound |
| The Cinder Wastes | Northeast | Skarn, Pyre Colossus |
| The Drowned Fen | South | Ulven, Mother of the Drowned |
| The Cinder Throne | North, beyond the cathedral | The Cinder Tyrant |

The original areas (the Ashen Moors, Whispering Woods, Sunken Graveyard and Ruined Cathedral) are still there, including Malakor.

Walking near a realm's waystone attunes it. Press `M` to open the world map and travel to any attuned waystone.

Falling in battle returns you to Ashehaven with your level, gear and shards, at the cost of a fifth of your gold.

## Controls

| Input | Action |
| --- | --- |
| Left click or hold | Move, attack, pick up loot or talk |
| `WASD` / arrow keys | Move |
| Right click or `1` | Cleave |
| Hold `Q` or `2` | Whirlwind |
| `E` or `3` | Meteor Strike at the cursor |
| `C` or `4` | Frost Nova |
| `V` or `5` | Chain Lightning (level 2) |
| `X` or `6` | Ashen Aegis, a damage-absorbing ward (level 3) |
| `G` or `7` | Cinder Wrath, when Fury is full (level 4) |
| `Space` | Evade Dash |
| `R` or `F` | Health Flask |
| `T` | Town portal |
| `M` | World map and fast travel |
| `Tab` or `I` | Gear and backpack |
| Hold `Alt` | Show loot labels |
| Mouse wheel | Zoom |
| `O` | Settings |
| `Esc` | Pause or close |

Each level up offers three boons. Click one, or press `1`, `2` or `3`.

## Build and run

Requires the .NET 11 SDK and an OpenGL-capable driver. From the repository root:

```sh
dotnet build SanctumOfAshesII.slnx
dotnet run --project src/SanctumOfAshesII.csproj
```

Settings are stored separately from the original game's.

## Developer notes

- The title and subtitle are in `src/Core/GameConfig.cs`.
- Shaders are GLSL, wrapped into MonoGame effects at runtime by `src/Graphics/Shaders/GlslEffect.cs`. No content pipeline or Wine is needed. This depends on MonoGame 3.8.6.1's effect format, so check it when upgrading MonoGame.
- The shaders target OpenGL only.

`--capture <folder>` plays a scripted tour of the game, saves a screenshot of each scene and exits. It ignores the keyboard and mouse, is silent and does not save settings:

```sh
dotnet run --project src/SanctumOfAshesII.csproj -- --capture captures
```
