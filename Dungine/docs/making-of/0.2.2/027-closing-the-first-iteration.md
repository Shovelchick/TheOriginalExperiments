<!-- 261207_code -->
<!-- 261207_documentation -->

# 027: Closing the first iteration

- **Date:** 2026-12-07
- **Status:** Done, except the checks listed under Verification
- **Area:** docs

## The goal

The owner closed this development iteration at version 0.2.3 and named the next one "Dungine: Aragorn" (version 0.2.4). Every document had to describe what the iteration made, and the next iteration had to be set up.

## What we did

- **Version.** The version was 0.1.0.0 until earlier the same day, when the owner asked for 0.2.3. The conventions say the version lives in three files; the first change missed `src/app.manifest`, so it is now 0.2.3.0 in `src/TheVampireAndHisDog.csproj`, `src/app.manifest` and `src/ProjectInfo.cs`.
- **Changelog** rewritten for the whole iteration, grouped as Added, Changed and Removed (it had grown a long "Added later" list), with a new, empty section on top for version 0.2.4, Dungine: Aragorn.
- **Release notes:** `docs/rn/rn0.1.md` is now `docs/rn/rn0.2.md` (the notes are named for the major and minor numbers) with a section for 0.2.3.0 and a stub for 0.2.4.
- **README, manual, FAQ, troubleshooting, known issues and roadmap** describe the dungeon, Design Mode and the map editor (the manual has a new section for it), what does nothing yet, and what is unchecked on screen; the roadmap has a section for the next iteration.
- **Lore:** a new `docs/lore/Dungeon.md` for the Undercroft with the status of each item, a row for it in `Carried-Over.md` and the lore index. **Notices** now say where the floor layouts come from and that their source and terms need the owner's confirmation.
- **Making-of index** tidied: a stray `\n` and a blank line that broke its table are gone, the rows are in number order, and a note explains why four numbers (010, 021, 022 and 023) were used twice. No chapter was renumbered.
- **Conventions** (`agents/Dungine-Series-Conventions.md`) say the first iteration closed at 0.2.3.0 on 2026-12-07.
- The documentation stamps of the files changed are 261207.

## Decisions and trade-offs

- **Decision:** the closed iteration keeps the version 0.2.3.0, and the next is started in the docs only; no code or project file says 0.2.4 until the owner starts work on it.
- **Decision:** I did not rename or edit the earlier chapters, even where later work made them out of date (for example 013 and 014 say the well opens the editor; chapter 024 replaced that). The chapters are a diary.
- **Open:** whether the "What carries forward" chapter the conventions ask for belongs at the end of the game rather than of an iteration; none was written.

## Verification

Documents only, apart from the manifest's version. The build and tests were run after the last code change (0.2.3.0 in the project file) with no warnings and 296 tests passing, and again after the manifest change (see the report). The links in the documents were not checked by a tool.

## What's next

Dungine: Aragorn, version 0.2.4, at the owner's word.
