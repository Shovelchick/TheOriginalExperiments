# The Making of The Knight

A running, human-readable story of how the game gets built: what we decided, what we tried, what broke, and why things look the way they do. It is not a changelog (see [CHANGELOG](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/docs/CHANGELOG.md) for releases) and not a raw commit log. Think of it as a developer diary you could hand to a curious player.

## Chapters

| # | Date | Chapter | Summary |
| --- | --- | --- | --- |
| 001 | 2026-11-30 | [The repository scaffold](001-repo-scaffold.md) | The empty repo gets its docs layout, licence and agent instructions. |
| 002 | 2026-11-30 | [Setting up the MonoGame project](002-monogame-project-setup.md) | A .NET 11 / C# 15 MonoGame DesktopGL project that opens a 1280x720 window. |
| 003 | 2026-11-30 | [Moving repo-wide files to the root](003-repo-layout.md) | SDK pin, NuGet config, tools and a solution file move to the repo root; `src/` is code only. |
| 004 | 2026-11-30 | [The Shovelchick Games intro](004-studio-intro.md) | A silhouetted figure drags a shovel into frame and strikes the ground to reveal the studio name. |
| 005 | 2026-11-30 | [Refining the studio intro](005-refining-studio-intro.md) | A black silhouette on white, a walk with planted footfalls, and a single-line wordmark. |
| 006 | 2026-11-30 | [A more natural walk](006-intro-walk.md) | Heel-to-toe steps, a slower approach, and hair that moves with each footfall. |
| 007 | 2026-11-30 | [Smoothing the silhouette](007-smoothing-the-silhouette.md) | The hips and shoulders read through the turn, and multisampling softens the edges. |
| 008 | 2026-11-30 | [A flat `src/` and the first lore](008-flat-src-and-lore.md) | The game project moves up into `src/`, and `docs/lore/` gets its first setting documents. |
| 009 | 2026-11-30 | [From studio intro to title screen](009-intro-to-title.md) | The intro holds, fades to white and gives way to the game title. |
| 010 | 2026-11-30 | [A heavier title and a Play button](010-title-font-and-play-button.md) | The title moves to Arial Black, and a Play button appears three seconds later. |
| 011 | 2026-11-30 | [The game moves into AppData](011-appdata.md) | Settings and artwork move into `src/AppData/`, and the code reads them. |
| 012 | 2026-11-30 | [AppData grouped by screen](012-appdata-folders.md) | Startup and title files each move into their own folder. |
| 013 | 2026-11-30 | [A Game folder in AppData](013-appdata-game-folder.md) | The screens and `game.json` move under `AppData/Game/`. |
| 014 | 2026-11-30 | [The Game folder is removed](014-appdata-flat.md) | Everything in `AppData/Game/` moves up into `AppData/`. |
| 015 | 2026-11-30 | [A home for characters](015-actor-folder.md) | `AppData/Actor/` is ready for heroes, villains and mobs. |
| 016 | 2026-11-30 | [Planning for a series](016-series-conventions.md) | The conventions to carry into later games are written into `AGENT.md`. |
| 017 | 2026-11-30 | [PascalCase data files](017-pascalcase-data-files.md) | All data files are renamed to one style. |
| 018 | 2026-11-30 | [The game board](018-game-board.md) | The first card battle rules, playable against the Rats with placeholder cards. |
| 019 | 2026-11-30 | [A manual, a front page and code comments](019-documentation.md) | The code is commented, and the game gets a manual and a fuller README. |
| 020 | 2026-11-30 | [Less in the engine](020-less-in-the-engine.md) | Board styling, opponent behaviour and the font's characters move into AppData. |
| 021 | 2026-11-30 | [One file to ship](021-single-file-publishing.md) | Publishing makes a single self-contained executable. |
| 022 | 2026-11-30 | [What carries forward](022-what-carries-forward.md) | The handoff to *The Wizard*: what to reuse, settle and leave behind. |

> Add a new row at the bottom of this table whenever you add a chapter.

## How to add a chapter

1. Copy [`_TEMPLATE.md`](_TEMPLATE.md) to `NNN-short-slug.md` in this folder. `NNN` is the next three-digit number, and the slug is lowercase with hyphens, for example `003-first-card-on-screen.md`.
2. Fill it in. Keep it readable: short paragraphs, plain language, and a clear "what changed / why" for each chapter.
3. Put images, screenshots, GIFs, diagrams and other attachments in `assets/NNN-short-slug/` (same name as the chapter, without `.md`). Link to them with relative paths, such as `![Title screen](assets/003-first-card-on-screen/title.png)`. Give every image alt text.
4. Add the chapter to the table above.

### Conventions

- **One chapter per meaningful step**, such as a feature, a milestone, a notable decision or a problem worth remembering. Small tweaks can be added to the latest chapter instead of getting their own.
- **Chapters are dated and numbered, and never renumbered.** If something later changes, add a new chapter or an "Update" note instead of rewriting history.
- **The last chapter of the game is "What carries forward":** what the next game in the series should take from this one.
- **Be honest about verification.** Say what was actually run or seen, and what was not.
- **Never include secrets**, personal data or machine-specific paths.
- Keep binaries reasonable in size. Prefer PNG or WebP for stills and short GIFs or MP4s for motion.

## Folder layout

```text
docs/making-of/
├── README.md          this index and the conventions
├── _TEMPLATE.md       copy this to start a chapter
├── 001-repo-scaffold.md
├── 002-monogame-project-setup.md
├── 003-repo-layout.md
└── assets/
    ├── 001-repo-scaffold/
    ├── 002-monogame-project-setup/
    └── 003-repo-layout/
```
