<!-- 261206_code -->
<!-- 261206_documentation -->

# 019: Map editor: floor list, legend and a lighter look

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** UI

## The goal

The owner asked for: door arrows 50% larger; an off-white standard background; inaccessible squares black with no X; smaller Load and Save buttons, Save beside Load at the top; a list of all floors under them, each with a "+" at its left (insert a blank floor below, after asking) and a "-" at its right (remove it, after asking); a click on a name loading that floor, after asking whether to save or discard if the floor on the grid has unsaved changes; and a legend of the map's colours and icons under the list.

## What we did

- **Art** (data only, except the inaccessible tile): `twoWayLength` 9 to 13.5, `oneWayLength` 4 to 6, `arrowheadLength` 3 to 4.5 and `arrowheadHalfWidth` 2 to 3. `gridColor` is off-white (`#F5F2E8`). An inaccessible cell is filled with the new `inaccessibleColor` (black); the cross and `crossColor` are gone.
- **Left column:** Load and Save are two small buttons side by side at the top. Under them the floor's name or the last message, then the floor list (`FloorRows`, `FloorRow` in `MapEditorLayout`), then the legend (`Legend`), anchored to the bottom.
- **Floor list** (`FloorLibrary`, `Rules/FloorLibrary.cs`): lists the `*.json` files of `floorsFolder` by floor number. "+" inserts a blank 20×20 floor (open cells inside a wall, the party at the lower left facing north, named "Level N") as the next number and moves every later floor down one. "-" deletes the floor's file and moves every later floor up one. Moving a floor writes `Floor<NN>.json` for its new number, changes its `floor` number, and renames it too if its name was the default "Level N" for its old number.
- **Questions** (`Prompt`, `MapEditorLayout.Prompt`): a box in the middle of the window. "+" and "-" ask YES or NO. Anything that would lose edits (a click on another floor's name, Load, or a "+" or "-" after YES) first asks SAVE, DISCARD or CANCEL when the floor on the grid differs from what was last loaded or saved. SAVE saves, then goes on only if the save worked. Esc, or a click outside the box, cancels.
- **Load** is now: read the floors folder again and the floor on the grid again from its file (after the same question). The chooser panel and its settings (`chooserTitle`, `chooserWidthFraction`, `chooserRowFraction`) are gone, since the list does its job.
- **Legend** (`LegendEntry`): a swatch drawn by the same art code as the grid (`DrawSwatchTile`, `DrawSwatchEdge`, `CellLook.ForTile`) and its words, for wall, the four kinds of door, and each tile.
- **Data:** the words are under `text.legend` and `text.prompt` in `DungeonCrawlerMapEditor.json`; `buttonWidthFraction` is now for the two buttons together; `floorRowFraction`, `legendRowFraction` and `promptWidthFraction` are new.

## Decisions and trade-offs

- **Decision (folder):** "AppData/DungeonMap/*" was taken to mean the floors folder named by `floorsFolder`, `DungeonCrawler/DungeonMap/`.
- **Decision (off-white):** "standard background" was taken to mean the empty grid squares; the window around the grid stays black. To keep walls visible on off-white, the wall colour is now black (also the two ends of each door) and the grid lines a lighter grey (`#C9C4B6`). Message and comment tiles (`#EDE8D8`) are close to the new empty colour but carry their black M and C. All of this is in the JSON.
- **Decision (Load):** with the list always showing, Load rereads the folder and the loaded floor, so a floor file added or changed outside the editor shows up.
- **Decision (numbers):** floors stay numbered 1, 2, 3 and so on, so an insert or a remove renames files. `DungeonCrawlerUI.json` still names `Floor01.json`; the editor never changes it.
- **Left out:** a scroll bar: floors beyond what fit above the legend (about 12 at 1280×720) are not shown. A floor file that cannot be read shows by its file name, without "+" or "-". Floors are changed only in the runtime AppData folder (beside the built game), not in `src/AppData`, like Save.

## Verification

See the report at the end of this task for whether `dotnet build` and `dotnet test` were run. **Not seen on screen:** everything drawn: the off-white grid and black walls, the larger arrows, the buttons, the floor list and its "+" and "-", the legend swatches and the text at this size, and the question box. Insert and remove were tested on copies of the floor files in a temporary folder, not in the running editor.

## What's next

The owner's next item.
