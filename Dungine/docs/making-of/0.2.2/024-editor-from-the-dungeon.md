<!-- 261207_code -->
<!-- 261207_documentation -->

# 024: Open the map editor from the dungeon

- **Date:** 2026-12-07
- **Status:** Done, except the checks listed under Verification
- **Area:** UI, tooling

## The goal

In Design Mode, the town's well must start the dungeon crawler normally. A click in the upper-left corner of its viewport opens the Dungeon Crawler Map Editor, and a Close button on the editor brings the player back to the game.

## What we did

- **The well** no longer branches on Design Mode (`SceneFlow.EnterDungeon`).
- **The corner** is a square of `view.editorCorner` design pixels (40) at the view's upper-left, in `DungeonCrawlerUI.json`. Only in Design Mode, a click in it makes the editor (`DungeonScene.Update`, `EditorCorner`).
- **CLOSE** is a button at the top of the editor's right column (`MapEditorLayout.CloseButton`, text `close` in `DungeonCrawlerMapEditor.json`). If the floor has unsaved edits it asks to save, discard or cancel first, as for loading another floor.
- **Coming back** makes a new dungeon screen (the old one is disposed when a scene is replaced) on the same floor number and square, facing the same way, reading the floor file again so edits and new signs show. If the floor was removed or the square is now rock, the party starts at the floor's start. The message log starts afresh.
- Tests: the Close button's place and the corner's rectangle.

## Decisions and trade-offs

- **Decision:** Close and Esc differ: Esc still asks the leave-the-dungeon question.
- **Not done:** edits are saved only to the runtime AppData, as before; the dungeon reads them from there.

## Verification

Build and tests are run through the Remote Control session (see the report). **Not seen on screen:** the click in the corner, the Close button's look and place, and the party's return to its square.

## What's next
