<!-- 261203_code -->
<!-- 261203_documentation -->

# 003: Keywords, stage A

- **Date:** 2026-12-03
- **Status:** Done in code and tests; not yet checked on screen
- **Area:** rules, data, rendering

## The goal

Add the owner's official keywords, defined in data and done by the engine, as close to Magic: the Gathering as possible: Formation (Banding), Quickstrike (First strike), Aerial (Flying), Ward (Protection from a colour), Overrun (Trample), Revive (Regenerate), Alert (Vigilance), Guardian (Defender), Intercept (Reach), Swift (Haste) and Lifedrain (Lifelink). The first brief named Haste and Lifesteal; the owner's later list uses Swift and Lifedrain, which are used here. More keywords will come, so adding one has to be easy.

## What we did

Stage A is the part the current combat can carry: the data, the card text, and the keywords Swift, Lifedrain, Overrun, Ward and Revive. Stage B (Formation, Quickstrike, Aerial, Alert, Guardian, Intercept) needs the player to choose attackers and blockers and combat damage in both directions, so it comes with that work.

- **Data.** `Card/Keywords.json` defines the eleven keywords: name, what it takes (`None`, `Color` or `Cost`), the label on a card and a reminder sentence. A creature lists its keywords as names or as `{ "name": "Ward", "color": "Red" }` and `{ "name": "Revive", "cost": 2 }` (`CardKeyword`, read by a small converter). A bad keyword stops the game with an error naming the file and card: unknown, wrong extras, repeated, on a spell, or not done by the engine yet.
- **One card is one card.** A card with the same name in two sets must have the same keywords (`DifferenceFrom`), in any order.
- **Engine.** `src/Rules/Keywords.cs` has `KeywordRule`, the behaviours, named as in the data; `KeywordRules.IsDone` lists those done. Adding a keyword that behaves in a new way is a data entry, an enum entry and the code. `Match` does the five:
  - **Swift:** a creature can attack, and is not shown asleep, the turn it is cast, whatever `newCardsCanAttack` says.
  - **Lifedrain:** a creature's attack gains its side that much life (`AttackResult.LifeGained`), to a creature or a side, unless protected damage was prevented.
  - **Overrun:** damage beyond what its blocker can take goes to the other side; the older rule `excessDamageHitsPlayer` still does this for every creature.
  - **Ward (a colour):** as Magic's protection. The creature cannot be targeted by cards of that colour (`Match.CanTarget`; a spell cannot be cast if it has no other target, and the computer's choice skips it), takes no damage from them, and is not blocked by a creature of that colour, so its attack hits the side. A colourless card has no colour to match.
  - **Revive (a Mana cost):** as Magic's regenerate. When the creature would be destroyed in combat or by a damage spell and its side can pay, the Mana is spent, its damage is removed and it is tired. It can be paid again each time it would be destroyed. A **tired** creature (`PlayerState.Tired`) cannot attack until its side's next turn begins, and shows the sleeping icon.
- **Card text.** A coloured creature with keywords shows them in the rules text box, each label with its reminder, wrapped, shrunk and cut the way a spell's text is (`KeywordSettings.TextFor`, drawn by `CardRenderer`). A plain card without a colour shows none.
- **Tests (103 pass, 11 new):** the shipped file, reading names and objects, each way a card can be wrong, reprints, the text, and each of the five behaviours, including Revive paid twice, with too little Mana, and the tired creature resting.

## Decisions and trade-offs

- **Decision (the owner's):** as close to Magic as possible; they can be changed later. No existing card has a keyword; only the new set and test cards will.
- **Decision:** Revive is paid automatically whenever the creature would be destroyed and there is Mana. Magic asks the player; there is no prompt for it yet, and the computer would need a rule for when to pay.
- **Decision:** a Ward creature is not blocked by the colour, not "protected from being the target of spells of its own colour only". An enchanting Charm cannot exist yet, so Magic's "can't be enchanted" has nothing to apply to.
- **Left for Stage B** (with choosing attackers and blockers and two-way combat damage): Quickstrike, Aerial, Intercept, Guardian, Alert and Formation. Formation follows banding, as the owner said: a band may include one creature without it, and the banding side divides the damage. Combat damage is to be simultaneous, with first strike.
- **Trade-off:** the combat is still one-way (an attacker hurts the creature opposite it, which does not hit back), so Lifedrain is the attacker's only; the same holds for Overrun.

## Verification

Build 0 warnings; 103 of 103 tests pass, on macOS. **Not verified:** a match on screen with keyworded cards. No card has a keyword yet, so nothing in a real match shows them, and the card text for a creature with keywords was not seen. It needs the new set or a way to test cards (the owner's item 10). Windows was not run.

## What's next

Either a way to test new cards (so keywords can be seen), or Stage B with the choice of attackers and blockers, as the owner says.
