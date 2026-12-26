<!-- 261205_documentation -->

# Queen of the Darkness: Frequently asked questions

**Where are my settings kept?**
The phase-strip triangles are saved in `preferences.json` in a `QueenOfTheDarkness` folder inside your user's application-data folder. Delete that file to go back to the defaults.

**I changed a file in `AppData/`, and the game has not picked it up.**
If you are running a published copy, delete the `AppData` folder beside the game. The game unpacks `AppData.pak` only the first time it runs. If you are running from source, rebuild.

**Why can't I make the window smaller than 1280×720?**
The board is designed for that size, and it keeps its 16:9 shape while you resize it. The Collection has the same minimum but can take any shape.

**Why are the cards in the Collection in alphabetical order?**
The Collection lists each set's cards by name. The order of the set's file is not used there.

**Why do some cards not have keywords?**
Only cards whose 2ED match is certain carry keywords. Three Unlimited keyword groups and the uncertain spells are waiting for the owner (see [Known issues](KNOWN-ISSUES.md)).

**Why does the logo show, and where is the Dungine video?**
The studio logo is the first screen. The Dungine video and the older intro are kept in the source, but they are not in the game's flow.

**Why does my hand show only keyword names?**
At rest, a card in your hand shows its keyword labels only, such as "Revive 2". Raise or enlarge the card to see its reminder text.

**Can I play Charm or Relic cards?**
No. They are recognised, but no card has one, and their rules are not set yet.
