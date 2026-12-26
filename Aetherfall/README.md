# Aetherfall

**Version 0.0.2 · Alpha**

Hollowmoon fell. Its shards can kindle a forge, wake the dead, or turn a battle. In Aetherfall, every card in your hand is both a possible play and a piece of power you can spend to make something else happen.

Aetherfall is an original collectible card game built around one-on-one duels against the computer. Pick one of five premade decks or build your own 40-card deck from a set of 250 cards.

![Fancy main menu beside a ruined citadel and a shattered celestial ring](docs/media/aetherfall-menu.png)

[The story](#the-story) · [Factions](#factions-and-starter-decks) · [Play](#play-from-source) · [Controls](#controls) · [Development](#development)

## The story

1. **Hollowmoon falls.** The moon breaks apart and shatters Aetherfall. Its fragments scatter through the ruins. Unbound prospectors and drifters follow the debris, carrying relics such as the Hollowmoon Compass from one contested site to the next.
2. **Five factions stake their claims.** Warlord Ignareth rallies the Cinderborn under a burning banner. The Tidecallers draw power from the deep, where an Abyssal Leviathan can empty a harbor. Yarrow, Grovemother, raises new life among the Thornwild. Valdris and the Gravesong give the dead another verse, while the Sunforged gather defenders at the Citadel of Dawn.
3. **The next shard changes the fight.** A shard used now can help bring a champion onto the field later. Keeping that same card in hand could give you the spell or Reaction that saves you. The conflict plays out in individual duels, one such choice at a time.

## Factions and starter decks

| Faction | Premade deck | How it plays |
| --- | --- | --- |
| **Cinderborn** | Emberstorm Rush | Push early damage with fast creatures, then finish with direct damage. |
| **Tidecallers** | Tidebound Control | Return threats to hand, freeze creatures, and draw into answers. |
| **Thornwild** | Rootbound Titans | Build up shards, grow a resilient board, and field large creatures. |
| **Gravesong** | Verses of the Dead | Trade creatures, drain life, and bring threats back from the graveyard. |
| **Sunforged** | Dawnwall Legion | Build a wide board, restore life, and strengthen allies with auras. |
| **Unbound** | Available to any deck | Fill gaps with neutral creatures, spells, relics, and locations. |

## Build a deck

Open **Deck Builder** from the main menu to create a deck, or choose **Edit in Deck Builder** from deck selection to start with a premade list. Filter the collection by faction and card type. Left-click a collection card to add a copy, right-click it to remove a copy, and hover to inspect its rules. The mana curve shows how many cards you have at each cost.

A playable deck has **40 cards** with up to **three copies** of any card. A saved deck can be incomplete while you work on it. On Windows, custom decks are stored as JSON in `%AppData%\Aetherfall\Decks`.

![Deck builder with faction and type filters, an Emberstorm Rush deck list, a grid of illustrated cards, and a mana curve](docs/media/aetherfall-deck-builder.png)

## Play a match

- **Start at 20 life.** You draw five cards and can mulligan once to shuffle them back and draw four. Reduce the opposing hero to zero life or force the opponent to draw from an empty deck. At the 120-turn limit, the higher life total wins and equal life totals result in a draw.
- **Build your shards.** Once per turn, you can attach a card from your hand face-down as a shard. A faction card with a printed cost of six requires two attached shards of its faction. Any ready shards can pay the cost. Unbound cards have no faction requirement.
- **Fight for the board.** Creatures and Champions attack. Spells resolve immediately, Relics and Locations stay in play, and Reactions give the defender a chance to respond after attackers are declared. Once Reactions are finished, the defender assigns blockers.
- **Read the keywords.** Swift lets a creature attack the turn it arrives. Soar restricts which creatures can block it. Pierce sends excess combat damage through to the defending hero, and Lifebond restores life when its source deals damage.

### Fancy and Procedural

**Fancy** is the startup mode. It includes an illustrated menu and arena, shared generated card art, animated particles and combat effects, a looping soundtrack, and sound effects. Press **F10** on any screen to switch to silent **Procedural** mode with the original geometric art, or back to Fancy. The toggle works during a match and while editing a deck.

![Fancy game board with opposing hero bars, a creature on the battlefield, cards in hand, and the turn log](docs/media/aetherfall-board.png)

<details>
<summary>Watch the animated match preview</summary>

A short, silent AI-vs-AI capture showing cards entering play, combat effects, and the turn log recording the exchange.

![Animated Aetherfall match with cards moving into play and combat effects appearing on the board](docs/media/aetherfall-match.gif)

</details>

## Play from source

Install the **.NET 11 SDK**, then run these commands from the repository root, where `CardGame.slnx` lives. The client uses MonoGame DesktopGL and builds with C# 15.

```sh
dotnet build CardGame.slnx
dotnet run --project src/CardGame.Game
```

Choose **Play vs AI**, select your deck and an opponent deck, then choose **Start Match**. The in-game **How to Play** screen covers the full turn sequence.

### Controls

| Input | Action |
| --- | --- |
| **Left-click** | Play a card, select an attacker or blocker, or choose a target. |
| **Right-click** | Attach a hand card as a shard, activate an ability on a battlefield creature, or cancel a selection. |
| **Drag a hand card** | Drop it on the board to play it or on your hero bar to attach it as a shard. |
| **Hover a card** | Inspect a larger view and its rules. |
| **Space** | End the turn or pass during a Reaction window. |
| **Enter** | Confirm the current action, such as an attack or block. |
| **Esc** | Cancel targeting or open the pause menu during a match. |
| **F10** | Switch between Fancy and Procedural. |

## Development

| Path | Contents |
| --- | --- |
| [`Directory.Build.props`](Directory.Build.props) | Shared runtime, language, and version settings. |
| [`src/CardGame.Core`](src/CardGame.Core) | Deterministic rules engine, card data, ability parser, AI, and match simulator. |
| [`src/CardGame.Game`](src/CardGame.Game) | MonoGame client, screens, rendering, and bundled presentation assets. |
| [`tests/CardGame.Tests`](tests/CardGame.Tests) | xUnit tests for rules, keywords, card data, versioning, and seeded simulations. |

```sh
dotnet test CardGame.slnx
dotnet run --project src/CardGame.Game -- --shots ./screenshots
```

The second command visits the main screens, runs a seeded AI-vs-AI demo, and writes PNG captures into `./screenshots` before exiting. Aetherfall is in alpha and deck balance is still being tuned.

See the [changelog](docs/CHANGELOG.md), [source guide](src/README.md), [development guide](docs/dev/DEVELOPMENT.md), and [support information](docs/SUPPORT.md).

## License and credits

Copyright © 2026 Shovelchick Games. Aetherfall is distributed under the [Apache 2.0 License](LICENSE). See the [third-party notices](docs/NOTICES.md) and the [Fancy artwork credits and generation prompts](src/CardGame.Game/Content/Fancy/ART.md).
