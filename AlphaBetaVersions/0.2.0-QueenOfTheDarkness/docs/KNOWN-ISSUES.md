<!-- 261205_documentation -->

# Queen of the Darkness: Known issues

Version 1.0.0.0 (2026-12-05).

## Not yet checked

- **The game has not been run on screen since the keyword, combat and Collection changes.** The build and the 117 tests pass on macOS, but nothing has been watched in play since the keywords, the new combat, the studio logo, the hand's keyword labels and the Collection were added. Check these first.
- **Windows is not checked for this version.** Nothing has been run on Windows since the studio logo and the Collection were added.
- **The Collection's free-size window** has not been checked on Windows or macOS. Its minimum is 1280×720.
- **The studio logo's slide** (the logo off to the left, the "Powered by Dungine" image in) has not been seen moving.

## Decisions waiting for the owner

- **Overrun's reminder text reads "Deal excess combat damage to a the opponent."** The owner's wording has "a the"; the game uses it as given. Confirm whether it should read "to the opponent".
- **Revive's text and its cost.** The reminder says "If this creature would be destroyed, instead remove all damage from it, remove it from combat, and it becomes tired." The keyword also has a cost, and the rules do not yet say what the cost does. Either the cost leaves the rule, or the text says it.
- **Revive: a prompt or payment.** Whether a player is asked to pay Revive's cost, or it is paid automatically, has not been decided.
- **Formation's reminder and its rule differ.** The reminder says "Can attack or block with other creatures." The game also spreads damage through a band of neighbouring Formation creatures, and that band rule is not in the reminder.
- **Three Unlimited keyword groups are not applied.** Their cards are not yet matched by name to their 2ED cards, so the keywords are not on those cards. The owner needs to say which card is which.
- **Ward the Eclipse** is matched to Circle of Protection: Black. That is not confirmed.
- **Spells in the 2ED matches.** About 146 spell pairings are uncertain. Those spells do not carry keywords for that reason.

## Records

- **The Unlimited/2ED mapping lists are not in the repository.** Chapter 032 of the making-of describes two alphabetical lists and a plain-text file. The owner removed the alphabetical lists in commit `ca313aa`. All four mapping files are kept outside this repository, in `SCG/Resources/Veilloom/AlphaToMtg/`.
- **The Rows button** was added and removed in the same iteration. Chapter 032 describes it; the Collection now shows six by two.

## Carried over from The Lich King

- **Close during a match ends the game at once.** The Close button asks no question on the board, only on the title screen. Esc on the board asks to forfeit.
- **The computer does not cast interrupts.** It discards them first. Only the player can use them.
- **Charm and Relic have no rules.** The loader refuses a card of either type, and no card has one.
- **Five phases are only shown.** Start, Draw, Mana, Secondary and Cleanup appear in the phase strip but are not separate steps. Only Primary, Combat and End do work of their own.
- **The destroyed count is always 0.** It is a placeholder for a future mechanic.
- **Placeholder set icons.** The icons of Alpha, Beta, The Rogue and The Dragon are stand-ins from *The Lich King*; Unlimited has its own icon.
- **Art only for Unlimited, Alpha and Beta.** The Rogue's and The Dragon's cards, and the mobs' cards, have an empty picture window.
- **Cards at rest in hand have no art.** It shows once a card is raised, enlarged, dragged or on the board.
- **"Cannot be played" is broad.** A card's cost circle is dark red whenever it cannot be dragged right now. Whether that is the intended meaning has not been confirmed.
- **The Dungine video and the old intro are kept but not played.** `Dungine/` and `Game/SGIntro/` are in the source and are not in `Game/Flow.json`.
- **`NETSDK1244` on publish.** `IncludeAllContentForSelfExtract` enables a legacy mode that extracts managed assemblies to disk at startup. It is left in pending a decision.
- **Updating an install.** A published game unpacks `AppData.pak` only the first time it runs; delete the `AppData` folder beside it to get new data.
