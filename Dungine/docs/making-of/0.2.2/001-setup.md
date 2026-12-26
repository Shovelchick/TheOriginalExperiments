<!-- 261206_code -->
<!-- 261206_documentation -->

# 001: Setting up from TheLight

- **Date:** 2026-12-06
- **Status:** Done, except the checks listed under Verification
- **Area:** tooling

## The goal

Start *The Vampire and his Dog*, game 8 in the series, from *TheLight* 0.1.0.0, so that the project carries that game's engine, card sets in `AppData`, keywords, Magic-style combat, Collection screen, the Shovelchick Games to Powered by Dungine intro, the title screen buttons (PLAY, DECKBUILDER, COLLECTION, SETTINGS, QUIT), the confirm-to-quit and forfeit-on-close questions, and the babble and formant voice engines with `Voices.json`, under the new name. No new feature is started.

## What we did

- Read `AGENT.md`, `CLAUDE.md`, the series conventions, *TheLight*'s `docs/lore/Carried-Over.md` and its chapter 063 ("What carries forward") first.
- Copied *TheLight*'s committed files at `cd76cfc` (so no `bin/`, `obj/` or untracked files): repo-wide files, `src/` with `AppData/`, `tests/`, `tools/`, `Mob-Colors.md`, `Town.md`, `Voices.md` and the making-of template. *TheLight* was only read. Files that already existed here were kept as they were: `LICENSE`, `.gitignore`, `AGENT.md`, `AGENTS.md`, `agents/` and the workspace file (the owner's own uncommitted changes, which match *TheLight*'s). Left behind: *TheLight*'s 63 chapters, its 0.1 release notes, its `generated_images/` folder and its logo.
- Renamed the project: `TheVampireAndHisDog.slnx`, `src/TheVampireAndHisDog.csproj`, namespace and assembly `TheVampireAndHisDog`, `TheVampireAndHisDogGame`, `TheVampireAndHisDog.Tests`, the lock files, `ProjectInfo.cs` (its address now points to the `ShovelchickGames/TheVampireAndHisDog` repository), the window title in `Game/Game.json` ("The Vampire and his Dog") and its `preferencesFolder` (`TheVampireAndHisDog`). Only the whole word `TheLight` was replaced, so Lady Light and the code's lights are untouched. The `_code` stamp of each renamed C# file is now 261206.
- Version stays 0.1.0.0 in the project file, manifest and `ProjectInfo.cs`.
- Title screen: "THE" / "VAMPIRE" / "AND HIS DOG" under VEIL / LOOM. `Vampire.png` and `AndHisDog.png` replace `Light.png`; `The.png` is *TheLight*'s, unchanged. They were made with a one-off Python (Pillow) script that follows `tools/make-title-art.ps1`'s sizing (the same Filigree font, VAMPIRE at the reference size, AND HIS DOG at 0.6 of it). `TitleScreen.json` and `TitleScreenArt.json` list the new words, so the PowerShell script makes the same words on Windows.
- Docs: the README, `CLAUDE.md`, changelog, FAQ, known issues, notices, roadmap, troubleshooting, manual, both release-note files (`rnX.Y.md` and a started `rn0.1.md`), the lore README and `Carried-Over.md`, and this making-of are now *The Vampire and his Dog*'s. The repository logo was only renamed (it is still the template's image).
- The series conventions file now says this is the eighth game.

## Decisions and trade-offs

- **Decision:** everything else in *TheLight*'s `AppData` came across, including the town, Lady Light as the player and the Zombies, Rats and Bats, as placeholders, so the game still runs as it did. Play still opens *TheLight*'s town. Whether this game keeps the town is the owner's call (it is Open in `Carried-Over.md`).
- **Decision:** the title is three lines, "THE" over "VAMPIRE" over "AND HIS DOG" (my choice). Another split or font is the owner's call.
- **Decision:** version 0.1.0.0 for development, as *TheLight* did.
- **Decision:** the renamed C# files get today's `_code` stamp, because the conventions say a code change sets it; *TheLight*'s own setup had not done that.
- **Left as it was:** keyword names and rules, Everwoven and Vielloom lore, the many-genre scope, Shards, and every engine behaviour. The `QOTD_DIAGNOSTICS` setting keeps its old name because it is engine code.

## Pictures and attachments

A mock of the title words, made outside the game by repeating the title screen's layout arithmetic at 1000×700 (no buttons): ![Title words mock](assets/001-setup/title-words-mock.png)

## Verification

Only text and file checks were made, in a Linux shell without the .NET SDK: a search for any remaining `TheLight` name in `src/`, `tests/`, `tools/` and the solution (none), JSON files parsed after editing, and the title images were produced and laid out in the mock above. **Not run:** `dotnet build`, `dotnet test`, a publish. **Not seen on screen:** the title screen with the new words and its buttons, the studio logo and Powered by Dungine intro, the quit and forfeit questions, the Collection screen, the town or the board. Not heard: the voices. Nothing was committed.

## What's next

Build and run on the owner's machine, look at the title screen, then the owner's next item.
