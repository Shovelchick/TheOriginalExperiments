<!-- 261206_code -->
<!-- 261206_documentation -->

# 002: A New Game menu without the Collection

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** UI

## The goal

The owner asked for a new title screen menu, in this order: NEW GAME, LOAD GAME, SETTINGS, QUIT. "Play" becomes "New Game", "Load Game" is new, and the Collection logic goes. This replaces chapter 001's instruction to keep the Collection screen and the five buttons.

## What we did

- `Game/TitleScreen/TitleScreen.json`: the buttons are now New Game (action `Play`), Load Game (no action), Settings (no action) and Quit (action `Quit`).
- Removed the Collection: `src/Scenes/CollectionScene.cs`, `Game/Collection/Collection.json`, the `Collection` title action, the `CollectionSettings` and `CollectionText` records, `GameData.LoadSetFiles` (only the Collection used it), the title screen's `collection` and `returning` parameters (only the way back from the Collection used them), the scene flow's wiring for it, and `CollectionDataTests`. `GameSpecificDataTests` no longer checks the Collection's button words, and `TitleMenuTests` checks the new four buttons.
- Comments that named the Collection as the owner of the free-size window now name the town, which also uses it.
- Updated the AppData guide, the series conventions, the README, `CLAUDE.md`, the manual, changelog, release notes, known issues, roadmap, FAQ, troubleshooting and lore.

## Decisions and trade-offs

- **Decision:** New Game keeps the existing `Play` action (go to the next screen in `Game/Flow.json`), so it still opens the town. Renaming the action to `NewGame` would change the engine for no difference in behaviour.
- **Decision:** Load Game is a placeholder with no action, like Settings: it does nothing when clicked. There is no saving yet, so there is nothing to load.
- **Decision:** Deckbuilder is not in the new order, so it is off the menu. It was only a placeholder button with no code behind it, so nothing else was removed for it.
- **Kept:** the free-size window code (`OpenFreeWindow`, `IScene.FreeWindow`, `WindowLimits.AspectLocked`), because the town uses it too, and the card drawing (`CardRenderer`), which the board uses.

## Verification

Checked in a shell without the .NET SDK: a search for any remaining `Collection`, `LoadSetFiles` or `returning` in `src/` and `tests/` (none, apart from a test summary saying nothing opens a Collection), and the JSON parses. **Not run:** `dotnet build` and `dotnet test`. **Not seen on screen:** the four buttons on the title screen (their widths in one row, and the longer words "New Game" and "Load Game" fitting), New Game opening the town, Load Game and Settings doing nothing, and Quit asking to exit.

## What's next

The owner's next item.
