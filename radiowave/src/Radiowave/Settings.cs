using System.Collections.Generic;
using System.IO;
using MelonLoader;
using UnityEngine;

namespace Radiowave
{
    // One value in UserData/Radiowave.cfg.
    internal sealed class Setting<T>
    {
        private readonly MelonPreferences_Entry<T> entry;

        public Setting(MelonPreferences_Entry<T> entry) => this.entry = entry;

        public T Value
        {
            get => entry.Value;
            set
            {
                if (EqualityComparer<T>.Default.Equals(entry.Value, value)) return;
                entry.Value = value;
                Settings.Changed();
            }
        }
    }

    // The settings file: one table per section ("Radiowave" for General, "Radiowave_Cheats", ...). MelonLoader only
    // writes its preferences when asked to, so a change is written a moment after it was made.
    internal static class Settings
    {
        private const float SaveDelay = 1f;

        private static readonly Dictionary<string, MelonPreferences_Category> categories = new Dictionary<string, MelonPreferences_Category>();
        private static float saveAt = -1f;

        public static Setting<T> Bind<T>(string section, string key, T fallback, string description) =>
            new Setting<T>(Category(section).CreateEntry(key, fallback, null, description));

        public static Setting<T> Bind<T>(string section, string key, T fallback, string description, T min, T max) where T : System.IComparable =>
            new Setting<T>(Category(section).CreateEntry(key, fallback, null, description, false, false, new MelonLoader.Preferences.ValueRange<T>(min, max)));

        public static void Changed() => saveAt = Time.unscaledTime + SaveDelay;

        public static void Frame()
        {
            if (saveAt >= 0f && Time.unscaledTime >= saveAt) Save();
        }

        public static void Save()
        {
            saveAt = -1f;
            foreach (MelonPreferences_Category category in categories.Values) category.SaveToFile(false);
        }

        private static MelonPreferences_Category Category(string section)
        {
            if (categories.TryGetValue(section, out MelonPreferences_Category category)) return category;
            string id = section == "General" ? ModInfo.Name : $"{ModInfo.Name}_{section}";
            category = MelonPreferences.CreateCategory(id, $"{ModInfo.Name}: {section}");
            category.SetFilePath(Path.Combine(MelonUtils.UserDataDirectory, ModInfo.Name + ".cfg"), true, false);
            categories[section] = category;
            return category;
        }
    }
}
