# Series conventions

Copied from *TheLight* (which copied it from *Queen of the Darkness*, *The Lich King*, *The Dragon* and *The Rogue*), because `AGENTS.md` here does not contain it. Update this file when a convention changes.

These games form a series that builds toward a complex card/RPG. *The Knight*, a simple card game, is the first, *The Wizard* is the second, *The Rogue* is the third, *The Dragon* is the fourth (its iteration closed at version 1.0 on 2026-12-03), *The Lich King* is the fifth (closed at version 1.0.0.0 on 2026-12-03), *Queen of the Darkness* is the sixth (closed at version 1.0.0.0 on 2026-12-05), *TheLight* is the seventh (its first iteration closed at version 0.1.0.0 on 2026-12-06), and *The Vampire and his Dog*, which became this project, is the eighth (set up on 2026-12-06 at version 0.1.0.0; its first iteration closed at version 0.2.3.0 on 2026-12-07, and this project, Dungine, is at version 0.3.0.0, developed in this repository, `SCG/Dungine`; the title screen reads "Dungine v0.3.0"). It builds on *TheLight*'s engine and content. Each game is its own MonoGame project; for now new development iterations stay in this Dungine repository. Copy this section into each new game and update it there when a convention changes. Treat an earlier game, whether in its own repository or retired (see below), as read-only reference unless the owner asks for a change to it.

### Project and iteration names

- The project is named Dungine. Iterations are identified by version number only, such as "Dungine <version>", with no codenames.
- Code, namespaces, project files and folders are named `Dungine` (renamed from `TheVampireAndHisDog` on 2026-12-07). The one exception is `preferencesFolder` in `Game/Game.json`, which stays `TheVampireAndHisDog` so that players' saved preferences still load.
- Past making-of chapters, changelog entries and release notes keep the names they were written with.

### Retired iterations

- Old iterations live in [ShovelchickGames/AlphaBetaVersions](https://github.com/ShovelchickGames/AlphaBetaVersions), one `<version>-<Name>/` folder each (`0.1.0-TheKnight/`, `0.1.1-TheWizard/`), without Git history.
- Each one's making-of lives in this repository, in `docs/making-of/<version>/`, and links to the game's files by GitHub URL: `https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/<version>-<Name>/<path>` (add `?raw=true` for an embedded image).
- The main page, [`docs/making-of/README.md`](../docs/making-of/README.md), lists every version.

To retire an iteration, when the owner asks:

1. Check the old repository for uncommitted, untracked, unpushed and stashed work. If any history exists only locally, bundle it first (`git bundle create <file> --all`).
2. Copy its tracked files at `HEAD` into `AlphaBetaVersions/<version>-<Name>/`, with no `.git` and no `.DS_Store`, and verify that the copy is byte-identical.
3. Move its making-of into `docs/making-of/<version>/`, and leave no second copy in AlphaBetaVersions.
4. Repoint links to the GitHub URLs, including the copy's own links into the making-of, and check that they resolve.
5. Add the version's row to the main making-of page.
6. Keep the original until the owner has pushed both repositories. Only the owner removes the old repository or folder. Deleting a GitHub repository loses its history unless it was bundled.

### Repository layout

- Repo-wide files sit at the root: `global.json`, `nuget.config`, `.config/dotnet-tools.json`, `.gitignore` and the `.slnx` solution.
- The game project sits directly in `src/` (no per-project subfolder), and `tests/` holds the test projects, and `tools/` holds scripts that generate assets and the programs publishing runs.
- `docs/` holds what people read, including `lore/` and `making-of/`.
- Screens are `IScene` classes in `src/Scenes/`. `src/Data/` loads `AppData`.

### Startup

- A game starts with the studio logo (`Game/StudioLogo/`: the Shovelchick Games logo for 3 seconds with no music, which then slides off to the left as the "Powered by Dungine" image slides in), then its title screen. `Game/Flow.json` lists this order. The older Shovelchick Games intro (`Game/SGIntro/`) and the Dungine video splash (`Dungine/`) stay in the source but are not in the flow.
- The logo screen and the title screen show in a window of a fixed size that cannot be resized (`Game/Game.json`; 1000×700 here). It becomes resizable when play begins, and opens at 1280×720 here, the board's own size (`designWidth` and `designHeight` in `GameBoard/GameBoard.json`), which is also the smallest it can be; it can then be resized, but always keeps that shape (the window is held to the board's ratio while its edges and corners are dragged, and it is never larger than the largest window of that ratio that fits the desktop), so the board fills it with no bars. Maximizing gives that largest window, centred. Black bars appear only in full screen (F11, `fullScreen` in `Game/Input.json`) on a display of another shape, where the board is centred at its own ratio.
- `Game/Flow.json` lists the scenes: here `StudioLogo`, `Title`, `Intro`, `Town`. The flow ends at `Town` or `Board`; the town does not yet lead to a match, so reaching the board means ending the list with `Board`.
- The logo screen can be skipped with a click or the skip keys and buttons in `Game/Input.json`.
- The game asks before it ends something: Esc in the town asks whether to leave town (`leaveTown`, `onConfirm` `ReturnToTitle`). Esc during a match asks whether to forfeit and return to the title screen (`Game/Flow.json` gives the board the question `forfeit`, whose `onConfirm` in `Game/Dialog.json` is `ReturnToTitle`), and on the title screen Esc, the Quit button or (as on the board) the window's Close button asks whether to exit (`exit`, `onConfirm` `ExitGame`). On the board the Close button asks the board's question, whether to forfeit. The words, buttons and look are in `Game/Dialog.json` and the keys that answer (`confirm`, `cancel`) in `Game/Input.json`. Elsewhere, such as in the logo screen, quit and Close end the game at once.
- The Dungine video splash (kept, not in the flow) is `DungineIntroScene`, played inside the game window from `Dungine/Dungine.json`: JPEG frames in a ZIP and a WAV soundtrack, extracted from `Dungine-Intro.mp4`. The MP4 stays in the repository but is left out of `AppData.pak`. Its sound pauses while the window is in the background.

