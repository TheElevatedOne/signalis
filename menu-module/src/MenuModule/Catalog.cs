using System;
using System.Collections.Generic;
using System.Linq;
using MelonLoader;
using MelonLoader.Preferences;
using UnityEngine;

namespace MenuModule
{
    // One screen of the Mods tab: the list of mods, a mod's page, one of its sections, or the choices of a list.
    internal sealed class Level
    {
        public string Title = "";
        public ModPage Page;
        public Func<List<Row>> Source;
        public List<Row> Rows = new List<Row>();
        public int Selected, Scroll, Built = -1;
        public bool CanReset;

        public void Build()
        {
            Rows = Source();
            Built = Page != null ? Page.Version : 0;
            Selected = Mathf.Clamp(Selected, 0, Math.Max(0, Rows.Count - 1));
        }
    }

    // Turns what is loaded (mods, their preferences, the pages mods made with ModMenu) into levels and rows.
    internal static class Catalog
    {
        // A page with more rows than this shows its sections first.
        private const int LongPage = 9;
        // A list with more choices than this also opens as a list of its own.
        public const int LongChoice = 5;

        public static Level Root(Action<Level> open) => new Level
        {
            Title = "Mods",
            Source = () =>
            {
                Assign();
                var rows = new List<Row>();
                foreach (ModPage page in ModMenu.Pages.Values.Where(p => !p.Hidden).OrderBy(p => p.Title, StringComparer.OrdinalIgnoreCase))
                {
                    ModPage target = page;
                    rows.Add(new Row
                    {
                        Kind = RowKind.Link, Label = page.Title, Description = Summary(page),
                        Value = () => target.Mod != null ? target.Mod.Info.Version : "",
                        Pressed = () => open(PageLevel(target, open)),
                    });
                }
                return rows;
            },
        };

        private static string Summary(ModPage page)
        {
            if (!string.IsNullOrEmpty(page.Summary)) return page.Summary;
            return page.Mod != null && !string.IsNullOrEmpty(page.Mod.Info.Author) ? $"By {page.Mod.Info.Author}." : "";
        }

        // What a section holds, for its hint line: the names of its rows, as many as fit.
        private static string Contents(IEnumerable<Row> rows)
        {
            string text = "";
            foreach (Row row in rows)
            {
                if (text.Length + row.Label.Length > 64) return text + ", ...";
                text += (text.Length > 0 ? ", " : "") + row.Label;
            }
            return text;
        }

        public static Level PageLevel(ModPage page, Action<Level> open) => new Level
        {
            Title = page.Title, Page = page, CanReset = true,
            Source = () =>
            {
                List<Row> rows = Rows(page);
                var sections = rows.Select(r => r.Section).Distinct().ToList();
                if (page.OnePage || rows.Count <= LongPage || sections.Count < 2) return rows;
                var links = new List<Row>();
                foreach (string section in sections)
                {
                    string name = section;
                    int count = rows.Count(r => r.Section == name);
                    // (A section of one row is that row: nothing to open.)
                    if (count == 1) { links.Add(rows.First(r => r.Section == name)); continue; }
                    links.Add(new Row
                    {
                        Kind = RowKind.Link, Label = name.Length > 0 ? name : "General", Description = Contents(rows.Where(r => r.Section == name)),
                        Value = () => count.ToString(),
                        Pressed = () => open(new Level
                        {
                            Title = name.Length > 0 ? name : "General", Page = page, CanReset = true,
                            Source = () => Rows(page).Where(r => r.Section == name).ToList(),
                        }),
                    });
                }
                return links;
            },
        };

        // The choices of a list row as a level: picking one sets it and goes back.
        public static Level Picker(Row row, Action picked)
        {
            var level = new Level { Title = row.Label, Selected = Mathf.Max(0, row.GetIndex()) };
            level.Source = () =>
            {
                var rows = new List<Row>();
                string[] names = row.Names();
                for (int i = 0; i < names.Length; i++)
                {
                    int index = i;
                    rows.Add(new Row
                    {
                        Kind = RowKind.Link, Label = names[i], Description = row.Description,
                        Value = () => row.GetIndex() == index ? "current" : "",
                        Pressed = () => { row.SetIndex(index); picked(); },
                    });
                }
                return rows;
            };
            return level;
        }

