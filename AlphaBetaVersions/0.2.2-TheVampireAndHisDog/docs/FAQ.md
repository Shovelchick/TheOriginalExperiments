<!-- 261206_code -->
<!-- 261207_documentation -->

# The Vampire and his Dog: Frequently Asked Questions

## What is The Vampire and his Dog?

Game 8 in the Dungine series from Shovelchick Games, built on the engine and content of *TheLight* 0.1.0.0. It is at version 0.2.3.0; the next iteration is Dungine: Aragorn (0.2.4). See the [README](../README.md).

## Who are the vampire and his dog?

Not decided yet. See the [lore](lore/README.md).

## Can I play a match?

The card game works as it did in *TheLight*, but New Game opens *TheLight*'s town, which does not lead to a match. The [manual](man/README.md#the-card-game) shows how to point the game at the board.

## Where is the game's data?

In `src/AppData/`. It defines the game; the source is the engine. See the [AppData guide](../src/AppData/README.md).

## What can I do in the dungeon?

Walk its ten floors, take the stairs between them, and read the messages on its signs. There is nothing to find or fight yet. The [manual](man/README.md#the-dungeon) has the keys.

## How do I edit the dungeon's floors?

Turn on Design Mode (an empty `design.mode` file in the runtime `AppData/` folder), start the dungeon from the town's well and click the upper-left corner of the view. The [manual](man/README.md#design-mode-and-the-map-editor) explains the editor.

## Where did my edited floor go?

The editor saves into the runtime `AppData/` folder of the game you are running. Copy the floor file back to `src/AppData/DungeonCrawler/DungeonMap/` to keep it in the project.
