<!-- 261205_documentation -->

# Queen of the Darkness: Roadmap

*Queen of the Darkness* is finished at version 1.0.0.0 (2026-12-05). The owner has named the next game in the series, *TheMonk*, and it has not been started. The lists below are ideas for this game or later ones, not promises.

## Owner's plans, not yet set

- **The next game: *TheMonk*.** Its story, characters and mechanics are for the owner to set.
- **The Mana Well** may change. The owner has not said how.
- **Exile and Mulligan** are planned as rules.
- **Sorting the hand by colour order.**
- **Effects, targets and timing in data.** Card effects, what they can target and when they happen are to move into `AppData`.
- **The intros.** A stop-motion style for the studio logo, and what to do with the Dungine splash.
- **A new title font.** The title's words are images for now.
- **Renaming the pack** to the game's title.
- **A card-testing method for the Unlimited set,** to be agreed with Donn.
- **Revive:** whether its cost is paid by a prompt or automatically (see [Known issues](KNOWN-ISSUES.md)).

## Game

- Settle the keyword questions in [Known issues](KNOWN-ISSUES.md): Overrun's wording, Revive's cost and Formation's band rule.
- Pair the three uncertain Unlimited keyword groups and the uncertain spells, once the owner says which cards match.
- Give Start, Draw, Mana, Secondary and Cleanup steps of their own, so the phase strip is more than a display.
- Give the computer opponent interrupts to cast.
- Set the rules for Charm and Relic, the two permanent card types.
- Give the destroyed count a mechanic, or remove it.
- Give Epic a card, and give the other sets rarities.
- Art for The Rogue's and The Dragon's sets, and for the mobs' cards.
- Replace the placeholder set icons.

## Engineering

- Check the game on screen and on Windows, and publish and play a copy from a fresh folder on each platform.
- Add continuous integration, with `ContinuousIntegrationBuild` and the committed lock files.
- Move the turn's shape and attack order into `Rules.json` once the mechanics are settled.

See also [Known issues](KNOWN-ISSUES.md) and [What carries forward](https://github.com/ShovelchickGames/Dungine/blob/development/docs/making-of/0.2.0/035-what-carries-forward.md).
