<!-- 261205_code -->
<!-- 261205_documentation -->

# 034: Closing the iteration

- **Date:** 2026-12-05
- **Status:** Done; the documents are written, and the game has not been played since the keyword and Collection changes
- **Area:** docs

## The goal

The owner is ending this development iteration of *Queen of the Darkness*, and the next game in the series will be *TheMonk*. The owner asked for every document to be brought up to date: the repository README, the changelog, the release notes, the lore, the manual, the making-of and anything similar. Nothing about *TheMonk* is started here.

## What we did

- **README.md** names the game, its status, the build and test commands for `QueenOfTheDarkness.slnx`, the controls, the documents and the layout (including `agents/`).
- **Changelog and release notes.** `docs/CHANGELOG.md` has the version 1.0.0.0 entry for this iteration, and `docs/rn/rn1.0.md` is the release note. The version is the one already in `src/QueenOfTheDarkness.csproj`, `src/app.manifest` and `src/ProjectInfo.cs`; nothing was bumped.
- **Manual.** `docs/man/README.md` describes the game as it is: the logo and title, the Collection, the board, a turn, combat, the keywords, interrupts, sorting, opponents, and the keys.
- **Known issues, roadmap, FAQ, troubleshooting and notices** were still the templates copied from *The Lich King*. They are written for this game. The notices name Magic: The Gathering as a trademark of Wizards of the Coast; the owner should check that wording.
- **Lore.** `docs/lore/Carried-Over.md` lists what this game starts with, marked Canon, Open or Proposed. Only what the owner has said is Canon. `docs/lore/README.md` is empty and was left alone, as the owner's file.
- **`src/README.md`** was a placeholder; it now says what SDK to install and what is in the source.
- **Making-of.** This chapter and chapter 035 are added to the index. Chapter 035 is the "What carries forward" chapter the series conventions ask for at the end of a game.

## Decisions and trade-offs

- **The version stays 1.0.0.0.** The project was already at that number, and the owner has not asked for a different one. If the owner wants 1.1 or another number, the three version files and the changelog heading change together.
- **Documents say what is true, not what was planned.** Where something is not verified (the Windows build, the screen after the keyword changes, the Collection's window), the known-issues list says so, rather than a status that reads as checked.
- **The removed mapping lists are not described as present.** Chapter 032 describes the alphabetical lists and the Rows button; the owner removed the lists in commit `ca313aa`, and the Rows button is gone. The known-issues list records both.
- **The release is not tagged** and no publish has been made for this chapter.

## Verification

- The repository's documents were read against the data they describe: the set card counts (Unlimited 277, Alpha 276, Beta 277, The Rogue 150, The Dragon 200), the 38 cards with keywords in each of Unlimited, Alpha and Beta, the twelve keywords and their reminder texts, the opponents in `Match.json`, the phases and keys in `GameBoard.json` and `Input.json`, the hover and zoom sizes, and the window sizes in `Game.json`.
- Every relative link in the new documents was checked to exist.
- The build and the 117 tests were run on macOS after the last code change (chapter 033).
- **Not verified:** the game has not been run on screen since the keyword and combat changes, and nothing has been published from this iteration's final state.

## Pictures and attachments

None.

## What's next

Chapter 035 is the list of what the next game should take from this one. After that, the next game, *TheMonk*, starts when the owner says so.
