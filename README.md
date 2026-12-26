# Radiowave

![Static Badge](https://img.shields.io/badge/CLAUDE-VIBECODED?style=for-the-badge&logo=claude&label=VIBECODED&labelColor=%23333333&color=%23de7356)

<p align="center"><img src="icon.png" alt="Radiowave icon: a radio tuner with a wave on an orange terminal screen" width="128"></p>

An in-game cheat menu for [SIGNALIS](https://store.steampowered.com/app/1262350/SIGNALIS/): the cheats of the WeMod
trainer and a few more. Press <kbd>F1</kbd> in the game.

It comes in two separate versions with the same cheats and the same menu. Use the one for the mod loader you have:

| Version | For | File | Thunderstore package |
|---|---|---|---|
| MelonLoader | [MelonLoader 0.5.7][melonloader], which mod managers (r2modman, the Thunderstore app) set up | `Mods/Radiowave.dll` | `ELEVATED-Radiowave` |
| BepInEx | [BepInEx 6 for IL2CPP][bepinex], installed by hand | `BepInEx/plugins/ELEVATED-Radiowave/Radiowave.dll` | `ELEVATED-Radiowave_BepInEx` |

Install one of them, not both: they are the same mod, and the two together were never tried.

![The cheat menu on its Inventory tab, over a save room](docs/menu.png)

## Cheats

| Tab | Cheat | What it does |
|---|---|---|
| Player | Immortal | Enemy attacks do nothing to you |
| Player | Invisible | Enemies don't wake up, and those that chase or attack you go back to sleep |
| Player | Heal to Full | Restores all health |
| Player | Noclip | Walk through walls and doors |
| Inventory | Unlimited Ammo | The magazine of the weapon in hand stays full |
| Inventory | Unlimited Taser | The stun prod is not used up |
| Inventory | Unlimited Flares | Signal flares are not used up |
| Inventory | Set Inventory Slots | 1 to 9000 slots instead of the game's own limit |
| Inventory | Add Item | Any of the game's 115 items, 1 to 900 at a time, picked from a list with filters |
| Weapons | Rapid Fire | A tenth of the pause between two shots |
| Enemies | One-Hit Kills | Any hit kills, and the enemy doesn't get back up |
| Enemies | No Enemies | Rooms you enter have no enemies in them |
| Enemies | Kill Enemies in Room | Brings down every enemy that is active right now |
| Game | Interactions Always Visible | Marks everything in the room you can look at, take, open or use |
| Game | Door Interactions Always Visible | Door signs (open, locked, broken) show from anywhere in the room |
| Game | Game Speed | 0.1x to 20x |
| Game | Reveal Map | Puts every room of the current area on the map |
| Game | Unlock Doors | Unlocks every locked door of the current area |

All eleven cheats of the WeMod trainer are there (Immortal, Invisible, Unlimited Ammo, Unlimited Taser, Set Inventory
Slots, Add Item, Rapid Fire, One-Hit Kills, both Interactions cheats, Game Speed); the other seven are extras. Two of
WeMod's limits are gone: Invisible works at once, without leaving the room, and the inventory cheats don't need the
inventory to be opened first.

![Interactions Always Visible and Door Interactions Always Visible in a save room](docs/interactions.png)

## Using it

- <kbd>F1</kbd> opens and closes the menu. While it is open the mouse is free and the game ignores it.
- Every cheat can have a hotkey: click the button on the right of its row and press a key. <kbd>Backspace</kbd>
  removes the hotkey, <kbd>Esc</kbd> cancels. A hotkey shows a short note in the corner when it switches a cheat.
- **Settings** changes the menu key and the size of the menu, and has a button that switches every cheat off.
- Cheats that are on stay on the next time you start the game.

Everything is saved in one file, which appears after the first start and which the menu writes for you:

| Version | File | Sections |
|---|---|---|
| MelonLoader | `UserData/Radiowave.cfg` | `[Radiowave]` for General, then `[Radiowave_Cheats]`, `[Radiowave_Hotkeys]`, `[Radiowave_Values]` |
| BepInEx | `BepInEx/config/com.elevated.radiowave.cfg` | `[General]`, `[Cheats]`, `[Hotkeys]`, `[Values]` |

| Section | Key | Default | Meaning |
|---|---|---|---|
| General | `MenuKey` | `F1` | Opens and closes the menu |
| General | `MenuScale` | `0` | Size of the menu; 0 follows the height of the window (1 at 1080p) |
| General | `ShowToasts` | `true` | The note in the corner |
| Cheats | one key per switch, e.g. `Immortal` | `false` | On or off |
| Hotkeys | one key per cheat, e.g. `HealToFull` | `None` | A Unity key name |
| Values | `InventorySlots` | `12` | Slots while Set Inventory Slots is on (1 to 9000) |
| Values | `GameSpeed` | `2` | Speed while Game Speed is on (0.1 to 20) |
| Values | `AddItemChoice`, `AddItemAmount` | `Health50`, `1` | What Add Item adds |

## Installing

Both versions are made for SIGNALIS 2.2 "Krähe" on Steam.

### MelonLoader version

With r2modman or the Thunderstore app: install `Radiowave`; MelonLoader comes with it.

By hand: put [MelonLoader 0.5.7][melonloader] into the game folder (next to `SIGNALIS.exe`), start the game once, then
copy `Radiowave.dll` into the game's `Mods` folder. The first start is slower and needs the internet: MelonLoader
downloads its tools and reads the game's code.

On Linux (Proton), Wine must be told to load MelonLoader's `version.dll`: set the game's launch options in Steam to

```sh
WINEDLLOVERRIDES="version=n,b" %command%
```

### BepInEx version

Needs [BepInEx 6 for IL2CPP games][bepinex] (a bleeding edge build, `BepInEx-Unity.IL2CPP-win-x64`; made and tested
with be.793).

1. Unpack BepInEx into the game folder (next to `SIGNALIS.exe`) and start the game once. The first start takes a
   minute: BepInEx reads the game's code.
2. Copy `Radiowave.dll` to `BepInEx/plugins/ELEVATED-Radiowave/`.

On Linux (Proton), Wine must be told to load BepInEx's `winhttp.dll`. Either set the game's launch options in Steam to

```sh
WINEDLLOVERRIDES="winhttp=n,b" %command%
```

or let `make bepinex` (below) write that into the game's own Proton prefix.

[bepinex]: https://builds.bepinex.dev/projects/bepinex_be
[melonloader]: https://thunderstore.io/c/signalis/p/Thunderstore/MelonLoader_Signalis/

## Building

The cheats and the menu are in `src/Common`; `src/BepInEx` and `src/MelonLoader` each hold one version's project and
its few lines for the loader (settings, log, frames). Both builds need the .NET SDK (6 or newer) and a game folder in
which their loader has started the game once, because the game's types are generated there: `BepInEx/interop` for
BepInEx, `MelonLoader/Managed` for MelonLoader.

```sh
make build                 # both: bin/BepInEx/Release/Radiowave.dll and bin/MelonLoader/Release/Radiowave.dll
make build-bepinex         # one of them
make build-melonloader
make install               # the BepInEx plugin into the game's BepInEx/plugins
make uninstall
make install-melonloader   # the MelonLoader mod into MELON_DIR/Mods
make uninstall-melonloader
make package               # both Thunderstore zips into dist/ (see package.sh)
make icon                  # draw icon.png again (tools/make_icon.py)
make bepinex               # put BepInEx into the game folder and set the winhttp override in its Proton prefix
make unbepinex             # take BepInEx out again, plugins and configs included
```

`GAME_DIR` (the game), `MELON_DIR` (a game folder or mod manager profile with MelonLoader), `PREFIX` and `BEPINEX_SRC`
(an unpacked BepInEx build) can be given on the command line; the defaults are the Steam library in
`~/.local/share/Steam` and the test rig's copies.

Name, version, descriptions and dependencies of the two packages are in `thunderstore.conf`; their pages are
`thunderstore/melonloader/README.md` and `thunderstore/bepinex/README.md`. The SIGNALIS community on Thunderstore has
only a MelonLoader pack, so the BepInEx package has no dependencies and its page tells people to install BepInEx by
hand.

## How it was tested

`tools/rig.sh run --loader melonloader --test all` (or `--loader bepinex`) starts a private copy of the game offscreen
(own folder, own Proton prefix, a copy of the saves, no sound), loads a save and checks every cheat, with the cheat off
as the control where that is possible: a hit costs 4 health without Immortal and none with it, 40 clicks in 5 seconds
fire 10 shots without Rapid Fire and 40 with it, and so on. The menu is opened and clicked with a real key press and
mouse clicks. The last runs: 22 checks with each version, all passed.

What the test can't show:

- **No Enemies** is the game's own switch for its developers; the test only sees that the switch is set.
- **One-Hit Kills** was tried on regular enemies, not on bosses.
- The MelonLoader version ran in a game folder with the MelonLoader pack unpacked into it, not in a mod manager's
  profile.

The game only starts with the Steam client running (its DRM asks it), so Steam shows SIGNALIS as running during a
test. `tools/rigmod` keeps a test from earning achievements.

For looking into the game's code there are `tools/types.py` (name lists from Il2CppDumper's output),
`tools/decompile.sh` (one method through Ghidra) and `tools/xref.py` (who uses a class, a string or a method).

## License

[MIT](LICENSE)
