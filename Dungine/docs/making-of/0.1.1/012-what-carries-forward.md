# 012: What carries forward

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** docs, series

## The goal

*The Wizard* is the second game in the series. This chapter hands over to the next one: what to take, what to settle and what to leave behind. Treat this repository as read-only reference from there.

## Where the game ended

Version 1.0: a studio intro, a title screen with a sound, and two card battles in a row, Mordenhalden against the Rats and then the Zombies. A 100-card set, drag to cast, spells with their own animations, a resizable window, and publishing as an executable plus a data pack.

## Start the next game with

1. The same repository layout: repo-wide files at the root, the project in `src/`, tests in `tests/`, scripts in `tools/`, and `docs/`.
2. A copy of [`AGENT.md`](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.1-TheWizard/AGENT.md) and `agents/`. "Series conventions" changed during this game: publishing now makes the executable and `AppData.pak`, and the first run unpacks it.
3. A new making-of journal from [`_TEMPLATE.md`](_TEMPLATE.md).

## Engine pieces to reuse

| Piece | Where | Carry it as |
| --- | --- | --- |
| Scene system and input | `src/Scenes/IScene.cs`, `src/WizardGame.cs` | As is. `SceneInput` now says whether the button is held, for dragging. |
| AppData loader | `src/Data/GameData.cs` | As is. Strict JSON, errors with file and line, caches for images and sounds. |
| Unpacking the data | `src/Data/AppDataFolder.cs`, the pack target in the `.csproj` | As is, with the new game's name. |
| Error box and window limits | `src/Program.cs`, `src/WindowLimits.cs` | As is. Find the data only after MonoGame's `Game` is constructed, or the box does not show. |
| Rounded shapes and text | `src/RoundedShapes.cs`, `src/UiFont.cs`, `tools/make-ui-font.ps1` | As is. |
| Card rules | `src/Rules/` | A good base: creatures, two kinds of spell, spent mana, lasting damage, card sets and deck limits. No MonoGame dependency. |
| Spell animations | `src/Scenes/SpellAnimation.cs`, `AppData/Effects/` | The idea of a card naming an effect file. |
| Board screen | `src/Scenes/GameBoardScene.cs` | Reference. It is large and mixes layout, drawing, input, animation and pacing. |
| Cards and sets | `AppData/Set/` | The format. A deck is a list of card ids and copies, held by its character. |

## Settle early

- **How a card effect is described.** Today a spell either damages or adds defense. A larger card game needs effects, targets and timing that data can express.
- **A deck builder** will need somewhere to save the player's deck outside the shipped files.
- **Updating shipped data.** An existing `AppData` folder is never touched, so a new version keeps old files until the player deletes it. A version number in the folder would let the game notice.
- **Card balance** was only checked with the simple computer opponent playing both sides.
- **Art size.** Most of the data is large PNG art, much of it for characters the game does not use yet.

## Known limitations

- No save, settings screen, way back to the title or music. Escape quits at once.
- A battle needs a mouse.
- The computer opponent is simple and plays spells poorly.
- Only Windows has been tried.
- The lore leaves open how the Rats and Zombies connect to the story, and where the Necroforest is. Most card names are proposals.
- Several project documents are still empty templates: roadmap, FAQ, known issues, troubleshooting and notices.

## Lessons

- **Check before writing.** The owner added files while work was under way, and a script once overwrote two of them.
- **Look at the screen.** Pictures from a temporary harness caught layout and font faults that tests could not. It was never kept in the repository; making it a tool is still worth doing.
- **Commit between pieces of work,** and let one assistant finish before another edits the same files.
- **Test the published game,** not only the build. Packaging faults only showed there.

## Pictures and attachments

![A battle in the finished game](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.1-TheWizard/docs/man/images/drag.png?raw=true)

## Verification

This chapter was written from the repository and the earlier chapters.

## What's next

The next game in the series, in its own repository.

## Update

Jeffery and Grogorth the Destroyer joined the actor library. Jeffery sits in his front view, and Grogorth wears a faded olive tunic with muddy stains. Each actor has a portrait with a single white ring and transparent front and side sprites.

The Rats and Zombies also got transparent front views for future dungeon encounters. The three zombies keep their poses from the portrait, and the rats surge forward as a swarm.

Bats joined the mob library with a white-ringed portrait and a transparent front view of a colony in flight.

Slime joined the mob library with five transparent front views. Blue, red, green, purple, and rainbow each have their own trio, with different silhouettes and details within each group.

The slime colors now have separate mob definitions and portraits. The slimes are made entirely of gel. Most trios stagger at least one member, and the rainbow trio stands in a row. Ogres, Kobolds, Hags, Skeletons, and Skeleton Warriors joined the library with front views and white-ringed portraits. The front bat now spreads its wings in the Bats portrait.

Spiders joined the library with three distinct spiders in the portrait and a colorful swarm in the front view.

The Dungine splash now plays between the Shovelchick Games intro and the game title. The game renders JPEG frames and plays the WAV soundtrack extracted from the reusable MP4.

## Update: more to carry

Two pieces added after this chapter was written are worth taking. `src/Scenes/DungineIntroScene.cs` plays a video as numbered JPEG frames in a ZIP with a WAV soundtrack, inside the game window; and `IScene.Pause` lets a scene stop its sound when the window loses focus. The new mobs are data and art only: each has an empty deck and no behavior.

The build had no warnings or errors and all 34 tests passed.

## Update: the Dungine splash is a series convention

The owner confirmed on 2026-12-01 that every game in the series starts with the studio intro, then the Dungine splash, then the title. `AGENT.md` now says so under "Series conventions", so the next game should carry over `DungineIntroScene` and `AppData/Dungine/`.

## Update: the video stays out of the pack

At the owner's request `Dungine-Intro.mp4` is no longer packed into `AppData.pak`. It stays in the repository. The pack step in `src/TheWizard.csproj` now stages the files it wants first, which is how to leave anything else out. The build had no warnings or errors and all 34 tests passed. The pack went from 140.0 MB to 137.9 MB, without the video, and the published game ran for 30 seconds from an empty folder with no error output.
