# Radiowave

![Static Badge](https://img.shields.io/badge/CLAUDE-VIBECODED?style=for-the-badge&logo=claude&label=VIBECODED&labelColor=%23333333&color=%23de7356)

![Icon](https://raw.githubusercontent.com/TheElevatedOne/radiowave/refs/heads/main/icon.png)

An in-game cheat menu for SIGNALIS: the cheats of the WeMod trainer and a few more. Press **F1** in the game.

This is the MelonLoader version, the one a mod manager installs. If you run the game with BepInEx 6 instead, get
[Radiowave BepInEx][bepinex-version]; the two are the same mod, so install only one.

![The cheat menu on its Inventory tab, over a save room](https://raw.githubusercontent.com/TheElevatedOne/radiowave/refs/heads/main/docs/menu.png)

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

Every cheat starts off. Invisible works at once, without leaving the room, and the inventory cheats don't need the
inventory to be opened first.

![Interactions Always Visible and Door Interactions Always Visible in a save room](https://raw.githubusercontent.com/TheElevatedOne/radiowave/refs/heads/main/docs/interactions.png)

## Using it

- **F1** opens and closes the menu. While it is open the mouse is free and the game does not take your keys.
- Every cheat can have a hotkey: click the button on the right of its row and press a key. **Backspace** removes the
  hotkey, **Esc** cancels. A hotkey shows a short note in the corner when it switches a cheat.
- The **Settings** tab changes the menu key and the size of the menu, and has a button that switches every cheat off.
- Cheats that are on stay on the next time you start the game.

## Installation

Install with r2modman or the Thunderstore app; [MelonLoader for SIGNALIS][melonloader] is installed with it. The first
start with MelonLoader is slower and needs the internet: MelonLoader downloads its tools and reads the game's code.

To install by hand, put `Mods/Radiowave.dll` into the `Mods` folder of a game that has MelonLoader 0.5.7.

Made for SIGNALIS 2.2 "Krähe" on Steam. On Linux (Proton), Wine must load MelonLoader's `version.dll`; without a mod
manager, set the game's launch options in Steam to

```sh
WINEDLLOVERRIDES="version=n,b" %command%
```

[melonloader]: https://thunderstore.io/c/signalis/p/Thunderstore/MelonLoader_Signalis/
[bepinex-version]: https://github.com/TheElevatedOne/radiowave#installing

## Configuration

Everything is saved in `UserData/Radiowave.cfg`, which appears after the first start. The menu writes it for you.

| Table | Key | Default | Meaning |
|---|---|---|---|
| `[Radiowave]` | `MenuKey` | `"F1"` | Opens and closes the menu |
| `[Radiowave]` | `MenuScale` | `0.0` | Size of the menu; 0 follows the height of the window (1 at 1080p) |
| `[Radiowave]` | `ShowToasts` | `true` | The note in the corner |
| `[Radiowave_Cheats]` | one key per switch, e.g. `Immortal` | `false` | On or off |
| `[Radiowave_Hotkeys]` | one key per cheat, e.g. `HealToFull` | `"None"` | A Unity key name |
| `[Radiowave_Values]` | `InventorySlots` | `12` | Slots while Set Inventory Slots is on (1 to 9000) |
| `[Radiowave_Values]` | `GameSpeed` | `2.0` | Speed while Game Speed is on (0.1 to 20) |
| `[Radiowave_Values]` | `AddItemChoice`, `AddItemAmount` | `"Health50"`, `1` | What Add Item adds |

## Known limits

- **One-Hit Kills** was tried on regular enemies, not on bosses.
- **No Enemies** is a switch the game's developers left in; it takes effect in the next room you enter.
- **Unlimited Ammo** keeps the magazine full, so the weapon never reloads and no ammunition is used up.
- Not tried together with other SIGNALIS mods.

## Contact

Report bugs at [github.com/TheElevatedOne/radiowave/issues](https://github.com/TheElevatedOne/radiowave/issues), with
your `MelonLoader/Latest.log` and what you did before it went wrong.
