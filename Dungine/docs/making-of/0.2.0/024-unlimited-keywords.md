<!-- 261204_code -->
<!-- 261204_documentation -->

# 024: Keywords from the 2ED file onto the Unlimited cards

- **Date:** 2026-12-04
- **Status:** Partly done: the keywords the engine performs are in; the rest wait for Stage B
- **Area:** data

## The goal

The owner asked to go through `AppData/tmp/2ED.json` and apply each card's keywords to the matching card in `Set/Unlimited/Unlimited.json`.

## How the cards were paired

Unlimited's cards have new names, so they cannot be paired by name. All 92 creatures of the 2ED file were grouped by colour, mana value, power/toughness and rarity, and the groups match Unlimited's 92 creatures one for one (a `*` power or a 0 toughness was matched by the group left over, which is unambiguous). Keywords map: Banding to Formation, First strike to Quickstrike, Flying to Aerial, Protection from a colour to Ward (black is Purple), Trample to Overrun, Regenerate to Revive (cost from the card's text), Vigilance to Alert, Defender to Guardian, Reach to Intercept, Haste to Swift.

## What was applied

The loader refuses a keyword the engine does not perform yet (`which the game does not do yet`), so only Overrun, Ward, Revive and Swift went in now, on 14 cards. A card name is one card in every set, so the same 14 keyword lists are on the same-named cards in Alpha and Beta too, or the game would stop with a reprint error.

The full pairing, including the keywords waiting for Stage B, is below.

| Unlimited card | 2ED card | Keywords (all) |
|---|---|---|
| Lantern Templar | Benalish Hero | Formation |
| Warded Steward | Serra Angel | Aerial, Alert |
| Bannered Sentry | Wall of Swords | Aerial, Guardian |
| Ivory Sentry | White Knight | Quickstrike, Ward Purple |
| Mirrored Harpooner | Air Elemental | Aerial |
| Drifting Skiff | Mahamoti Djinn | Aerial |
| Glimmering Skiff | Phantasmal Forces | Aerial |
| Murmuring Cartographer | Phantom Monster | Aerial |
| Lagoon Cartographer | Wall of Air | Aerial, Guardian |
| Briny Corsair | Wall of Water | Guardian |
| Barrow Cultist | Black Knight | Quickstrike, Ward White |
| Midnight Carrion | Drudge Skeletons | Revive 1 |
| Nether Phantom | Hypnotic Specter | Aerial |
| Nether Scribe | Lord of the Pit | Aerial, Overrun |
| Bleak Hollowman | Nether Shadow | Swift |
| Ashen Gravedigger | Nightmare | Aerial |
| Rotbound Cultist | Sengir Vampire | Aerial |
| Nether Warlock | Wall of Bone | Revive 1, Guardian |
| Cursed Crypt-Keeper | Will-o'-the-Wisp | Aerial, Revive 1 |
| Murk Gravedigger | Zombie Master | Revive 1 |
| Charred Imp | Dragon Whelp | Aerial |
| Smoldering Smith | Roc of Kher Ridges | Aerial |
| Blistering Rampager | Shivan Dragon | Aerial |
| Wild Rampager | Two-Headed Giant of Foriys | Overrun |
| Coal Firebrand | Uthden Troll | Revive 1 |
| Wild Sapper | Wall of Fire | Guardian |
| Scarred Warlord | Wall of Stone | Guardian |
| Dappled Foxling | Birds of Paradise | Aerial |
| Barkskin Foxling | Cockatrice | Aerial |
| Glade Panther | Elvish Archers | Quickstrike |
| Sprouting Wisp | Force of Nature | Overrun |
| Bramble Grazer | Giant Spider | Intercept |
| Antlered Panther | Timber Wolves | Formation |
| Loamy Treant | Wall of Brambles | Revive 1, Guardian |
| Thorned Matron | Wall of Ice | Guardian |
| Burl Colossus | Wall of Wood | Guardian |
| Hollowtree Thistle | War Mammoth | Overrun |
| Spindle Drone | Living Wall | Revive 1, Guardian |

## Flagged, not guessed

- **Three groups cannot be paired:** Mesa Pegasus (Formation, Aerial) or Samite Healer (none) are Stalwart Paladin and Gilded Almoner; Granite Gargoyle (Aerial), Sedge Troll (Revive 1) and Goblin King (none) are Tempered Sapper, Volcanic Firebrand and Brazen Imp; Scryb Sprites (Aerial), Shanodin Dryads (Forestwalk) and Llanowar Elves (none) are Fernbound Basilisk, Rooted Dryad and Briar Stalker. Those cards have no keywords until the owner says which is which.
- **Scavenging Ghoul** (Ashen Banshee) regenerates by removing a corpse counter, not by paying mana, so Revive has no cost to give it.
- **A coloured Revive cost** (`{B}`, `{R}`, `{G}`) is written as plain cost 1; Revive has no colour.
- **No match in the game:** Landwalk, Swampwalk and Forestwalk (Bog Wraith, Shanodin Dryads), Heal (Drudge Skeletons, Wall of Bone, Will-o'-the-Wisp, Regeneration), and Enchant (42 auras). Death Ward and Regeneration (an instant and an aura) give Regenerate, but only creatures have keywords. No 2ED card has a Lifedrain counterpart.

## Verification

Build clean and 109 tests pass with the data. **Not verified:** which of the ambiguous pairings is right (waiting on the owner).
