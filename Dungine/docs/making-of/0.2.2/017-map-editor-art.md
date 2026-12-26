<!-- 261206_code -->
<!-- 261206_documentation -->

# 017: Dungeon Crawler Map Editor: how the grid looks

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** UI

## The goal

The owner renamed the editor to the **Dungeon Crawler Map Editor** and gave a drawing spec: a black grid with thin grey lines; bright white walls; red doors and blue hidden doors with arrows across them; and a coloured tile with a symbol for each kind of square.

## What we did

- **Rename:** the editor is called the Dungeon Crawler Map Editor in the code, data and docs. Chapters 013 to 016 keep the old name because they are the record of what was said then. The name is not drawn on the screen, since nothing there has a title.
- **Grid:** background, squares and grid lines are black, black and grey (`backgroundColor`, `gridColor`, `gridLineColor`), lines one pixel thick.
- **Edges** (`MapEditorArt.DrawEdge`): a wall is a bright white line. A door is a line that is white for its first quarter, red for the middle half and white for the last quarter; across the red part is a 9-pixel line with an arrowhead at each end for a two-way door, or a 4-pixel line with one arrowhead, the way the door opens, for a one-way door. Hidden doors are the same in blue.
- **Tiles** (`MapEditorArt.DrawCell`), all drawn from flat shapes: stairs light green with a dark green arrow up or down; elevator yellow with a dark bar on its door side; pit and chute pink with `^^^` and `| |`; inaccessible crossed out corner to corner; darkness dark purple; rotator teal with a yellow arc and arrowhead turning clockwise or counter-clockwise; message and comment off-white with a black M or C; key light blue with a red key; combat red with a black skull; teleporter bright green with a dark green double arrow; magic seal dark blue with a white spiral; special event brown with a white !.
- **Data:** every colour, the line width, door proportions and lengths, arrowhead size and the words on the tiles are under `art` in `Dungeon/MapEditor.json`. Lengths are for a grid 720 pixels high and grow with a taller one (the spec's 1, 9 and 4 pixels are at 720).

## Decisions and trade-offs

- **Decision (layers):** a cell is one tile. Its kind (stairs, elevator, pit, chute, rotator, key, darkness, inaccessible) is the tile when it has one. On a plain floor the first of teleporter, combat, magic seal, special event, message and comment is the tile. Anything else noted on the cell shows as small coloured squares ("chips") along the top of the cell, in that order, so a comment on a darkness square is a dark purple tile with an off-white chip.
- **Decision:** the floor files do not say which side of an elevator its door is on, so the editor puts the mark on the first side (north, east, south, west) that has a door of any kind, and none if there is no door beside it.
- **Decision:** the cross on an inaccessible square is light grey, since the spec gave no colour. The pit and chute marks are dark pink for the same reason.
- **Decision:** the symbols (`^^^`, `| |`, M, C, !) are the font's letters, so they are only as good as the font's glyphs; the rest are drawn shapes.
- **Left out:** nothing from the spec.

## Verification

See the report at the end of this task for whether `dotnet build` and `dotnet test` were run. **Not seen on screen:** any of the drawing. The cells are about 22 pixels wide at 1280×720, so the key, skull, spiral and arrows are small and may need their proportions tuned; the door arrows and the white/red/white line proportions are at the spec's sizes but have not been looked at.

## What's next

The owner's next item.
