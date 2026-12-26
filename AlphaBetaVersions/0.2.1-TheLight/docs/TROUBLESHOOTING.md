# TheLight: Troubleshooting

## The build fails

Check that the .NET SDK is 11.0.100 or a later 11.0 feature band (`dotnet --version`; `global.json`). Warnings are treated as errors here, so fix any warning the build names.

## The game says a setting is missing or wrong

A missing or misspelled setting is an error that names the file. Open that file in `AppData/` and fix the named field. File names are case-sensitive on macOS and Linux.

## A published game shows old data

The game unpacks `AppData.pak` only the first time it runs and then reads the `AppData/` folder beside it. After installing a new build over an old one, delete that `AppData/` folder so the new pack unpacks.

## Debug mode does not turn on

Create an empty `debug.mode` file in the *runtime* `AppData/` folder, beside `Game/` (a build, a published copy and each of the Debug and Release outputs have their own), then restart. Builds never create the file. Start the game with `QOTD_DIAGNOSTICS=1` to log the marker path it looked for and whether debug mode is enabled.

## No sound

With no audio device the game stays quiet. Town ambience pauses when the window loses focus. Voices play only when a portrait on the card board is clicked.

## A voice mispronounces a word

Add the word to `AppData/Game/Pronunciations.json`, spelled out sound by sound (see the [AppData guide](../src/AppData/README.md)). No rebuild is needed beyond copying the file beside the game.

## Play opens the town, not a match

That is how 0.1.0.0 is set up. See [Known issues](KNOWN-ISSUES.md).

## Esc asks a question I did not expect

Esc and the window's Close button ask the screen's own question: exit on the title screen, leave town in the town, forfeit on the card board.
