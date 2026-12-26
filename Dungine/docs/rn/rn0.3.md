<!-- 261207_code -->
<!-- 261207_documentation -->

# Dungine: Version 0.3 release notes

The story is in the making-of ([0.3.0](../making-of/0.3.0/README.md), and [0.2.3](../making-of/0.2.3/README.md) for the work before it); the list of changes is in the [changelog](../CHANGELOG.md).

## Version 0.3.0.0 (in development)

Started 2026-12-07 in the `Dungine-0.2.3` repository from a copy of *TheVampireAndHisDog*; it was numbered 0.2.3.0 at first and became 0.3.0.0. The title screen now reads "Dungine v0.3.0" in the standard font, and the title bar "Dungine 0.3.0". The map editor opens in a 1440×920 window of fixed size. Elevators are gone, and so are the ten old floors; a blank 24×24 floor 1 is made when the dungeon starts without one, and no floor can be larger than that. Walls now block torchlight, and Darkness cells show only what torches light. The title screen's buttons are in the standard font, and the editor's floor list scrolls. An on-screen pass fixed a torch drawn over a sign's words, outside walls that could not be seen in the editor and the cramped LIGHT SOURCE boxes. Doors now look like doors, side-wall torches face the party, and signs keep their wood's gaps clear of the words. The editor now saves floors to `src/AppData/` when the game runs inside the source tree. More is in the [roadmap](../ROADMAP.md). These notes grow as the iteration goes on.
