# Changelog

## 0.2.0

- The cheats are now a page of the **Mods** tab in the game's own settings, which
  [Menu Module](https://thunderstore.io/c/signalis/p/ELEVATED/MenuModule/) adds. Radiowave needs it; a mod manager
  installs it along.
- Removed: the menu on F1 (F1 is the game's own key for its manual). Its key and size (`MenuKey`, `MenuScale`) are
  gone from `UserData/Radiowave.cfg`, and `ShowToasts` is now `ShowNotes`. Cheats that were on, hotkeys and values
  are kept. Menu Module's shortcut key, F2, opens the Mods tab from the game.
- The note of a hotkey is in the game's own font.
- Add Item: the item is picked from a list of its own, by type.
- Removed: the BepInEx version. Radiowave is a MelonLoader mod only.

## 0.1.0

- Cheat menu in the game on F1: tabs Player, Inventory, Weapons, Enemies, Game and Settings; a hotkey for every cheat.
- The WeMod trainer's cheats: Immortal, Invisible, Unlimited Ammo, Unlimited Taser, Set Inventory Slots, Add Item,
  Rapid Fire, One-Hit Kills, Interactions Always Visible, Door Interactions Always Visible, Game Speed.
- Extras: Heal to Full, Noclip, Unlimited Flares, No Enemies, Kill Enemies in Room, Reveal Map, Unlock Doors.
- Cheats, hotkeys and values are kept in `UserData/Radiowave.cfg`.
