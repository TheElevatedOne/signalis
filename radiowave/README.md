# Radiowave

![Static Badge](https://img.shields.io/badge/CLAUDE-VIBECODED?style=for-the-badge&logo=claude&label=VIBECODED&labelColor=%23333333&color=%23de7356)

<p align="center"><img src="icon.png" alt="Radiowave icon: a radio tuner with a wave on an orange terminal screen" width="128"></p>

Cheats for [SIGNALIS](https://store.steampowered.com/app/1262350/SIGNALIS/), in the game's own settings: the cheats of the WeMod trainer and a few more. Open **Settings**,
go to the **Mods** tab and choose **Radiowave**, or press **F2** while you play.

The Mods tab comes from [Menu Module](../menu-module/), which Radiowave needs; a mod manager installs it along.

![Radiowave's page in the Mods tab of the settings](docs/menu.png)

## Cheats

| Section | Cheat | What it does |
|---|---|---|
| Player | Immortal | Enemy attacks do nothing to you |
| Player | Invisible | Enemies don't wake up, and those that chase or attack you go back to sleep |
| Player | Heal to Full | Restores all health |
| Player | Noclip | Walk through walls and doors |
| Inventory | Unlimited Ammo | The magazine of the weapon in hand stays full |
| Inventory | Unlimited Taser | The stun prod is not used up |
| Inventory | Unlimited Flares | Signal flares are not used up |
| Inventory | Set Inventory Slots | 1 to 9000 slots instead of the game's own limit |
| Inventory | Add Item | Any of the game's 115 items, 1 to 900 at a time, picked from a list by type |
| (the page itself) | Rapid Fire | A tenth of the pause between two shots |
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

![Interactions Always Visible and Door Interactions Always Visible in a save room](docs/interactions.png)

## Using it

- **Settings → Mods → Radiowave** on the title screen or in the pause menu. **F2** (Menu Module's shortcut key) opens
  the Mods tab straight from the game and closes it again.
- The page has a section per kind of cheat. A switch is changed with left and right or with confirm; a button
  (Heal to Full, Add Item, Kill Enemies in Room, Reveal Map, Unlock Doors) is pressed with confirm. Buttons need a
  loaded save.
- **Add Item:** choose the **Item Type**, confirm on **Item** to pick from the list, set the **Amount**, then press
  **Add**.
- **Hotkeys** gives every cheat a key of your choice: confirm on its row and press the key. **Backspace** removes it,
  **Esc** keeps the old one. A hotkey shows a short note in the corner when it switches a cheat.
- **Options** switches the notes off and has a button that switches every cheat off.
- Cheats that are on stay on the next time you start the game.

![The Player section after Heal to Full, with its note in the corner](docs/player.png)

## Installation

Install with r2modman or the Thunderstore app; [MelonLoader for SIGNALIS][melonloader] and [Menu Module][menu-module]
are installed with it. The first start with MelonLoader is slower and needs the internet: MelonLoader downloads its
tools and reads the game's code.

To install by hand, put `Mods/Radiowave.dll` and Menu Module's `Mods/MenuModule.dll` into the `Mods` folder of a game
that has MelonLoader 0.5.7.

Made for SIGNALIS 2.2 "Krähe" on Steam. On Linux (Proton), Wine must load MelonLoader's `version.dll`; without a mod
manager, set the game's launch options in Steam to

```sh
WINEDLLOVERRIDES="version=n,b" %command%
```

[melonloader]: https://thunderstore.io/c/signalis/p/Thunderstore/MelonLoader_Signalis/
[menu-module]: https://thunderstore.io/c/signalis/p/ELEVATED/MenuModule/

## Configuration

Everything is saved in `UserData/Radiowave.cfg`, which appears after the first start. The page writes it for you.

| Table | Key | Default | Meaning |
|---|---|---|---|
| `[Radiowave]` | `ShowNotes` | `true` | The note in the corner |
| `[Radiowave_Cheats]` | one key per switch, e.g. `Immortal` | `false` | On or off |
| `[Radiowave_Hotkeys]` | one key per cheat, e.g. `HealToFull` | `"None"` | A Unity key name |
| `[Radiowave_Values]` | `InventorySlots` | `12` | Slots while Set Inventory Slots is on (1 to 9000) |
| `[Radiowave_Values]` | `GameSpeed` | `2.0` | Speed while Game Speed is on (0.1 to 20) |
| `[Radiowave_Values]` | `AddItemChoice`, `AddItemAmount` | `"Health50"`, `1` | What Add Item adds |

## Known limits

- **One-Hit Kills** was tried on regular enemies, not on bosses.
- **No Enemies** is a switch the game's developers left in; it takes effect in the next room you enter.
- **Unlimited Ammo** keeps the magazine full, so the weapon never reloads and no ammunition is used up.
- Tried with keyboard and mouse, not with a gamepad, and not together with other SIGNALIS mods.

## Building

Needs the .NET SDK and a SIGNALIS folder (or mod manager profile) with MelonLoader 0.5.7 that has started the game
once: the mod compiles against the assemblies MelonLoader generates on that first start. Building Radiowave builds
[Menu Module](../menu-module/) too.

```sh
make build MELON_DIR=/path/to/SIGNALIS      # bin/Release/Radiowave.dll
make install MELON_DIR=/path/to/SIGNALIS    # copies it into Mods/ (Menu Module has its own "make install")
make package                                # dist/ELEVATED-Radiowave-<version>.zip for Thunderstore
make icon                                   # draws icon.png again (tools/make_icon.py)
```

`GAME_DIR` is the Steam install by default; `MELON_DIR` is the test rig's copy of the game if there is one, else
`GAME_DIR`. The version is the one in `src/Radiowave/Info.cs`; `thunderstore.conf` and the top entry of
`CHANGELOG.md` have to match it.

## Testing

The mod tests itself in the game, offscreen: `../tools/rig.sh` copies the game and a save, starts it under Proton in a
headless gamescope and presses the keys the test asks for.

```sh
../tools/rig.sh run --mods "menu-module radiowave" --test radiowave:all
```

The test loads the first save and checks every cheat by its effect, then the hotkeys and the page in the Mods tab
(`src/Radiowave/SelfTest.cs`). Results and screenshots land in `../.rig/runs/`.

## Contact

Report bugs at [github.com/TheElevatedOne/signalis/issues](https://github.com/TheElevatedOne/signalis/issues), with
your `MelonLoader/Latest.log` and what you did before it went wrong.
