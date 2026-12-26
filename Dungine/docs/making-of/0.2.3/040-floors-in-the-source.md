# 040: Floors in the source

- **Date:** 2026-12-07
- **Status:** Done; not yet used by the owner
- **Area:** tooling, data

## The goal

The editor saved floors beside the built game, so an edited floor was not part of the project until it was copied there by hand, and a publish packed the source's floors, not the edited ones.

## What we did

`GameData` looks for a `bin` folder above the AppData it reads with the project file beside it. Finding one, it knows the project's own AppData, and `KeepInSource` makes the files of a folder come from and go to there. The dungeon and the editor ask for that for the floors folder. Everything else is still read from the build's copy. The editor says where a save went, and says on opening when there is no source.

## Decisions and trade-offs

- **Decision:** one copy, not two kept in step. Writing to both would leave two files that can disagree; with one, what is saved is what is played.
- **Decision:** a publish inside the source tree counts as having a source, so floors edited there are not stranded in `publish/AppData`.
- **Decision:** nothing is moved over by itself. An automatic copy from a build's folder would bring back floors removed in the editor. The one floor there was, a blank floor 1, was copied into `src/AppData` by hand.
- The pack now leaves out `.bak`, `.saving` and `.DS_Store` files.

## Verification

The build had no warnings and the tests passed, with new ones that save, insert and remove floors in a made-up source tree. The real build and publish folders were checked to resolve to `src/AppData`, and a publish to a scratch folder packed `Floor01.json` and no backup files. The running editor, inside a scratch source tree, made the blank floor and saved an edit there and showed "SAVED Floor01.json TO SOURCE".

## What's next

The owner's next items.
