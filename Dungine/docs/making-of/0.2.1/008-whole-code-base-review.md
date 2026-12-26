<!-- 261205_code -->
<!-- 261205_documentation -->

# 008: Whole code base review

- **Date:** 2026-12-05
- **Status:** Built and tested (`dotnet build`: 0 warnings, 0 errors; `dotnet test`: 130 passed). Not run on screen.
- **Area:** code quality

## The goal

A review of the whole code base for repetition, .NET 11 and C# practice, MonoGame practice, speed, clear names, formatting, tests, XML documentation and unused code. Chapter 007's colour circle work had not been compiled; this was the first build of it.

## What we did

- **Baseline.** The colour circle code from chapter 007 built and its tests passed. One older test failed: `FailingToDrawLoses`.
- **A real bug, fixed.** When a side could not draw at the start of its turn, `Match` ended the game and then the next line of `StartTurn` set the phase back to Shard or Play, so the lost game went on and could still be played. `StartTurn` now returns when the draw ended the game. The two copies of the "draw, and lose if the deck is empty" loop (turn draw and spell draw) became one `DrawCards`.
- **`GameBoardScene.cs` split.** The 2,400-line class is now `partial` across ten files by topic: `.cs` (fields, loading, update), `.Play`, `.Hand`, `.HandDrawing`, `.SidePanel`, `.Phases`, `.Buttons`, `.Layout`, `.Drawing` and `.Tips`. The move was scripted from a copy and checked line for line (every line of the old file is in exactly one new file), then the clean-ups below were made.
- **Clean-ups in the scene.**
  - `DrawSidePanel` (150 lines) became `DrawPortrait`, `DrawLifeBand`, `DrawShardsBand`, `DrawPileCounters` and `DrawName`.
  - The shard, life and pile text, the band thicknesses, the pile box length and pitch, the middle of the slots, and the ring colour lookup were each written two to four times; each is now one method (`ShardsText`, `LifeText`, `PileTexts`, `ShardBandThickness`, `PileBoxLength`, `SlotsMiddle`, `RingColor`, and so on) used by drawing and by the tips.
  - `ComputePortraitCentreY` had a branch that could never run (a third side); removed.
  - The phase icon atlas loading (40 lines in the constructor) moved to `PhaseIconAtlas`, with its ink search testable.
  - "NEXT PHASE" was hard coded; it is now `text.nextPhase` in `GameBoard.json`. The grey button colours and the phase layout numbers are named constants.
  - `_autoPhase` (a property with a field name) is `AutoAdvancePhase`. Unneeded `ToList()` and per-frame `new[] { Side... }` arrays are gone; `Match.BothSides` is shared.
- **XML documentation.** Added the 17 record parameters that had no `<param>` (`GameRules`, `BoardText`, `BoardStyle`, `OpponentBehavior`) and the missing summaries on the scene's private members. The compiler's documentation check now reports nothing.
- **Tests (124 to 130).** `EmptyDeckTests` (a spell that draws from an empty deck loses; a game lost on the turn-start draw stays over; `BothSides`) and `PhaseIconAtlasTests`.

## Decisions and trade-offs

- **Decision:** a file split by topic, not by new classes. The scene's state is shared by nearly every method, so partial classes keep the behaviour identical and the diff reviewable. Turning the topics into separate classes (a hand, a phase strip, a tip) is the next step if the scene keeps growing.
- The analyzers' disposal warnings for textures in the scene and the title screen are not real: `GameData` owns and disposes those textures.
- Not changed: `Settings.cs` (1,165 lines) is mostly records; `TheLightGame.cs`, `RoundedShapes.cs` and `UiFont.cs` were only checked by analyzers.
- `src/AppData/README.md` still describes the colour circles as on the right of the portrait; it needs a rewrite beyond this pass.

## Verification

`dotnet build` 0 warnings and 0 errors (warnings are errors here); `dotnet test` 130 passed. The game was not started, so the drawing code, which moved but was not rewritten, has not been seen on screen. Run it once and look at both portraits, the phase strip, the hand and the tips before relying on this.

## Update: colour circles centred on the counters' boxes

The owner saw the circles sitting a little too far from the portrait. They were placed a fixed `gap` (12) outside the outer ring, not related to the Deck and Shard boxes. They are now centred across the boxes' thickness: centre radius = picture radius + half the deck box's thickness + `gap` (now 0, meaning "moved out from that middle"). The arc's ends and the fitted diameter are worked out on that radius, so the circles' size changes too. `BoardGeometry.ColorCircles` takes the centre radius instead of the outer radius and gap. Built and tested (130 pass); not seen on screen.

## Update: game data out of the source

The owner asked that anything about this game lives in `AppData` and only engine code stays in the source. The source was searched for fixed words, colours, file names and tuning numbers. Moved to data: the Collection screen's five button labels (`Game/Collection/Collection.json` `text`); the grey of a disabled button, the End Turn colour while moves remain and the colour of a switched-off phase triangle (`GameBoard.json` `colors.disabledInk`, `movesLeftInk`, `phaseTriangleOff`); the End Turn light's tail length and lap time (`style.endTurn`); and the phase strip's icon fill, clearance, triangle sizes and the gold trail's thickness, speed and length (`style.phases`). The old values are the defaults, so nothing should look different. Left in the source on purpose, as engine or tool code: the sort key names, texture sizes and oversampling, the sort arrow's drawn size, UI font cache sizes and window-system constants. Left alone but game-specific: the `TheLight` folder name for player preferences, and the numbers in the unused Shovelchick intro animation (`Startup/ShovelchickIntro.cs`), which are not in the game's flow. Built and tested (132 pass).

## Update: the three left-over items, and the AppData README

The owner agreed to move the rest too. The preferences folder name is `preferencesFolder` in `Game/Game.json` (`PlayerPreferences.PathIn`, and `Load` no longer takes a null path). The Collection card shape is `cardWidth` and `cardHeight` in `Collection.json`. The Shovelchick intro's walk start, braking time, toe-roll start and shovel grip distance are `ident.performer` in `SGIntro.json`; the many other pose coefficients inside its drawing code (body proportions, swings) stay, because they are the animation's drawing, not settings. `src/AppData/README.md` now lists these, the settings from the previous update, and describes the colour circles as they are now (left of the portrait, in line with the counters). Built and tested (132 pass).
