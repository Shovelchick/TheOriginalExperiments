<!-- 261207_code -->
<!-- 261207_documentation -->

# 001: Version 0.3.0

- **Date:** 2026-12-07
- **Status:** Done
- **Area:** project, docs

## The goal

The owner asked for Dungine's version to become 0.3.0, and then said that from here on the project is named Dungine and its iterations go by version number.

The story so far: [*The Vampire and his Dog*](../0.2.2/README.md) closed its first iteration as 0.2.3.0, and the work continued as [*Dungine: Aragorn*](../0.2.3/README.md), which this version number takes over.

## What we did

The version is 0.3.0.0 in the project file, the manifest and `ProjectInfo.cs`. The title screen reads "Dungine v0.3.0" and the title bar "Dungine 0.3.0". The documents that give the current version follow, and Aragorn's release notes moved to [`rn0.3.md`](../../rn/rn0.3.md).

## Decisions and trade-offs

- **Decision:** the project is Dungine, and an iteration is named by its version number only, with no codename. Earlier chapters, changelog entries and release notes keep the names they were written with.
- **Decision:** this version has its own making-of folder, with chapters numbered from 001. Aragorn's chapters stay in `0.2.3/`.

## Verification

The solution built with no warnings and all 314 tests passed (macOS). The game was started; its screen was not checked by eye.

## What's next

[The code takes the name too](002-the-code-is-named-dungine.md).
