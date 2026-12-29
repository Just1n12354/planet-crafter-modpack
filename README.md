# Justin Helfer - quality of life mod for The Planet Crafter

No free items, no speed boost, no teleport. It shows information and moves items you already own.

This is an unofficial fan mod, not affiliated with Miju Games.

## Features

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
2. Close the game and run `powershell -ExecutionPolicy Bypass -File build.ps1` (Windows, uses the C# compiler that ships with Windows).

Tested with game version 2.210 and BepInEx 5.4.23.6, single player. As a co-op guest some chest counts may be missing.

Optional: works together with akarnokd's *Craft From Nearby Containers* and *Auto Store* (pinned materials stay in your backpack). Neither is required or included.

## Deutsch

Komfort-Mod ohne Cheats wie Gratis-Items, Tempo oder Teleport: Bauliste anheften, Material aus den Kisten holen, Kisten finden, Todesmarker. Alle Tasten stehen oben in der Tabelle und im Spiel unter Esc > ModHilfe.

## License

MIT
