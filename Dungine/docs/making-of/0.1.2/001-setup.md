# 001: Setting up from The Wizard

- **Date:** 2026-12-01
- **Status:** Done
- **Area:** tooling, docs, series

## The goal

*The Rogue* is the third game in the series. Before it gets a story of its own, it needs to build and run as *The Wizard* did.

## What we did

The repository began as an untouched copy of the Shovelchick Games repository template. We copied *The Wizard's* engine (`src/`), tests, tools, solution and build files, and all of its `AppData/`, art included. *The Wizard* was only read.

The code is renamed to *The Rogue*: the projects, namespaces, `RogueGame`, the window and error box titles, and the title art, regenerated with `tools/make-title-art.ps1`. The version starts at 0.0.0.0.

`AGENT.md` was replaced with *The Wizard's* version, which carries the series conventions, updated to name this game and the spelling "Shagobeth".

## Decisions and trade-offs

- **All content comes across.** The owner said *The Rogue* builds on *The Wizard's* art, so every actor, mob and boss is here, about 142 MB of data. Copying only what the current match needs was rejected.
- **The game still plays as The Wizard.** Mordenhalden fights the Rats and then the Zombies. This is a working starting point, not *The Rogue's* story.
- **The set keeps its name.** `Set/TheWizard.json` holds the cards made for that game.
- **No lore was carried over.** `docs/lore/` waits for the owner.
- **The other template documents are unchanged,** including the root README and `docs/NOTICES.md`. *The Wizard's* notices list what this game also uses.

## Pictures and attachments

![The first battle, Mordenhalden against the Rats, in a window titled The Rogue](assets/001-setup/first-battle.png)

## Verification

- The solution built with no warnings or errors, and all 34 tests passed.
- Publishing for `win-x64` made `TheRogue.exe` and `AppData.pak`. It gave warning NETSDK1244 about `IncludeAllContentForSelfExtract`, a setting that came from *The Wizard*.
- Run from a new folder holding only those two files, the game unpacked 136 files and showed the "The Rogue" title words. A later fresh run reached the first battle.
- After `AppData/Game.json` was deliberately broken, the next run kept the edited file and showed an error box naming the file and line 3.
- Not checked: sound, the intros frame by frame, playing a battle through, resizing, and platforms other than Windows.

## What's next

*The Rogue's* story, opponents and new mechanics.
