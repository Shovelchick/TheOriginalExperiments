# 036: Curved counter bands

- **Date:** 2026-12-02
- **Status:** Done
- **Area:** rendering

## The goal

Make the box around the mana counter fit its numbers more closely, and draw the numbers in a regular, not bold, weight.

## What we did

- `style.manaBadge.width` became `padding` (14, design pixels). The band is now as long as its text plus the padding at each end, so it shrinks and grows with the numbers ("0/0", "10/10").
- Liberation Sans Regular (SIL OFL, from the official liberation-fonts 2.1.5 release; its Bold file is byte-identical to the one already shipped) was downloaded with the owner's go-ahead and added as `Game/Fonts/LiberationSans-Regular.ttf`. The existing licence file covers the family. `Game/Fonts/ManaFont.json` names it and `GameBoard.json`'s `manaFont` points at that, so the Mana numbers, and the band's width measured from them, use the regular weight.
- The band was then moved outward so its inner (bottom) edge sits on the picture's edge, where the colored ring starts, instead of being centered on the ring. It covers that part of the ring, and the opponent's name and the corner margins move up with it.
- The life counter got the mirror image: a curved band at the bottom, its inner (top) edge on the picture's edge, hugging its number (`lifeBadge.padding`, `cornerRadius`; `radius` is now half its thickness). `ArcBand` draws it by mirroring the same image about the circle's centre. The pile badges sit clear of it on the ring.
- **A trial:** the deck, discard and destroyed counts are one curved band at the left (9 o'clock), its inner edge on the picture's edge, with three rows from the top (deck, discards, destroyed) and thin lines between them. `style.pileBadges.combined` set to false brings the three circles back; both are kept. Numbers only: single-letter labels would not tell Deck, Discarded and Destroyed apart (all start with D), and an icon was not drawn.
- **One line at the inner edge:** the bands draw no border on their inner edge, so the portrait's own edge line is the line there and the band simply continues the circle. Before, the band's border and the circle's edge were two lines about a pixel apart. The life number uses the regular mana font, and the counters' numbers are regular, smaller (18) and turned so each reads across the band, in line with the band's own radial ends. The dividers between the three counters are gone.
- **Square corners:** all three bands now have `cornerRadius` 0. The setting stays.
- **Tighter fit:** the mana and life numbers are size 24, and each band is as thick as its number is tall plus `verticalPadding` (8) instead of a fixed height. The three counters are `gap` (3) apart, edge to edge, with `padding` (8) at the band's ends.
- **Outer corners only:** `cornerRadius` is now 4 on all three bands and rounds only the outer two corners; the inner two stay square so the inner edge stays one line with the circle.
- **Straight numbers:** the numbers in all three bands stand straight and upright (csb asked for no rotation); an earlier version set them along the arc (`UiFont.DrawOnArc`) and fanned the left ones. The three counters are 6 apart (`pileBadges.gap`).
- **The combined band hugs too:** it is as thick as its widest number is wide plus `padding` (14) on each side, and as long as its three numbers plus `verticalPadding` (8) at the ends, the same rule as the mana and life bands; the counters are 9 apart. The portraits' column reserves room for two-digit numbers so it does not shift as they change.
- **The Opponent and The Player mirror:** names count as their capital letters' height, and the distance from the window's top (The Opponent) or bottom (The Player) to the name, and from the name to its portrait, match; measured at 1448×900 as 15 and 15 pixels, and 23 and 23.

## Decisions and trade-offs

- **Only the Mana numbers changed weight.** Every other board text stays bold.

## Verification

On macOS (arm64): 55 of 55 tests passed; a Release screenshot from a fresh copy at 1200×700 shows the regular-weight numbers and the band hugging "0/0" and "0/1". Not checked: Windows.
- **Centred numbers and short dividers:** the mana and life numbers are centred across their band's visible part (between the circle and the border's inner side, averaged over the curve under the number), and the left numbers are back in a plain column (centred by the font's advance); centring uses the ink of the digits (`UiFont.DrawInked`), not font metrics. A one-pixel line (`pileBadges.dividerLength`, `dividerColor`) sits between neighbouring left numbers. The divider lines are 50% opaque, 14 long, with a 4 pixel buffer to the numbers on each side (`dividerOpacityFraction`, `dividerBuffer`), which sets the numbers' spacing when lines are shown.
- **One circle for all numbers:** the left numbers' middles are the same distance from the portrait's centre as the mana and life numbers' middles (half the mana band's thickness out from the picture's edge). The left band reaches from the picture's edge past that to half the widest number plus `padding`, so it is thicker than the other two; lower `padding` to thin it.
- **Names 10 down and up:** `style.panel.nameInset` (10) moves The Opponent's name down from the window's top and The Player's up from its bottom, with each portrait moving along so the name-to-portrait gap stays.
- **Three boxes:** csb dropped the shared band and its divider lines. Each left number now has its own box (`pileBadges.boxGap`, 5, between them; `ArcBand` got a `shift` so a box can sit up or down the circle with its edges on the same circle), as thick as the mana band and `verticalPadding` above and below its number; the dividers and `padding` settings are gone.
