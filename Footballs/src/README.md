# Footballs

American football versus soccer, on one pitch, with one round ball. Built with MonoGame 3.8.6 (DesktopGL), .NET 11 and C# 15.

## Run

From the repository root:

```sh
dotnet run --project src/Footballs
```

Test:

```sh
dotnet test src/Footballs.slnx
```

All graphics and sound are generated in code, so there is no content pipeline step.

## Controls

| Action | Keyboard | Gamepad |
|---|---|---|
| Move / sprint | WASD or arrows / Shift | Left stick / right trigger |
| Snap, throw, pass, dive, tackle | Space | A |
| Shoot (soccer): hold, then release; W/S aims | F or Enter | X |
| Next receiver or defender | Q or Tab | Left bumper |
| Call pass / run / field goal / punt | 1 / 2 / 3 / 4 | A / B / Y / right bumper |
| Camera / sound / full screen / pause | C / M / F11 / Esc | Start pauses |

## How the two sports meet

Whichever team has the ball plays by its own rules.

- The American team defends the uprights and attacks the net. It has four downs to make ten yards. A touchdown is 6, the kick after it is 1 and a field goal is 3. Both kicks go into the soccer net, past the keeper.
- The soccer team defends the net and attacks the uprights. A goal (4) is the ball going between the uprights, under the crossbar. Offside, fouls, penalties, corners, throw-ins and goal kicks apply.
- Winning the ball from soccer gives the American team first and ten on that spot. A caught soccer pass can be run back.
- Turnovers on downs, strips, interceptions and punts give soccer the ball.
- A safety is 2 to soccer and an own goal is 3 to the American team.
- Matches are two halves of four minutes of live play.

Points and timing are in `Footballs/Config/GameRules.cs`. Field dimensions and markings are in `Footballs/Config/FieldLayout.cs`.

## Checking it without playing

`--demo` lets the computer play both teams, `--team american|soccer` skips the menu, and `--capture <folder>` saves a screenshot every few seconds and then exits.
