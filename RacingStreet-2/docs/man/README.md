# Racing Street! 2

An arcade street racer with combat, set in Providence, Rhode Island. It is the sequel to Racing Street.

## Requirements

* Windows with a Direct3D 11 graphics card (shader model 5).
* The .NET 11 SDK.
* An internet connection for the first build, if the NuGet packages and the MonoGame content tool are not already cached.

## Run

From the repository root:

```powershell
dotnet run -c Release --project src/RacingStreet2
```

## Controls

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Accelerate | W or Up | Right trigger |
| Brake and drift | S or Down | Left trigger |
| Steer | A and D, or Left and Right | Left stick |
| Fire | Space or Ctrl | X |
| Boost | Shift | A |
| Change camera | C | Y |
| Pause | Esc or P | Start |
| Choose a stage (title screen) | A and D, or Left and Right | D-pad or left stick |
| Start | Enter | Start |
| Help | H | |
| Photo mode (while paused) | F | |
| Graphics quality | F9 | |
| Full screen | F11 | |
| Mute | M | |

## Stages

Downcity Sprint, College Hill Climb, Federal Hill Run, Interstate Dash and WaterFire Finale. Reach each checkpoint before the clock runs out. Passing traffic closely earns score and boost, holding a drift earns boost, and shooting civilian cars costs points.

## How accurate Providence is

* Street routes, building footprints, rivers and parks come from OpenStreetMap.
* Eighteen landmarks are modelled by hand.
* Most other buildings have no recorded height or facade, so those are inferred.
* The hills are modelled by hand.
* Small residential side streets are not all included.

## Test

```powershell
dotnet test src/RacingStreet2.slnx
```

## Automated screenshots and timing

The game accepts `--stage N`, `--shot file.png`, `--seconds S`, `--at metres`, `--title`, `--look x,y,z,distance,azimuth,pitch`, `--size WxH`, `--bench`, `--mute` and `--windowed`.

## Rebuild the city data

`src/tools/OsmCityTool` downloads from the Overpass API and rewrites `src/RacingStreet2/Data/providence-city.json`. Run it from the repository root:

```powershell
dotnet run --project src/tools/OsmCityTool -- --cache osm-cache
```

Best scores and `crash.log` are kept in `%LOCALAPPDATA%\RacingStreet2`.
