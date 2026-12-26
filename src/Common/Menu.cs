using System;
using UnityEngine;

namespace Radiowave
{
    // The cheat menu: a window with one tab per category and a settings tab.
    internal static class Menu
    {
        private const int Settings = -1;
        private static readonly Category[] Tabs = { Category.Player, Category.Inventory, Category.Weapons, Category.Enemies, Category.Game };
        private static readonly KeyCode[] KeyCodes = (KeyCode[])Enum.GetValues(typeof(KeyCode));

        public static bool Open { get; private set; }
        private static Rect window = new Rect(40, 40, 480, 600);
        private static int tab = (int)Category.Player;
        private static Vector2 scroll;
        private static GUI.WindowFunction draw;
        private static Cheat rebinding;
        private static bool rebindingMenu;
        private static string toast;
        private static float toastUntil;
        private static bool cursorWasVisible;
        private static CursorLockMode cursorWasLocked;
        private static string failed = "";

        public static void Toast(string text)
        {
            if (string.IsNullOrEmpty(text) || !Core.ShowToasts.Value) return;
            toast = text;
            toastUntil = Time.unscaledTime + 2.5f;
        }

        // An error in the menu or the update is logged once per place, not every frame.
        public static void Fail(string where, Exception e)
        {
            if (failed.Contains(where)) return;
            failed += where + ";";
            Host.Current.Error($"{where}: {e}");
        }

        public static void SetOpen(bool open)
        {
            if (Open == open) return;
            Open = open;
            rebinding = null; rebindingMenu = false;
            if (open) { cursorWasVisible = Cursor.visible; cursorWasLocked = Cursor.lockState; }
            else
            {
                Cursor.visible = cursorWasVisible; Cursor.lockState = cursorWasLocked;
                try { PlayerState.suspendInputCheats = false; } catch { }
            }
        }

        // Hotkeys, and the key that is being chosen in the menu.
        public static void Keys()
        {
            if (rebinding != null || rebindingMenu)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) { rebinding = null; rebindingMenu = false; return; }
                foreach (KeyCode key in KeyCodes)
                {
                    if (key == KeyCode.None || (int)key >= (int)KeyCode.Mouse0 || !Input.GetKeyDown(key)) continue;
                    KeyCode chosen = key == KeyCode.Backspace ? KeyCode.None : key;
                    if (rebindingMenu) { if (chosen != KeyCode.None) Core.MenuKey.Value = chosen; }
                    else rebinding.Key.Value = chosen;
                    rebinding = null; rebindingMenu = false;
                    break;
                }
                return;
            }
            if (Input.GetKeyDown(Core.MenuKey.Value)) SetOpen(!Open);
            foreach (Cheat cheat in CheatList.All)
                if (cheat.Key.Value != KeyCode.None && Input.GetKeyDown(cheat.Key.Value)) cheat.Activate();
        }

        // While the menu is open the mouse is free and the game does not react to it.
        public static void HoldInput()
        {
            if (!Open) return;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            try { PlayerState.suspendInputCheats = true; } catch { }
        }

        public static void Draw()
        {
            CheatList.Get<InteractionsVisible>().Draw();

            float scale = Core.MenuScale.Value > 0f ? Core.MenuScale.Value : Mathf.Max(1f, Screen.height / 1080f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            if (toast != null && Time.unscaledTime < toastUntil)
                GUI.Box(new Rect(12, 12, 16 + 8 * toast.Length, 24), toast);

            if (!Open) return;
            if (draw == null) draw = (GUI.WindowFunction)new Action<int>(Window);
            window = GUI.Window(0x52574156, window, draw, $"{Info.Name} {Info.Version}");
        }

        private static void Window(int id)
        {
            GUILayout.BeginHorizontal(Ui.None);
            foreach (Category category in Tabs)
                if (GUILayout.Toggle(tab == (int)category, category.ToString(), GUI.skin.button, Ui.None) && tab != (int)category) { tab = (int)category; scroll = Vector2.zero; }
            if (GUILayout.Toggle(tab == Settings, "Settings", GUI.skin.button, Ui.None) && tab != Settings) { tab = Settings; scroll = Vector2.zero; }
            GUILayout.EndHorizontal();
            GUILayout.Space(6);

            scroll = GUILayout.BeginScrollView(scroll, Ui.None);
            if (tab == Settings) SettingsTab();
            else
                foreach (Cheat cheat in CheatList.All)
                    if ((int)cheat.Category == tab) Row(cheat);
            GUILayout.EndScrollView();

            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }

        private static void Row(Cheat cheat)
        {
            GUILayout.BeginHorizontal(Ui.None);
            if (cheat is Toggle toggle)
            {
                bool on = GUILayout.Toggle(toggle.On, " " + cheat.Name, Ui.None);
                if (on != toggle.On) toggle.On = on;
            }
            else if (GUILayout.Button(cheat.Name, Ui.Width(240))) cheat.Activate();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(rebinding == cheat ? "press a key" : KeyName(cheat.Key.Value), Ui.Width(110))) { rebinding = rebinding == cheat ? null : cheat; rebindingMenu = false; }
            GUILayout.EndHorizontal();
            if (cheat.Description.Length > 0) Ui.Note(cheat.Description);
            cheat.Safe(cheat.DrawOptions);
            GUILayout.Space(8);
        }

        private static void SettingsTab()
        {
            GUILayout.BeginHorizontal(Ui.None);
            GUILayout.Label("Menu key", Ui.None);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(rebindingMenu ? "press a key" : KeyName(Core.MenuKey.Value), Ui.Width(110))) { rebindingMenu = !rebindingMenu; rebinding = null; }
            GUILayout.EndHorizontal();
            Ui.Note("Click a key button, then press the new key. Backspace removes a hotkey, Escape cancels.");
            GUILayout.Space(8);

            Core.ShowToasts.Value = GUILayout.Toggle(Core.ShowToasts.Value, " Show a note when a hotkey switches a cheat", Ui.None);
            GUILayout.Space(8);

            float scale = Ui.Slider("Menu size", Core.MenuScale.Value, 0f, 3f, "0.0");
            Core.MenuScale.Value = scale < 0.5f ? 0f : Mathf.Round(scale * 10f) / 10f;
            Ui.Note("0 follows the height of the window.");
            GUILayout.Space(8);

            if (GUILayout.Button("Switch every cheat off", Ui.Width(240)))
                foreach (Cheat cheat in CheatList.All)
                    if (cheat is Toggle toggle) toggle.On = false;
            Ui.Note("Cheats that are on stay on the next time you start the game.");
        }

        private static string KeyName(KeyCode key) => key == KeyCode.None ? "no key" : key.ToString();
    }
}
