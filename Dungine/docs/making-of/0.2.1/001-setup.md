<!-- 261205_code -->
<!-- 261205_documentation -->

# 001: Setting up from Queen of the Darkness

- **Date:** 2026-12-05
- **Status:** Done, except the checks listed under Verification
- **Area:** tooling

## The goal

Start *TheLight*, game 7 in the series, from *Queen of the Darkness* 1.0.0.0, so that the project carries that game's engine, card sets in `AppData`, keywords, Magic-style combat, Collection screen and the Shovelchick Games to Powered by Dungine intro, under the new name. No new feature is started.

## What we did

- Copied *Queen of the Darkness*'s tracked files (so no `bin/`, `obj/` or untracked files): repo-wide files, `src/` with `AppData/`, `tests/`, `tools/`, the series conventions, `Mob-Colors.md`, and the making-of README and template. *Queen of the Darkness* was only read. Files that already existed here (`LICENSE`, `.gitignore`, `agents/`, the `docs/` templates) were kept, except `AGENT.md`, which is replaced by *Queen of the Darkness*'s version (it adds the conventions row and fixes two broken links).
- Renamed the project: `TheLight.slnx`, `src/TheLight.csproj`, namespace and assembly `TheLight`, `TheLightGame`, `TheLight.Tests`, lock files, the application-data folder name in `PlayerPreferences`, the window title in `Game/Game.json`, and `ProjectInfo.cs`.
- Version set to 0.1.0.0 in the project file, manifest and `ProjectInfo.cs`.
- Title screen: "THE" and "LIGHT" (`The.png`, `Light.png`) replace the three-line Queen of the Darkness words, under VEIL / LOOM. Made with a one-off Python (Pillow) script that follows `tools/make-title-art.ps1`'s sizing (same font, LIGHT at DARKNESS's size); `TitleScreen.json` and `TitleScreenArt.json` list the new words.
- Docs: README, changelog, FAQ, known issues, notices, roadmap, troubleshooting, manual and release-note template are TheLight templates; `docs/lore/Carried-Over.md` lists what carries over; the repo logo was only renamed.

## Decisions and trade-offs

- **Decision:** the title is "THE" over "LIGHT" (my choice; the name is written TheLight). A single word or other font is the owner's call.
- **Decision:** version 0.1.0.0 for development, not 1.0.0.0.
- **Left as it was:** Dronningen, the opponents and card content are Queen of the Darkness's, as placeholders. Keyword names and rules, Everwoven/Vielloom lore and the many-genre scope are unchanged.
- *Queen of the Darkness*'s notes said the next game was *TheMonk*; the owner chose *TheLight*.

## Verification

Only text and file checks were made, on a Linux shell without the .NET SDK: a search for remaining `QueenOfTheDarkness` names, and the new title images were produced. **Not run:** `dotnet build`, `dotnet test`, a publish. **Not seen on screen:** the title screen with the new words, the studio logo and Powered by Dungine intro, the Collection screen, or the board.

## Pictures and attachments

None.

## What's next

Build and run on the owner's machine, look at the title screen, then the owner's next item.
