# The Making of The Dragon

A running, human-readable story of how the game gets built: what we decided, what we tried, what broke, and why things look the way they do. It is not a changelog (see [CHANGELOG](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.1.3-TheDragon/docs/CHANGELOG.md) for releases) and not a raw commit log. Think of it as a developer diary you could hand to a curious player.

## Chapters

| # | Date | Chapter | Summary |
| --- | --- | --- | --- |
| 001 | 2026-12-01 | [Setting up from The Rogue](001-setup.md) | The Rogue's engine and content come across under the new name. |
| 002 | 2026-12-01 | [The Shovelchick silhouette](002-shovelchick-silhouette.md) | Refined the legs and feet in the studio intro. |
| 003 | 2026-12-01 | [How the feet turn](003-foot-silhouette.md) | Rounded the side profile and drew a wider forefoot for the front stance. |
| 004 | 2026-12-01 | [The stopping step](004-the-stopping-step.md) | Planted the feet through the stop and smoothed the lower silhouette. |
| 005 | 2026-12-01 | [A smoother stride](005-a-smoother-stride.md) | Refined the foot swing and filled out the torso silhouette. |
| 006 | 2026-12-01 | [From shin to foot](006-from-shin-to-foot.md) | Smoothed the ankle and foot roll and enlarged the bust in silhouette. |
| 007 | 2026-12-01 | [Bust projection](007-bust-projection.md) | The projection increase was reverted. |
| 008 | 2026-12-01 | [Fire in a grayscale dungeon](008-fire-in-a-grayscale-dungeon.md) | Kept the torch flames in color through a grayscale Dungine splash. |
| 009 | 2026-12-01 | [One-bit stonework](009-one-bit-stonework.md) | Dithered the dungeon entrance and softened the SGIntro chest outline. |
| 010 | 2026-12-01 | [Block lettering](010-block-lettering.md) | Rebuilt the Dungine title card and smoothed the SGIntro profile. |
| 011 | 2026-12-01 | [Card playability](011-card-playability.md) | Dimmed cards that cannot be played and gave playable cards a matching glow. |
| 012 | 2026-12-02 | [A leaner pack](012-leaner-pack.md) | Unused front and side views are left out of `AppData.pak`, cutting it from 100 MB to 13 MB. |
| 013 | 2026-12-02 | [The Bats](013-the-bats.md) | The Bats become a Purple opponent with their own ten cards and a 40-card deck. |
| 014 | 2026-12-02 | [The Hags](014-the-hags.md) | The Hags get a Red and Purple deck of their own ten cards. |
| 015 | 2026-12-02 | [The Kobolds](015-the-kobolds.md) | The Kobolds get a Red deck of their own ten cards. |
| 016 | 2026-12-02 | [The Ogres](016-the-ogres.md) | The Ogres get a Purple and Green deck of their own ten cards. |
| 017 | 2026-12-02 | [The Skeletons](017-the-skeletons.md) | The Skeletons get a Purple deck of their own ten cards. |
| 018 | 2026-12-02 | [The Skeleton Warriors](018-the-skeleton-warriors.md) | The Skeleton Warriors get a Purple and Red deck of their own ten cards. |
| 019 | 2026-12-02 | [The Blue and Green Slimes](019-the-slimes.md) | The Blue and Green Slimes get a deck of their own color. |
| 020 | 2026-12-02 | [The Purple, Red and Rainbow Slimes](020-more-slimes.md) | The last three slimes get decks, the Rainbow Slimes using every color but Colorless. |
| 021 | 2026-12-02 | [The Spiders](021-the-spiders.md) | The Spiders get a Purple, Green and Red deck of their own ten cards. |
| 022 | 2026-12-02 | [Mob colors](022-mob-colors.md) | Each mob can have a color of its own, separate from its cards. |
| 023 | 2026-12-02 | [Crisp text and dashed slots](023-crisp-text.md) | Text is rasterized at its on-screen size from TrueType fonts, and empty slots get a 1 pixel dashed outline. |
| 024 | 2026-12-02 | [Portrait rings](024-portrait-rings.md) | Portraits get a ring in their colors; a mob can have several colors, and the Rats are Purple and Red. |
| 025 | 2026-12-02 | [The life badge](025-life-badge.md) | Life moves into a circle at the bottom of each portrait, the ring is 5 pixels, and the middle line is gone. |
| 026 | 2026-12-02 | [Pile badges](026-pile-badges.md) | Deck, discard and destroyed counts move into small circles that follow the portrait ring. |
| 027 | 2026-12-02 | [Portraits in the corners](027-corner-portraits.md) | Portraits sit in the window corners, End Turn moves left, and the pile badges grow. |
| 028 | 2026-12-02 | [The mana badge](028-mana-badge.md) | Mana moves into a badge at the top of each portrait, and names sit below the portraits. |
| 029 | 2026-12-02 | [A boxed mana counter and bigger portraits](029-bigger-portraits.md) | The mana counter becomes a rounded box and the portraits and counters grow 25%. |
| 030 | 2026-12-02 | [A curved mana band](030-curved-mana-band.md) | The mana counter becomes a band that curves with the portrait ring. |
| 031 | 2026-12-02 | [Sets D003 and D004](031-sets-d003-d004.md) | Alpha00 becomes D003, and D004 adds 50 Red cards. |
| 032 | 2026-12-02 | [Abbazagorath on the board](032-abbazagorath-plays.md) | Abbazagorath becomes the player, with a Red deck from D004. |
| 033 | 2026-12-02 | [Set names, set codes and card ids](033-set-codes-and-ids.md) | Sets get a name and a four-letter code, and card ids become `CODE-Card_Name`. |
| 034 | 2026-12-02 | [A squarer mana band, and the opponent's name above](034-squarer-mana-band-and-name-above.md) | The mana band gets a corner radius, and the opponent's name moves above its portrait. |
| 035 | 2026-12-02 | [End Turn in the lower right](035-board-split-and-end-turn.md) | End Turn moves to the lower right corner; a 40/60 board split was tried and reverted. |
| 036 | 2026-12-02 | [Curved counter bands](036-mana-band-hugs-text.md) | Mana, life and the pile counts become curved bands on the ring, sized to their numbers. |
| 037 | 2026-12-02 | [The Alpha One set](037-alpha-one.md) | A 276-card set after Magic's Alpha, with new names and only color, type, cost and attack/defense. |
| 038 | 2026-12-02 | [Zombies first, in five colors](038-zombies-first.md) | Zombies become the first opponent and get a five-color ring. |
| 039 | 2026-12-02 | [Exact-size hover and zoom, same-curve bands, Alpha One deck](039-hover-zoom-bands-deck.md) | Hover and right-click zoom at exact screen sizes, band edges of equal curvature, and Abbazagorath plays Alpha One. It keeps growing through 2026-12-03 with the window, phases, hand, sorting, set folders, icons and art, ChatGPT's fonts and life feedback, step by step. |
| 040 | 2026-12-03 | [Closing The Dragon](040-closing-the-dragon.md) | The second half of the game's work in one place: phases, hand limit, the fanned and compact hand, sorting, set folders with icons and art, and life feedback. |
| 041 | 2026-12-03 | [What carries forward](041-what-carries-forward.md) | What The Lich King takes from The Dragon, and what it leaves behind. |
