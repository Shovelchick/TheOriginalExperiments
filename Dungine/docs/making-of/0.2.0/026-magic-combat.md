<!-- 261204_code -->
<!-- 261204_documentation -->

# 026: Combat follows Magic; Quickstrike, Alert and Formation work

- **Date:** 2026-12-04
- **Status:** Done in code, data and tests; not yet checked on screen; expect to tweak
- **Area:** code and data

## The goal

The owner approved changing battles to match Magic ("we'll tweak things later") so that the last three keywords could work, and asked for them to be switched on for their waiting cards.

## What changed in combat

Two new rules in `Rules/Rules.json`, both on, each able to be switched off:

- `blockersFightBack`: the creature opposite deals its damage to the attacker too, at the same time. Either can be destroyed (and a creature with Revive can be kept). Lifedrain works for the blocker as well.
- `attackingTaps`: a creature that attacks is tired until its side's next turn, and a tired creature cannot block. A creature kept by Revive is tired as well, so it cannot block either.

## The keywords

- **Quickstrike (first strike):** creatures with it deal their damage first; a creature destroyed by it deals none. If both have it, they strike together.
- **Alert (vigilance):** the attacker is not tired by attacking, so it can still block.
- **Formation (banding):** a creature with Formation forms a band with the creatures next to it that have Formation and up to one next to it that has not, among those fighting (attackers that are attacking this turn, or the defending side's creatures). Damage dealt to any member is assigned by the band's side to the member that is not protected from the source and has the most defense left. There is no choice screen, so the side always chooses the toughest, which is how Magic's banding is usually used. Creatures with a gap between them are not a band.
- All eleven keywords are now done. The six cards that waited (Lantern Templar, Antlered Panther, Warded Steward, Ivory Sentry, Barrow Cultist, Glade Panther) and the rest of the 38 paired cards have their full lists, in Unlimited, Alpha and Beta.
- The board shows an attacker destroyed by its blocker for the length of the attack, as it does a destroyed blocker.

## Verification

Build clean; 115 tests pass, including new ones for two-way damage, Quickstrike (all three orderings), tapping and Alert, and Formation (a band, a creature alone, a plain creature joining, and a gap). **Not verified:** on screen, and how a whole match plays now (fights are deadlier and tired attackers leave gaps), so the opponent's play and the decks may want tuning. Banding is the loosest fit to Magic, because a lane board has no groups to declare.

## What's next

The owner's check and tweaks.
