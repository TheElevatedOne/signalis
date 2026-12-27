# Menu Module

![Static Badge](https://img.shields.io/badge/CLAUDE-VIBECODED?style=for-the-badge&logo=claude&label=VIBECODED&labelColor=%23333333&color=%23de7356)

<p align="center"><img src="icon.png" alt="Menu Module icon: a settings screen with its last tab lit" width="128"></p>

A **Mods** tab in [SIGNALIS](https://store.steampowered.com/app/1262350/SIGNALIS/)'s own settings, where the settings of your mods can be changed while you play. It is made
of the game's own rows, fonts and sounds, and works with the same keys and mouse as the rest of the settings.

On its own it only lists your mods and their settings. Mods made for it, such as
[Radiowave](../radiowave/), add buttons and pages of their own.

![The Mods tab with the list of installed mods](docs/mods-tab.png)

## Using it

- Open **Settings** on the title screen or in the pause menu and go to the last tab, **Mods**. One step to the left
  of the first tab gets you there at once.
- <kbd>F2</kbd> opens the tab from the title menu, the pause menu and the running game, and closes it again. The key
  can be changed, or switched off with <kbd>Backspace</kbd>, on Menu Module's own page.
- The tab lists every MelonLoader mod. Confirm on a mod opens its page; a page of more than nine rows is split into
  sections.
- A row is changed with left and right, as in the game's settings. Confirm flips a switch, presses a button, or opens
  a long list as a page of its own. The line at the bottom says what the highlighted row does.
- **Key bindings:** confirm on the row, then press the key. <kbd>Esc</kbd> keeps the old key, <kbd>Backspace</kbd>
  removes it.
- **Text:** confirm on the row, type, then <kbd>Enter</kbd>. <kbd>Esc</kbd> keeps the old text.
- **Back** goes up one level, and so does cancel (<kbd>Esc</kbd>) inside a page. On the list of mods <kbd>Esc</kbd>
  does what it does on the game's own tabs: back to the title menu, or on with the game.
- **Defaults** is there on pages that hold a mod's saved settings; press it twice to put that page back.
- Lists longer than the screen scroll as you move through them, or with the mouse wheel.

![A page with a row of every kind](docs/rows.png)

## What shows up

Every mod gets an entry with its version. A mod that keeps its settings in MelonLoader's preferences gets a page of
them without doing anything:

| Setting | Row |
|---|---|
| on/off | Switch |
| a number with limits | Slider |
| a number without limits | Stepper: left and right count, held longer they count faster |
| one of a set of names | List |
| a key | Key binding |
| text | Text |

A change is written to the mod's settings file at once. Whether it takes effect without a restart is up to the mod.

## Installation

Install with r2modman or the Thunderstore app; [MelonLoader for SIGNALIS][melonloader] is installed with it. The first
start with MelonLoader is slower and needs the internet: MelonLoader downloads its tools and reads the game's code.

To install by hand, put `Mods/MenuModule.dll` into the `Mods` folder of a game that has MelonLoader 0.5.7.

Made for SIGNALIS 2.2 "Krähe" on Steam. On Linux (Proton), Wine must load MelonLoader's `version.dll`; without a mod
manager, set the game's launch options in Steam to

```sh
WINEDLLOVERRIDES="version=n,b" %command%
```

[melonloader]: https://thunderstore.io/c/signalis/p/Thunderstore/MelonLoader_Signalis/

## Configuration

`UserData/MenuModule.cfg` appears after the first start. The tab writes it for you.

| Table | Key | Default | Meaning |
|---|---|---|---|
| `[MenuModule]` | `OpenKey` | `"F2"` | The shortcut key, a Unity key name; `"None"` switches it off |

## For mod authors

A mod whose settings are `MelonPreferences` needs no code for Menu Module. To add rows that are not preferences,
reference `MenuModule.dll`, declare the dependency and fill your page when your mod starts:

```csharp
using MelonLoader;
using MenuModule;

[assembly: MelonAdditionalDependencies("MenuModule")]

public sealed class MyMod : MelonMod
{
    private static bool immortal;
    private static float speed = 1f;

    public override void OnInitializeMelon()
    {
        ModPage page = ModMenu.For(this);
        page.Summary = "One line that shows while the mod is highlighted in the list.";
        page.Toggle("Player", "Immortal", "Enemy attacks do nothing to you.", () => immortal, on => immortal = on);
        page.Button("Player", "Heal", "Restores all health.", () => ModMenu.Notify("Health restored"), "Heal");
        page.Slider("Game", "Speed", "Speed of the game.", 0.5f, 4f, 0.5f, () => speed, value => speed = value, value => value.ToString("0.0") + "x");
    }
}
```

The first argument of a row is its section. A page with more than nine rows shows its sections as entries to open;
set `page.OnePage = true` to keep one long list.

| Call | Row |
|---|---|
| `Toggle(section, label, description, get, set)` | Switch |
| `Choice(section, label, description, options, get, set)` | List; `options` is asked again whenever the page is shown |
| `Slider(section, label, description, min, max, step, get, set, format)` | Slider |
| `Stepper(section, label, description, step, get, set, format)` | Number without limits |
| `Button(section, label, description, pressed, caption)` | Button |
| `Key(section, label, description, get, set)` | Key binding (`KeyCode`) |
| `Text(section, label, description, get, set)` | Text |
| `Info(section, label, description, value)` | Read-only value, refreshed while on screen |

Rows made this way are not saved by Menu Module; keep their values where you like. For preferences on a page:

| Call | Does |
|---|---|
| `page.Name(entry, label)` | Another label than the entry's display name |
| `page.Range(entry, min, max, step)` | Shows a number as a slider |
| `page.Hide(entry)` | Leaves the entry out (entries created hidden are left out anyway) |
| `page.Add(category)` | Puts a category on the page whose name doesn't start with the mod's name |
| `page.ListPreferences = false` | Shows only the rows you added |

`ModMenu.IsOpen` tells whether the tab is on screen (a good moment to ignore your hotkeys), `ModMenu.Notify(text)`
shows a short note in the corner in the game's font, `page.Refresh()` rebuilds a page whose rows changed.

## Known limits

- Tried with keyboard and mouse. A gamepad goes through the same game code, but was not tried.
- Tried in English. The tab's own words (Mods, Back, On, Off) are not translated, and names in Chinese, Japanese or
  Korean were not tried with the game's fonts.
- Seven rows fit on a page at a time; longer pages scroll.

## Building

Needs the .NET SDK and a SIGNALIS folder (or mod manager profile) with MelonLoader 0.5.7 that has started the game
once: the mod compiles against the assemblies MelonLoader generates on that first start.

```sh
make build MELON_DIR=/path/to/SIGNALIS      # bin/Release/MenuModule.dll
make install MELON_DIR=/path/to/SIGNALIS    # copies it into Mods/
make package                                # dist/ELEVATED-MenuModule-<version>.zip for Thunderstore
make icon                                   # draws icon.png again (tools/make_icon.py)
```

`GAME_DIR` is the Steam install by default; `MELON_DIR` is the test rig's copy of the game if there is one, else
`GAME_DIR`. The version is the one in `src/MenuModule/Info.cs`; `thunderstore.conf` and the top entry of
`CHANGELOG.md` have to match it.

## Testing

The mod tests itself in the game, offscreen: `../tools/rig.sh` copies the game, starts it under Proton in a headless
gamescope and presses the keys and mouse buttons the test asks for.

```sh
../tools/rig.sh run --mods menu-module --test menu-module:all
```

The test opens the settings from the title menu, goes to the Mods tab and changes a row of every kind with keyboard and
mouse (`src/MenuModule/MenuTest.cs`). Results and screenshots land in `../.rig/runs/`.

## Contact

Report bugs at [github.com/TheElevatedOne/signalis/issues](https://github.com/TheElevatedOne/signalis/issues), with
your `MelonLoader/Latest.log` and what you did before it went wrong.
