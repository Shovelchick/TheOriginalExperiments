# TheLight: Manual

For players and for anyone running the game from source. Version 0.1.0.0, a development build; where something is not finished, this manual says so.

## Contents

1. [Starting the game](#starting-the-game)
2. [The title screen](#the-title-screen)
3. [The town](#the-town)
4. [The card game](#the-card-game)
5. [Voices](#voices)
6. [Debug mode](#debug-mode)
7. [Where things are saved](#where-things-are-saved)

## Starting the game

From source, with the .NET SDK 11.0.100 or later 11.0 installed, run this from the repository root:

```bash
dotnet run --project src/TheLight.csproj
```

A published build is a single executable with `AppData.pak` beside it; run the executable. The first run unpacks `AppData/` beside the game. The game shows the Shovelchick Games logo for three seconds, then the "Powered by Dungine" image, then the title screen. Space, Enter or a click skips the logo.

The title screen is a fixed 1000×700 window. The town and the card board open a resizable window that keeps the shape of the artwork. F11 toggles full screen.

## The title screen

| Button | What it does |
| --- | --- |
| Play | Opens the town. |
| Deckbuilder | Not yet available. |
| Collection | Lists every card in each set. |
| Settings | Not yet available. |
| Quit | Asks whether to exit. Esc and the window's Close button ask the same question. |

## The town

The town has eight buildings around a well. Hover over a building to see its name beside the cursor.

| Building | Person |
| --- | --- |
| Donny's Tavern | Donny |
| Treehorn Inn | Treehorn |
| Quintana Temple | Quintana, the priest |
| Walter's Weapons Shop | Walter |
| Maude's Magic Emporium | Maude |
| Bunny's Armor | Bunny |

Two of the eight buildings have no named owner yet. The town follows its own time of day, season and weather:

- **Time of day:** Dawn, Daytime, Twilight, Dusk and Night. Windows and lanterns light up at Dusk and Night, and random patches light at Dawn and Twilight.
- **Weather:** None, Sunny, Windy, Rainy and Thunderstorm. In Winter, Snow and Blizzard replace Rainy and Thunderstorm.
- **Seasons:** Summer (the original), Spring, Fall and Winter.
- **Sound:** birdsong at Dawn and Daytime (Winter has none), crickets at Night, wind, rain, thunder and a temple bell that strikes the local hour (twelve at noon and midnight) and chimes three times every 30 seconds at Dawn and Twilight.

Esc or the window's Close button asks whether to leave town and return to the title screen. In this build the time of day, weather and season change only in [debug mode](#debug-mode).

## The card game

The card game is *Queen of the Darkness*'s, with Shards. In this build the town does not lead into a match, so the card board is reached by pointing `AppData/Game/Flow.json` at it: end its `scenes` list with `"Board"` instead of `"Town"` and give `questions` an entry named `Board` with `"forfeit"`. The opponents, in order, are the Zombies, the Rats and the Bats; Lady Light is the player with a 40-card White deck.

- **Goal.** Each side starts with 20 life. Reduce the other side's life to 0, or make it unable to draw from an empty deck.
- **A turn** goes through the Start, Draw, Shard, Primary, Combat, Secondary, Cleanup and End phases. You draw one card; hand size is 7.
- **Shards.** In the Shard phase, drag a card from your hand onto your portrait to put it into the Shardwell. That raises your Shardwell and shards to spend by 1, and the shards can be spent the same turn. The Shardwell fills back up at the start of your turn. The Deck, Shard and Life counters are on your portrait; hover over one for what it shows.
- **Colour circles.** Six circles sit between your Deck and Shards counters, one for each colour. A circle is dim until its colour is lit.
- **Casting and combat.** Drag a card from the hand to a slot to cast it. Creatures cannot attack the turn they arrive. Interrupts can be cast at any time and resolve newest first; rituals are cast on your own turn. Right-click a card to enlarge it. The hand sorts by Name, Color, Cost, Type, Attack, Defense or Rarity with the button at the bottom of the screen.
- **Keywords:** Formation, Quickstrike, Doublestrike, Aerial, Ward, Overrun, Revive, Alert, Guardian, Intercept, Swift and Lifedrain. Their reminder texts are in `AppData/Card/Keywords.json`.
- **Leaving.** Esc or the window's Close button asks whether to forfeit and return to the title screen. "Keep playing" returns to the match.

## Voices

Characters speak without recorded speech. On the card board, click a portrait to hear the character say one of its lines, shown as a caption beside the portrait. Each voice in `AppData/Game/Voices.json` chooses an engine:

- **Babble:** one short blip per letter. It has a voice but no words.
- **Formant:** robotic but understandable speech built from the spelling of the words, with stress, melody and rhythm. Words that sound wrong can be added, spelt out sound by sound, to `AppData/Game/Pronunciations.json`.

The voices are Zombie and LadyLight (formant) and Rat and Bat (babble). Every setting is documented in the [AppData guide](../../src/AppData/README.md). Voices were set by reading the numbers, not by ear, so expect to tune them.

## Debug mode

Debug mode lets you change the town without waiting. Create an empty file named `debug.mode` in the runtime `AppData/` folder, beside `Game/`, and restart. For a build from source that folder is the build output, for example `src/bin/Debug/net11.0/AppData/`. A build never creates the file, and publishing never packs it.

In town, click a chimney:

| Chimney | Cycles |
| --- | --- |
| Upper-left building | Time of day: Dawn, Daytime, Twilight, Dusk, Night, then back to Dawn. |
| Upper-right workshop | Weather: Sunny, Windy, Rainy, Thunderstorm, None (Snow and Blizzard in Winter). |
| Lower-left building | Season: Summer, Spring, Fall, Winter. |

A label shows the current time and weather, and the chimneys pulse white. Remove the file and restart to turn debug mode off. Setting `QOTD_DIAGNOSTICS=1` before starting logs the marker path and whether debug mode is on.

## Where things are saved

Player preferences, such as the phase-triangle toggle, are saved to `preferences.json` in the `TheLight` folder of your application-data folder. The game never writes to `AppData/` after unpacking it.

For problems, see [Troubleshooting](../TROUBLESHOOTING.md).
