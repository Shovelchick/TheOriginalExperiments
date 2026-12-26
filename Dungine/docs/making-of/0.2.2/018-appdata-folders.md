<!-- 261206_code -->
<!-- 261206_documentation -->

# 018: AppData folders reorganised

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** Data

## The goal

The owner asked for the characters to live together and for everything the dungeon crawler uses to live in one folder, with clearer file names.

## What we did

The owner laid out the folders on disk; the code, data, tests and docs were then changed to match.

- **`Actor/`** holds `Boss/`, `Everwoven/` and `Mob/`, unchanged inside (so `Actor/Everwoven/CountVorhees/CountVorhees.json`, `Actor/Mob/Rats/Rats.json`).
- **`DungeonCrawler/`** holds `UI/DungeonCrawlerUI.json` (was `Dungeon/Dungeon.json`), `MapEditor/DungeonCrawlerMapEditor.json` (was `Dungeon/MapEditor.json`), `DungeonMap/Floor01.json` and `Floor02.json` (was `Dungeon/Floors/`), `Asset/StoneWall.png` (was `Dungeon/StoneWall.png`) and `Town/` (was `Town/`, the shopkeepers' portraits).
- **References changed:** the two settings paths in `DungeonScene` and `MapEditorScene`; `floor`, `stoneTexture` and the party in the UI file; `floorsFolder` in the editor file; `Match.json`; `Game/Pak.json`'s exclude and resize globs; `Card/Library.json`'s `ownerFolders` (now `Actor/Mob`); the tests that name these files; and the comments and docs.
- Making-of chapters 001 to 017 keep the old paths because they are the record of what was true then.

## Decisions and trade-offs

- **Decision:** the owner kept `Boss/`, `Everwoven/` and `Mob/` as subfolders of `Actor/` rather than merging their contents, and put the editor's file in its own `MapEditor/` folder so the editor's Load chooser (every `*.json` in `DungeonMap/`) lists only floors.
- **Decision:** a few tests build their own temporary folders with a library listing `Mob`; they are self-contained and were left as they are.
- Old copies of the moved files may stay in `bin/` and `obj/` until those are cleaned.

## Verification

See the report at the end of this task for whether `dotnet build` and `dotnet test` were run. **Not seen on screen:** the game starting, the town, the dungeon crawler and the editor reading from their new paths. An empty `AppData/Town/` and a `.DS_Store` in `DungeonCrawler/` were left for the owner.

## What's next

The owner's next item.
