using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace Radiowave
{
    // The BepInEx 6 (IL2CPP) version of the mod.
    [BepInPlugin(Info.Guid, Info.Name, Info.Version)]
    public sealed class RadiowavePlugin : BasePlugin
    {
        public override void Load()
        {
            Core.Start(new BepInExHost(this));
            new Harmony(Info.Guid).PatchAll(typeof(RadiowavePlugin).Assembly);
            AddComponent<Driver>();
        }
    }

    // Settings in BepInEx/config/com.elevated.radiowave.cfg, which BepInEx writes on every change.
    internal sealed class BepInExHost : Host
    {
        private readonly RadiowavePlugin plugin;

        public BepInExHost(RadiowavePlugin plugin) => this.plugin = plugin;

        public override string Loader => "BepInEx";
        public override string DataDir => Paths.BepInExRootPath;

        public override Setting<T> Bind<T>(string section, string key, T fallback, string description) =>
            new Entry<T>(plugin.Config.Bind(section, key, fallback, description));

        public override Setting<T> Bind<T>(string section, string key, T fallback, string description, T min, T max) =>
            new Entry<T>(plugin.Config.Bind(section, key, fallback, new ConfigDescription(description, new AcceptableValueRange<T>(min, max))));

        public override void Log(string text) => plugin.Log.LogInfo(text);
        public override void Error(string text) => plugin.Log.LogError(text);

        private sealed class Entry<T> : Setting<T>
        {
            private readonly ConfigEntry<T> entry;

            public Entry(ConfigEntry<T> entry) => this.entry = entry;

            public override T Value { get => entry.Value; set => entry.Value = value; }
        }
    }
}
