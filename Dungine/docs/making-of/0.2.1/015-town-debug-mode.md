<!-- 261205_code -->
<!-- 261205_documentation -->

# 015. Town states and debug mode

- **Date** 2026-12-05
- **Status** Done
- **Area** Gameplay and debugging

## The goal

Define the town's time-of-day states and make them easy to cycle during development.

## What we did

`Game/Town/Town.json` lists Dawn, Daytime, Twilight, Dusk and Night. The game checks for `AppData/debug.mode` at startup. When present, clicking the upper-left building's chimney advances one state and wraps from Night to Dawn. A debug label shows the current state.

## Decisions and trade-offs

Dawn is the initial state. All five states share the same artwork. The chimney hotspot uses source-image coordinates, so it follows the artwork when the screen resizes. The marker is local to the running copy of the game and is excluded from packaged AppData.

## Verification

The solution built with .NET 11. The live click and resize behavior still needs a visual check.

## What's next

Give the town states distinct visuals.
