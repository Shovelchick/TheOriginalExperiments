<!-- 261206_code -->
<!-- 261206_documentation -->

# 016: Map editor: choosing a cell's type

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** tooling, UI, data

## The goal

The owner asked that clicking a square of the Dungeon Map Editor's grid lets you choose what the square is, with the options listed to the right of the grid: four kinds of door with a tick box for each side, stairs, elevator, darkness, magic seal, inaccessible, pit, chute, rotator, message, comment, key, combat, special event and teleporter. Save should keep the edits.

## What we did

- **The model** (`FloorEditor`, `src/Rules/FloorEditor.cs`): holds a copy of the floor's map, hidden doors and per-cell notes, changes one option at a time, and writes the floor back as a floor file. It needs no screen, so it has its own tests (`FloorEditorTests`).
- **The file** (`DungeonFloorFile`): two optional lists were added, `hidden` (doors that stay hidden until found) and `notes` (a seal, message, comment, key name, turn direction, combat enemy type, special event for a cell). They are checked on loading and written only when used, so the two shipped floors still come out exactly as they are (tested). The crawler ignores them for now.
- **The screen:** clicking a cell on the grid selects it (gold outline) and shows its options at the right, under the hover information. Tick boxes turn things on and off; the message, comment, key, combat and teleporter-number boxes take typed text (Enter, Esc or a click elsewhere ends typing; Backspace repeats when held). Typing arrives through the window's text input, which was added to the game's input for scenes (`SceneInput.Typed`).
- **Fitting both on the right:** the hover information keeps its place at the top (at most 7 lines; the readout is a little smaller still, and edges are two to a line), and the options use the rest of the column, 23 lines of equal height. Every size is a fraction of the window and set in `Dungeon/MapEditor.json`.
- **On the grid:** hidden doors are drawn in a darker brown; a cell with a seal, message, comment, combat, special event or teleporter has a small dot.
- **Save** now writes the edited floor, after checking it, to the file it was loaded from.

## Decisions and trade-offs

- **Decision:** "Message" appears twice in the owner's list; I made it one option with a text box. The "Key []" box is the key's name or number.
- **Decision:** the kind of a cell is one thing at a time (stairs up or down, elevator, darkness, inaccessible, pit, chute, rotator or key), because the file holds one character per cell; choosing one replaces the last. Magic seal, message, comment, combat, special event and teleporter can go with any kind.
- **Decision:** a door ticked on a side is the edge between two cells, so the neighbour shows it too. A one-way door ticked on a side opens the way of that side (N lets the party walk north through it); the neighbour does not show it ticked on its own side. Unticking a door leaves a wall (the list has no option for a plain wall or an open way, so edges cannot be made either yet).
- **Decision:** a door cannot be put beside an inaccessible cell, nothing can be put on one except unticking it, and the party's start cannot become inaccessible; the editor says NOT ALLOWED HERE.
- **Decision:** a teleporter has a number; a Start cell sends the party to the End cell with its number, and there is one End for each number (giving another cell the same End number takes it over). The file keeps teleporters as the existing `warps`, so a Start whose number has no End is not written. A cell that was both the end of one warp and the start of another in an old file keeps only the End when opened.
- **Left out:** moving the party's start, changing the floor's size or name, and plain walls and open edges.

## Verification

See the report at the end of this task for whether `dotnet build` and `dotnet test` were run. **Not seen on screen:** the options on the right (the lines are about 20 pixels high at 1280×720, so the text may be small), clicking and ticking, typing into the boxes, the selected cell's outline, hidden doors and the dots on the grid, and Save with edits.

## What's next

The owner's next item.
