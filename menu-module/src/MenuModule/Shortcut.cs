using UnityEngine;

namespace MenuModule
{
    // The key that opens the Mods tab from where the game itself lets the settings be opened: the title menu, the
    // pause menu, and the game while it can be paused. Pressed again on the Mods tab, it closes the settings; a game
    // that the key paused goes on then.
    internal static class Shortcut
    {
        private const float Patience = 5f;

        private static bool wanted;         // the settings were asked for and the Mods tab is shown once they are up
        private static bool byKey;          // the settings on screen were opened by the key
        private static bool resume;         // ... from the running game, which goes on when they close
        private static float wantedUntil;

        // What the last press of the key did (for the self-test).
        internal static string Last = "";

        public static void Update()
        {
            if (!SettingsTab.Installed) return;
            TabbedNavigation tabs = SettingsTab.Tabs;
            bool open = tabs.gameObject.activeInHierarchy;

            if (wanted)
            {
                if (open)
                {
                    wanted = false;
                    byKey = true;
                    if (tabs.tab != SettingsTab.TabIndex) tabs.selectTab(SettingsTab.TabIndex);
                }
                else if (Time.unscaledTime > wantedUntil) wanted = resume = false;
            }
            else if (byKey && !open)
            {
                // Closed again. The pause menu comes back a moment later; then the game goes on.
                PauseMenu pause = PauseMenu.instance;
                if (!resume || pause == null || PlayerState.gameState != PlayerState.gameStates.paused) byKey = resume = false;
                else if (pause.BaseMenu != null && pause.BaseMenu.activeInHierarchy)
                {
                    byKey = resume = false;
                    pause.togglePause();
                }
            }

            KeyCode key = MenuModuleMod.OpenKey.Value;
            if (key == KeyCode.None || wanted || SettingsTab.Capturing || !Input.GetKeyDown(key)) return;
            if (open)
            {
                Last = tabs.tab != SettingsTab.TabIndex ? "settings: to the Mods tab" : "settings: closed";
                if (tabs.tab != SettingsTab.TabIndex) tabs.selectTab(SettingsTab.TabIndex);
                else SettingsTab.CloseAll();
                return;
            }
            Open();
        }

        private static void Open()
        {
            NewMainMenu title = Object.FindObjectOfType<NewMainMenu>();
            if (title != null)
            {
                // (Only from the title's own list of entries: not from "press any key", the load screen or a fade.)
                Last = "title: no menu on screen";
                if (title.MenuSet == null || !title.MenuSet.activeInHierarchy || title.fadingOut) return;
                // As if the player had gone to the title menu's settings entry and confirmed it: the entry is the
                // highlighted one then, as the game expects it to be while its settings are open.
                MenuNavigation entries = title.MenuSet.GetComponentInChildren<MenuNavigation>();
                int settings = -1;
                if (entries != null && entries.MenuObjects != null)
                    for (int i = 0; i < entries.MenuObjects.Count; i++)
                        if (entries.MenuObjects[i] != null && entries.MenuObjects[i].name.IndexOf("Option", System.StringComparison.OrdinalIgnoreCase) >= 0) settings = i;
                Last = "title: no settings entry";
                if (settings < 0) return;
                entries.currentInt = settings;
                title.openOptions();
                Last = "title: settings asked for";
                Ask(false);
                return;
            }
            PauseMenu pause = PauseMenu.instance;
            Last = $"game: state {PlayerState.gameState}";
            if (pause == null || pause.BaseMenu == null) return;
            if (PlayerState.gameState == PlayerState.gameStates.play)
            {
                pause.togglePause();        // the game's own pause, as its pause key does it
                if (PlayerState.gameState != PlayerState.gameStates.paused) return;
                pause.OpenOptions();
                Ask(true);
            }
            else if (PlayerState.gameState == PlayerState.gameStates.paused && pause.BaseMenu.activeInHierarchy)
            {
                pause.OpenOptions();
                Ask(false);
            }
        }

        private static void Ask(bool fromGame)
        {
            wanted = true;
            resume = fromGame;
            wantedUntil = Time.unscaledTime + Patience;
        }
    }
}
