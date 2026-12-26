<!-- 261206_code -->
<!-- 261207_documentation -->

# The Making of Dungine: Aragorn

A running, human-readable story of how the game gets built: what we decided, what we tried, what broke, and why things look the way they do. It is not a changelog (see [CHANGELOG](../../CHANGELOG.md) for releases) and not a raw commit log. Think of it as a developer diary you could hand to a curious player.

*Dungine: Aragorn* starts from *The Vampire and his Dog*. The story up to that point, chapters 001 to 027, is in [0.2.2](../0.2.2/README.md). The story continues in [0.3.0](../0.3.0/README.md).

## How to write a chapter

- One numbered, dated chapter for each meaningful step. Numbers are never reused or renumbered.
- Start from [`_TEMPLATE.md`](_TEMPLATE.md), and be honest about what was verified and what was not.
- Put images or attachments in `assets/<chapter>/`, such as `assets/028-aragorn-starts/`.
- Add the chapter to the table below.
- Changes made with another AI tool are the owner's; record them in a chapter credited to that tool.

## Chapters

Numbering continues from 0.2.2. It ends at chapter 041.

| # | Date | Chapter | Summary |
| --- | --- | --- | --- |
| 028 | 2026-12-07 | [Dungine: Aragorn starts](028-aragorn-starts.md) | The iteration begins in its own repository at 0.2.3.0; walls stop torchlight and torches light Darkness cells. |
| 029 | 2026-12-07 | [The title screen says Dungine 0.2.3](029-title-screen.md) | The title words are replaced by "Dungine" and "0.2.3". |
| 030 | 2026-12-07 | [No more elevators](030-no-more-elevators.md) | The elevator cells become ordinary floor and the cell kind is removed. |
| 031 | 2026-12-07 | [A plain title](031-plain-title.md) | The title screen is one centred line, "Dungine v0.2.3", in the standard font. |
| 032 | 2026-12-07 | [A blank first floor](032-a-blank-first-floor.md) | A blank 32×32 floor 1 is made when the dungeon starts without one. |
| 033 | 2026-12-07 | [The editor's window](033-the-editors-window.md) | The map editor opens in a 1440×920 window and gives it back on closing. |
| 034 | 2026-12-07 | [A fixed editor window](034-a-fixed-editor-window.md) | The editor's window cannot be resized or made full screen. |
| 035 | 2026-12-07 | [Floors up to 24×24](035-floors-up-to-24.md) | A floor can be at most 24×24; the editor grid and the blank floor follow. |
| 036 | 2026-12-07 | [Buttons in the standard font](036-standard-font-buttons.md) | The title screen's menu buttons use the standard UI font. |
| 037 | 2026-12-07 | [A scrolling floor list](037-a-scrolling-floor-list.md) | The editor's floor list scrolls by wheel or bar, and its floor names can be read. |
| 038 | 2026-12-07 | [The on-screen pass](038-the-on-screen-pass.md) | Signs make room for torches, the editor shows outside walls, and LIGHT SOURCE can be read. |
| 039 | 2026-12-07 | [Real doors](039-real-doors.md) | Doors are plank doors in stone arches, side torches face the party, and sign seams keep off the words. |
| 040 | 2026-12-07 | [Floors in the source](040-floors-in-the-source.md) | Inside the source tree, the dungeon and the editor read and write the floors in `src/AppData`. |
| 041 | 2026-12-07 | [A folder for each version](041-a-folder-for-each-version.md) | The making-of moves into `docs/making-of/0.2.3/`, and its links follow. |
