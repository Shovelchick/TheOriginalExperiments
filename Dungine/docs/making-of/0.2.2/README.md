<!-- 261206_code -->
<!-- 261207_documentation -->

# The Making of The Vampire and his Dog

A running, human-readable story of how the game gets built: what we decided, what we tried, what broke, and why things look the way they do. It is not a changelog (see [CHANGELOG](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.2.2-TheVampireAndHisDog/docs/CHANGELOG.md) for releases) and not a raw commit log. Think of it as a developer diary you could hand to a curious player.

*The Vampire and his Dog* starts from *TheLight* 0.1.0.0. The story up to that point is in that game's own making-of (its chapters 001 to 063, ending with "What carries forward"); where a file carried over from *TheLight* mentions a chapter number, it means *TheLight*'s chapter (or, where *TheLight*'s own files said so, *Queen of the Darkness*'s), not this one's.

## How to write a chapter

- One numbered, dated chapter for each meaningful step. Numbers are never reused or renumbered.
- Start from [`_TEMPLATE.md`](_TEMPLATE.md), and be honest about what was verified and what was not.
- Put images or attachments in `assets/<chapter>/`, such as `assets/001-setup/`.
- Add the chapter to the table below.
- Changes made with another AI tool are the owner's; record them in a chapter credited to that tool.

## Chapters

A few numbers were used twice (010, 021, 022 and 023), because two lines of work wrote chapters at the same time. A number is never changed afterwards, so such chapters are told apart by their file names, which the table gives; within a number the rows are in the order the work was done. The numbering continues from 028 in [0.2.3](../0.2.3/README.md).

