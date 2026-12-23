# Gloom & Glitter

**Version 0.0.3 · Alpha**

*A gothic Metroidvania, served with a side of sequins.*

![Gloom & Glitter Fancy title art with a silver Gothic wordmark, rainbow ampersand, and jeweled lettering](src/GloomAndGlitter/Content/Fancy/title.png)

The Valley of Eternal Night is dark, damp and deadly serious. Its gargoyles brood, its
bishops chant, and its vampire count has not smiled in four hundred years. Then **Lux Valentine**
walks in with a pompadour, a rainbow sequin jacket, glitter heels, and absolutely no indoor voice.

## Explore the valley

Explore twelve interconnected rooms across the Ashen Cathedral, Weeping Catacombs, Thornwood Cemetery, and Crimson Spire. The map helps you find your way back to sealed routes, and vanity mirrors save your progress. Spend the Glitter you collect at Madame Hemlock’s shop on supplies and gear.

Double jump from the start, then unlock Strut Dash to slip through Mourning Veils and Glitter Bombs to shatter cracked walls. In combat, strike upward to reach flying enemies or pose to stun enemies nearby. Use the Wardrobe to equip outfits and accessories alongside twelve weapons across five fighting styles, from whips and thrusts to projectiles. The valley has ten enemy types and eight boss encounters, each with dialogue and an enraged phase.

## Story beats

- **Ashen Cathedral.** Lux enters through the Nave of Ash to find the Count who blotted out the sun. Vesper guards the bell tower, and Archdeacon Morrowgrave keeps vigil over the relics of Saint Morrow.
- **Weeping Catacombs.** Past the Drowned Crypt, Lux meets the Mother of the Ossuary. Her gift, the Strut Dash, lets Lux return to passages blocked by Mourning Veils.
- **Thornwood Cemetery.** A giant hound stalks the graves, and Selenne, the Widow of the Moon, has her own grievance with the Count. Her Glitter Grenade Pouch gives Lux a way through cracked walls.
- **Crimson Spire.** Sir Hollowmere stands by his old oath, and Count Vauclair waits beyond him in the Throne of Eternal Night.

<details>
<summary>Ending spoilers</summary>

Vauclair admits that he kept the valley dark to hide how alone he was. After Lux defeats him, dawn returns in every color. The Count discovers that sunlight no longer burns him, and Lux invites him to brunch.

</details>

## Screenshots

![Lux in the candlelit Nave of Ash, beneath the stained glass of the Ashen Cathedral](docs/screenshots/nave-of-ash-fancy.png)

*The Nave of Ash in Fancy mode.*

![Lux jumping above a vanity mirror beneath the moon in Thornwood Cemetery](docs/screenshots/thornwood-cemetery.png)

*Double jumping through Thornwood Cemetery in Procedural mode.*

![The Wardrobe showing Lux’s equipment, item categories, and combat stats](docs/screenshots/wardrobe-fancy.png)

*The Wardrobe in Fancy mode, where you can compare and equip gear.*

## Play

From the repository root, run the game with the .NET 11 SDK and an OpenGL-capable graphics driver.

```sh
dotnet run --project src/GloomAndGlitter -c Release
```

The project also provides a .NET 10 build target.

```sh
dotnet run --project src/GloomAndGlitter -c Release -p:GgTargetFramework=net10.0
```

Press **F10** on the title screen or during play to switch graphics and audio modes.

- **Procedural** uses pixel art and the original synthesized soundtrack. It scales by whole pixels when the window fits the 480 × 270 canvas.
- **Fancy** uses realistic gothic textures and sprites, smoother animation, fog, lighting, and a stereo mix modeled on acoustic instruments and foley. It renders at the size of the 16:9 viewport, with crisp bitmap text and item icons.

## Controls

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Move | Arrows or WASD | D-pad or left stick |
| Jump / double jump | Z or Space, then press again in midair | A, then press again in midair |
| Attack / attack upward | X or J / hold Up or W while attacking | X / hold Up while attacking |
| Strut Dash, once unlocked | C, K, or Left Shift | RT or RB |
| Glitter Bomb, once unlocked | V or L | B |
| Pose to stun nearby enemies | T or P | Y |
| Interact with doors, mirrors, and shops | Up, W, or E | Up |
| Wardrobe | I or Tab | Back |
| Map | M | LB |
| Pause | Esc | Start |
| Confirm menus or advance dialogue | Enter, Z, or Space | A or Start |
| Switch graphics and audio modes | F10 | |
| Fullscreen | F11 or Left Alt+Enter | |

## Development

Gloom & Glitter uses MonoGame DesktopGL and .NET. The levels are ASCII tile maps, saves are JSON, and the music and sound effects are synthesized at runtime.

```sh
dotnet build src/GloomAndGlitter.slnx
dotnet test src/GloomAndGlitter.slnx
```

The xUnit suite covers gameplay systems, audio, art, and level reachability.

The scripted capture tour runs in a game window and writes PNGs to the specified folder. Use `--fancy` to start the tour in Fancy mode.

```sh
dotnet run --project src/GloomAndGlitter -c Release -- --capture screenshots
```

[Changelog](docs/CHANGELOG.md) · [Roadmap](docs/ROADMAP.md) · [Known issues](docs/KNOWN-ISSUES.md) · [Development guide](docs/dev/DEVELOPMENT.md)

## License

Copyright © 2026 A Pretty Cool Program. Distributed under the [Apache License 2.0](LICENSE).
