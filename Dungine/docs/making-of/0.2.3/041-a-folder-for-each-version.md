<!-- 261207_code -->
<!-- 261207_documentation -->

# 041: A folder for each version

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** docs

## The goal

Dungine's development iterations stay in this one project for now, so each version needs its own making-of.

## What we did

The owner moved the chapters, index, template and images into `docs/making-of/0.2.3/`. The links that move broke, in the README, changelog, known issues, release notes, lore and two of the moved files, now point into that folder. `CLAUDE.md` and the series conventions say that a chapter goes in its version's folder.

## Decisions and trade-offs

- **Decision:** links go straight to the version's folder. There is no index above the version folders.

## Verification

The 48 moved files were identical to the committed ones before the links were edited. A check of the relative links in the Markdown files found no broken making-of link apart from the template's example image. Documentation only, so nothing was built or tested.

## Update

Later the same day the owner added *The Knight*'s making-of as `docs/making-of/0.1.0/` and asked for a main page. `docs/making-of/README.md` now lists the version folders, which replaces the decision above, and the README's general making-of links go to it.

At the owner's word, the 21 links in `0.1.0/` to *The Knight*'s own files (code, data, tools, lore, manual, changelog and `AGENT.md`) now go to the [TheKnight repository](https://github.com/ShovelchickGames/TheKnight) on its `main` branch. Each target was checked to exist there.

Later still, the owner moved a copy of *The Knight* without its Git folder to `SCG/AlphaBetaVersions/0.1.0-TheKnight/` and asked for the `0.1.0/` links to go there instead. The 21 links are now relative paths to that folder, and each target was checked to exist. They work only where `AlphaBetaVersions` sits beside this repository, so they are broken when the pages are read on GitHub.

Then the owner pushed [AlphaBetaVersions](https://github.com/ShovelchickGames/AlphaBetaVersions) to GitHub, and the same 21 links now go to its `0.1.0-TheKnight/` folder on the `main` branch, which replaces the relative paths above. Each target was checked to exist in that branch.

*The Wizard* followed. Its making-of is `docs/making-of/0.1.1/`, now listed on the main page, and a copy of its tracked files, without Git history, is in `0.1.1-TheWizard/` in AlphaBetaVersions. The three links in `0.1.1/` that were broken (`AGENT.md`, the changelog and a manual screenshot) go to that folder on GitHub. Each target was checked in the local copy; they work online once the copy is pushed.

The copy's own `docs/making-of/` was then removed as a duplicate of `0.1.1/`, and its five links to it now go to the `0.1.1/` folder on Dungine's `development` branch.

*The Rogue* followed the same way: its making-of is `docs/making-of/0.1.2/`, and a copy of its other tracked files is in `0.1.2-TheRogue/` in AlphaBetaVersions. The owner had removed the old game repositories from GitHub by then, so the links to those repositories in this chapter no longer work, and *The Rogue*'s history is in its local folder and a local Git bundle.

*The Dragon* followed: its making-of is `docs/making-of/0.1.3/`, and a copy of its other tracked files is in `0.1.3-TheDragon/` in AlphaBetaVersions. Its history is in its local folder and a local Git bundle.

*The Lich King* followed: its making-of is `docs/making-of/0.1.4/`, and a copy of its other tracked files is in `0.1.4-TheLichKing/` in AlphaBetaVersions. Its history is also saved in a local Git bundle.

*Queen of the Darkness* followed: its making-of is `docs/making-of/0.2.0/`, and a copy of its other tracked files is in `0.2.0-QueenOfTheDarkness/` in AlphaBetaVersions. Its history is also saved in a local Git bundle.

*TheLight* followed: its making-of is `docs/making-of/0.2.1/`, and a copy of its other tracked files is in `0.2.1-TheLight/` in AlphaBetaVersions. Its history is also saved in a local Git bundle.

Last came *The Vampire and his Dog*, filed as 0.2.2 at the owner's word although its iteration closed as version 0.2.3.0. Chapters 001 to 027 moved from this folder to `docs/making-of/0.2.2/`, so `0.2.3/` now starts at chapter 028. A copy of the repository's final tracked files, whose version reads 0.2.4.0, is in `0.2.2-TheVampireAndHisDog/` in AlphaBetaVersions, and its history is also saved in a local Git bundle.
