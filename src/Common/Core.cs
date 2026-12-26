using System;
using UnityEngine;

namespace Radiowave
{
    // The mod itself, without the loader: settings, hotkeys, the cheats' per-frame work and the menu.
    // A version of the mod calls Start once, then Update every frame and Gui for every IMGUI event.
    internal static class Core
    {
        public static Setting<KeyCode> MenuKey;
        public static Setting<float> MenuScale;
        public static Setting<bool> ShowToasts;
        public static Setting<string> TestMode;

        private static bool wasInLevel;

        public static void Start(Host host)
        {
            Host.Current = host;
            MenuKey = host.Bind("General", "MenuKey", KeyCode.F1, "Opens and closes the cheat menu.");
            MenuScale = host.Bind("General", "MenuScale", 0f, "Size of the menu. 0 follows the height of the window (1 at 1080p).");
            ShowToasts = host.Bind("General", "ShowToasts", true, "Shows a short note in the corner when a hotkey switches a cheat.");
            TestMode = host.Bind("Test", "Mode", "", "Development only: runs the named self-test after the game has started.");
            CheatList.Bind(host);
            host.Log($"{Info.Name} {Info.Version} ({host.Loader}) loaded, {CheatList.All.Length} cheats, menu on {MenuKey.Value}");
        }

        public static void Update()
        {
            try
            {
                Menu.Keys();
                bool inLevel = Game.InLevel;
                if (inLevel != wasInLevel)
                    foreach (Cheat cheat in CheatList.All)
                        if (cheat is Toggle toggle) cheat.Safe(inLevel ? toggle.LevelEntered : toggle.LevelLeft);
                wasInLevel = inLevel;
                if (inLevel)
                    foreach (Cheat cheat in CheatList.All) cheat.Safe(cheat.Tick);
                Menu.HoldInput();
                SelfTest.Update();
                Host.Current.Frame();
            }
            catch (Exception e) { Menu.Fail("update", e); }
        }

        public static void Gui()
        {
            try { Menu.Draw(); }
            catch (Exception e) { Menu.Fail("menu", e); }
        }
    }
}
