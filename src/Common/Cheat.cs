using System;
using UnityEngine;

namespace Radiowave
{
    internal enum Category { Player, Inventory, Weapons, Enemies, Game }

    // One entry of the menu. A cheat is a switch (Toggle) or a one-time action (Button); both can have a hotkey.
    internal abstract class Cheat
    {
        public abstract string Id { get; }
        public abstract string Name { get; }
        public abstract Category Category { get; }
        public virtual string Description => "";

        public Setting<KeyCode> Key;
        private bool failed;

        public virtual void Bind(Host host)
        {
            Key = host.Bind("Hotkeys", Id, KeyCode.None, $"Hotkey for \"{Name}\".");
        }

        // The hotkey was pressed, or the row was clicked in the menu.
        public abstract void Activate();

        // Every frame while a level is loaded.
        public virtual void Tick() { }

        // More controls under the row (a slider, a list).
        public virtual void DrawOptions() { }

        // Runs a part of a cheat; one that throws is reported once and not again every frame.
        public void Safe(Action action)
        {
            try { action(); }
            catch (Exception e)
            {
                if (failed) return;
                failed = true;
                Host.Current.Error($"{Id}: {e}");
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
            set { if (state.Value != value) { state.Value = value; Menu.Toast($"{Name} {(value ? "ON" : "OFF")}"); } }
        }

        public override void Bind(Host host)
        {
            base.Bind(host);
            state = host.Bind("Cheats", Id, false, Description.Length > 0 ? $"{Name}: {Description}" : Name);
        }

        public override void Activate() => On = !On;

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
        public override void Activate()
        {
            if (!Game.InLevel) { Menu.Toast($"{Name}: load a save first"); return; }
            Safe(() => Menu.Toast(Press()));
        }

        // Does it and says what happened.
        protected abstract string Press();
    }
}
