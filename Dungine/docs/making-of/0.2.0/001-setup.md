<!-- 261203_code -->
<!-- 261203_documentation -->

# 001: Setting up from The Lich King

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** tooling

## The goal

Start *Queen of the Darkness*, game 6 in the series, from *The Lich King's* engine and content (version 1.0.0.0), so that it builds, tests, publishes and runs before anything new is added. The owner's notes for this iteration are in `Resources/Dungine/QueenOfTheDarkness/TheQueenOfTheDarkness.md`; this chapter also checks them against what *The Lich King* already does.

## What we did

- Copied *The Lich King's* repo-wide files (`global.json`, `nuget.config`, `Directory.Build.props`, `.config/dotnet-tools.json`, the solution), `src/` (engine and `AppData/`), `tests/`, `tools/`, `.github/agents/Dungine-Series-Conventions.md`, the making-of README and template and `docs/lore/Mob-Colors.md` from its latest commit (`4d8beba`), so no `bin/`, `obj/` or untracked files came along. *The Lich King's* repository was only read. *The Dragon's* was not touched.
- Skipped every file that already existed here, so the owner's README, `AGENT.md`, `LICENSE`, `.gitignore`, `src/README.md`, the `docs/` placeholders (including the empty `docs/lore/README.md`), `agents/` and the rest of `.github/` are as they were.
- Renamed the project: `QueenOfTheDarkness.slnx`, `src/QueenOfTheDarkness.csproj`, namespace `QueenOfTheDarkness`, `QueenOfTheDarknessGame` (was `LichKingGame`), `QueenOfTheDarkness.Tests`, the assembly and manifest name, the address in `ProjectInfo.cs` and the window title (`Game/Game.json`: "Queen of the Darkness"). The published game is `QueenOfTheDarkness`, which `AppDataFolder` uses to tell a published game from a build. The lock files and the temporary-folder prefixes in the tests were renamed to match.
- Made the title in three lines, as the owner asked: `Queen.png` ("QUEEN"), `OfThe.png` ("OF THE", 0.45 of the size) and `Darkness.png` ("DARKNESS", 2304 px wide), all Arial Black for now, replacing `LichKing.png` and `The.png`. The title screen used to draw two words; `TitleScene` now draws any number of lines from `wordImages` in `TitleScreen.json` (`TitleSettings.WordImages`, `widestWordWidthFraction`, and a gap that is a fraction of the lines' average height), and `TitleScreenArt.json` and `tools/make-title-art.ps1` list the words the same way. They were drawn with a one-off Swift script on macOS that follows `tools/make-title-art.ps1`, which needs Windows. The title's words and its new font are the owner's to decide (see below).
- Updated the series conventions file to name *The Lich King* as the fifth game and this one as the sixth.

## What the owner's notes say, checked against The Lich King

**Already true in *The Lich King* (the note describes an earlier state):**

- *"Escape quits at once"*: not so. Esc asks "Forfeit the match and return to the title screen?" on the board and "Exit the game?" on the title screen (`Game/Flow.json`, `Game/Dialog.json`). The Close button on the board still ends the match at once.
- *"A way back to the title"*: forfeit returns to the title.
- *"Several documents are empty templates"*: the Lich King's CHANGELOG, FAQ, known issues, notices, roadmap, troubleshooting, manual and release notes are written; only `docs/lore/README.md`, the owner's file, is empty. This repository's `docs/` are still templates, to be written at the end.
- *"An existing AppData folder is never touched"*: true, but a version stamp (`AppData.version`) is written on unpack, and a mismatch is already named in the load error.
- *"The ultrawide fix"*: *The Lich King* keeps the board's 16:9 shape with no bars when a window is resized or maximized; bars show only in F11 full screen.
- *"Card types"*: Creature, Interrupt, Ritual, Charm and Relic exist (Charm and Relic are refused until they have rules). Rarities exist and are shown on the set icon.
- *"Sort button"*: the sort control exists with keys Name, Color, Cost, Type, Attack, Defense and Rarity.

**Still true (to do in this iteration):**

- No keywords, no Exile zone (a destroyed card goes to the discard pile), no mulligan, and the opening hand is fixed at seven.
- Cards have a cost, attack and defense, and a spell does exactly one thing (damage, defense, heal, draw or Mana). There is no way to say an effect, target or timing in data beyond that.
- Attacks resolve automatically, slot against opposite slot, one at a time; the player cannot pick the target or the blocker.
- The Mana Well starts at 1 and rises by 1 every turn (`manaWellStart`, `manaWellIncrease` in `Rules/Rules.json`); casting spends Mana and combat's end refills it.
- The hand's Color sort compares colour names alphabetically; there is no colour order.
- The pack is named `AppData.pak`, and the engine is not named for the game beyond the assembly.
- There is no save, settings screen, music or controller path to play (the input file has gamepad buttons for skip, quit and confirm only); the board needs a mouse; the computer opponent does not cast interrupts and plays spells simply; only Windows 11 was tried, and only for the quit questions.
- Art is large: `src/AppData` is 151 MB, most of it PNG art for sets and characters.
- The lore is open about the Rats, the Zombies and the Necroforest, and most card names are proposals.

**Not found in the code or data:** "magic types". Nothing in *The Lich King* is called that. It may mean the card types that follow Magic's (Creature, Interrupt, Ritual, Charm, Relic), or the colours; this is an open question for the owner.

**The notes' spellings and names to confirm:** "Lorocana" (the card game is spelled Lorcana), "Queen of Darkness" in the notes' heading against "Queen of the Darkness" in the repository and file names, "gametitle.pak", and "Magic equivilent". The Shovelchick Games intro is a walking-chick animation drawn by code from `Game/SGIntro/SGIntro.json`; the Dungine intro is an image sequence (`Dungine/Dungine-Frames.zip`) with a sound, so a stop-motion ident and a changed intro are both data and art work.

## Decisions and trade-offs

- **Decision:** the project, namespace and assembly are `QueenOfTheDarkness` (the repository's name), and the window title is "Queen of the Darkness". The owner's notes also say "The Queen of Darkness"; if that is the title, the window title, the title image and the files named for the game change.
- **Decision:** the title is "Queen of the Darkness", on three lines (the owner's answer), in the old font until the owner picks the new one.
- **Decision:** all of *The Lich King's* content came across as the baseline (Shagobeth as the player, the Zombies, Rats and Bats, the four sets). Nothing in it is confirmed for this game.
- **Decision:** the version is still 1.0.0.0 in the project file, manifest and `ProjectInfo.cs`; it changes with the first release of this game.
- **Left behind from *The Lich King's* repository:** its README, CHANGELOG, release notes, lore notes (`Carried-Over.md`), making-of chapters 002 to 025, and `.github/workspace`. Chapter 025 of *The Lich King* is the carry-forward list for this iteration.
- **`src/AppData/README.md` came across as it was**, so its chapter numbers (such as 037) mean *The Dragon's* chapters.

## Verification

On macOS (arm64), SDK 11.0.100: `dotnet build` of the solution with 0 warnings and 0 errors; `dotnet test`: 89 of 89 pass. `dotnet publish src/QueenOfTheDarkness.csproj -c Release -r osx-arm64` succeeds (41 MB `QueenOfTheDarkness`, 21 MB `AppData.pak`). Copied alone into an empty folder, the executable ran for ten seconds, unpacked `AppData/` with `AppData.version` reading `1.0.0.0`, and wrote nothing to its log. Not verified: the game on screen (the new three-line title in particular, since it was never seen in the window: Screen Recording was not allowed, so no screenshot could be taken; the Debug build ran for twenty seconds with an empty log), a Windows build or publish, and a `win-x64` publish.

## What's next

A plan for the owner's scope, after the owner decides the open questions: the title, "magic types", the ultrawide, AppData updating, the deck builder and which known limits are in scope.
