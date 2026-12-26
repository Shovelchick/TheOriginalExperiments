<!-- 261206_code -->
<!-- 261207_documentation -->

# The Vampire and his Dog: Known issues

Last updated 2026-12-07 (version 0.2.3.0, the first iteration closed).

## Not checked on screen

On 2026-12-07 the build had no warnings and all 296 tests passed, but the assistant that wrote the latest work has not seen the game running. These were built from numbers and tests, and nobody has confirmed them on screen:

- The look of the torches, their flicker (speed and how natural it is) and the strength of the warm light they cast; the look of the worn wooden signs and whether the writing reads well.
- The Dungeon Crawler Map Editor's newest parts: opening it from the dungeon's corner, the CLOSE button, the LIGHT SOURCE row of tick boxes, the small torches on its cells, and the floor list and legend.
- The new title words ("THE / VAMPIRE / AND HIS DOG").

## Dungeon

- **Most cells do nothing in the crawler.** Floors can hold hidden doors, seals, keys, turn directions, combats, special events, warps, pits, chutes and elevators, and the editor sets and saves them, but the crawler uses only walls, doors, one-way doors, stairs, messages and torches. Hidden doors act as ordinary doors.
- **Torchlight is approximate.** It is worked out for each whole wall, so a wall on the far side of a torch's wall is lit as if the light came through, and the dark floor cells are not lit. A torch shows only on a side that is a wall.
- **The editor saves to the runtime `AppData/` folder only** (for a published build, `publish/AppData`), not to `src/AppData/`. Copy an edited floor back to `src/AppData/DungeonCrawler/DungeonMap/` to keep it.
- **The floor list holds about twelve floors** and does not scroll.
- **Coming back from the editor** makes a new dungeon screen on the same floor and square: the message log starts empty again.
- **The elevator** is no longer an option in the editor, but every floor still has elevator cells.
- The dungeon is a basic interface: nothing to find, fight or open, no map outside debug mode and no saving of where the party is. The party boxes show portraits and names only.

## Carried over from TheLight

- **New Game opens TheLight's town**, and the town does not lead to a match. The town, its people and the Zombies, Rats and Bats are *TheLight*'s, kept as placeholders.
- Count Vorhees, the player, has no voice or lines yet, so clicking his portrait on the board says nothing.
- Load Game and Settings buttons do nothing. There is no saving yet, so there is nothing to load.
- The six colour circles beside the player's counters stay dim: nothing lights them yet.
- The Charm and Relic card types have no rules; no card may use them. Exile and Mulligan are still open.
- Nobody has listened to the voices as they stand; they were set by reasoning and measurement, not by ear.
- *TheLight*'s list of town rendering that was never checked live still applies; see its `docs/KNOWN-ISSUES.md`.

## Platform

- *TheLight* was built and tested on macOS arm64. The project targets Windows too, but no Windows build has been made.
