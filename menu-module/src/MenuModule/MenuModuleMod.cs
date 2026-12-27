using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(MenuModule.MenuModuleMod), MenuModule.ModInfo.Title, MenuModule.ModInfo.Version, MenuModule.ModInfo.Author, MenuModule.ModInfo.Link)]
[assembly: MelonGame("rose-engine", "SIGNALIS")]

namespace MenuModule
{
    public sealed class MenuModuleMod : MelonMod
    {
        internal static MelonLogger.Instance Log;
        internal static MelonPreferences_Entry<string> TestMode;
        internal static MelonPreferences_Entry<KeyCode> OpenKey;

        public override void OnInitializeMelon()
        {
            Log = LoggerInstance;
            string file = System.IO.Path.Combine(MelonUtils.UserDataDirectory, ModInfo.Name + ".cfg");
            MelonPreferences_Category own = MelonPreferences.CreateCategory(ModInfo.Name, ModInfo.Title);
            own.SetFilePath(file, true, false);
            OpenKey = own.CreateEntry("OpenKey", KeyCode.F2, "Shortcut Key",
                "Opens the Mods tab from the title menu, the pause menu and the running game, and closes it again. Backspace switches the key off.");
            MelonPreferences_Category test = MelonPreferences.CreateCategory(ModInfo.Name + "_Test", ModInfo.Title + ": Test", true);
            test.SetFilePath(file, true, false);
            TestMode = test.CreateEntry("Mode", "", null, "Development only: runs the named self-test after the game has started.", true);
            if (!string.IsNullOrEmpty(TestMode.Value)) MenuTest.MakePreferences();
            ModPage page = ModMenu.For(this);
            page.Title = ModInfo.Title;
            page.Summary = "This tab. Its shortcut key is set here.";
        }

        public override void OnUpdate()
        {
            SettingsTab.Update();
            Shortcut.Update();
            Notes.Update();
            SelfTest.Update();
        }
    }
}
