<!-- 261206_code -->
<!-- 261206_documentation -->

# 023: A combat square picks its mob from a drop-down

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** UI, tooling

## The goal

In the Dungeon Crawler Map Editor, ticking COMBAT on a square must make the designer pick an option from a drop-down that lists all the mobs. The default is Random, which picks a random mob.

## What we did

- **Ticking COMBAT sets it to Random** (`FloorEditor.Toggle`, `FloorOptions.RandomMob`), so a combat is never empty. A combat is saved as `Random` or the mob's folder name, in the floor file's `notes` as before.
- **A drop-down** replaces the text box beside COMBAT (`PanelWidgetKind.Choice`): the box shows the choice, a click opens a list under it with RANDOM first and then every mob by name; a click on a row picks it, a click anywhere else, or Esc, closes it. The box is empty and does nothing while COMBAT is off. The list is kept inside the window.
- **The mobs** (`MobChoices.List`) are the folders under `mobsFolder` (`Actor/Mob`, in `DungeonCrawlerMapEditor.json`) that have a data file named for them, shown by their `name` ("Blue Slime"), so a new mob folder appears by itself. The word RANDOM is `text.panel.random` in the same file.
- Tests: ticking gives Random and a mob picked is written; the options panel has a drop-down paired with a tick box; every mob folder is listed with its name.

## Decisions and trade-offs

- **Decision:** the saved value is the mob's folder name, not its display name, so a mob can be renamed without breaking floors. A saved name that no longer matches a mob is shown as it is.
- **Not done:** the crawler does not yet meet combats; "Random" is not resolved to a mob anywhere. The list has no scrolling: with the 14 mobs there are 15 rows, which fit; many more mobs would not.

## Verification

`dotnet build` succeeds with no warnings and `dotnet test` passes (276 tests; one test caught that the data loader refuses properties a record does not name, so mob names are read through `CharacterData`). **Not seen on screen:** the drop-down's look, its position near the bottom of the window, and clicking through it in the editor.

## What's next

The owner's next item.
