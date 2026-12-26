❰ [Manual contents](README.md)

# Fancy mode

The game has two graphics modes. Press `F10` at any time, including mid-run, to switch between them. A message at the bottom of the screen confirms the current mode.

| | Procedural (default) | Fancy |
|---|----------------------|-------|
| Look | Flat, clean shapes on a tiled floor. | Lit, shaded sprites on textured ground with props and fog. |
| Effects | Simple particles. | Trails, sparks, smoke, shockwaves, freeze-frames and screen flashes. |
| Music | None. | A looping rock soundtrack. |
| Voice | None. | Announcer lines. |

The mode resets to Procedural each time you start the game. To start in Fancy, use the `--fancy` option in [Command-line options](COMMAND-LINE.md).

![Fancy mode gameplay: lit hooded keeper with a lantern, shaded enemies with glowing eyes, scenery such as dead trees and tombstones, and drifting fog.](images/gameplay-fancy.jpg)

*Fancy mode at 3:00.*

## What changes visually

Fancy mode is a more atmospheric, stylised look. It is **not** photorealistic: all of its art is generated in code, and the project contains no photographs or image assets.

* **Characters.** Sprites are lit from the upper left with highlights and rim light. Enemies have glowing eyes, and each type has its own silhouette. The keeper has a flowing cloak and a flickering lantern that lights the ground around them.
* **World.** The ground is a textured, mossy surface with cracks. Scenery props such as tombstones, dead trees, rocks, bones, grass and glowing mushrooms are scattered across it. Fog drifts across the screen, embers float through the air, and the screen edges are darkened.
* **Effects.** Projectiles leave glowing trails. Hits throw sparks, defeated enemies burst into sparks and smoke, and rings of light expand on kills, level-ups and boss events. Big impacts cause a brief freeze-frame. The screen flashes on level-up, when you are hurt, on boss kills and at dawn.

## Soundtrack

A looping, hard-rock track plays in Fancy mode: an 8-bar loop in A minor at 144 beats per minute, with distorted power chords, bass, drums and a lead guitar with echo. It is synthesised by the game at start-up, so there are no audio files. It quietens during pause, level-up and game-over screens.

The music is rendered on a background thread the first time you switch to Fancy, so it can begin a moment after the switch.

## Voice announcements

Announcer lines are spoken in Fancy mode, and each also shows as a banner on screen.

| Event | Line |
|-------|------|
| Every 100 kills up to 1000, then every 500 up to 6000 | "100 kills!", "200 kills!" and so on |
| Health falls below 30% (at most once every 20 seconds) | "Low health!" |
| A boss spawns | "Boss incoming!" |
| A boss is defeated | "Boss defeated!" |
| A moth swarm starts | "Swarm incoming!" |
| You level up | "Level up!" |
| Dawn arrives | "Dawn has come. You survived!" |
| Your health reaches zero | "You have fallen." |

More important lines interrupt less important ones. "Level up!" is the lowest priority and is skipped if another line is playing.

### Requirements

Voice lines come from the system's own speech engine:

| Platform | Engine | Status |
|----------|--------|--------|
| Windows | The `System.Speech` package, using an installed male voice if one is available. | Tested. |
| macOS | The system `say` command (`/usr/bin/say`), which renders each line to a temporary WAV file using the default system voice. | Implemented but **not tested on a Mac**. The audio-file parsing was checked with a synthetic file only. |
| Anything else | None. | The banners still appear but there is no voice. |

The game renders the lines once, on a background thread, applies a little echo and a slightly lower pitch, and plays them as sound effects. This takes a few seconds after the first switch to Fancy.

On systems without that engine, Fancy mode still works, and the on-screen banners still appear, but the voice is silent.

## Testing the audio

You can check the generated audio without opening the game. See `--audiotest` in [Command-line options](COMMAND-LINE.md). It writes the soundtrack loop as a WAV file so you can listen to it.

❰ [Manual contents](README.md)
