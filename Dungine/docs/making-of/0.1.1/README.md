# The Making of The Wizard

A running, human-readable story of how the game gets built: what we decided, what we tried, what broke, and why things look the way they do. It is not a changelog (see [CHANGELOG](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.1-TheWizard/docs/CHANGELOG.md) for releases) and not a raw commit log. Think of it as a developer diary you could hand to a curious player.

## Chapters

| # | Date | Chapter | Summary |
| --- | --- | --- | --- |
| 001 | 2026-11-30 | [The foundation](001-foundation.md) | The project is set up the way *The Knight* was left: studio intro, title screen, data loading, tests and single-file publishing. |
| 002 | 2026-11-30 | [New rules and a new hero](002-new-rules.md) | The card battle arrives with spent mana, a random first turn, lasting damage, Mordenhalden and two battles in a row. |
| 003 | 2026-11-30 | [Real decks and the first spell](003-decks-and-spells.md) | The Rats and Zombies get their own decks, and the engine learns spells. |
| 004 | 2026-11-30 | [Drag to cast](004-drag-to-cast.md) | Cards glow and are dragged into place, and new creatures sleep. |
| 005 | 2026-11-30 | [A hundred cards](005-hundred-cards.md) | The first set grows to 100 cards and the four decks are rebuilt. |
| 006 | 2026-11-30 | [Fireball in flight](006-fireball-in-flight.md) | Fireball leaves drifting smoke and breaks into a flash and scattering embers. |
| 007 | 2026-11-30 | [Zap and Lightning Bolt](007-electrical-spells.md) | Two electrical spells get distinct cast and impact animations. |
| 008 | 2026-12-01 | [Simpler portrait borders](008-portrait-borders.md) | All four portraits keep a single white ring. |
| 009 | 2026-12-01 | [Data you can edit](009-appdata-export.md) | The published game writes its data out beside itself. |
| 010 | 2026-12-01 | [A clunk for the title](010-title-clunk.md) | A short impact plays as the title appears. |
| 011 | 2026-12-01 | [The data moves out of the executable](011-appdata-pack.md) | The data ships as `AppData.pak` beside the game. |
| 012 | 2026-12-01 | [What carries forward](012-what-carries-forward.md) | The handoff to the next game: what to reuse, settle and leave behind. |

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
