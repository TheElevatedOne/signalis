using System;
using System.Collections.Generic;
using System.IO;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(Radiowave.RadiowaveMod), Radiowave.Info.Name, Radiowave.Info.Version, Radiowave.Info.Author, "https://github.com/TheElevatedOne/radiowave")]
[assembly: MelonGame("rose-engine", "SIGNALIS")]

namespace Radiowave
{
    // The MelonLoader 0.5 version of the mod. MelonLoader applies the Harmony patches of the assembly by itself and
    // calls OnUpdate and OnGUI, so there is no component of its own.
    public sealed class RadiowaveMod : MelonMod
    {
        public override void OnInitializeMelon() => Core.Start(new MelonHost(LoggerInstance));

        public override void OnUpdate() => Core.Update();

        public override void OnGUI() => Core.Gui();

        public override void OnDeinitializeMelon() => (Host.Current as MelonHost)?.Save();
    }

    // Settings in UserData/Radiowave.cfg: one table per section ("Radiowave" for General, "Radiowave_Cheats", ...).
    // MelonLoader only writes its preferences when asked to, so a change is written a moment after it was made.
    internal sealed class MelonHost : Host
    {
        private const float SaveDelay = 1f;

        private readonly MelonLogger.Instance log;
        private readonly Dictionary<string, MelonPreferences_Category> categories = new Dictionary<string, MelonPreferences_Category>();
        private readonly string file = Path.Combine(MelonUtils.UserDataDirectory, "Radiowave.cfg");
        private float saveAt = -1f;

        public MelonHost(MelonLogger.Instance log) => this.log = log;

        public override string Loader => "MelonLoader";
        public override string DataDir => MelonUtils.UserDataDirectory;

        public override Setting<T> Bind<T>(string section, string key, T fallback, string description) =>
            new Entry<T>(this, Category(section).CreateEntry(key, fallback, null, description));

        public override Setting<T> Bind<T>(string section, string key, T fallback, string description, T min, T max) =>
            new Entry<T>(this, Category(section).CreateEntry(key, fallback, null, description, false, false, new MelonLoader.Preferences.ValueRange<T>(min, max)));

        public override void Log(string text) => log.Msg(text);
        public override void Error(string text) => log.Error(text);

        public override void Frame()
        {
            if (saveAt >= 0f && Time.unscaledTime >= saveAt) Save();
        }

        public void Save()
        {
            saveAt = -1f;
            foreach (MelonPreferences_Category category in categories.Values) category.SaveToFile(false);
        }

        private MelonPreferences_Category Category(string section)
        {
            if (categories.TryGetValue(section, out MelonPreferences_Category category)) return category;
            string id = section == "General" ? Info.Name : $"{Info.Name}_{section}";
            category = MelonPreferences.CreateCategory(id, $"{Info.Name}: {section}");
            category.SetFilePath(file, true, false);
            categories[section] = category;
            return category;
        }

        private sealed class Entry<T> : Setting<T>
        {
            private readonly MelonHost host;
            private readonly MelonPreferences_Entry<T> entry;

            public Entry(MelonHost host, MelonPreferences_Entry<T> entry)
            {
                this.host = host;
                this.entry = entry;
            }

            public override T Value
            {
                get => entry.Value;
                set
                {
                    if (EqualityComparer<T>.Default.Equals(entry.Value, value)) return;
                    entry.Value = value;
                    host.saveAt = Time.unscaledTime + SaveDelay;
                }
            }
        }
    }
}
