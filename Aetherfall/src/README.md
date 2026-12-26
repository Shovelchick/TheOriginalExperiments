# Aetherfall

Version 0.0.2. An original collectible card game for two players, built with MonoGame (DesktopGL), .NET 11 and C# 15.
Play against a heuristic AI, build 40-card decks from a 250-card launch set, and watch AI-vs-AI matches.

## Setting

The moon, Hollowmoon, has fallen and shattered the world of Aetherfall. Five factions fight over its shards:

| Faction | Identity |
| --- | --- |
| Cinderborn | Fire, burn and speed (aggro) |
| Tidecallers | Bounce, freeze and card draw (control) |
| Thornwild | Ramp, giants and healing |
| Gravesong | Drain, death triggers and reanimation |
| Sunforged | Healing, wide boards and auras |
| Unbound | Neutral cards playable in any deck |

## Rules summary

- 20 life. Decks are 40 cards with at most 3 copies of any card. Opening hand of 5 with one mulligan (redraw 4).
- **Resource system:** once per turn, attach a card from your hand face-down as a *shard*. A card costing N needs N ready shards, plus one shard of its own faction per 3 cost (Unbound cards need none).
- **Card types:** Creature, Spell, Relic (up to 4), Location (one), Champion (one), Reaction (cast when you are attacked).
- **Combat:** attackers are declared, the defender may cast Reactions, then assigns blockers. Summoning sickness applies unless a creature has Swift.
- **Keywords:** Swift, Soar, Skyguard, Pierce, Lifebond, Veil, Venom, Regrow, Plated, Quick, Fury, Shade, plus the numeric Overload.
- **Abilities:** triggered, activated and static, defined in a compact text DSL (e.g. `OnPlay: Damage(3)@Enemy`). Rules text on cards is generated from the parsed DSL, so it always matches behaviour.
- You lose at 0 life or when you must draw from an empty deck. A 120-turn cap decides by life total.

## Layout

```
src/CardGame.Core     rules engine, card model, ability DSL, 250-card data (embedded JSON), AI, simulator
src/CardGame.Game     MonoGame client (assembly "Aetherfall")
tests/CardGame.Tests  xUnit tests
```

The engine is deterministic and seedable (`Game` + `Rng`) and has no UI dependency.

## Build, run, test

Requires the .NET 11 SDK.

```
dotnet build CardGame.slnx
dotnet run --project src/CardGame.Game
dotnet test tests/CardGame.Tests
```

`dotnet run --project src/CardGame.Game -- --shots <dir>` renders the main screens and a demo AI-vs-AI match to PNG files and exits (used as a smoke test).

### Controls

Left-click plays a card, selects an attacker or picks a target. Right-click attaches a shard (hand), uses an ability (board) or cancels. Cards can be dragged from hand. Hover any card to zoom. Space ends the turn, Enter attacks or confirms, Esc pauses or cancels.

Custom decks are saved as JSON in `%AppData%\Aetherfall\Decks`.

## Tests

The suite covers core rules and every keyword, validation of the card set (250 unique cards, valid references, every effect implemented), and seeded AI-vs-AI simulations that must finish without exceptions or runaway games.

## Known limitations

- Fancy mode uses shared card illustrations and includes music and sound effects. Press F10 to switch to silent Procedural mode.
- The AI is greedy with no lookahead; deck balance is rough (Cinderborn is currently weakest).
- The built-in pixel font is ASCII-only.
