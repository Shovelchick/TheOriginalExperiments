<!-- 261205_code -->
<!-- 261205_documentation -->

# 012: Five buttons on the title screen

- **Date:** 2026-12-05
- **Status:** Done
- **Area:** gameplay, content

## The goal

The title screen had Play and Collection. It now shows five buttons: Play, Deckbuilder, Collection, Settings and Quit. Play starts the game and Quit asks whether to exit; Deckbuilder and Settings are placeholders with no action yet.

## What we did

- `Game/TitleScreen/TitleScreen.json` lost `playButton` and `collectionButton` and gained `menuButtons`: the font, delay, size, gap and colours, and a `buttons` list of `text` and optional `action` (`Play`, `Collection`, or none for a placeholder). Play is now an ordinary button in that list.
- `TitleButtonRow` (pure arithmetic) lays all five out as one centred row, shrunk to `maxRowWidthFraction` of the window if too wide; `TitleScene` draws them and acts on `Play` and `Collection`. The record types are in `src/Data/Settings.cs`.
- A first version kept the old Play image and drew it centred on the window, so the new buttons covered it and Play went missing. Making Play a regular button fixed that. `PlayButton.png` is no longer used by the game (the art generator still lists it).
- Quit (`action: Quit`) asks the same question as Esc on the title screen (`exit` in `Game/Dialog.json`): the scene raises a request through `IScene.TakeQuitRequest`, and `TheLightGame` opens the screen's question, or exits if it has none. Confirming leaves the game; cancelling returns to the title.
- Added `TitleMenuTests` (five buttons laid out in one row inside the window) and updated `CollectionDataTests`.

## Decisions and trade-offs

- **Decision:** The names and order (Play, Deckbuilder, Collection, Settings, Quit) are the owner's. Collection already worked, so it keeps working; Deckbuilder and Settings are placeholders.
- **Decision:** Quit reuses the existing exit question rather than a new one.
- The buttons are text on the same black fill as Collection, all one height, in one row; Play is now the same..

## Verification

`dotnet build` succeeded with no warnings and `dotnet test` passed (see the thread for the count). I did not run the game, so the look of the row of buttons (sizes and spacing in a 1000×700 window) has not been seen.

## What's next

Give Deckbuilder and Settings their actions by adding values to `TitleAction`.
