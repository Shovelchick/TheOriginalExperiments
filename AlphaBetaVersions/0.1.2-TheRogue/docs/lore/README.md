# The Rogue: Lore

World-building for *The Rogue*, game 3 in the series after *The Knight* and *The Wizard*. Every entry is marked **Canon**, **Proposed**, **Open** or **Superseded**. Only what the owner has said is Canon. Anything else is a proposal for the owner to approve or change.

## Canon decision log

| Date | Decision | Status |
| --- | --- | --- |
| 2026-12-01 | The game has six colors: Purple, Red, White, Blue, Green and Colorless, set out in the owner's Color Identity PDF. | Canon |
| 2026-12-01 | Sir Roderick (the Knight) is White. | Canon |
| 2026-12-01 | The Wizard is Blue. | Canon |
| 2026-12-01 | The Rogue is Green. | Canon |
| 2026-12-01 | The Rats are Purple. | Canon |
| 2026-12-01 | The Zombies are Purple. | Canon |

## Colors

Names and themes are from the owner's Color Identity PDF (`design/ColorIdentitySystem.pdf` in the project library). Only the parts of it used in the game so far are listed here.

| Color | Theme | Status |
| --- | --- | --- |
| White | Harmony: healing, damage prevention, shields, protecting allies, groups of small creatures. Weak at card draw and direct damage. | Canon |
| Blue | Ascendancy: drawing and filtering cards, interrupting, bouncing, disabling for a time. Fragile creatures, little healing. | Canon |
| Green | Vitality: ramp, big creatures, lasting buffs, regeneration. Weak early, little direct damage outside combat. | Canon |
| Purple | In the PDF, with the Siphon (drain) mechanic. | Canon |
| Red | In the PDF, with the Blitz (haste) and Breach (trample) mechanics. | Canon |
| Colorless | In the PDF. | Canon |

The mechanics named in the PDF (Guardian, Formation, Forecast, Interrupt, Stasis, Evolve, Regenerate and the rest) are not in the game yet. They were set aside for a later round.

## Heroes

| Hero | Color | Status |
| --- | --- | --- |
| Sir Roderick, the hero of *The Knight* | White | Canon |
| Mordenhalden, the Wizard | Blue | Canon |
| The Rogue | Green | Canon |

**Tamora is the Rogue.** *Proposed.* Her data file, `src/AppData/Actor/Tamora/Tamora.json`, calls her a rogue, and the owner added it. The owner has not yet said she is the Rogue, and her deck is on hold, so she has no cards.

The other characters, their descriptions and their stories are in `src/AppData/Actor/` and `src/AppData/Mob/`, carried over from the earlier games. They are the owner's writing, kept as they are. Their status here is **Open**: nothing in them has been confirmed as Canon for *The Rogue*.

## Mobs

| Mob | Color | Status |
| --- | --- | --- |
| Rats | Purple | Canon |
| Zombies | Purple | Canon |

Each mob owns its cards in its own file, `Mob/Rats/Rats.json` and `Mob/Zombies/Zombies.json`. The card names there come from *The Wizard* and are the owner's; their status here is **Open**. The creature types shown on the cards ("Rat", "Zombie") were added for the colored frames and are **Proposed**.

## Cards

The 150 cards of `src/AppData/Set/Alpha00.json` are 50 each of White, Blue and Green. The card names, such as Candle Acolyte, Mist Wisp, Oak Bear and The World Tree, and the way each color's cards look are design proposals and have no story behind them. They are **Proposed**. The set is called Alpha00 by the owner (**Canon**).

## Open questions

- Is Tamora the Rogue, and what is her deck?
- Which characters and mobs does the story keep from the earlier games?
- What are Red's and Purple's heroes, if they have any?
- Do the keyword mechanics from the PDF come back, and in which colors?
