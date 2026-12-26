<!-- 261205_documentation -->

# src/

The game's engine: C# on .NET 11 with MonoGame (DesktopGL). Everything that defines the game is in [`AppData/`](AppData/README.md), and this folder holds the code that reads it and runs it.

## Building

`global.json` asks for SDK 11.0.100 and allows a later 11.0 feature band, including preview SDKs, which is what the project was built with. Install that SDK, then run the commands in the repository [README](../README.md).

Each project commits a `packages.lock.json`. A CI build restores only what the lock files say with `-p:ContinuousIntegrationBuild=true`. A normal build may rewrite the lock file; restore it with `git checkout -- src/packages.lock.json` when the change is not wanted.

## Layout

- `Scenes/`: the screens (`IScene` classes): the studio logo, the title, the board and the Collection.
- `Rules/`: the match: turns, combat, keywords (`Keywords.cs`), the opponent (`SimpleOpponent.cs`) and the card types.
- `Data/`: the loader for `AppData`, the settings classes and the player's preferences (`PlayerPreferences.cs`).
- `Program.cs` and `QueenOfTheDarknessGame.cs`: the entry point and the window.
