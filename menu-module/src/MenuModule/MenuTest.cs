using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace MenuModule
{
    // Development only: the scripts of the self-test that drive the Mods tab with the real keyboard and mouse.
    internal static class MenuTest
    {
        // What the demo page changes.
        public static bool Switch = true;
        public static int Choice = 1, Long = 12, Pressed;
        public static float Slide = 40f, Steps = 3f;
        public static KeyCode Bound = KeyCode.F5;
        public static string Name = "Elster";

        private static MelonPreferences_Entry<bool> prefSwitch;
        private static MelonPreferences_Entry<int> prefNumber;
        private static string prefFile;

        // A page made with the API: one row of every kind.
        public static ModPage Demo()
        {
            ModPage page = ModMenu.For("MenuModuleDemo", "Row Test");
            if (page.Custom.Count > 0) return page;
            page.Summary = "One row of every kind, for the self-test.";
            page.OnePage = true;
            var many = new string[30];
            for (int i = 0; i < many.Length; i++) many[i] = "Choice " + (i + 1);
            page.Toggle("Rows", "A switch", "On or off.", () => Switch, v => Switch = v);
            page.Choice("Rows", "A short list", "One of three.", () => new[] { "Low", "Medium", "High" }, () => Choice, v => Choice = v);
            page.Choice("Rows", "A long list", "One of thirty: confirm opens them as a list.", () => many, () => Long, v => Long = v);
            page.Slider("Rows", "A slider", "From 0 to 100 in steps of 5.", 0f, 100f, 5f, () => Slide, v => Slide = v, v => v.ToString("0") + "%");
            page.Stepper("Rows", "A stepper", "Any whole number.", 1f, () => Steps, v => Steps = v);
            page.Button("Rows", "A button", "Counts how often it was pressed.", () => Pressed++, "Use");
            page.Info("Rows", "A value", "Read-only: how often the button was pressed.", () => Pressed.ToString());
            page.Key("Rows", "A key", "A key binding.", () => Bound, v => Bound = v);
            page.Text("Rows", "A text", "A text to type.", () => Name, v => Name = v);
            return page;
        }

        // The preferences of a mod that knows nothing about Menu Module.
        public static void MakePreferences()
        {
            prefFile = System.IO.Path.Combine(MelonUtils.UserDataDirectory, "PlainMod.cfg");
            MelonPreferences_Category prefs = MelonPreferences.CreateCategory("PlainMod", "Plain Mod");
            prefs.SetFilePath(prefFile, true, false);
            prefSwitch = prefs.CreateEntry("FastDoors", false, null, "Doors open at once.");
            prefNumber = prefs.CreateEntry("ExtraSlots", 2, null, "More inventory slots.", false, false, new MelonLoader.Preferences.ValueRange<int>(0, 10));
            prefs.CreateEntry("Scale", 1f, null, "A number without limits.");
            prefs.CreateEntry("QuickKey", KeyCode.F9, null, "A key.");
            prefs.CreateEntry("Greeting", "hello", null, "A text.");
        }

        // ---- the test's hands and eyes

        private static void Key(string name) => SelfTest.Log("@x key " + name);

        // The game's own menu keys on the keyboard.
        private const string UpKey = "w", DownKey = "s", LeftKey = "a", RightKey = "d";

        // Where a point of the settings screen is in the window (the screen is 64 x 36 units around the UI camera).
        private static string Pixel(Vector3 world)
        {
            Vector3 centre = SettingsTab.Tabs.transform.position + new Vector3(0f, -0.16f, 0f);
            foreach (Camera camera in Camera.allCameras) if (camera.name == "UI Overlay Camera") centre = camera.transform.position;
            int x = Mathf.RoundToInt(((world.x - centre.x) / 64f + 0.5f) * Screen.width);
            int y = Mathf.RoundToInt((0.5f - (world.y - centre.y) / 36f) * Screen.height);
            return $"{x} {y}";
        }

        private static void Click(Vector3 world) => SelfTest.Log($"@x mousemove {Pixel(world)} sleep 0.4 click 1");

        private static int Find(string label)
        {
            for (int i = 0; i < SettingsTab.RowCount; i++) if (SettingsTab.RowLabel(i) == label) return i;
            return -1;
        }

        // Moves the selection to a row with the real Down and Up keys, as a player would.
        private static IEnumerable<float> GoTo(int row)
        {
            for (int guard = 0; guard < 60 && SettingsTab.Selected != row; guard++)
            {
                Key(SettingsTab.Selected < row ? DownKey : UpKey);
                yield return 0.35f;
            }
        }

        // From the title screen into its settings, with the keyboard, as a player gets there.
        private static IEnumerable<float> OpenSettings()
        {
            float limit = Time.unscaledTime + 120f;
            NewMainMenu main = null;
            while (main == null && Time.unscaledTime < limit) { main = Object.FindObjectOfType<NewMainMenu>(); yield return 1f; }
            if (main == null) { SelfTest.Log("FAIL start: no main menu"); yield break; }
            titleMenu = main;
            yield return 6f;
            Key("Return");                                  // "press any key"
            limit = Time.unscaledTime + 40f;
            while ((main.MenuSet == null || !main.MenuSet.activeInHierarchy) && Time.unscaledTime < limit) yield return 0.5f;
            yield return 6f;                                // (the menu takes no key while it fades in)
            MenuNavigation titleNav = main.MenuSet != null ? main.MenuSet.GetComponentInChildren<MenuNavigation>() : null;
            if (titleNav == null) { SelfTest.Log("FAIL start: the title menu has no navigation"); yield break; }
            var entries = new List<string>();
            int settings = -1;
            for (int i = 0; i < titleNav.MenuObjects.Count; i++)
            {
                string name = titleNav.MenuObjects[i] != null ? titleNav.MenuObjects[i].name : "?";
                entries.Add(name);
                if (settings < 0 && (name.IndexOf("option", System.StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("setting", System.StringComparison.OrdinalIgnoreCase) >= 0)) settings = i;
            }
            SelfTest.Log($"title menu: {string.Join(", ", entries.ToArray())}; settings is entry {settings}, navigation {titleNav.navigation}");
            if (settings < 0) { SelfTest.Log("FAIL start: no settings entry in the title menu"); yield break; }
            bool across = (int)titleNav.navigation == 0;       // (0 is side by side)
            for (int guard = 0; guard < 12 && titleNav.currentInt != settings; guard++)
            {
                Key(titleNav.currentInt < settings ? (across ? RightKey : DownKey) : (across ? LeftKey : UpKey));
                yield return 0.4f;
            }
            yield return 0.5f;
            SelfTest.Log($"title menu: on entry {titleNav.currentInt} ({(titleNav.current != null ? titleNav.current.name : "none")}), in menu {main.inMenu}, any key wait {main.anyKeyWait}, can return {main.canReturn}, fading {main.fadingOut}, in options {main.inOptions}, state {PlayerState.gameState}");
            SelfTest.Log("@shot t00-title");
            yield return 1f;
            Key("Return");
            limit = Time.unscaledTime + 6f;
            while (!main.inOptions && Time.unscaledTime < limit) yield return 0.5f;
            yield return 3f;
            if (SettingsTab.Installed && !SettingsTab.Tabs.gameObject.activeInHierarchy)
            {
                // (Not through the keyboard: the rest of the test still runs, and the check after this says so.)
                SelfTest.Log($"title menu: Confirm did not open the settings (in options {main.inOptions}); opening them by call");
                openedByCall = true;
                main.openOptions();
                yield return 3.5f;
            }
        }

        private static bool openedByCall;
        private static NewMainMenu titleMenu;

        // Every kind of row with keyboard and mouse, on the title screen.
        public static IEnumerator<float> All()
        {
            Demo();
            foreach (float wait in OpenSettings()) yield return wait;
            SelfTest.Check("tab built", SettingsTab.Installed, $"index {SettingsTab.TabIndex}");
            if (!SettingsTab.Installed) yield break;
            TabbedNavigation tabs = SettingsTab.Tabs;
            SelfTest.Check("settings from the title menu", tabs.gameObject.activeInHierarchy && !openedByCall, $"Confirm on the title menu's settings entry: settings open {tabs.gameObject.activeInHierarchy}{(openedByCall ? ", but only by a call" : "")}");
            if (!tabs.gameObject.activeInHierarchy) yield break;
            OptionsMenu options = null;
            foreach (OptionsMenu candidate in Resources.FindObjectsOfTypeAll<OptionsMenu>())
                if (candidate.tabController != null && candidate.tabController.Pointer == tabs.Pointer) options = candidate;

            // ---- the game's own tabs still work
            MenuNavigation gameplay = tabs.tabs[0].GetComponent<MenuNavigation>();
            int textSpeed = options.textSpeed, startRow = gameplay.currentInt;
            Key(DownKey);
            yield return 0.5f;
            int movedTo = gameplay.currentInt;
            Key(UpKey);
            yield return 0.5f;
            SelfTest.Check("game tab navigation", movedTo == startRow + 1 && gameplay.currentInt == startRow, $"Gameplay tab: S {startRow} -> {movedTo}, W -> {gameplay.currentInt}");
            SelfTest.Log("@x key Down");
            yield return 0.5f;
            SelfTest.Log($"arrow keys: Down {startRow} -> {gameplay.currentInt}");
            if (gameplay.currentInt != startRow) { SelfTest.Log("@x key Up"); yield return 0.5f; }

            // ---- to the Mods tab with the tab key, through all the game's tabs
            string settingsTitle = SettingsTab.HeaderText;
            var seen = new List<string>();
            for (int i = 0; i < SettingsTab.TabIndex; i++)
            {
                Key("e");
                yield return 0.6f;
                seen.Add(tabs.tab.ToString());
            }
            yield return 0.5f;
            SelfTest.Check("tab key reaches Mods", SettingsTab.Showing && tabs.tab == SettingsTab.TabIndex, $"tabs passed: {string.Join(",", seen.ToArray())}; showing {SettingsTab.Showing}");
            SelfTest.Check("header shows the path", SettingsTab.HeaderText == "Mods" && settingsTitle != "Mods", $"'{settingsTitle}' -> '{SettingsTab.HeaderText}'");
            var listed = new List<string>();
            for (int i = 0; i < SettingsTab.RowCount; i++) listed.Add(SettingsTab.RowLabel(i));
            SelfTest.Check("list of mods", listed.Contains("Menu Module") && listed.Contains("Row Test") && listed.Contains("Plain Mod") && listed.Contains("RigHelper"), string.Join(", ", listed.ToArray()));
            yield return 2f;        // (the labels type themselves in)
            SelfTest.Log("@shot t01-mods");
            yield return 1f;
            Key("e");
            yield return 0.6f;
            bool wrapped = tabs.tab == 0 && !SettingsTab.Showing && SettingsTab.HeaderText == settingsTitle;
            Key("q");
            yield return 0.8f;
            SelfTest.Check("tab key wraps around", wrapped && SettingsTab.Showing, $"E from Mods: Gameplay and header '{settingsTitle}' {wrapped}; Q: back on Mods {SettingsTab.Showing}");

            // ---- into the demo page with Down and Confirm
            int demo = Find("Row Test");
            foreach (float wait in GoTo(demo)) yield return wait;
            bool selected = SettingsTab.Selected == demo;
            yield return 0.3f;
            string hint = SettingsTab.HintText;
            Key("Return");
            yield return 1.2f;
            SelfTest.Check("open a page", selected && SettingsTab.Path == "Mods / Row Test" && SettingsTab.RowCount == 9, $"selected with Down {selected}, hint '{hint}', path '{SettingsTab.Path}', rows {SettingsTab.RowCount}");

            // ---- Cancel goes up one level and does nothing else
            Key("Escape");
            yield return 1.5f;
            PauseMenu pauseMenu = PauseMenu.instance;
            bool pauseShown = pauseMenu != null && pauseMenu.MenuObject != null && pauseMenu.MenuObject.activeInHierarchy;
            SelfTest.Check("cancel", SettingsTab.Showing && SettingsTab.Path == "Mods" && SettingsTab.Selected == demo && !pauseShown, $"Esc on the page: path '{SettingsTab.Path}', row {SettingsTab.Selected} (the page was row {demo}); pause menu {pauseShown}, game state {PlayerState.gameState}");
            Key("Return");
            yield return 1.2f;

            // ---- switch
            Switch = true;
            Key(RightKey); yield return 0.5f; bool a1 = Switch;
            Key(LeftKey); yield return 0.5f; bool a2 = Switch;
            Key("Return"); yield return 0.8f; bool a3 = Switch;
            SelfTest.Check("switch", !a1 && a2 && !a3, $"on, Right -> {a1}, Left -> {a2}, Confirm -> {a3}; shown '{SettingsTab.SlotText(0)}'");

            // ---- short list
            Choice = 1;
            foreach (float wait in GoTo(1)) yield return wait;
            Key(RightKey); yield return 0.5f; int b1 = Choice;
            Key(RightKey); yield return 0.5f; int b2 = Choice;
            Key(LeftKey); yield return 0.5f; int b3 = Choice;
            SelfTest.Check("list", b1 == 2 && b2 == 0 && b3 == 2, $"1, Right -> {b1}, Right -> {b2} (wraps), Left -> {b3}; shown '{SettingsTab.SlotText(1)}'");

            // ---- long list: Confirm opens the choices
            Long = 12;
            foreach (float wait in GoTo(2)) yield return wait;
            Key("Return");
            yield return 1.2f;
            bool opened = SettingsTab.LevelCount == 3 && SettingsTab.RowCount == 30 && SettingsTab.Selected == 12;
            SelfTest.Log("@shot t02-choices");
            yield return 1f;
            foreach (float wait in GoTo(22)) yield return wait;
            string twentyThird = SettingsTab.SlotText(SettingsTab.NavIndex);
            Key("Return");
            yield return 1.2f;
            SelfTest.Check("long list", opened && Long == 22 && SettingsTab.LevelCount == 2, $"opened as a list at choice 13 {opened}; ten rows down '{twentyThird}', Confirm -> choice {Long + 1}; back on the page {SettingsTab.LevelCount == 2}");

            // ---- slider
            Slide = 40f;
            foreach (float wait in GoTo(3)) yield return wait;
            Key(RightKey); yield return 0.5f;
            float c1 = Slide;
            Key(LeftKey); yield return 0.3f; Key(LeftKey); yield return 0.5f;
            float c2 = Slide;
            SelfTest.Check("slider", c1 > 40f && c2 < c1, $"40, Right -> {c1}, Left twice -> {c2}; shown '{SettingsTab.SlotText(3)}'");
            Click(SettingsTab.SlotPosition(3, 11.9f + 0.75f * 30f));
            yield return 1.5f;
            SelfTest.Check("slider with the mouse", Mathf.Approximately(Slide, 75f), $"a click at three quarters of the line -> {Slide}");
            yield return 2f;        // (the labels type themselves in)
            SelfTest.Log("@shot t03-page");
            yield return 1f;

            // ---- stepper
            Steps = 3f;
            Key(DownKey); yield return 0.5f;
            foreach (float wait in GoTo(4)) yield return wait;
            Key(RightKey); yield return 0.5f;
            float d1 = Steps;
            Key(LeftKey); yield return 0.3f; Key(LeftKey); yield return 0.5f;
            SelfTest.Check("stepper", d1 > 3f && Steps < d1, $"3, Right -> {d1}, Left twice -> {Steps}");

            // ---- button: Confirm, then a mouse click on it
            Pressed = 0;
            foreach (float wait in GoTo(5)) yield return wait;
            Key("Return"); yield return 1f;
            int e1 = Pressed;
            Click(SettingsTab.SlotPosition(5, 19.9f));
            yield return 1.5f;
            SelfTest.Check("button", e1 == 1 && Pressed == 2, $"Confirm -> {e1}, mouse click -> {Pressed}; the value row shows '{SettingsTab.SlotText(6)}'");

            // ---- more rows than fit: the list moves
            Key(DownKey); yield return 0.5f;
            foreach (float wait in GoTo(7)) yield return wait;
            string keyRow = SettingsTab.SlotText(SettingsTab.NavIndex);
            yield return 0.3f;
            SelfTest.Check("scrolling", SettingsTab.Selected == 7 && SettingsTab.NavIndex == 6 && keyRow != null && keyRow.StartsWith("A key|"), $"row 8 of 9 selected: slot {SettingsTab.NavIndex} shows '{keyRow}', hint '{SettingsTab.HintText}'");

            // ---- key binding
            Bound = KeyCode.F5;
            Key("Return"); yield return 0.8f;
            bool f1 = SettingsTab.Capturing;
            string asking = SettingsTab.SlotText(SettingsTab.NavIndex);
            Key("F7"); yield return 0.8f;
            KeyCode f2 = Bound; bool f3 = SettingsTab.Capturing;
            Key("Return"); yield return 0.8f;
            Key("Escape"); yield return 1f;
            pauseShown = pauseMenu != null && pauseMenu.MenuObject != null && pauseMenu.MenuObject.activeInHierarchy;
            bool f4 = Bound == KeyCode.F7 && !SettingsTab.Capturing && SettingsTab.Showing && SettingsTab.LevelCount == 2 && !pauseShown;
            Key("Return"); yield return 0.8f;
            Key("BackSpace"); yield return 0.8f;
            SelfTest.Check("key binding", f1 && f2 == KeyCode.F7 && !f3 && f4 && Bound == KeyCode.None, $"Confirm asks '{asking}', F7 -> {f2}; Esc keeps it and stays on the page {f4}; Backspace -> {Bound}");

            // ---- text
            Name = "Elster";
            foreach (float wait in GoTo(8)) yield return wait;
            Key("Return"); yield return 0.8f;
            SelfTest.Log("@x type abc");
            yield return 1f;
            string typing = SettingsTab.SlotText(SettingsTab.NavIndex);
            Key("Return"); yield return 1f;
            string g1 = Name;
            Key("Return"); yield return 0.8f;
            SelfTest.Log("@x type zz");
            yield return 0.8f;
            Key("Escape"); yield return 1f;
            SelfTest.Check("text", g1 == "Elsterabc" && Name == "Elsterabc" && SettingsTab.Showing && SettingsTab.LevelCount == 2, $"typing shows '{typing}', Enter -> '{g1}'; more typing and Esc -> '{Name}'");
            SelfTest.Log("@shot t04-page-end");
            yield return 1f;

            // ---- the mouse wheel
            SelfTest.Log($"@x mousemove {Pixel(SettingsTab.SlotPosition(2, 19.9f))} sleep 0.3 click 4");
            yield return 1f;
            string top = SettingsTab.SlotText(0);
            SelfTest.Log("@x click 5");
            yield return 1f;
            SelfTest.Check("mouse wheel", top != null && top.StartsWith("A short list|") && SettingsTab.SlotText(0).StartsWith("A long list|"), $"the last row was selected (first row shown: the third); a notch up: first row '{top}'; a notch down: '{SettingsTab.SlotText(0)}'");

            // ---- back with Cancel: to the list
            Key("Escape"); yield return 1.2f;
            SelfTest.Check("back to the list", SettingsTab.LevelCount == 1 && SettingsTab.Showing && SettingsTab.Selected == demo, $"Esc: path '{SettingsTab.Path}', selected row {SettingsTab.Selected} (the page was row {demo})");

            // ---- a mod that knows nothing about Menu Module
            int plain = Find("Plain Mod");
            foreach (float wait in GoTo(plain)) yield return wait;
            Key("Return"); yield return 1.2f;
            var rows = new List<string>();
            for (int i = 0; i < SettingsTab.RowCount; i++) rows.Add(SettingsTab.SlotText(i));
            Key(RightKey); yield return 0.6f;
            foreach (float wait in GoTo(1)) yield return wait;
            Key(RightKey); yield return 0.4f; Key(RightKey); yield return 0.6f;
            string file = System.IO.File.Exists(prefFile) ? System.IO.File.ReadAllText(prefFile) : "";
            bool saved = file.Contains("FastDoors = true") && file.Contains("ExtraSlots = 4");
            SelfTest.Check("preferences of any mod", rows.Count == 5 && prefSwitch.Value && prefNumber.Value == 4 && saved,
                $"rows {string.Join("; ", rows.ToArray())}; Right on the switch -> {prefSwitch.Value}, Right twice on the slider -> {prefNumber.Value}; in the file {saved}");
            SelfTest.Log("@shot t05-preferences");
            yield return 1f;

            // ---- Defaults: down to the lower bar, right to Defaults, twice
            foreach (float wait in GoTo(4)) yield return wait;
            Key(DownKey); yield return 0.6f;
            Key(RightKey); yield return 0.6f;
            Key("Return"); yield return 1f;
            bool armed = prefSwitch.Value && SettingsTab.HintText.StartsWith("Press again");
            SelfTest.Log("@shot t06-defaults");
            yield return 1f;
            Key("Return"); yield return 1f;
            file = System.IO.File.Exists(prefFile) ? System.IO.File.ReadAllText(prefFile) : "";
            SelfTest.Check("defaults", armed && !prefSwitch.Value && prefNumber.Value == 2 && file.Contains("FastDoors = false"), $"first press only asks {armed}; second: switch {prefSwitch.Value}, slots {prefNumber.Value}");

            // ---- out of the settings with Cancel
            Key("Escape"); yield return 1.2f;
            Key("Escape"); yield return 2.5f;
            bool closed = !tabs.gameObject.activeInHierarchy;
            SelfTest.Check("back out of the settings", closed, $"Esc on the page, Esc on the list: settings closed {closed}");
            SelfTest.Check("game settings untouched", options.textSpeed == textSpeed, $"text speed {textSpeed} -> {options.textSpeed}");

            // ---- open it again, three times
            NewMainMenu main = Object.FindObjectOfType<NewMainMenu>();
            var again = new List<string>();
            for (int i = 0; i < 3 && main != null; i++)
            {
                main.openOptions();
                yield return 2.5f;
                tabs.selectTab(SettingsTab.TabIndex);
                yield return 1f;
                Key(DownKey); yield return 0.5f;
                again.Add($"{SettingsTab.Showing}/{SettingsTab.Path}/{SettingsTab.Selected}");
                Key("Escape"); yield return 2.5f;
            }
            SelfTest.Check("open again", again.Count == 3 && again.TrueForAll(s => s == "True/Mods/1"), string.Join(", ", again.ToArray()));

            // ---- the shortcut key, on the title menu
            yield return 3f;
            SelfTest.Log($"title menu before the shortcut key: shown {titleMenu.MenuSet.activeInHierarchy}, fading {titleMenu.fadingOut}, in options {titleMenu.inOptions}");
            Key("F2");
            yield return 3f;
            bool byKey = SettingsTab.Showing && SettingsTab.Path == "Mods";
            SelfTest.Log($"shortcut key: '{Shortcut.Last}'; settings open {tabs.gameObject.activeInHierarchy}, tab {tabs.tab}, key {MenuModuleMod.OpenKey.Value}");
            SelfTest.Log("@shot t07-shortcut");
            yield return 1f;
            Key("F2");
            yield return 3f;
            SelfTest.Check("shortcut key", byKey && !tabs.gameObject.activeInHierarchy, $"F2 on the title menu: the Mods tab {byKey}; F2 again: settings closed {!tabs.gameObject.activeInHierarchy}");
        }

        // Pictures of the tab, to look at.
        public static IEnumerator<float> Look()
        {
            Demo();
            foreach (float wait in OpenSettings()) yield return wait;
            if (!SettingsTab.Installed) { SelfTest.Log("FAIL look: the tab was not built"); yield break; }
            SettingsTab.Tabs.selectTab(SettingsTab.TabIndex);
            yield return 1.5f;
            SelfTest.Log("@shot m01-mods");
            yield return 1f;
            int demo = Find("Row Test");
            if (demo < 0) { SelfTest.Log("FAIL look: no demo page in the list"); yield break; }
            SettingsTab.Select(demo);
            yield return 0.5f;
            SettingsTab.Press(demo);
            yield return 1.5f;
            SelfTest.Log("@shot m02-page");
            yield return 1f;
            ModMenu.Notify("Immortal ON");
            yield return 1f;
            SelfTest.Log($"note: visible {Notes.Visible} '{Notes.Text}'");
            SelfTest.Log("@shot m03-note");
            yield return 1f;
        }
    }
}