### AppData-first design

The game is defined by [`src/AppData/`](../src/AppData/README.md); the source code is the engine that makes it work.

- Game-specific resources, data and information go in `AppData/*`; engine-specific ones go in the source code.
- Put configuration, rules, lists, tuning values, text, colours and images in `AppData/`, as JSON wherever the content is data. Keep source files for code and logic.
- When adding a feature, define its data first and have the code read it. Do not hard-code values that change what the game is.
- A missing or misspelled setting is an error that names the file.
- Files that set up the game as a whole sit in `Game/` (`Game.json`, `Input.json`, `Flow.json`, `Pak.json`, `Fonts/`, `SGIntro/`, `StudioLogo/`, `TitleScreen/`). Other screens have their own folders with their settings and images (`Dungine/`, `GameBoard/`).
- The Everwoven (the main characters of Vielloom: heroes, villains and other named characters) go in `Actor/Everwoven/<Name>/`. Monsters go in `Actor/Mob/<Type>/`.
- List new files and folders in `src/AppData/README.md`.
- Publishing makes a self-contained executable and `AppData.pak`, a zip of `AppData/`, beside it. `AppData/` keeps art at full size; `tools/PakImages` applies `AppData/Game/Pak.json` to the packed copy only: its `exclude` list leaves files out (images the game does not use yet, such as the front and side views) and its `resize` list shrinks images. `AppData/` is not embedded in the executable.
- The first time it runs, a published game unpacks `AppData.pak` to `AppData/` beside itself; it reads that folder and never writes to it again.

### Naming

