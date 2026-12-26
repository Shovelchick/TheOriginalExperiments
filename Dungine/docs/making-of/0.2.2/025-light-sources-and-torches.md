<!-- 261207_code -->
<!-- 261207_documentation -->

# 025: Light sources and torches

- **Date:** 2026-12-07
- **Status:** Done, except the checks listed under Verification
- **Area:** UI, tooling, dungeon view

## The goal

In the Dungeon Crawler Map Editor, "Elevator" becomes "Light Source", with N, E, S and W tick boxes that can be ticked together; a torch goes on the wall of each ticked side. Torches must look like real torches.

## What we did

- **The option** is a row `LIGHT SOURCE [] N [] E [] S [] W` where ELEVATOR was (`FloorOptions.LightSource`, option names `light:N` and so on, `FloorEditor.IsOn`/`Toggle`). The legend line ELEVATOR is LIGHT SOURCE too; the word is `lightSource` in the editor's `text`.
- **The file:** a cell's `notes` entry gains `"torches": "NE"`, letters in the order N, E, S, W (`DungeonCellNotes.Torches`, `CellMarks.Torches`); a floor with another letter or a repeat is refused. Floors without torches are unchanged byte for byte.
- **In the editor** each ticked side gets a small torch standing out from that edge (a brown stick with an orange teardrop flame and a yellow heart; colours `torchFlameColor` and `torchStickColor` under `art`), over whatever tile the cell has.
- **In the crawler** `TorchArt` paints a torch pixel by pixel (no image file): an iron plate with rivets at the foot, a tapering wooden handle with grain and shading, two iron bands, a head of pitch-soaked cloth with a glowing rim, a flame that is white-yellow at its heart and red at its edge, and a faint orange glow round it. It is hung at eye level on the wall of each ticked side that is a wall (`DungeonFaceKind.Torch`, `TorchSide`), drawn with alpha so the wall shows round it. A torch on a wall that also has the cell's sign sits beside the sign.
- Tests: ticking sides together and saving them; the face ahead and beside the party and none from behind; the picture's clear corners, colours and glow.

## Decisions and trade-offs

- **Decision:** a light source is a note on the cell, not a cell kind, because several sides can be ticked. The old elevator cell kind (`E` in the map) stays in the floor format, since every shipped floor has one; the editor still draws them and loads them, but no longer offers the option or the legend line. Nothing was converted.
- **Decision:** a torch is drawn only on a side that is a wall; ticking a side that is a door or open shows in the editor but not in the crawler.
- **Not done:** the flame does not flicker, and the torch does not light the corridor.

## Verification

Build and tests are in the report. **Not seen on screen:** how the torch looks (the flame's colours, the handle, the glow) in the crawler and the editor's small torch, the row of tick boxes' fit in the right column, and the torch beside a sign.

## What's next
