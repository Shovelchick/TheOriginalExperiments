<!-- 261205_documentation -->

# Queen of the Darkness: Troubleshooting

**The game stops with an error that names a file.**
A setting in `AppData/` is missing, misspelled, or refers to something that does not exist. The error names the file and the field. Fix that file, or if you are running a published copy, delete its `AppData` folder so the original files are unpacked again.

**A keyword makes the game refuse a set.**
The loader refuses a keyword the game does not run yet. Only the twelve keywords defined in `Card/Keywords.json` can be used on cards.

**A card's keywords are not applied.**
Cards with the same name must match in every set. Check that the same keywords are on the card in each of Unlimited, Alpha and Beta.

**The title's buttons overlap or are cut off.**
The title screen shrinks its buttons when the window is short. Make the window taller.

**Esc on the title screen is asking me to exit.**
That is the exit question. Click Stay, or press Esc or N, to keep playing.

**The game builds but a test fails after I changed the data.**
The tests read the real `AppData` folder. Check the error for the file named, and the test that refers to it.
