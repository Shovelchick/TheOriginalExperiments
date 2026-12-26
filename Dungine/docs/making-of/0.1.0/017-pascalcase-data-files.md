# 017: PascalCase data files

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** content

## The goal

Settle one naming style for data files before it carries into later games.

## What we did

| Before | After |
| --- | --- |
| `game.json` | `Game.json` |
| `input.json` | `Input.json` |
| `TitleScreen/titleScreen.json` | `TitleScreen/TitleScreen.json` |
| `TitleScreen/titleScreenArt.json` | `TitleScreen/TitleScreenArt.json` |

The code, the art script, `AppData/README.md` and `AGENT.md` use the new names. `SGIntro.json` and the character and mob files already matched.

## Decisions and trade-offs

- **PascalCase,** matching the folders and the character files. Property names inside the files stay camelCase.
- **Renamed with `git mv`.** Windows ignores case, so a plain rename would not have been recorded by git.

## Pictures and attachments

None.

## Verification

- The solution built on Windows with zero warnings or errors.
- Every file the code and JSON refer to exists with exactly that spelling and case.
- Seven frames rendered by a temporary harness were byte-identical, and the art script produced identical images.
- Not verified: running on a case-sensitive file system.

## What's next

New data files follow the same style.
