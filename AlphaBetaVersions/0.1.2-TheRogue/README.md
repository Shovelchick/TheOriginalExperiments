<div align="center">

  <img src=".github/repo/logo/TheRogue.png" alt="TheRogue">

  <h1>The Rogue</h1>

  <h4>Dungine v0.1.2</h4>

</div>

<h4 align="center">

  [Manual](docs/man/README.md)&nbsp;&bull;&nbsp;[Changelog](docs/CHANGELOG.md)&nbsp;&bull;&nbsp;[Roadmap](docs/ROADMAP.md)&nbsp;&bull;&nbsp;[Known Issues](docs/KNOWN-ISSUES.md)&nbsp;&bull;&nbsp;
  [FAQ](docs/FAQ.md)&nbsp;&bull;&nbsp;[Notices](docs/NOTICES.md)

</h4>

**The Rogue** is a card battler, and the third game in a series that builds toward a complex card/RPG, after *The Knight* and *The Wizard*. It builds on *The Wizard's* engine and art. You face a campaign of opponents, each with its own 40-card deck: you cast creatures, sorceries and instants with Mana, and your creatures attack and block. Instants can be cast at any time and resolve on a stack, newest first.

---

## How it is built

The game is a MonoGame project (C#, .NET) in `src/`. The code is only the engine. All content is data in `src/AppData/` as PascalCase JSON: card sets, decks, characters and mobs, rules, the board's layout and words, and the order of the screens. Broken data shows an error box naming the file and line.

- **Cards** live in sets in `AppData/Set/`. A card can name a `"color"`, and a colored card is drawn on that color's frame from `AppData/Card/Frames/`, with its words placed by `AppData/Card/Frames.json`. A card with no color keeps the plain look. The Rats' and Zombies' cards are Purple, and the Alpha00 set (`Set/Alpha00.json`) holds 150 White, Blue and Green cards: the Knight plays White, the Wizard plays Blue and the Rogue is Green. A mob owns its cards in its own file.
- **Decks** are 40 cards with at most 4 copies of any card. Actors and mobs keep their decks in their JSON, and `AppData/Match.json` lists the opponents.

## Build and run

```bash
dotnet build src/TheRogue.csproj
dotnet test
```

## Publish

```bash
dotnet publish src/TheRogue.csproj -c Release -r win-x64
dotnet publish src/TheRogue.csproj -c Release -r osx-arm64
```

Publishing makes a self-contained executable and, beside it, `AppData.pak`. The first time the game runs it unpacks the pack to an `AppData/` folder beside itself. After that `AppData/` is never updated, so test a published build from a fresh copy of the publish folder (the executable and `AppData.pak` only).

## More

- [AGENT.md](AGENT.md): the series conventions and the instructions for AI coding agents.
- [The making of The Rogue](https://github.com/ShovelchickGames/Dungine/blob/development/docs/making-of/0.1.2/README.md): the story of how the game gets built, chapter by chapter.
- [Lore](docs/lore/README.md): world-building, marked Canon, Proposed or Open.
- [Manual](docs/man/README.md), [Changelog](docs/CHANGELOG.md) and [release notes](docs/rn/rn1.0.md) for version 1.0.0.0.

---
