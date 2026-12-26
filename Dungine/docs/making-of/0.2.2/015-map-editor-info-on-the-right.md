<!-- 261206_code -->
<!-- 261206_documentation -->

# 015: Map editor: cell information on the right

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** UI

## The goal

The owner asked for the cell information of the Dungeon Map Editor (chapter 014) to move to the right of the grid, in slightly smaller text.

## What we did

- The information now starts just right of the grid, level with the top of the Load button, and fills the space to the window's edge (`MapEditorLayout.InfoArea`). The left side keeps Load, the floor's name and Save.
- Its text is smaller: `infoTextFraction` in `Dungeon/MapEditor.json` went from 0.032 to 0.026 of the window's height. Change that number to adjust it.
- The chapter 014 text that says the information is "below the Load button" is now out of date; this chapter replaces it.

## Decisions and trade-offs

- **Decision:** 0.026 is about 19% smaller, a guess at "a little"; the owner can say if it should change.

## Verification

See the report at the end of this task for whether `dotnet build` and `dotnet test` were run. **Not seen on screen:** the new place and size of the information, and whether its longest line (such as the OUTSIDE THE FLOOR text) fits the space right of the grid.

## What's next

The owner's next item.
