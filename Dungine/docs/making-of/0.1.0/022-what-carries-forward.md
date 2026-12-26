# 022: What carries forward

- **Date:** 2026-11-30
- **Status:** Done
- **Area:** docs, series

## The goal

*The Knight* is the first game in a series that builds toward a complex card RPG. This chapter is the handoff to the next one, *The Wizard*: what to take, what to settle and what to leave behind. Treat this repository as read-only reference from there.

## Where the game ended

Version 1.0: a studio intro, a title screen and a complete card battle between Sir Roderick and the Rats, using placeholder cards. It publishes as one self-contained executable.

## Start the next game with

1. A new repository with the same layout: repo-wide files at the root (`global.json`, `nuget.config`, `.config/dotnet-tools.json`, `.gitignore`, the `.slnx`), the project in `src/`, tests in `tests/`, scripts in `tools/`, and `docs/`.
2. A copy of [`AGENT.md`](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.0-TheKnight/AGENT.md) and `agents/`. The "Series conventions" section holds the rules; update it there when one changes.
3. A new making-of journal from [`_TEMPLATE.md`](_TEMPLATE.md).

## Engine pieces to reuse

| Piece | Where | Carry it as |
| --- | --- | --- |
| Scene system | `src/Scenes/IScene.cs`, `src/KnightGame.cs` | As is. A scene returns itself or the scene that replaces it, and receives one `SceneInput` per update. |
| AppData loader | `src/Data/GameData.cs` | As is. Strict JSON, `#RRGGBB` colours, errors that name the file, and one cache for textures. |
| Settings records | `src/Data/Settings.cs` | The pattern. Keep the shared records and write new ones for new screens. |
| Studio intro | `src/Startup/`, `src/Scenes/StudioIntroScene.cs`, `AppData/SGIntro/` | As is. It is the studio's, not this game's. |
| Text on screen | `src/UiFont.cs`, `tools/make-ui-font.ps1`, `AppData/Fonts/` | As is. |
| Title screen | `src/Scenes/TitleScene.cs`, `tools/make-title-art.ps1` | The code and script, with new words and data. Play opens `GameBoardScene` directly, so change that. |
| Rules engine | `src/Rules/` | A starting point. It has no MonoGame dependency, but see below. |
| Opponent | `src/Rules/SimpleOpponent.cs` | The idea of ranked behaviour in each mob's data file. |
| Board screen | `src/Scenes/GameBoardScene.cs` | Reference. It mixes layout, drawing, input and pacing in one class. |
| Tests | `tests/TheKnight.Tests/` | The setup, including `InternalsVisibleTo` and a test that plays the shipped data to the end many times. |
| Publishing | `src/TheKnight.csproj` | The `dotnet publish` property group (see [chapter 021](021-single-file-publishing.md)). |

## AppData conventions

- The game is defined by `src/AppData/`; the code is the engine. Define the data first, then read it.
- Folders and data files are PascalCase, property names camelCase. Times are in seconds and names ending in `Fraction` are parts of 1.
- A missing or misspelled setting stops the game and names the file.
- Whole-game files sit at the top level, and each screen has its own folder.
- Characters go in `Actor/<Name>/` and monsters in `Mob/<Type>/`, with a data file named after the folder and images named `<Name>-<View>.png`.
- A card list says what cards exist, a deck file says how many of each, and `Match.json` says who plays with which.
- List every new file in `AppData/README.md`.

## Rules still unconfirmed

These are first readings. Settle the ones *The Wizard* shares before building on them.

| As built | Open question | Where to change it |
| --- | --- | --- |
| Mana is not spent. The well only limits each card's cost. | Should casting use it up? This fills the board quickly. | `castingSpendsMana` in `Rules.json` |
| Each side has its own Mana Well. | Or one shared well? | Code |
| The player goes first and draws. | Who starts, and do they draw? | `firstSide`, `firstSideDrawsOnFirstTurn` |
| A card attacks on the turn it is cast. | Should it wait? | `newCardsCanAttack` |
| Damage does not add up, and attackers are never hurt. | Should cards stay damaged or strike back? | Code |
| A turn starts with the well rising, then a draw. | The original line "At the beginning of every turn," was never finished. | Code |
| Sir Roderick fights the Rats. | Who is fought, and in what order? | `Match.json` |

## Known limitations

- The cards are placeholders, and both sides share one deck.
- Cards have only a cost, attack and defense. There are no abilities, card types or effects.
- A match has exactly two sides, one character against one. There is no campaign, map, progression or saving.
- The board needs a mouse. There is no sound, settings screen or way back to the title, and Escape quits at once.
- The window size is fixed.
- Rule numbers are not checked for sense, for example an opening hand larger than the deck.
- The Zombies, the front and side views and the characters' biographies are not shown.
- Only Windows has been tried. The macOS builds have not been run on a Mac.
- Publishing warns `NETSDK1244`, because .NET calls unpacking the game's files a legacy mode.

## A shared engine library

The series conventions say to move code into a common library only when a second game needs it. When *The Wizard* does, these are the candidates:

- **Ready:** the scene interface, the AppData loader and colour converter, the text drawing and font script, the studio intro, and the input bindings.
- **After a second use shows the right shape:** buttons and card drawing from the board, the title screen, and the battle rules.
- **Stays with each game:** its AppData, art, lore and screens.

Some of these use `TheKnight` namespaces and `internal` types, so moving them means renaming and deciding what is public.

## Lessons

- **Keep rules apart from drawing.** It made the rules testable and let whole matches run without a window.
- **Plan for card effects early.** This is the biggest step from here to a card RPG. Decide how data describes an effect before many cards exist.
- **Confirm rules before adding switches for them.**
- **Commit between pieces of work.** A rebase with auto-stash while changes were uncommitted left conflict markers in a commit, which broke the build until they were removed.
- **Make the screenshot harness a tool.** The board was checked by a temporary script that clicked through a match and saved pictures. It was not kept in the repository.
- **Record what was not verified.** It shows the next person where to look.

## Pictures and attachments

![The finished game board](assets/018-game-board/board-without-frames.png)

## Verification

This chapter was written from the repository and the earlier chapters. No code changed, and nothing was built or run for it.

## What's next

*The Wizard*, in its own repository.
