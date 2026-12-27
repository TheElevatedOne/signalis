# SIGNALIS mods

![Static Badge](https://img.shields.io/badge/CLAUDE-VIBECODED?style=for-the-badge&logo=claude&label=VIBECODED&labelColor=%23333333&color=%23de7356)

Two [MelonLoader](https://thunderstore.io/c/signalis/p/Thunderstore/MelonLoader_Signalis/) mods for
[SIGNALIS](https://store.steampowered.com/app/1262350/SIGNALIS/) (Unity 2020.3, IL2CPP), each in its own directory with
its own Makefile:

| Mod | What it is | Needs | Thunderstore |
|---|---|---|---|
| [Menu Module](menu-module/) | A **Mods** tab in the game's own settings, in the game's own look. Every mod's settings can be changed there with keyboard and mouse; mods can add buttons and pages of their own | - | `ELEVATED-MenuModule` |
| [Radiowave](radiowave/) | Cheats, as a page of that tab: immortal, invisible, unlimited ammo, add any item, one-hit kills, game speed, reveal map and more, each with a hotkey | Menu Module | [`ELEVATED-Radiowave`](https://thunderstore.io/c/signalis/p/ELEVATED/Radiowave/) |

![Radiowave's page in the Mods tab of the game's settings](radiowave/docs/menu.png)

Made for SIGNALIS 2.2 "Krähe" on Steam and MelonLoader 0.5.7.

`tools/` holds what is needed to test the mods without a person at the computer: `rig.sh` runs a private copy of the
game offscreen, with its own Wine prefix, a copy of the saves and no sound, and presses keys and takes screenshots for
the mods' self-tests; `package.sh` builds the Thunderstore zips; `types.py`, `decompile.sh` and `xref.py` read the
game's code.

## Building

Needs the .NET SDK and a SIGNALIS folder (or mod manager profile) with MelonLoader 0.5.7 that has started the game
once, because the mods compile against the assemblies MelonLoader generates on that first start.

```sh
make -C menu-module install MELON_DIR=/path/to/SIGNALIS
make -C radiowave install MELON_DIR=/path/to/SIGNALIS
```

`make package` in a mod's directory builds its Thunderstore zip into `dist/`. Each mod's README has the details.

## License

MIT, see [LICENSE](LICENSE).
