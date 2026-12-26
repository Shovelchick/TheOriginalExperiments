# The Wizard: Troubleshooting

For problems during play, see also the [manual's table](man/README.md#troubleshooting).

## The game will not start

| What you see | What to do |
| --- | --- |
| A box saying `AppData.pak` is missing | Put `AppData.pak` in the same folder as `TheWizard.exe`. |
| A box saying the pack could not be unpacked | Move both files to a folder you can write to. If the box says the pack is damaged, copy it again. |
| A box naming a file in `AppData` | Fix that file, using the line number if one is given, or delete the whole `AppData` folder. |
| An error that began after getting a new version | Delete the `AppData` folder, so the new data is unpacked. |

## Something looks or sounds wrong

| What you see | What to do |
| --- | --- |
| Changes you made do not appear | Check that you edited the `AppData` folder beside the executable you are running, then restart the game. |
| Old cards or art after a new version | Delete the `AppData` folder. |
| No sound | Check the computer has an audio device and its volume is up. |
| Some characters show as `?` | The font only has the characters listed in `AppData/Fonts`. See the [AppData guide](../src/AppData/README.md#generated-images). |

## Building from source

| What you see | What to do |
| --- | --- |
| The SDK is not found, or is too old | Install the .NET 11 SDK. `global.json` names the version. |
| `TheWizard.exe` is being used by another process | Close the game, then build again. |
| Publishing fails to zip `AppData` | A file in `src/AppData` is open in another program. Close it and publish again. |
| Warning `NETSDK1244` when publishing | Expected. Nothing needs doing. |
| A replaced image still shows the old one in a build | A build only copies newer files. Delete the copy under `src/bin` and build again. |
