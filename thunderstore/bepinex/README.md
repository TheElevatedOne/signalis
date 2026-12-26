# Radiowave BepInEx

![Static Badge](https://img.shields.io/badge/CLAUDE-VIBECODED?style=for-the-badge&logo=claude&label=VIBECODED&labelColor=%23333333&color=%23de7356)

![Icon](https://raw.githubusercontent.com/TheElevatedOne/radiowave/refs/heads/main/icon.png)

An in-game cheat menu for SIGNALIS: the cheats of the WeMod trainer and a few more. Press **F1** in the game.

**This is the BepInEx 6 version, and it is installed by hand.** The mod managers set SIGNALIS up with MelonLoader,
which can't load it: with a mod manager or MelonLoader, get [Radiowave][melonloader-version] instead. The two are the
same mod, so install only one.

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

Radiowave needs [BepInEx 6 for IL2CPP games][bepinex] (a bleeding edge build, `BepInEx-Unity.IL2CPP-win-x64`; made
and tested with be.793) and SIGNALIS 2.2 "Krähe" on Steam.

1. Unpack BepInEx into the game folder (next to `SIGNALIS.exe`) and start the game once. The first start takes a
   minute: BepInEx reads the game's code.
2. Put the contents of this package's `plugins/` into `BepInEx/plugins/ELEVATED-Radiowave/`.

On Linux (Proton), Wine must be told to load BepInEx's `winhttp.dll`: set the game's launch options in Steam to

```sh
WINEDLLOVERRIDES="winhttp=n,b" %command%
```

Radiowave has not been tried in a game folder that also has MelonLoader in it.

[bepinex]: https://builds.bepinex.dev/projects/bepinex_be
[melonloader-version]: https://thunderstore.io/c/signalis/p/ELEVATED/Radiowave/

## Configuration

Everything is saved in `BepInEx/config/com.elevated.radiowave.cfg`, which appears after the first start. The menu
writes it for you.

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

## Known limits

- **One-Hit Kills** was tried on regular enemies, not on bosses.
- **No Enemies** is a switch the game's developers left in; it takes effect in the next room you enter.
- **Unlimited Ammo** keeps the magazine full, so the weapon never reloads and no ammunition is used up.

## Contact

Report bugs at [github.com/TheElevatedOne/radiowave/issues](https://github.com/TheElevatedOne/radiowave/issues), with
your `BepInEx/LogOutput.log` and what you did before it went wrong.
