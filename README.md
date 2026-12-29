# Planet Crafter Modpack

My quality-of-life setup for The Planet Crafter: my own mod **Justin Helfer** plus five mods by [akarnokd](https://github.com/akarnokd/ThePlanetCrafterMods).

| Mod | Author | What it does |
|---|---|---|
| Justin Helfer | me | pin blueprints, fetch from chests, find chests, death marker |
| (Cheat) Craft From Nearby Containers | akarnokd | build and craft with items from chests within 40 m (Home toggles) |
| (Cheat) Auto Store | akarnokd | K stores your backpack into nearby chests |
| (UI) Continue | akarnokd | continue button in the main menu |
| (UI) Inventory Move Multiple Items | akarnokd | move several items at once |
| (UI) Mod Config Menu | akarnokd | change mod settings in game |

My own mod gives no free items, no speed boost and no teleport. It shows information and moves items you already own. The two mods marked "(Cheat)" by their author make chest handling easier than in the base game; delete their folders if you do not want that.

![overview](docs/modpack.svg)

The same diagram, editable: [docs/modpack.excalidraw](docs/modpack.excalidraw)

## Justin Helfer

This is an unofficial fan mod, not affiliated with Miju Games.

| Key | What it does |
|---|---|
| P | Point at a blueprint: pin its materials to the screen with have / needed counters (max. 4) |
| Shift+P | Pinned blueprint: plan 2x, 3x ... up to 10x |
| H | Point at a blueprint: move the missing materials from your chests (current planet) to your backpack |
| V (hold) | Mark the chests that contain missing materials |
| J | Key overview |
| I | Hide / show everything from this mod |
| O | Remove all pinned lists and the death marker |
| Esc | "ModHilfe" button: full explanation, German or English |

Also: a marker where you died, a combined shopping list, sub-recipes for missing parts, and a small info line (time, play time, backpack slots).

Note: H moves items from chests at any distance on the current planet. If that is too convenient for you, unbind it in the config.

Keys can be changed in `BepInEx/config/justin.planetcrafter.helfer.cfg`. In-game labels are German; the help screen is also available in English.

## Install

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (x64) into the game folder and start the game once.
2. Close the game and run `powershell -ExecutionPolicy Bypass -File install.ps1`.

The script downloads akarnokd's mods from the official v810 release and builds mine with the C# compiler that ships with Windows. Only want my mod? Run `build.ps1` instead.

Tested with game version 2.210 and BepInEx 5.4.23.6, single player. As a co-op guest some chest counts may be missing. If you have akarnokd's *Pin Recipe to Screen*, remove it, or you get two lists.

## Deutsch

Modpack aus meinem Mod und fünf Mods von akarnokd. Installieren mit install.ps1. Mein Mod: Bauliste anheften, Material aus den Kisten holen, Kisten finden, Todesmarker. Alle Tasten stehen oben in der Tabelle und im Spiel unter Esc > ModHilfe.

## Support

The mod is free. If you want to say thanks: [paypal.me/ImJustinin](https://paypal.me/ImJustinin)

## License

My code: MIT. The akarnokd mods are Apache-2.0, are not part of this repository and are downloaded from the author. This is an unofficial fan project, not affiliated with Miju Games.