- Folders are PascalCase.
- JSON property names are camelCase. Colours are `#RRGGBB`, times are in seconds and names ending in `Fraction` are parts of 1.
- A character or mob folder holds a data file with the folder's name (`Actor/Mob/Rats/Rats.json`) and images named `<Name>-<View>.png` (`SirRoderick-Portrait.png`; views so far are `Portrait`, `FrontView` and `SideView`).
- A mob owns its cards: they are listed under `cards` in its own data file, next to its `deck` (`Actor/Mob/Rats/Rats.json`). They join the library with the sets in `Set/<Name>/`, and a card id must be unique across all of them. Sets in `Set/` are for cards that no one mob owns.
- On the game board the top half of the field is "The Opponent" and the bottom half is "The Player". Use those names in docs and comments.
- Every set lives in its own folder, `Set/<Name>/<Name>.json` (`Set/TheRogue/TheRogue.json`), which also holds the set's art, and has a set `name` ("The Rogue") and a `code` of four capital letters or digits (`RGUE`), then an optional `icon` (an image in the set's folder, drawn at the right of a full card's type bar; the frame images carry no set symbol of their own) and its `cards`. A card's art is a PNG named for its id in the set's folder (`Set/Alpha/ALPH-Erupt_the_Torrent.png`), drawn in the frame's picture window. A card's `id` is `CODE-Card_Name`: the code, a hyphen, and the card name with spaces as underscores (`DRGN-Flint_Urchin`). The id may be used once, so the same card name can sit in two sets.
- **A card name is one card in every set, as in Magic: the Gathering.** Reprints must have the same color, type, cost, numbers and abilities; only art, frames, flavor text and other looks may differ by set. The loader fails, naming the file and the field, when same-named cards differ in gameplay.
- A card can name a `color` in its JSON. A coloured card is drawn on that colour's frame (`Card/Frames/<Colour>.png`), with its words placed by `Card/Frames.json`; a card with no colour keeps the plain look.
- Card types are Creature, Interrupt, Ritual, Charm and Relic (`"type": "Interrupt"`, `"Ritual"`, `"Charm"`, `"Relic"`; a creature has no `type`). An interrupt can be cast at any time and goes on a stack that resolves newest first; a ritual is cast on its caster's own turn. Charm and Relic are permanents that stay on the board; their rules are not set yet, so no card may have either type. A ritual or interrupt has exactly one effect: `damage`, `defenseBonus`, `heal`, `draw` or `shards`. Mana is now Shards: each side has a Shardwell, a side's turn has a Shard phase in which a card dragged from the hand onto the side's portrait goes into the Shardwell, and the rules live in `Rules/Rules.json` (`shardWellStart`, `shardCardsPerPhase`, `shardsPerCard`). The label each type shows on a card frame is `frameCreature`, `frameInterrupt`, `frameRitual`, `frameCharm` or `frameRelic` in `GameBoard/GameBoard.json`; a new type needs its name in `CardType` and its label there.
- Keywords (Formation, Quickstrike, Doublestrike, Aerial, Ward, Overrun, Revive, Alert, Guardian, Intercept, Swift, Lifedrain) are defined in `Card/Keywords.json`, with the owner's reminder text, and run by `Rules/Keywords.cs` and `Match`; the loader refuses a keyword the game does not do yet. Hand cards show only the keyword labels.
- There is no Collection screen: the owner removed it on 2026-12-06 (chapter 002). The town has a free-size window (minimum 1280×720, any shape), unlike the board. Player preferences (the phase-triangle toggle) are saved to `preferences.json` in the user's application-data folder.
- Card rarities are Common, Uncommon, Rare and Epic, listed from the most common to the rarest in `Card/Rarities.json`; add a rarity there to add one. A card's optional `"rarity"` must name one of them, or loading fails naming the card's file. The hand's sort by Rarity follows that order; a card without a rarity sorts before every rarity. The set icon on a card with a rarity is painted in that rarity's colour, outline, gradient and glow from the same file (Common charcoal with a light outline, Uncommon silver, Rare gold, Epic ember orange with a slight glow); a card without a rarity shows the icon as it is.
- Data files are PascalCase, named after the screen or thing they describe (`Game.json`, `TitleScreen.json`, `TitleScreenArt.json`, `SirRoderick.json`). Match the case exactly in code, because macOS and Linux file systems can be case-sensitive.
- The hero of *The Knight* is Sir Roderick. Always spell it "Sir Roderick".
- Mordenhalden's former apprentice is spelled "Shagobeth".
- The version lives in `src/Dungine.csproj`, `src/app.manifest` and `src/ProjectInfo.cs`; change all three together.

### File header stamps

- A file that starts with the two lines `// YYMMDD_code` and `// YYMMDD_documentation` (a date as year, month, day, such as `261203`) carries them for its last change. When you modify its code, set the `_code` date to today; when you modify its documentation (comments and doc comments), set the `_documentation` date to today. Change a line only for that kind of change.
- Give both lines, dated today, to every new file you create. In a file that cannot take `//` comments, such as Markdown, write them as `<!-- YYMMDD_code -->` and `<!-- YYMMDD_documentation -->`.

### Making-of journal

