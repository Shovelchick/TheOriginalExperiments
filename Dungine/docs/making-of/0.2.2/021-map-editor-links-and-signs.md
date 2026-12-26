<!-- 261206_code -->
<!-- 261206_documentation -->

# 021: Map editor: teleporter link and message signs

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** UI

## The goal

The owner asked for a dark green 2-pixel line to the other end of a teleporter when its square is clicked, and for a message on a square with a wall to be written on a wooden sign bolted to the wall, or on a signpost when the square has no wall.

## What we did

- **Link line:** `FloorEditor.TeleporterPartners` gives the cells at the other end of a link: for a start, the end with its number; for an end, every start with that number. While a teleporter cell is selected the scene draws a line from its middle to the middle of each partner (`MapEditorArt.DrawLink`), in the teleporter line colour (dark green) and `linkWidth` 2 pixels, over the floor and under the selection outline.
- **Message tiles:** the message tile is no longer an off-white square with an M. `CellLook` gains `MessageWall`, the first side (north, east, south, west) whose edge is a wall. With one, the tile is `EditorTile.Message`: a brown board with a dark edge, two lines of writing and a bolt at each end, flush against that wall. With none it is the new `EditorTile.MessagePost`: a post with a board on top. The cell's own background stays the grid's off-white. As a chip (when the cell has another tile) a message is still the small off-white square.
- **Data:** `art` gains `linkWidth`, `signColor`, `signBorderColor`, `signBoltColor`, `signWritingColor` and `postColor`, and loses `messageLetter`. The legend's message line becomes "MESSAGE SIGN", with "MESSAGE POST" added after it.

## Decisions and trade-offs

- **Decision:** a cell is about 22 pixels wide at 1280×720, too small to write a message's text on, so the "writing" is two lines of marks, not the message.
- **Decision:** only a wall counts: a door, a one-way door or an open edge does not. When a cell has several walls, the first in the order north, east, south, west gets the sign.
- **Decision:** the link line is drawn only for the selected cell, not for every teleporter at once.

## Verification

See the report at the end of this task for whether `dotnet build` and `dotnet test` were run. **Not seen on screen:** the link line, the sign, the signpost, and the legend's two message swatches. Their proportions are guesses at 22 pixels and may need tuning.

## What's next

The owner's next item.
