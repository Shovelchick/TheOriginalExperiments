❰ [Manual contents](README.md)

# Command-line options

Normal players do not need any options. They are mainly for starting in Fancy mode and for the automated checks used to verify the game.

## Contents

* [Running with options](#running-with-options)
* [Options](#options)
* [Examples](#examples)
* [Output files](#output-files)

## Running with options

With `dotnet run`, put the options after `--`:

```powershell
dotnet run --project src/SurviveThis -c Release -- --fancy
```

Or run the built program directly, from the repository root:

```powershell
.\src\SurviveThis\bin\Release\net11.0\SurviveThis.exe --fancy
```

## Options

| Option | Effect |
|--------|--------|
| `--fancy` | Start in Fancy graphics mode instead of Procedural. |
| `--smoke [seconds]` | Unattended test mode. A simple bot plays the game for the given number of simulated seconds (default 600), then writes a report and exits. Audio is off. |
| `--timescale N` | With `--smoke`, runs N simulation steps per frame, so a run finishes faster. Default 8. |
| `--god` | With `--smoke`, keeps the bot at full health so it can play a whole run. |
| `--toggle` | With `--smoke`, switches Procedural and Fancy every 15 simulated seconds, to test mode switching. |
| `--shots DIR` | With `--smoke`, saves screenshots to `DIR` at 1, 3, 6 and 9 minutes, plus the first level-up menu and the end screen. The report is also written there. |
| `--audiotest [DIR]` | Opens no window. Renders the soundtrack and two voice lines, prints checks (including a self-test of the WAV parser used for macOS voice files), and writes `soundtrack-loop.wav` and `audio-report.txt` to `DIR` (default: the program's folder). |

`--smoke` is a test aid, not a game mode. Its bot is simple and is not representative of a human player.

## Examples

Run a full ten-minute bot session at 12 times speed in Fancy mode and save screenshots (replace the folder with one that suits you):

```powershell
.\src\SurviveThis\bin\Release\net11.0\SurviveThis.exe --smoke 600 --timescale 12 --fancy --god --shots C:\Temp\shots
```

Render the soundtrack to a file you can listen to:

```powershell
.\src\SurviveThis\bin\Release\net11.0\SurviveThis.exe --audiotest C:\Temp\audio
```

## Output files

| File | Written by | Contents |
|------|------------|----------|
| `smoke-report.txt` | `--smoke` | One line per toggle (with `--toggle`) and a final summary: end state, time, level, kills, health, weapons, upgrades taken and what dealt the last hit. |
| `t01min.png`, `t03min.png`, `t06min.png`, `t09min.png` | `--smoke --shots` | Screenshots at those minutes, if the run lasts that long. |
| `levelup-menu.png`, `victory.png` or `gameover.png` | `--smoke --shots` | The level-up menu and the end screen. |
| `soundtrack-loop.wav`, `audio-report.txt` | `--audiotest` | The rendered loop, and its length, peak level, loudness, any invalid samples and the voice-render results. |

❰ [Manual contents](README.md)
