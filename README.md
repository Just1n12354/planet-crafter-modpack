# Planet Crafter Modpack

Quality-of-life mods for **The Planet Crafter**. My own mod **Justin Helfer** plus five mods by [akarnokd](https://github.com/akarnokd/ThePlanetCrafterMods).

![overview](docs/overview.svg)

## Install (Windows)

1. Put [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (x64) into the game folder and start the game once.
2. Close the game.
3. Download this repository (green **Code** button, **Download ZIP**), unpack it and double-click **install.bat**.

Game in another folder? Run `install.ps1 -GameDir "D:\...\The Planet Crafter"`.

## Keys (Justin Helfer)

| Key | What it does |
|---|---|
| P | Point at a blueprint: pin its materials to the screen (max. 4) |
| Shift+P | Plan it 2x, 3x ... up to 10x |
| H | Point at a blueprint: fetch the missing materials from chests within 40 m |
| V | Store your backpack into nearby chests that already hold the same item (Auto Store, pinned materials stay) |
| B (hold) | Show the chests that contain missing materials |
| J | Key overview |
| I | Hide / show the mod |
| O | Clear pinned lists and death marker |
| Esc | **ModHilfe** button: everything explained, German or English |

It also marks where you died and shows time, play time and backpack slots. The mod speaks German or English (follows your system language, switch it in **ModHilfe**).

Range of H: `Reichweite` in `BepInEx/config/justin.planetcrafter.helfer.cfg`, default 40 m, `0` = whole planet. All keys can be changed there too.

**Only my mod, without building:** download the ZIP from [Releases](https://github.com/Just1n12354/planet-crafter-modpack/releases/latest) and unpack it into `BepInEx/plugins`.

## What is in the pack

| Mod | Author | What it does |
|---|---|---|
| Justin Helfer | Justin | see above |
| (Cheat) Craft From Nearby Containers | akarnokd | craft and build with items from chests within 40 m |
| (Cheat) Auto Store | akarnokd | V stores your backpack into nearby chests |
| (UI) Continue | akarnokd | continue button in the main menu |
| (UI) Inventory Move Multiple Items | akarnokd | move several items at once |
| (UI) Mod Config Menu | akarnokd | change mod settings in game |

Justin Helfer gives no free items, no speed and no teleport. The two mods their author labels "(Cheat)" make chest handling easier than in the base game; delete their folders if you do not want that.

Tested with game version 2.210 and BepInEx 5.4.23.6, single player. As a co-op guest some chest counts may be missing. Remove akarnokd's *Pin Recipe to Screen* if you have it.

## Folders

- `src/` source code and build script of Justin Helfer
- `docs/` the diagram, also editable in [Excalidraw](docs/overview.excalidraw)

## Support

The mod is free. If you want, you can give me a little money: [paypal.me/ImJustinin](https://paypal.me/ImJustinin). Questions or wishes: open an issue here, I am happy to help.

## Deutsch

Modpack mit meinem Mod und fünf Mods von akarnokd. BepInEx 5 installieren, Spiel einmal starten und schliessen, dann `install.bat` doppelklicken. Im Spiel erklärt **Esc > ModHilfe** alles.

## License

My code: [MIT](LICENSE). The akarnokd mods are Apache-2.0 and are downloaded from the author during installation. Unofficial fan project, not affiliated with Miju Games.