        // ---- preferences

        // Gives every preference category a page: the one that asked for it, else the mod whose name it starts with,
        // else a page of its own. Every loaded mod gets a page, with or without settings.
        private static void Assign()
        {
            foreach (MelonBase melon in MelonBase.RegisteredMelons)
                if (melon != null && melon.Info != null) ModMenu.For(melon);
            var claimed = new HashSet<MelonPreferences_Category>(ModMenu.Pages.Values.SelectMany(p => p.Categories));
            foreach (MelonPreferences_Category category in MelonPreferences.Categories)
            {
                if (category == null || claimed.Contains(category) || category.IsHidden) continue;
                ModPage owner = null;
                foreach (ModPage page in ModMenu.Pages.Values)
                    if (page.Mod != null && Belongs(category, page.Mod) && (owner == null || page.Id.Length > owner.Id.Length)) owner = page;
                if (owner == null) owner = ModMenu.For(category.Identifier, Clean(category.DisplayName ?? category.Identifier));
                owner.Categories.Add(category);
                claimed.Add(category);
            }
        }

        private static string Squash(string s) => new string((s ?? "").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();

        private static bool Belongs(MelonPreferences_Category category, MelonBase mod)
        {
            string id = Squash(category.Identifier), shown = Squash(category.DisplayName);
            foreach (string name in new[] { Squash(mod.Info.Name), Squash(mod.MelonAssembly?.Assembly?.GetName().Name) })
                if (name.Length > 0 && (id.StartsWith(name) || shown.StartsWith(name))) return true;
            return false;
        }

        // "Radiowave: Cheats" or "Radiowave_Cheats" on Radiowave's page -> "Cheats".
        private static string SectionName(MelonPreferences_Category category, ModPage page)
        {
            string name = category.DisplayName ?? category.Identifier ?? "";
            foreach (string prefix in new[] { page.Title, page.Mod?.Info.Name, page.Mod?.MelonAssembly?.Assembly?.GetName().Name, category.Identifier })
            {
                if (string.IsNullOrEmpty(prefix) || !name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                name = name.Substring(prefix.Length);
                break;
            }
            name = Clean(name.TrimStart(':', '_', '-', ' ', '.'));
            return name.Length > 0 ? name : "General";
        }

        // "AddItemAmount" -> "Add Item Amount", "menu_key" -> "Menu key".
        private static string Clean(string name)
        {
            name = (name ?? "").Replace('_', ' ').Trim();
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i]) && (char.IsLower(name[i - 1]) || (i + 1 < name.Length && char.IsLower(name[i + 1]) && char.IsLetter(name[i - 1])))) text.Append(' ');
                text.Append(name[i]);
            }
            return text.ToString();
        }

        public static List<Row> Rows(ModPage page)
        {
            var rows = new List<Row>(page.Custom);
            if (page.ListPreferences)
                foreach (MelonPreferences_Category category in page.Categories)
                {
                    if (category.IsHidden) continue;
                    string section = SectionName(category, page);
                    foreach (MelonPreferences_Entry entry in category.Entries)
                    {
                        if (entry == null || entry.IsHidden || page.HiddenEntries.Contains(entry)) continue;
                        Row row = FromEntry(entry, page);
                        row.Section = section;
                        rows.Add(row);
                    }
                }
            if (rows.Count == 0 && page.Mod != null)
            {
                MelonBase mod = page.Mod;
                rows.Add(new Row { Kind = RowKind.Info, Label = "Version", Description = "This mod has no settings.", Value = () => mod.Info.Version });
                rows.Add(new Row { Kind = RowKind.Info, Label = "Author", Description = "This mod has no settings.", Value = () => mod.Info.Author });
            }
            return rows;
        }

        private static void Set(MelonPreferences_Entry entry, object value)
        {
            try
            {
                entry.BoxedValue = value;
                entry.Category.SaveToFile(false);
            }
            catch (Exception e) { MenuModuleMod.Log.Error($"{entry.Category.Identifier}.{entry.Identifier}: {e.Message}"); }
        }

        public static void Reset(Level level)
        {
            var files = new HashSet<MelonPreferences_Category>();
            foreach (Row row in level.Rows)
            {
                if (row.Entry == null) continue;
                row.Entry.ResetToDefault();
                files.Add(row.Entry.Category);
            }
            foreach (MelonPreferences_Category category in files) category.SaveToFile(false);
        }

        public static bool HasPreferences(Level level) => level.CanReset && level.Rows.Any(r => r.Entry != null);

        private static bool IsNumber(Type t) =>
            t == typeof(int) || t == typeof(float) || t == typeof(double) || t == typeof(long) || t == typeof(short) || t == typeof(byte) ||
            t == typeof(uint) || t == typeof(ulong) || t == typeof(ushort) || t == typeof(sbyte);

        private static Row FromEntry(MelonPreferences_Entry entry, ModPage page)
        {
            Type type = entry.GetReflectedType();
            var row = new Row
            {
                Entry = entry,
                Label = page.Names.TryGetValue(entry, out string label) ? label : !string.IsNullOrEmpty(entry.DisplayName) ? entry.DisplayName : Clean(entry.Identifier),
                Description = entry.Description ?? "",
                Marked = () => entry.GetValueAsString() == entry.GetDefaultValueAsString(),
            };
            if (type == typeof(bool))
            {
                row.Kind = RowKind.Option;
                row.GetIndex = () => (bool)entry.BoxedValue ? 1 : 0;
                row.SetIndex = i => Set(entry, i == 1);
            }
            else if (type == typeof(KeyCode))
            {
                row.Kind = RowKind.Key;
                row.GetKey = () => (KeyCode)entry.BoxedValue;
                row.SetKey = key => Set(entry, key);
            }
            else if (type.IsEnum)
            {
                string[] names = Enum.GetNames(type);
                Array values = Enum.GetValues(type);
                row.Kind = RowKind.Option;
                row.Options = () => names;
                row.GetIndex = () => Math.Max(0, Array.IndexOf(values, entry.BoxedValue));
                row.SetIndex = i => Set(entry, values.GetValue(Mathf.Clamp(i, 0, values.Length - 1)));
            }
            else if (IsNumber(type))
            {
                bool whole = type != typeof(float) && type != typeof(double);
                float[] range = null;
                if (page.Ranges.TryGetValue(entry, out float[] asked)) range = asked;
                else if (entry.Validator is IValueRange limits)
                    try { range = new[] { Convert.ToSingle(limits.MinValue), Convert.ToSingle(limits.MaxValue), 0f }; } catch (Exception) { }
                row.GetValue = () => Convert.ToSingle(entry.BoxedValue);
                row.SetValue = v => Set(entry, Convert.ChangeType(whole ? Mathf.Round(v) : v, type));
                if (range != null && range[1] > range[0])
                {
                    row.Kind = RowKind.Slider;
                    row.Min = range[0]; row.Max = range[1];
                    row.Step = range[2] > 0f ? range[2] : whole ? Mathf.Max(1f, Mathf.Round((range[1] - range[0]) / 100f)) : Nice((range[1] - range[0]) / 100f);
                }
                else
                {
                    row.Kind = RowKind.Step;
                    row.Step = whole ? 1f : 0.1f;
                }
            }
            else if (type == typeof(string))
            {
                row.Kind = RowKind.Text;
                row.GetText = () => (string)entry.BoxedValue ?? "";
                row.SetText = text => Set(entry, text);
            }
            else
            {
                row.Kind = RowKind.Info;
                row.Value = () => entry.GetValueAsString();
                row.Marked = null;
            }
            return row;
        }

        // A step of 1, 2 or 5 times a power of ten near the wanted one.
        private static float Nice(float step)
        {
            if (step <= 0f) return 0.01f;
            float power = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(step)));
            float digit = step / power;
            return (digit < 1.5f ? 1f : digit < 3.5f ? 2f : digit < 7.5f ? 5f : 10f) * power;
        }
    }
}
