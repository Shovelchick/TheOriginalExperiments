# 002: Setting up the MonoGame project

- **Date:** 2026-11-30
- **Status:** Done (window launch not yet verified, see Verification)
- **Area:** tooling, rendering
- **Update:** paths below describe the current flat `src/` layout (see [chapter 008](008-flat-src-and-lore.md)).

## The goal

Get an empty but real game running: a window that opens, clears the screen to a colour and closes cleanly, built the same way on Windows and macOS.

## What we did

We scaffolded a [MonoGame](https://monogame.net/) project that now lives directly in `src/`.

- **Framework:** MonoGame 3.8 **DesktopGL** (OpenGL based), which runs on both Windows and macOS from one codebase.
- **Runtime and language:** .NET 11 and C# 15, with nullable reference types and implicit usings turned on.
- **`Program.cs`:** three lines that create the game and call `Run()`.
- **`KnightGame.cs`:** the game class. It sets the window to 1280x720, shows the mouse cursor, titles the window "The Knight", clears the screen to dark slate blue each frame, and quits when you press Escape or the gamepad Back button.
- **Content pipeline:** `Content/Content.mgcb` is an empty content project, wired into the build via the MonoGame Content Builder package. The `dotnet-mgcb` and `dotnet-mgcb-editor` tools are pinned in `.config/dotnet-tools.json` at the repository root so everyone uses the same version.
- **Build settings:** `global.json` pins the .NET 11 SDK, and `nuget.config` uses nuget.org only.

To build and run it from the repository root, use `dotnet build` and then `dotnet run --project src`.

## Decisions and trade-offs

- **DesktopGL over DirectX (WindowsDX).** WindowsDX is Windows only. DesktopGL lets one project serve both target platforms, at the cost of Windows-only graphics features we do not need for a card game.
- **Self-contained publishing per platform.** Release builds are produced per runtime (`win-x64`, `osx-arm64`, `osx-x64`) so players need no .NET install.
- **Latest SDK and language.** We target .NET 11 and C# 15 from the start, with `RollForward` set to `Major` so newer runtimes still run the game.

## Pictures and attachments

No screenshot yet. The cloud machine used for this step has no display, so the window could not be captured. When someone runs the game locally, drop a screenshot into [`assets/002-monogame-project-setup/`](assets/002-monogame-project-setup/) and link it here.

## Verification

- The project **builds cleanly**.
- **Not verified:** actually launching the window. The environment had no display, so we do not yet know first-hand that the dark blue window appears and Escape closes it.

## What's next

Run it on a real Windows or macOS machine to confirm the window, then start on the first card on screen.
