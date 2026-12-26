# The Dragon: Troubleshooting

**The game stops at start with an error box.** A missing or misspelled setting in `AppData` stops the game with a message that names the file, and the line where it can. Fix that file, or delete the whole `AppData` folder beside a published game to unpack the original files again.

**A published game still behaves like the old version.** It unpacks `AppData.pak` only on its first run. Delete the `AppData` folder beside the executable and start the game again.

**A set's cards are missing after updating.** Sets now live in `Set/<Name>/<Name>.json`. A flat file left over in `Set/` (such as `Set/AlphaOne.json`) is ignored. A set folder without a file named after the folder is skipped.

**A card has no picture.** Its art is a PNG named for its id in its set's folder, such as `Set/AlphaOne/ALP1-Cinder_Magmite.png`. Check the spelling and capitals exactly; macOS and Linux can be case-sensitive.

**A set icon does not appear.** The set's JSON must name the file (`"icon": "Icon.png"`) and the file must be in the set's folder. A named file that is missing stops the game with an error naming it. Only full cards show it, not cards in hand at rest.

**The window will not get bigger.** It keeps its 1200×700 shape and cannot be larger than your desktop.

**The hand seems to cover the sort controls or the slots.** The hand's height is `handShownFraction` in `GameBoard/GameBoard.json`.

**Building from source.** Use the .NET SDK named in `global.json` (11.0.100 or a later feature band). From the repository root: `dotnet build`, then `dotnet test`. `dotnet publish src/TheDragon.csproj -c Release` makes a single-file executable and `AppData.pak`.
