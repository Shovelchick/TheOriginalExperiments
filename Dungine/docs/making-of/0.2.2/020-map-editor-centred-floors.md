<!-- 261206_code -->
<!-- 261206_documentation -->

# 020: Map editor: no Load button, centred floors, two-column list

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** UI

## The goal

The owner asked for: no Load button, just load the floors folder; a floor smaller than 32×32 centred on the grid; 2-pixel black outside walls; the loaded levels in two columns labelled "Level #"; the text between the buttons and the list removed; a 2-pixel horizontal line above the legend with "Legend" centred; and the Save button above that line.

## What we did

- **Load is gone** (button, `Reload`, `text.load`, `text.noFloor`). The floors folder is listed when the editor opens, and the first floor is shown at once so the grid is not empty.
- **Centring:** `MapEditorLayout.GridCell` and the new `FloorCell` put the floor's middle in the grid's middle, `(32 - size) / 2` cells in from the top left, so a floor of odd size is half a cell nearer the top left. Clicking, hovering, the selection outline and the cell information all use the same mapping.
- **Outside walls:** a wall on the floor's outer boundary is drawn 2 pixels thick (`thickness` on `MapEditorArt.DrawEdge`); the two far sides are moved back a line so they stay inside the floor. Doors on the boundary and inside walls keep the usual thickness.
- **List:** `FloorRows` gives two columns, filled along each row (1 2 / 3 4), from the top of the window down to just above Save; each line is a "+", the label `text.level` (`LEVEL {0}`, the floor's number) and a "-". The floor's own name is no longer shown.
- **Legend and Save:** `Legend` now returns a 2-pixel line (in the text colour), a centred heading, and the entries. `SaveButton` sits just above the line, centred in the space left of the grid, and is half the width it was (`buttonWidthFraction` 0.5).
- **Messages:** with the text under the buttons gone, the last message (saved, not saved, not allowed, a floor that could not be changed) is shown in one line just above the Save button, and is empty otherwise.

## Decisions and trade-offs

- **Decision:** "just load the `DungeonMap/*`" was taken to mean the list is read on opening and the first floor is shown, so a floor is on the grid without a click.
- **Decision:** the list is row-first (1 2 / 3 4) so a floor keeps its place when one is added after it.
- **Decision:** the line above the legend is the text colour (light), so it shows on the black window.
- **Left out:** scrolling when the list outgrows the space (about 24 floors fit in two columns at 1280×720).

## Verification

See the report at the end of this task for whether `dotnet build` and `dotnet test` were run. **Not seen on screen:** the centring, the 2-pixel outside walls, the two-column list and its "LEVEL #" text at this size, the heading and line above the legend, and the Save button's new place.

## What's next

The owner's next item.
