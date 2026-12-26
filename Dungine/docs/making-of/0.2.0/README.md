# The Making of Queen of the Darkness

A running, human-readable story of how the game gets built: what we decided, what we tried, what broke, and why things look the way they do. It is not a changelog (see [CHANGELOG](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.2.0-QueenOfTheDarkness/docs/CHANGELOG.md) for releases) and not a raw commit log. Think of it as a developer diary you could hand to a curious player.

*Queen of the Darkness* starts from *The Lich King* 1.0.0.0. The story up to that point is in *The Lich King's* own making-of (its chapters 001 to 025) and, before it, *The Dragon's* (001 to 041); where this repository's files mention "chapter 037" or the like, they mean those chapters, not this one's.

## How to write a chapter

- One numbered, dated chapter for each meaningful step. Numbers are never reused or renumbered.
- Start from [`_TEMPLATE.md`](_TEMPLATE.md), and be honest about what was verified and what was not.
- Put images or attachments in `assets/<chapter>/`, such as `assets/001-setup/`.
- Add the chapter to the table below.
- Changes made with another AI tool are the owner's; record them in a chapter credited to that tool.

## Chapters

| # | Date | Chapter | Summary |
| --- | --- | --- | --- |
| 001 | 2026-12-03 | [Setting up from The Lich King](001-setup.md) | The Lich King's engine and content come across under the new name. |
| 002 | 2026-12-03 | [A taller board for taller screens](002-taller-board-for-taller-screens.md) | The board grows from 16:9 up to about 16:10 in a taller window, so a Mac's full screen has no bars; what is left is a surround from data. |
| 003 | 2026-12-03 | [Keywords, stage A](003-keywords-stage-a.md) | The eleven official keywords are defined in data; Swift, Lifedrain, Overrun, Ward and Revive work, in Magic's way, and creatures show them on their cards. |
| 004 | 2026-12-03 | [Cost circle colours](004-cost-circle-colours.md) | A card that cannot be cast has a black cost circle; one that can has the card's own colour. |
| 005 | 2026-12-03 | [The hand no longer overlaps the player's slots](005-hand-clearance.md) | The player's row of slots moves up where it would leave the hand less than a clearance from `GameBoard.json`. |
| 006 | 2026-12-04 | [The board keeps one height](006-fixed-board-height.md) | Extra window height is margins, not a wider gap; `maxDesignHeight` is 720. |
| 007 | 2026-12-04 | [The player's side is 5% larger](007-bigger-player-side.md) | `opponentFraction` 0.45 to 0.4225, so the player's half has 57.75% of the height. |
| 008 | 2026-12-04 | [Equal gaps from the divider](008-divider-gaps.md) | The player's portrait sits as far under the divider as the opponent's is above it, measured at the mana and life bands. |
| 009 | 2026-12-04 | [Slots and portrait at the hand clearance](009-slots-at-hand-clearance.md) | The player's row and portrait sit exactly `handClearance` above the hand; the equal divider gaps end. |
| 010 | 2026-12-04 | [The divider between the counters](010-divider-between-the-counters.md) | The divider is halfway between the opponent's life counter and the player's mana counter; `opponentFraction` is removed. |
| 011 | 2026-12-04 | [The opponent's row moves up](011-opponent-row-up.md) | The opponent's slots end at the middle of the opponent's life counter. |
| 012 | 2026-12-04 | [Rows mirror around the divider](012-slots-mirror-the-divider.md) | The opponent's row of slots is as far above the divider as the player's is below it. |
| 013 | 2026-12-04 | [The player's title](013-player-title.md) | The player's title, if the character has one, shows under their name at half its size (`titleScale`). |
| 014 | 2026-12-04 | [Larger phase icons](014-bigger-phase-icons.md) | Phase icons 26 to 32 (`iconSize`); the indicator is a 2-pixel outline with no fill. |
| 015 | 2026-12-04 | [Cost circles and the title's weight](015-cost-circle-and-title-weight.md) | Cost circles are the card's colour or black in every view; digits centred with a 2-unit buffer; the title is regular weight. |
| 016 | 2026-12-04 | [Sleep in the text box](016-sleep-in-the-text-box.md) | Centring the sleep animation on the rules box; reverted at the owner's request. |
| 017 | 2026-12-04 | [End Turn light 1 unit thick](017-end-turn-orbit-thickness.md) | The light circling End Turn is `orbitThickness` 1 wide along its whole trail. |
| 018 | 2026-12-04 | [The deck](018-the-deck.md) | A pile of face-down cards beside the player's portrait; removed in 019. |
| 019 | 2026-12-04 | [Drawn cards fly to the hand](019-drawn-cards-fly-to-the-hand.md) | The deck image is removed; a drawn card flies from the portrait to the hand (`style.drawFlight`). |
| 020 | 2026-12-04 | [Tooltips](020-tooltips.md) | Hover tips on the mana, life, deck, discard and removed counters of both sides and on the phase icons (`text.tooltips`, `style.tooltip`). |
| 021 | 2026-12-04 | [Smaller title header](021-smaller-title-header.md) | "VEIL / LOOM" on the title screen is 25% smaller (`headerWidthFraction`, `headerMaxHeightFraction`). |
| 022 | 2026-12-04 | [Phase triangles remembered](022-phase-triangles-remembered.md) | Phase-strip triangles default to off; clicks are saved to `preferences.json` in the player's app-data folder. |
| 023 | 2026-12-04 | [Studio logo](023-studio-logo.md) | A still Shovelchick Games logo, 3 seconds, no music, replaces the animated intro in `Flow.json`; the animated intro is kept. |
| 024 | 2026-12-04 | [Unlimited keywords](024-unlimited-keywords.md) | 2ED keywords mapped onto Unlimited cards (and their Alpha and Beta reprints): 14 cards now, the rest recorded for Stage B; three groups flagged. |
| 025 | 2026-12-04 | [Aerial, Intercept, Guardian](025-aerial-intercept-guardian.md) | Three more keywords work and are on their Unlimited, Alpha and Beta cards; Formation, Quickstrike and Alert wait for a combat decision. |
| 026 | 2026-12-04 | [Magic combat](026-magic-combat.md) | Blockers deal damage back and attackers tap (`blockersFightBack`, `attackingTaps`); Quickstrike, Alert and Formation work and are on all their cards. |
| 027 | 2026-12-04 | [Keyword text without Magic names](027-keyword-text-without-magic-names.md) | The reminder text of every keyword no longer starts with the Magic keyword name. |
| 028 | 2026-12-04 | [Hand cards: keywords only, 12 px](028-hand-card-keywords-only.md) | Hand cards show keyword names without reminders; their rules text is 12 px at the 720-high board (`compact.rules`). |
| 029 | 2026-12-04 | [Collection](029-collection.md) | A Collection button on the title screen opens a browser for the cards of each set (page, set, enlarge). |
| 030 | 2026-12-04 | [Doublestrike](030-doublestrike.md) | New keyword: deals Quickstrike and regular combat damage; no card uses it yet. |
| 031 | 2026-12-04 | [Keyword definitions](031-keyword-definitions.md) | The reminder text of eleven keywords replaced with the owner's wording. |
| 032 | 2026-12-04 | [Rows button and A-to-Z lists](032-collection-rows-and-card-lists.md) | A Rows button (1/2/3) on the Collection screen; the Unlimited/2ED list as an alphabetical table and a plain-text file. |
| 033 | 2026-12-05 | [Actors renamed Everwoven](033-actors-renamed-everwoven.md) | The `Actor` data folder is now `Everwoven`; references, tests and docs updated. |
| 034 | 2026-12-05 | [Closing the iteration](034-closing-the-iteration.md) | The documents for version 1.0.0.0 are written for this game: README, changelog, release notes, manual, known issues, roadmap, FAQ, notices, lore and the source notes. |
| 035 | 2026-12-05 | [What carries forward](035-what-carries-forward.md) | What *TheMonk* should take from this game, and what it should leave behind. |
