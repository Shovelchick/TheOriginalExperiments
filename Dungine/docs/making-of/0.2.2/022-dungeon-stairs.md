<!-- 261206_code -->
<!-- 261206_documentation -->

# 022: Stairs between the dungeon floors

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** gameplay

## The goal

The owner asked for stairs. They are not sure the elevators will stay, so those are left alone.

## What we did

- **Stepping onto a stair takes it** (`DungeonScene.TakeStairs`): a down stair loads the next floor (`Floor<NN>.json` in the same folder as the floor named in `DungeonCrawlerUI.json`) and puts the party on its up stair; an up stair loads the floor above and puts the party on its down stair. Only a step onto the stair counts; arriving on one, or turning on it, does nothing, so the party steps off and on to use it again.
- **Where the party lands** (`DungeonFloor.Arrive`, `DungeonFloor.Find`): on the matching stair, or at the floor's start if the floor has none (Floors 6 and 9 have no up stair). It faces the start's way if it can step that way, otherwise the first way it can.
- **Leaving and dead ends:** the up stair on Floor 1, where the party starts, leads back to the town (`SceneFlow.ReturnToTown`; the owner asked for this after the first version blocked it). A down stair with no floor below it gives a message and does nothing. The words (`ascend`, `sealedDown`) are in `DungeonCrawlerUI.json`.
- **The log:** going down shows the new floor's entry message; going up says the party climbs to the floor's name.
- **Window:** going from the dungeon (board-shaped window) to the town (free-shaped) now switches the window mode too (`TheVampireAndHisDogGame`); before, only changes to or from a fixed window did.
- Tests: arriving finds the matching stair or the start and faces a walkable way; every floor with a down stair has a walkable arrival below it.

## Decisions and trade-offs

- **Decision:** the town is made afresh on return, so it starts at dawn in summer again.
- **Noted:** the stair pairs match as drawn on most floors, but where one floor's down stair is far from the next floor's up stair (the PDF does not tie them), the party simply lands on the next floor's stair, not at the same coordinates.
- **Not done:** elevators, shoots, pits, warps, turn tables, keys and darkness; the party does not remember a floor's state when it leaves.

## Verification

`dotnet build` succeeds with no warnings and `dotnet test` passes (273 tests). **Not seen on screen:** walking onto a stair in the game, the messages, and the view redrawing on the new floor.

## What's next

The owner's next item.