- Each version has its own folder, `docs/making-of/<version>/` (such as [`0.3.0/`](../docs/making-of/0.3.0/README.md)), with its own `README.md`, `_TEMPLATE.md` and `assets/`. A chapter goes in the folder of the version being worked on; a new version's folder is started with its own README and template, and gets a row on the main page, [`docs/making-of/README.md`](../docs/making-of/README.md).
- Chapters restart at 001 for each version; each version has its own `docs/making-of/<version>/` folder.
- Follow that folder's README: one numbered, dated chapter for each meaningful step, never renumbered, honest about what was verified. When your work changes the game (features, setup, tooling, notable decisions or problems), add the chapter as part of the task, not afterwards. Use the template and conventions in that README, put images or attachments in `docs/making-of/<version>/assets/<chapter>/`, and add the chapter to the index table.
- End each game with a "What carries forward" chapter (TheLight's was its chapter 063): the code, data formats, conventions and lessons the next game should take, and what it should leave behind.

### Title screen, town and voices

- The title screen's buttons (New Game, Load Game, Settings, Quit) are the `menuButtons` list in `Game/TitleScreen/TitleScreen.json`, laid out by `TitleButtonRow`; a button with no `action` is a placeholder. New Game uses the `Play` action, which goes to the next screen in `Game/Flow.json`.
- The town (`TownScene`, `Town*.cs` in `src/Scenes/`) is one painted backdrop with lit and unlit art, five times of day, weather, four seasons, lanterns, chimneys, a bell and ambience. Everything placeable is in source-image pixels in `Game/Town/Town.json`; portraits are in `Town/<Building>/`. An empty `debug.mode` file in the runtime `AppData/` folder (never copied by a build, never packed) turns chimneys into controls for time of day, weather and season.
- Speech is made by code, never recorded. `src/Audio/` holds the babble and formant engines, `Game/Voices.json` the voices and `Game/Pronunciations.json` the dictionary; a character or mob names its `voice` and `lines` in its own file. Voices, like town visuals, must be heard and seen by the owner before they count as verified.

### Game styles and the dungeon crawler

- The game will have several styles of play. The first is a first-person, grid-based dungeon crawler: `DungeonScene` in `src/Scenes/`, reached from the dungeon intro (the town's well, then [CONTINUE]). The card board stays in the code for later.
- Its screen is set in `DungeonCrawler/UI/DungeonCrawlerUI.json` (layout in design pixels of 1280×720, colours, words, keys, party) and its floors in `DungeonCrawler/DungeonMap/Floor<NN>.json` (walls, doors and one-way doors between cells; format in `src/AppData/README.md`; `floor` in `DungeonCrawlerUI.json` names the one the crawler starts on). Movement is `DungeonPosition` in `src/Rules/Dungeon.cs` and the floor is `DungeonFloor` in `src/Rules/DungeonFloor.cs`; the perspective is `DungeonViewGeometry`, which needs only numbers, so both are tested without a graphics device.
- In a build or publish inside the source tree, the map editor saves floors to `src/AppData/DungeonCrawler/DungeonMap/Floor<NN>.json`. If `Floor01.json` is missing when the dungeon starts, a blank 24×24 floor is created (`blankFloor` in `DungeonCrawlerUI.json`).
- A floor is at most 24×24 (`maxFloorSize` in `DungeonCrawler/Dungeon.json`). There are no Elevator squares: they were removed.
- The map editor's window is fixed at 1440×920 while it is open (`windowWidth` and `windowHeight` in `DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json`).
- The genre's well-known games are references for how it plays only: its layout, art and names are this game's own.

### The game board's code

- `GameBoardScene` is a partial class split across files in `src/Scenes/` by concern: `GameBoardScene.cs` itself plus `.Play`, `.Hand`, `.HandDrawing`, `.SidePanel`, `.Phases`, `.Buttons`, `.Layout`, `.Drawing`, `.Speech` and `.Tips`. Put new code in the partial that owns its concern rather than growing one file.
- `BoardGeometry` holds the layout arithmetic that needs nothing but numbers (window fit, hand fan, `BoardGeometry.ColorCircles`), so it can be tested without a graphics device. `PhaseIconAtlas` holds the phase icons.
- The row of colour circles beside the player's portrait is configured under `shardColorCircles` in `GameBoard/GameBoard.json` (size, gap, buffer) and read through the `ShardColorCircles` record in `src/Data/Settings.cs`. Change its look in the JSON, not in code.

### Building and checking

- Building and testing (`dotnet build`, `dotnet test`) need the .NET 11 SDK. A session without it cannot compile, so say a change was not built or run, and record that under Verification in the making-of chapter.
- After writing a file, read it back to confirm it saved. Keep a file's existing line endings.
- Review against: DRY, .NET 11/C# and MonoGame best practices, performance, detailed names, formatting and maintainability, missing tests, complete XML docs, and no unused code.

### Shared code

Each game currently holds its own code. If a later game needs much of the same code (such as the scene system, the `AppData` loader or the studio intro), it may move into a common engine library in its own repository. Do that when a second game actually needs it, not before.
