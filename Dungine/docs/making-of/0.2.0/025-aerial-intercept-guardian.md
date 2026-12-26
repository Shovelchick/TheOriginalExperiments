<!-- 261204_code -->
<!-- 261204_documentation -->

# 025: Aerial, Intercept and Guardian work

- **Date:** 2026-12-04
- **Status:** Done for three keywords; three need a decision
- **Area:** code and data

## The goal

The owner asked for the six keywords the engine did not perform (Formation, Quickstrike, Aerial, Alert, Guardian, Intercept) to work, as close to Magic as possible, and to switch each on for its waiting cards.

## What we did

- **Aerial (Flying):** an attacker with Aerial can be blocked only by a creature with Aerial or Intercept; otherwise it is unblocked and hits the side. 
- **Intercept (Reach):** a creature with it can block Aerial attackers (and any other).
- **Guardian (Defender):** the creature never attacks, but blocks as normal.
- The three are added to the engine's done list, so cards may list them. All 35 waiting cards were updated in Unlimited, Alpha and Beta (same-named cards must match): 26 carry Aerial, Guardian or Intercept, along with the keywords from chapter 024. Six cards still wait for a keyword of the other three: Lantern Templar, Antlered Panther (Formation), Warded Steward (Alert), Ivory Sentry, Barrow Cultist and Glade Panther (Quickstrike).
- Tests: Aerial blocked only by Aerial or Intercept, Guardian cannot attack but blocks; 111 pass.

## Why Formation, Quickstrike and Alert wait

Combat here is one-sided: the creature opposite blocks and takes the attacker's damage, but never hits back, and attacking never taps a creature. In Magic each of the three depends on exactly that: First strike decides who deals damage first, Vigilance decides whether an attacker is tapped and cannot block, and Banding lets attackers and blockers pool and divide damage. With no return damage and no tapping, they would do nothing on screen, so a card listing them is still refused. They need a combat decision from the owner: creatures that fight back, and attacking that taps.

## Verification

Build clean, 111 tests pass. **Not verified:** on screen, a flier going past a ground blocker.

## What's next

The owner's decision on two-way combat and tapping.
