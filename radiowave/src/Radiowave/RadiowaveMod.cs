using System;
using MelonLoader;
using MenuModule;
using UnityEngine;

[assembly: MelonInfo(typeof(Radiowave.RadiowaveMod), Radiowave.ModInfo.Name, Radiowave.ModInfo.Version, Radiowave.ModInfo.Author, Radiowave.ModInfo.Link)]
[assembly: MelonGame("rose-engine", "SIGNALIS")]
[assembly: MelonAdditionalDependencies("MenuModule")]

namespace Radiowave
{
    // Cheats for SIGNALIS. Their switches and buttons are a page of the Mods tab that Menu Module adds to the game's
    // settings; this class is the hotkeys and the cheats' work in every frame. MelonLoader applies the Harmony patches
    // of the assembly by itself.
    public sealed class RadiowaveMod : MelonMod
    {
        internal static MelonLogger.Instance Log;
        internal static Setting<bool> ShowNotes;
        internal static Setting<string> TestMode;

        private static bool wasInLevel;
        private static string failed = "";

        public override void OnInitializeMelon()
        {
            Log = LoggerInstance;
            ShowNotes = Settings.Bind("General", "ShowNotes", true, "Shows a short note in the corner when a hotkey switches a cheat or a button was used.");
            TestMode = Settings.Bind("Test", "Mode", "", "Development only: runs the named self-test after the game has started.");
            foreach (Cheat cheat in CheatList.All) cheat.Bind();
            Page.Build(this);
            Log.Msg($"{ModInfo.Name} {ModInfo.Version} loaded, {CheatList.All.Length} cheats");
        }

        public override void OnUpdate()
        {
            try
            {
                Hotkeys();
                bool inLevel = Game.InLevel;
                if (inLevel != wasInLevel)
                    foreach (Cheat cheat in CheatList.All)
                        if (cheat is Toggle toggle) cheat.Safe(inLevel ? toggle.LevelEntered : toggle.LevelLeft);
                wasInLevel = inLevel;
                if (inLevel)
                    foreach (Cheat cheat in CheatList.All) cheat.Safe(cheat.Tick);
                SelfTest.Update();
                Settings.Frame();
            }
            catch (Exception e) { Fail("update", e); }
        }

        // (Only the markers of "Interactions Visible" are drawn here.)
        public override void OnGUI()
        {
            try { CheatList.Get<InteractionsVisible>().Draw(); }
            catch (Exception e) { Fail("markers", e); }
        }

        public override void OnDeinitializeMelon() => Settings.Save();

        // A key that is being chosen or typed in the Mods tab is not a hotkey press.
        private static void Hotkeys()
        {
            if (ModMenu.IsOpen) return;
            foreach (Cheat cheat in CheatList.All)
                if (cheat.Key.Value != KeyCode.None && Input.GetKeyDown(cheat.Key.Value)) cheat.Activate();
        }

        // A short note in the corner, in the game's font.
        internal static void Note(string text)
        {
            if (ShowNotes.Value) ModMenu.Notify(text);
        }

        // An error in the update is logged once per place, not every frame.
        internal static void Fail(string where, Exception e)
        {
            if (failed.Contains(where)) return;
            failed += where + ";";
            Log.Error($"{where}: {e}");
        }
    }
}
