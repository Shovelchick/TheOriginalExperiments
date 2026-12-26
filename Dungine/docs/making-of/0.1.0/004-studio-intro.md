# 004 — The Shovelchick Games intro

- **Date** — 2026-11-30
- **Status** — Done
- **Area** — Rendering and startup
- **Update** — the reuse instructions follow the move to `src/AppData/` (see [chapter 011](011-appdata.md), [chapter 012](012-appdata-folders.md), [chapter 013](013-appdata-game-folder.md) and [chapter 014](014-appdata-flat.md)).

## The goal

Give The Knight a studio intro that can open other Shovelchick Games projects. A silhouetted woman walks in from the left, dragging a shovel. She turns to face the viewer, lifts the shovel, and strikes the ground. The studio name appears at the point of impact.

## What we did

The supplied silhouette guided the woman's profile and swept hair. The walk and front-facing pose are built from animated shapes. A low sun lights the silhouette, the dragging blade kicks up grit, and sparks mark the strike. The intro runs for about seven seconds and fades out. Space, Enter, or gamepad Start skips it.

## Reuse in another project

Copy [ShovelchickIntro.cs](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/src/Startup/ShovelchickIntro.cs), [ShovelchickIntroSettings.cs](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/src/Startup/ShovelchickIntroSettings.cs), [ShovelchickGames.png](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/src/AppData/SGIntro/ShovelchickGames.png) and the `ident` section of [SGIntro.json](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/src/AppData/SGIntro/SGIntro.json) into another MonoGame project. Read that section into `ShovelchickIntroSettings`, load the wordmark with premultiplied alpha, and pass both with the graphics device to the intro constructor. Call `Advance` with the elapsed game time in `Update` and call `Draw` while `IsComplete` is false. Call `Skip` from the host's input handling and dispose the intro when finished with it. The host owns the wordmark texture.

The preview below is a standalone GIF for projects that need a rendered clip. It shows the current version from [chapter 005](005-refining-studio-intro.md).

## Pictures and attachments

![A woman walks into frame with a trailing shovel, raises it, then strikes the ground to reveal Shovelchick Games.](assets/004-studio-intro/shovelchick-intro.gif)

## Verification

The solution built on Windows with zero warnings or errors. The MonoGame renderer captured all 111 preview frames at 15 frames per second. A graphics harness verified timed completion and the skip method. The normal game startup loaded the packaged wordmark, displayed the intro, and returned to the game screen.
