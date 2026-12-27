using MelonLoader;
using MenuModule;

namespace Radiowave
{
    // Radiowave's page in the Mods tab: the cheats by category, a hotkey for each, and the options.
    internal static class Page
    {
        public static void Build(MelonBase mod)
        {
            ModPage page = ModMenu.For(mod);
            page.Summary = $"Cheats: {CheatList.All.Length} switches and buttons, each with a hotkey of your choice.";
            page.ListPreferences = false;       // (the rows below are the same settings, with better names)

            foreach (Cheat cheat in CheatList.All) cheat.Rows(page, cheat.Category.ToString());

            foreach (Cheat cheat in CheatList.All)
            {
                Cheat bound = cheat;
                string does = cheat is Toggle ? "switches" : "uses";
                page.Key("Hotkeys", cheat.Name, $"A key that {does} {cheat.Name} while you play. Backspace removes it.", () => bound.Key.Value, key => bound.Key.Value = key);
            }

            page.Toggle("Options", "Notes", "Shows a short note in the corner when a hotkey switches a cheat or a button was used.",
                () => RadiowaveMod.ShowNotes.Value, on => RadiowaveMod.ShowNotes.Value = on);
            page.Button("Options", "Every Cheat Off", "Switches all the cheats off at once.", AllOff, "Off");
        }

        private static void AllOff()
        {
            int count = 0;
            foreach (Cheat cheat in CheatList.All)
                if (cheat is Toggle toggle && toggle.On) { toggle.On = false; count++; }
            RadiowaveMod.Note(count == 1 ? "1 cheat switched off" : $"{count} cheats switched off");
        }
    }
}
