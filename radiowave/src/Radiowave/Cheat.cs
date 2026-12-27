using System;
using MenuModule;
using UnityEngine;

namespace Radiowave
{
    internal enum Category { Player, Inventory, Weapons, Enemies, Game }

    // A cheat is a switch (Toggle) or a one-time action (Button); both can have a hotkey.
    internal abstract class Cheat
    {
        public abstract string Id { get; }
        public abstract string Name { get; }
        public abstract Category Category { get; }
        public virtual string Description => "";

        public Setting<KeyCode> Key;
        private bool failed;

        public virtual void Bind()
        {
            Key = Settings.Bind("Hotkeys", Id, KeyCode.None, $"Hotkey for \"{Name}\".");
        }

        // The hotkey was pressed.
        public abstract void Activate();

        // Every frame while a level is loaded.
        public virtual void Tick() { }

        // The cheat's row in the Mods tab; a cheat with more to set (a slider, a list) adds rows under it.
        public abstract void Rows(ModPage page, string section);

        // Runs a part of a cheat; one that throws is reported once and not again every frame.
        public void Safe(Action action)
        {
            try { action(); }
            catch (Exception e)
            {
                if (failed) return;
                failed = true;
                RadiowaveMod.Log.Error($"{Id}: {e}");
            }
        }
    }

    internal abstract class Toggle : Cheat
    {
        private Setting<bool> state;
        private bool applied;

        public bool On
        {
            get => state.Value;
            set => state.Value = value;
        }

        public override void Bind()
        {
            base.Bind();
            state = Settings.Bind("Cheats", Id, false, Description.Length > 0 ? $"{Name}: {Description}" : Name);
        }

        public override void Activate()
        {
            On = !On;
            RadiowaveMod.Note($"{Name} {(On ? "ON" : "OFF")}");
        }

        public override void Rows(ModPage page, string section) => page.Toggle(section, Name, Description, () => On, on => On = on);

        public sealed override void Tick()
        {
            if (On) { if (!applied) { applied = true; Enabled(); } Active(); }
            else if (applied) { applied = false; Disabled(); }
        }

        // The level went away: what was applied is gone with it.
        public virtual void LevelLeft() => applied = false;

        // A level was loaded. A cheat that is off must really be off there, also if it was switched off on the title
        // screen, where nothing is applied or taken back.
        public void LevelEntered()
        {
            if (On) return;
            applied = false;
            Disabled();
        }

        protected virtual void Enabled() { }
        protected virtual void Active() { }
        protected virtual void Disabled() { }
    }

    internal abstract class Button : Cheat
    {
        // What the button in the Mods tab says.
        public virtual string Caption => "Use";

        public override void Activate()
        {
            if (!Game.InLevel) { RadiowaveMod.Note($"{Name}: load a save first"); return; }
            Safe(() => RadiowaveMod.Note(Press()));
        }

        public override void Rows(ModPage page, string section) => page.Button(section, Name, Description, Activate, Caption);

        // Does it and says what happened.
        protected abstract string Press();
    }
}
