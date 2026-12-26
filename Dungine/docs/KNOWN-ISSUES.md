<!-- 261206_code -->
<!-- 261207_documentation -->

# Dungine: Known issues

Last updated 2026-12-07 (Dungine 0.3.0, in development).

## Seen only in captured frames

On 2026-12-07 the assistant looked at the signs, signposts, torches, the editor's colours and legend, the Design Mode corner and the CLOSE button, in frames captured from the running game on a scratch floor ([chapter 038](making-of/0.2.3/038-the-on-screen-pass.md)). The owner has not yet judged them by eye. Not tried at all: a real mouse wheel or trackpad on the floor list, and how the flicker looks in motion (only still frames were compared).

The doorways, the turned side-wall torches and the signs with their wood kept clear of the words ([chapter 039](making-of/0.2.3/039-real-doors.md)) have been seen only the same way.

Left as they are by the owner for now: in the editor, long legend labels are drawn smaller than short ones, one-way door arrows are small, and a torch on the same side as a sign is drawn over it.

## Dungeon

- **Most cells do nothing in the crawler.** Floors can hold hidden doors, seals, keys, turn directions, combats, special events, warps, pits and chutes, and the editor sets and saves them, but the crawler uses only walls, doors, one-way doors, stairs, messages and torches. Hidden doors act and look like ordinary doors, and in the view a one-way door looks like a two-way one from both sides.
- **Torchlight is approximate.** Each wall, floor and ceiling of a cell has one brightness, so the light changes in steps. A torch shows only on a side that is a wall.
- **A published game outside the source tree keeps its floors to itself**, in the `AppData/` folder it unpacked, which a later version does not refresh.
- **Floor files left in a build's `AppData/` are no longer read** when there is a source tree; the source's floors are.
- **Coming back from the editor** makes a new dungeon screen on the same floor and square: the message log starts empty again.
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
