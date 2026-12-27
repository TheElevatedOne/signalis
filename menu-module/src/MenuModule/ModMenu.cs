using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace MenuModule
{
    // Menu Module's API. Without any of this a mod's MelonPreferences already appear on its page in Settings > Mods.
    // Use it to add buttons, live values and settings that aren't preferences, or to tidy up how preferences are shown.
    //
    //   var page = ModMenu.For(this);                                      // in your mod's OnInitializeMelon()
    //   page.Summary = "One line shown while the mod is highlighted.";
    //   page.Button("Cheats", "Heal", "Restores all health.", () => Heal(), "Use");
    //   page.Toggle("Cheats", "No clip", "Walk through walls.", () => noClip, v => noClip = v);
    //   page.Range(speedEntry, 0f, 10f, 0.5f).Name(speedEntry, "Speed").Hide(internalEntry);
    public static class ModMenu
    {
        internal static readonly Dictionary<string, ModPage> Pages = new Dictionary<string, ModPage>(StringComparer.OrdinalIgnoreCase);

        // The page of a mod (made on first use). Its preference categories are listed on it automatically.
        public static ModPage For(MelonBase mod)
        {
            if (mod == null) throw new ArgumentNullException(nameof(mod));
            ModPage page = For(mod.Info.Name, mod.Info.Name);
            page.Mod = mod;
            return page;
        }

        // A page that doesn't belong to a mod.
        public static ModPage For(string id, string title)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            if (!Pages.TryGetValue(id, out ModPage page)) Pages[id] = page = new ModPage(id, title);
            return page;
        }

        // True while the Mods tab of the settings is on screen.
        public static bool IsOpen => SettingsTab.Showing;

        // Where the player is in it, as the header shows it ("Mods / Radiowave / Player"); null while it is closed.
        public static string Path => SettingsTab.Showing ? SettingsTab.Path : null;

        // The label of the highlighted row; null while the tab is closed or Back is highlighted.
        public static string Selected => SettingsTab.Showing && SettingsTab.OnRow ? SettingsTab.RowLabel(SettingsTab.Selected) : null;

        // A short note in a corner of the screen, in the game's own font. Works in the game and in menus.
        public static void Notify(string text) => Notes.Show(text);

        // Raised when a page is shown, e.g. to refresh what a mod shows there.
        public static event Action<ModPage> PageOpened;

        internal static void RaiseOpened(ModPage page)
        {
            try { PageOpened?.Invoke(page); }
            catch (Exception e) { MenuModuleMod.Log.Error(e.ToString()); }
        }
    }

    public sealed class ModPage
    {
        internal ModPage(string id, string title) { Id = id; Title = title; }

        public string Id { get; }
        // Name shown in the list of mods.
        public string Title { get; set; }
        // One line shown under the list while the mod is highlighted.
        public string Summary { get; set; } = "";
        // Keeps the mod out of the menu.
        public bool Hidden { get; set; }
        // A page with many rows shows its sections as pages of their own. True = everything on one page.
        public bool OnePage { get; set; }
        // False = the page only has the rows added here; the mod's preferences are not listed by themselves.
        public bool ListPreferences { get; set; } = true;

        internal MelonBase Mod;
        internal readonly List<Row> Custom = new List<Row>();
        internal readonly List<MelonPreferences_Category> Categories = new List<MelonPreferences_Category>();
        internal readonly HashSet<MelonPreferences_Entry> HiddenEntries = new HashSet<MelonPreferences_Entry>();
        internal readonly Dictionary<MelonPreferences_Entry, string> Names = new Dictionary<MelonPreferences_Entry, string>();
        internal readonly Dictionary<MelonPreferences_Entry, float[]> Ranges = new Dictionary<MelonPreferences_Entry, float[]>();
        internal int Version;

        // ---- preferences

        // Puts a preference category on this page (for a category whose name doesn't start with the mod's name).
        public ModPage Add(MelonPreferences_Category category) { if (!Categories.Contains(category)) Categories.Add(category); Version++; return this; }
        public ModPage Hide(MelonPreferences_Entry entry) { HiddenEntries.Add(entry); Version++; return this; }
        public ModPage Name(MelonPreferences_Entry entry, string label) { Names[entry] = label; Version++; return this; }
        // Shows a numeric preference as a slider from min to max. step 0 = whole numbers for integers, 1/100 of the range otherwise.
        public ModPage Range(MelonPreferences_Entry entry, float min, float max, float step = 0f) { Ranges[entry] = new[] { min, max, step }; Version++; return this; }

        // ---- rows that aren't preferences (not saved by Menu Module)

        public ModPage Button(string section, string label, string description, Action pressed, string caption = "Run") =>
            Add(new Row { Kind = RowKind.Button, Section = section, Label = label, Description = description, Pressed = pressed, Caption = caption });

        public ModPage Toggle(string section, string label, string description, Func<bool> get, Action<bool> set) =>
            Add(new Row { Kind = RowKind.Option, Section = section, Label = label, Description = description, GetIndex = () => get() ? 1 : 0, SetIndex = i => set(i == 1), Marked = get });

        // One of a list. options is asked again each time the page is shown. With more than a few options the row also
        // opens them as a list of their own.
        public ModPage Choice(string section, string label, string description, Func<string[]> options, Func<int> get, Action<int> set) =>
            Add(new Row { Kind = RowKind.Option, Section = section, Label = label, Description = description, Options = options, GetIndex = get, SetIndex = set });

        public ModPage Slider(string section, string label, string description, float min, float max, float step, Func<float> get, Action<float> set, Func<float, string> format = null) =>
            Add(new Row { Kind = RowKind.Slider, Section = section, Label = label, Description = description, Min = min, Max = max, Step = step, GetValue = get, SetValue = set, Format = format });

        // A number changed in steps with left and right, without limits.
        public ModPage Stepper(string section, string label, string description, float step, Func<float> get, Action<float> set, Func<float, string> format = null) =>
            Add(new Row { Kind = RowKind.Step, Section = section, Label = label, Description = description, Step = step, GetValue = get, SetValue = set, Format = format });

        // A read-only line whose value is refreshed while it is on screen.
        public ModPage Info(string section, string label, string description, Func<string> value) =>
            Add(new Row { Kind = RowKind.Info, Section = section, Label = label, Description = description, Value = value });

        // A key binding: select the row, then press the key.
        public ModPage Key(string section, string label, string description, Func<KeyCode> get, Action<KeyCode> set) =>
            Add(new Row { Kind = RowKind.Key, Section = section, Label = label, Description = description, GetKey = get, SetKey = set });

        // A text, typed on the keyboard after selecting the row.
        public ModPage Text(string section, string label, string description, Func<string> get, Action<string> set) =>
            Add(new Row { Kind = RowKind.Text, Section = section, Label = label, Description = description, GetText = get, SetText = set });

        // Builds the page again, e.g. after rows were added. The highlighted row stays where it is.
        public void Refresh() => Version++;

        private ModPage Add(Row row) { Custom.Add(row); Version++; return this; }
    }
}
