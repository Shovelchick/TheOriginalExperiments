# TheLight: Known issues

Last updated 2026-12-06 (version 0.1.0.0). Most of the town and audio work was checked by reading data, running tests and inspecting published builds, not by looking at a running window or listening; where that is the only check, it is listed here.

## Gameplay

- **The town does not lead to a match.** Play opens the town, and `Game/Flow.json` ends there. See the [manual](man/README.md#the-card-game) for how to point the flow at the board.
- Deckbuilder and Settings buttons do nothing.
- The six colour circles beside the player's counters stay dim: nothing lights them yet.
- Rarity has no card data yet, so sorting the hand by rarity changes nothing.
- The Charm and Relic card types have no rules; no card may use them. The older open rules (Exile, Mulligan) are still open.

## Town

- Live rendering was not checked for most of the town work: the weather, seasons, winter lights, snow, sunshafts, fog, emblems and hover tooltips. Expect the sizes, speeds and brightness to need tuning.
- Debug mode needs a `debug.mode` file that a build never creates (see the [manual](man/README.md#debug-mode)). Local Debug and Release folders each read their own copy.
- The sandbox that built some chapters could not start a graphics device, so the town's click targets and window resizing were not exercised.
- The squirrels added in chapter 054 were later removed.

## Voices

- Nobody has listened to the voices as they stand. The settings were chosen by reasoning and measurement, not by ear.
- Numbers and abbreviations are silent in the formant voice, and diphthongs are two short sounds rather than a glide.
- Characters speak only when their portrait is clicked on the board; the town's people do not speak.

## Platform

- Built and tested on macOS arm64. The project targets Windows too, but no Windows build or run was made in this iteration.
