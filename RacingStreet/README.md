# Racing Street

**Version 0.0.2 · Early prototype**

Racing Street is an arcade racer set in Providence, Rhode Island. Take a pseudo-3D course through four parts of the city, reach checkpoints before the clock runs out, and keep the car together through traffic, mines, and hostile interceptors.

## How a run works

Choose a starting stage on the title screen and press `Enter` or gamepad `Start`. Each run starts with a countdown. Checkpoints add time and score, and the HUD tracks the current street, speed, armor, and position on the route. Off-road driving slows you down, and collisions can cost armor. Running out of time or armor ends the run.

A stage finish awards a bonus for the time remaining. Press `Enter` or `Start` on the results screen to continue to the next stage with your score and half of your remaining time. Start at Downcity Sprint to play all four stages in order.

## The Providence stages

The courses follow street geometry from the bundled OpenStreetMap data. In Procedural mode, each stage has its own time-of-day palette.

| Stage | Setting | Route highlights |
| --- | --- | --- |
| **1. Downcity Sprint** | Sunset | Providence Place to India Point Park via downtown and the waterfront |
| **2. College Hill Climb** | Dawn | Kennedy Plaza toward Blackstone, with stretches along Waterman Street and Angell Street |
| **3. Federal Hill Run** | Night | Providence Station toward Olneyville, including Broadway and Atwells Avenue |
| **4. Interstate Dash** | Day | Olneyville toward India Point on city streets, ending with a stretch on the Iway |

## Screenshots

![A red car racing through Downcity at sunset, with the timer and route map on screen](docs/screenshots/downcity-sprint.png)

*Downcity Sprint at sunset in Procedural mode.*

![The player car approaching a checkpoint on Broadway at night with 10 seconds on the clock](docs/screenshots/federal-hill-run.png)

*Federal Hill Run on Broadway in Procedural mode.*

![The red player car following traffic down Westminster Street on Interstate Dash](docs/screenshots/interstate-dash-fancy.png)

*Interstate Dash on Westminster Street in Fancy mode.*

## Requirements

- [.NET 11 SDK](https://dotnet.microsoft.com/download) for the `net11.0` target.
- A desktop OpenGL driver compatible with MonoGame DesktopGL. Development and capture were done on Windows.
- An internet connection for the initial NuGet restore if the dependencies are uncached, and for refreshing the OpenStreetMap data.

## Build and run

From the repository root, build the game and the stage-data tool, then launch the game:

```powershell
dotnet build src/RacingStreet.slnx
dotnet run --project src/RacingStreet
```

The game uses MonoGame 3.8 DesktopGL and opens in a resizable 1280 × 720 window.

## Controls

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Choose a starting stage | A / D or Left / Right | — |
| Accelerate | W or Up | A or right trigger |
| Brake | S or Down | B or left trigger |
| Steer | A / D or Left / Right | Left stick or D-pad |
| Fire | Space or Left Ctrl | X |
| Confirm / start | Enter | Start |
| Pause / resume | Esc or P | Start |
| Mute | M | — |
| Toggle Fancy / Procedural | F10 | — |
| Fullscreen | F11 | — |

## Graphics and audio

**Procedural** is the default and draws the road, skyline, cars, and scenery in code. Press `F10` on the title screen or while racing to switch to **Fancy**, which uses bundled AI-generated photographic artwork for the sky, pavement, vehicles, and roadside props. Both modes use the same pseudo-3D road geometry, simulation, HUD, and synthesized audio.

The game's art, audio, and code are original. *Out Run* and *Road Blasters* inspired its arcade driving and combat mechanics.

## Stage data

The game reads the bundled [Providence stage data](src/RacingStreet/Data/providence-stages.json). To regenerate it from OpenStreetMap, run this command from the repository root.

```powershell
dotnet run --project src/tools/OsmStageTool
```

The generator downloads major Providence roads from Overpass, finds routes through landmark waypoints using Dijkstra's algorithm, and saves the polylines, street names, road classes, and bridge flags. It caches the download in the temp directory and can try multiple Overpass servers.

### Known limitations

- The game generates hills separately from the mapped street geometry.
- Stage routing ignores one-way rules. Interstate Dash uses city streets before its final stretch on the Iway.
- If no bundled stage can be loaded, the game uses a built-in track and displays a notice on the title screen.

## License and credits

Copyright © 2026 Shovelchick Games. Distributed under the [Apache 2.0 License](LICENSE).

> Map data © OpenStreetMap contributors, [ODbL 1.0](https://www.openstreetmap.org/copyright).

The stage data derived from OpenStreetMap remains subject to the ODbL and must keep this attribution. See [third-party notices](docs/NOTICES.md) for details.