| # | Date | Chapter | Summary |
| --- | --- | --- | --- |
| 001 | 2026-12-06 | [Setting up from TheLight](001-setup.md) | TheLight's engine and content come across under the name The Vampire and his Dog, with new title words and docs. |
| 002 | 2026-12-06 | [A New Game menu without the Collection](002-title-menu-without-collection.md) | The title buttons are New Game, Load Game, Settings and Quit, and the Collection screen is gone. |
| 003 | 2026-12-06 | [Count Vorhees is the player](003-count-vorhees-is-the-player.md) | Count Vorhees, purple and white, replaces Lady Light as the player, with a 40-card Purple and White deck from Unlimited. |
| 004 | 2026-12-06 | [Intro and dungeon intro placeholders](004-intro-and-dungeon-intro-placeholders.md) | New Game shows an INTRO PLACEHOLDER screen before the town, and the well shows a DUNGEON INTRO PLACEHOLDER screen; each has a [CONTINUE] button. |
| 005 | 2026-12-06 | [The dungeon crawler's first interface](005-dungeon-crawler-interface.md) | [CONTINUE] on the dungeon intro opens a first-person, grid-based dungeon with the party, a compass, movement buttons and a log, all set in AppData. |
| 006 | 2026-12-06 | [Stonework in the Undercroft](006-dungeon-stonework.md) | Staggered stone courses and dark mortar follow the perspective of the dungeon walls. |
| 007 | 2026-12-06 | [A format for dungeon floors, and Floor 1](007-dungeon-floor-format.md) | Dungeon floors with walls, doors and one-way doors between cells, a loader with checks and tests, and level 1 of the PDF. |
| 008 | 2026-12-06 | [Debug map instead of dungeon buttons](008-dungeon-debug-map.md) | The dungeon's six movement buttons are removed; in debug mode a top-down map of the level, with the party and its facing, takes their place. |
| 009 | 2026-12-06 | [The crawler plays Floor 1](009-the-crawler-plays-floor-1.md) | The dungeon crawler walks Floor 1, with walls and doors drawn on cell edges and the whole floor on the debug map. |
| 010 | 2026-12-06 | [Weathered dungeon stone](010-weathered-dungeon-stone.md) | Irregular courses, chipped corners, and shaded bevels give the masonry depth. |
| 010 | 2026-12-06 | [Floor 2 of the dungeon](010-dungeon-floor-2.md) | Level 2 from the dungeon design: a dark room, a spiral to the down stair, the elevator block, the up stair and a pit. |
| 011 | 2026-12-06 | [Mossy limestone walls](011-mossy-limestone-walls.md) | An original rough limestone texture follows the perspective of the dungeon walls. |
| 012 | 2026-12-06 | [Design mode flag](012-design-mode-flag.md) | An empty `design.mode` file in AppData turns on a Design Mode flag at startup; nothing uses it yet. |
| 013 | 2026-12-06 | [Dungeon Map Editor, first screen](013-dungeon-map-editor.md) | In Design Mode the well opens a 32×32 grid with a LOAD button that shows a dungeon floor on it. |
| 014 | 2026-12-06 | [Map editor: choose, inspect, save](014-map-editor-choose-inspect-save.md) | LOAD opens a chooser of floor files, hovering a cell describes it, SAVE writes the floor back to its file. |
| 015 | 2026-12-06 | [Map editor: cell information on the right](015-map-editor-info-on-the-right.md) | The cell information moves to the right of the grid, in slightly smaller text. |
| 016 | 2026-12-06 | [Map editor: choosing a cell's type](016-map-editor-cell-options.md) | Clicking a cell lists what it can be and what is on it; Save writes the edits. |
| 017 | 2026-12-06 | [Dungeon Crawler Map Editor: how the grid looks](017-map-editor-art.md) | The editor is renamed, and its grid, walls, doors and tiles are drawn as specified. |
| 018 | 2026-12-06 | [AppData folders reorganised](018-appdata-folders.md) | Characters move under `Actor/`, the dungeon crawler's files under `DungeonCrawler/`; every path follows. |
| 019 | 2026-12-06 | [Map editor: floor list, legend and a lighter look](019-map-editor-floor-list.md) | Load and Save shrink and sit together; the floors are listed with + and -, with questions before anything is lost; a legend; an off-white grid. |
| 020 | 2026-12-06 | [Map editor: no Load button, centred floors, two-column list](020-map-editor-centred-floors.md) | The floors load on opening and are centred on the grid; two-column LEVEL # list; Save above a line over the legend. |
| 021 | 2026-12-06 | [Floors 3 to 10 of the dungeon](021-dungeon-floors-3-to-10.md) | The remaining eight floors of the dungeon design, with their marks and warps, are in the data. |
| 021 | 2026-12-06 | [Map editor: teleporter link and message signs](021-map-editor-links-and-signs.md) | A selected teleporter draws a line to the other end; a message is a wall sign or a signpost. |
| 022 | 2026-12-06 | [Stairs between the dungeon floors](022-dungeon-stairs.md) | Stepping onto a down or up stair loads the next or previous floor and puts the party on the matching stair. |
| 022 | 2026-12-06 | [Messages in the dungeon](022-messages-in-the-dungeon.md) | The crawler shows a cell's message as a wall sign or signpost and logs it on entering. |
| 023 | 2026-12-06 | [A combat square picks its mob from a drop-down](023-combat-mob-dropdown.md) | Ticking COMBAT in the map editor opens a drop-down of RANDOM (the default) and every mob. |
| 023 | 2026-12-07 | [Worn wood signs with the real words](023-worn-wood-signs.md) | A message's board is painted worn wood with its words on it, sized to fit them. |
| 024 | 2026-12-07 | [Open the map editor from the dungeon](024-editor-from-the-dungeon.md) | In Design Mode a click in the view's upper-left corner opens the editor; its Close button returns to the game. |
| 025 | 2026-12-07 | [Light sources and torches](025-light-sources-and-torches.md) | Elevator becomes Light Source: N/E/S/W tick boxes, a torch drawn on each wall in the editor and in the crawler. |
| 026 | 2026-12-07 | [Flickering torches and torchlight](026-flickering-torches.md) | Flames flicker; torches light the walls, floor and ceiling near them. |
| 027 | 2026-12-07 | [Closing the first iteration](027-closing-the-first-iteration.md) | The documentation is brought up to date for version 0.2.3.0, and 0.2.4 (Dungine: Aragorn) is set up as the next iteration. |
