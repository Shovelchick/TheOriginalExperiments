# The Making of The Rogue

A running, human-readable story of how the game gets built: what we decided, what we tried, what broke, and why things look the way they do. It is not a changelog (see [CHANGELOG](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.2-TheRogue/docs/CHANGELOG.md) for releases) and not a raw commit log. Think of it as a developer diary you could hand to a curious player.

## Chapters

| # | Date | Chapter | Summary |
| --- | --- | --- | --- |
| 001 | 2026-12-01 | [Setting up from The Wizard](001-setup.md) | The Wizard's engine and content come across under the new name. |
| 002 | 2026-12-01 | [Smaller portraits in the pack](002-smaller-portraits.md) | Publishing shrinks the portraits to 512 pixels, taking about 46 MB off the pack. |
| 003 | 2026-12-01 | [A fixed window for the intros and title](003-fixed-title-window.md) | The intros and title screen show in a 1000×700 window that cannot be resized. |
| 004 | 2026-12-01 | [More of the game in AppData](004-more-of-the-game-in-appdata.md) | Screen order, more rules, the campaign and effect tuning move into data. |
| 005 | 2026-12-01 | [A Game folder in AppData](005-a-game-folder.md) | The files that set up the game as a whole move into `AppData/Game/`. |
| 006 | 2026-12-01 | [A dark board with off-white cards](006-dark-board.md) | The board and card colours trade places. |
| 007 | 2026-12-01 | [A livelier hand](007-a-livelier-hand.md) | The opponent's hand goes, cards peek and rise, and a dragged card floats. |
| 008 | 2026-12-01 | [Colored cards](008-colored-cards.md) | Cards get a color, and the Rats are drawn on the Purple frame. |
| 009 | 2026-12-01 | [Tamora the rogue](009-tamora.md) | Tamora gains an actor record, portrait, and two full-body views. |
| 010 | 2026-12-01 | [A smaller End Turn button](010-a-smaller-end-turn-button.md) | A ">" button frees room for bigger card slots. |
| 011 | 2026-12-01 | [Mobs own their cards](011-mobs-own-their-cards.md) | Mobs hold their own cards in their files, and the Zombies become Purple. |
| 012 | 2026-12-01 | [Alpha00, instants and the stack](012-alpha00-and-instants.md) | A 150-card set in three colors, instants on a stack, and rebuilt hero decks. |
| 013 | 2026-12-01 | [A bigger hovered card, and no status line](013-hover-and-no-status-line.md) | A hovered card grows to 200%, and the line at the top of the board is gone. |
| 014 | 2026-12-01 | [Closing the iteration](014-closing-the-iteration.md) | The documentation is brought up to date and the version is 1.0.0.0. |

> Add a new row at the bottom of this table whenever you add a chapter.

## How to add a chapter

1. Copy [`_TEMPLATE.md`](_TEMPLATE.md) to `NNN-short-slug.md` in this folder. `NNN` is the next three-digit number, and the slug is lowercase with hyphens, for example `002-first-card-on-screen.md`.
2. Fill it in. Keep it readable: short paragraphs, plain language, and a clear "what changed / why" for each chapter.
3. Put images, screenshots, GIFs, diagrams and other attachments in `assets/NNN-short-slug/` (same name as the chapter, without `.md`). Link to them with relative paths and give every image alt text.
4. Add the chapter to the table above.

### Conventions

- **One chapter per meaningful step**, such as a feature, a milestone, a notable decision or a problem worth remembering. Small tweaks can be added to the latest chapter instead of getting their own.
- **Chapters are dated and numbered, and never renumbered.** If something later changes, add a new chapter or an "Update" note instead of rewriting history.
- **The last chapter of the game is "What carries forward":** what the next game in the series should take from this one.
- **Be honest about verification.** Say what was actually run or seen, and what was not.
- **Never include secrets**, personal data or machine-specific paths.
- Keep binaries reasonable in size. Prefer PNG or WebP for stills and short GIFs or MP4s for motion.
