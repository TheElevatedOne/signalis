using System;

namespace Radiowave
{
    // One setting of the mod, kept in the config file of the loader it runs in.
    internal abstract class Setting<T>
    {
        public abstract T Value { get; set; }
    }

    // What the mod needs from its loader. Each version (src/BepInEx, src/MelonLoader) brings its own.
    internal abstract class Host
    {
        public static Host Current;

        // The loader's name, for the log.
        public abstract string Loader { get; }

        // Folder for the self-test's results.
        public abstract string DataDir { get; }

        public abstract Setting<T> Bind<T>(string section, string key, T fallback, string description);

        // A number that the loader keeps between min and max.
        public abstract Setting<T> Bind<T>(string section, string key, T fallback, string description, T min, T max) where T : IComparable;

        public abstract void Log(string text);
        public abstract void Error(string text);

        // Once a frame: a host that does not write its config by itself does it here.
        public virtual void Frame() { }
    }
}
