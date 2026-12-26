# The Making of TheLight

A running, human-readable story of how the game gets built: what we decided, what we tried, what broke, and why things look the way they do. It is not a changelog (see [CHANGELOG](https://github.com/ShovelchickGames/AlphaBetaVersions/blob/main/0.2.1-TheLight/docs/CHANGELOG.md) for releases) and not a raw commit log. Think of it as a developer diary you could hand to a curious player.

*TheLight* starts from *Queen of the Darkness* 1.0.0.0. The story up to that point is in that game's own making-of (its chapters 001 to 035); where this repository's files mention a chapter number from before 001 here, they mean those chapters, not this one's.

## How to write a chapter

- One numbered, dated chapter for each meaningful step. Numbers are never reused or renumbered.
- Start from [`_TEMPLATE.md`](_TEMPLATE.md), and be honest about what was verified and what was not.
- Put images or attachments in `assets/<chapter>/`, such as `assets/001-setup/`.
- Add the chapter to the table below.
- Changes made with another AI tool are the owner's; record them in a chapter credited to that tool.

## Chapters

| # | Date | Chapter | Summary |
| --- | --- | --- | --- |
| 001 | 2026-12-05 | [Setting up from Queen of the Darkness](001-setup.md) | Queen of the Darkness's engine and content come across under the name TheLight. |
| 002 | 2026-12-05 | [A deck for Lady Light](002-lady-light-deck.md) | Lady Light gets a 40-card White deck from the Unlimited set (and, in 003, becomes the player). |
| 003 | 2026-12-05 | [Lady Light is the player](003-lady-light-is-the-player.md) | Match.json now names Lady Light, with her White deck, as the player instead of Dronningen. |
| 004 | 2026-12-05 | [Mana becomes Shards](004-mana-becomes-shards.md) | Mana is Shards; a Shard phase lets each side put a card into its Shardwell; the well refills at turn start. |
| 005 | 2026-12-05 | [A circle for each colour](005-shard-color-circles.md) | Six 20px colour circles in an arc along the right of the player's portrait; what they show is open. |
| 006 | 2026-12-05 | [Colour circles follow the bands](006-color-circles-follow-the-bands.md) | The circles are 15px and spread evenly between the right edges of the shards and life bands. |
| 007 | 2026-12-05 | [Colour circles between the deck and shards counters](007-color-circles-between-deck-and-shards.md) | The circles move to the left of the portrait, sized to fit between the Deck and Shard counters with a 3px buffer. |
| 008 | 2026-12-05 | [Whole code base review](008-whole-code-base-review.md) | Fixed a lost-draw bug, split the 2,400-line board scene into ten files, removed repetition, completed XML docs, added tests. |
| 009 | 2026-12-05 | [Babble voices](009-babble-voices.md) | Characters speak in procedural babble: one blip per letter, shaped by a voice profile in AppData; click a portrait to hear it. |
| 010 | 2026-12-05 | [Robotic formant speech](010-formant-speech.md) | A second voice engine: text becomes speech sounds by spelling rules and is spoken by a formant synthesizer, so the words can be understood; each voice picks babble or formant. |
| 011 | 2026-12-05 | [A more human formant voice](011-human-formant-voice.md) | Glottal pulse with jitter and breath, stress, phrase melody, rhythm, coarticulation and a pronunciation dictionary in AppData make the formant voice sound more like a person. |
| 012 | 2026-12-05 | [Five buttons on the title screen](012-title-screen-buttons.md) | Play, Deckbuilder, Collection, Settings and Quit buttons, defined in TitleScreen.json. |
| 013 | 2026-12-05 | [The Close button asks to forfeit on the board](013-close-button-asks-to-forfeit.md) | The window's Close button asks the screen's own question: forfeit on the board, exit on the title screen. |
| 014 | 2026-12-05 | [The starting town](014-starting-town.md) | Play opens the town artwork, which scales to fit the window. |
| 015 | 2026-12-05 | [Town states and debug mode](015-town-debug-mode.md) | A startup marker enables chimney clicks to cycle through five town states. |
| 016 | 2026-12-05 | [Town lighting](016-town-lighting.md) | Each town state changes the lighting, and Night loops back to Daytime. |
| 017 | 2026-12-05 | [Weather effects](017-weather-effects.md) | The upper-right chimney cycles animated sunlight, wind and rain in debug mode. |
| 018 | 2026-12-05 | [Debug marker diagnostics](018-debug-marker-diagnostics.md) | Startup diagnostics report the exact runtime marker path and whether debug mode is enabled. |
| 019 | 2026-12-05 | [Weather animation and audio](019-weather-animation-and-audio.md) | Sunshafts drift and fade, treetops sway, leaves cross the square, and wind and rain have sound. |
| 020 | 2026-12-05 | [Thunderstorms](020-thunderstorms.md) | Slower, more varied sunshafts, more wind-driven foliage, and thunderstorms. |
| 021 | 2026-12-05 | [Town signs](021-town-signs.md) | Hanging signs identify Donny's Tavern, Treehorn Inn, and Quintana Temple. |
| 022 | 2026-12-05 | [Wall-mounted signs](022-wall-mounted-signs.md) | The three town signs hang from iron arms attached to the buildings. |
| 023 | 2026-12-05 | [Town sign placement](023-sign-placement.md) | Moved and resized the three signs and re-angled their brackets. |
| 024 | 2026-12-05 | [Town signposts and ambience](024-town-signposts-and-ambience.md) | Signposts, door lanterns, clear chimneys, birdsong and crickets. |
| 025 | 2026-12-05 | [Panel signs](025-panel-signs.md) | Pale signs hang from wall-mounted iron arms as shown in the reference. |
| 026 | 2026-12-05 | [Wooden signposts](026-wooden-signposts.md) | Wooden boards hang from iron arms fixed to freestanding timber posts. |
| 027 | 2026-12-05 | [Signpost directions and dawn](027-signpost-directions-and-dawn.md) | Re-angled the signposts, painted the letters white, and added Dawn to the repeating cycle. |
| 028 | 2026-12-05 | [Taller signposts](028-taller-signposts.md) | The signposts are 25 percent taller and the lettering is bright white. |
| 029 | 2026-12-05 | [Higher town signs](029-higher-town-signs.md) | Raised the three signposts another 25 percent. |
| 030 | 2026-12-05 | [Taller signboards](030-taller-signboards.md) | Made the boards taller and enlarged the white lettering. |
| 031 | 2026-12-05 | [More town door lanterns](031-town-door-lanterns.md) | Added lanterns beside the small cottage and temple doors. |
| 032 | 2026-12-05 | [Switchable lights and worn signs](032-switchable-lights-and-worn-signs.md) | Town lights follow the time of day, and weathered signs sway in wind. |
| 033 | 2026-12-05 | [Brighter night lights](033-brighter-night-lights.md) | Windows, lanterns and the hearth glow brighter at night. |
| 034 | 2026-12-05 | [Town chimes and chimneys](034-town-chimes-and-chimneys.md) | Flickering lanterns, temple chimes, chimney smoke, and ragged signs. |
| 035 | 2026-12-05 | [Donny’s portrait](035-donny-portrait.md) | Added a portrait of the tavern owner. |
| 036 | 2026-12-05 | [Donny’s nametag and fuller chimney smoke](036-donny-nametag-and-smoke.md) | Refined Donny’s portrait and thickened the active chimney plumes. |
| 037 | 2026-12-05 | [Temple bell strikes](037-temple-bell-strikes.md) | Three-strike periodic chimes and a bell count based on the local hour. |
| 038 | 2026-12-05 | [Treehorn and weather None](038-treehorn-and-weather-none.md) | Added the innkeeper portrait and a selectable weather-free state. |
| 039 | 2026-12-05 | [Quintana’s portrait](039-quintana-portrait.md) | Added a portrait of the temple priest. |
| 040 | 2026-12-05 | [Town portrait details](040-town-portrait-details.md) | Updated the three character portraits with new clothing and accessories. |
| 041 | 2026-12-05 | [Town emblems and Walter](041-town-emblems-and-walter.md) | Added pictorial signs, a weapons shop portrait, and a chimney-controlled hearth. |
| 042 | 2026-12-05 | [Tavern and weapons shop locations](042-tavern-and-weapons-shop-locations.md) | Moved both establishments to the west side of the square. |
| 043 | 2026-12-05 | [Doorway signs](043-doorway-signs.md) | Hung the four emblem signs above their building doors. |
| 044 | 2026-12-05 | [Restore freestanding signs](044-restore-freestanding-signs.md) | Restored the previous freestanding signposts. |
| 045 | 2026-12-05 | [Maude’s Armor Emporium](045-maudes-armor-emporium.md) | Added the armor shop’s shield sign and owner portrait. |
| 046 | 2026-12-05 | [Maude’s Magic Emporium](046-maudes-magic-emporium.md) | Moved and renamed Maude’s shop and gave it a potion-bottle sign. |
| 047 | 2026-12-05 | [Bunny’s Armor and Maude’s storefront](047-bunnys-armor.md) | Added Bunny, repositioned Maude’s sign and lantern, and gave Maude an olive robe. |
| 048 | 2026-12-05 | [Linked and changing lanterns](048-linked-and-changing-lanterns.md) | Linked Donny’s fixtures, added five designs for Maude’s lantern, and removed Bunny’s sunglasses. |
| 049 | 2026-12-05 | [Well mist](049-well-mist.md) | Purple and green mist drifts out of the well and glows after daylight. |
| 050 | 2026-12-06 | [Overflowing well mist](050-overflowing-well-mist.md) | Made the well mist billow over the rim like a cauldron. |
| 051 | 2026-12-06 | [White and red well fog](051-white-and-red-well-fog.md) | Added low, translucent fog around every side of the well. |
| 052 | 2026-12-06 | [Dudeburg entrance sign](052-dudeburg-entrance-sign.md) | Added wooden arrows pointing into and out of town. |
| 053 | 2026-12-06 | [Steady well overflow](053-steady-well-overflow.md) | Made the well fog pour continuously over the rim. |
| 054 | 2026-12-06 | [Daytime wildlife and stronger well fog](054-daytime-wildlife.md) | Removed the entrance signpost, added squirrels, improved birdsong, and made the fog more visible. |
| 055 | 2026-12-06 | [Town seasons](055-town-seasons.md) | Added Spring, Fall, and Winter artwork, plus Snow and Blizzard. |
| 056 | 2026-12-06 | [Seasonal town details](056-seasonal-town-details.md) | Added the season chimney control, winter roof lights and snow, and Fall pumpkins. |
| 057 | 2026-12-06 | [Roof lights and debug chimneys](057-roof-lights-and-debug-chimneys.md) | Aligned and enlarged the winter bulbs, slowed their flicker, and highlighted debug chimneys. |
| 058 | 2026-12-06 | [Roof plaques and winter square](058-roof-plaques-and-winter-square.md) | Moved lights below the eaves, added central snow and roof plaques, and extended the chimney glow. |
| 059 | 2026-12-06 | [Painted doorway emblems](059-painted-doorway-emblems.md) | Moved the white building emblems from roof plaques to the ground in front of the doors. |
| 060 | 2026-12-06 | [Varied cobblestone snow](060-varied-cobblestone-snow.md) | Gave each snow patch its own size and outline. |
| 061 | 2026-12-06 | [Brighter doorway emblems](061-brighter-doorway-emblems.md) | Centered and standardized the bright white ground emblems. |
| 062 | 2026-12-06 | [Door emblems and sunshafts](062-door-emblems-and-sunshafts.md) | Fitted door emblems, added building tooltips, and brightened sunshafts. |
| 063 | 2026-12-06 | [What carries forward](063-what-carries-forward.md) | Closed the first iteration: updated every document and listed what the next game, The Vampire and his Dog, takes and leaves. |
