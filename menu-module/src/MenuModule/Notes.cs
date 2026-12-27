using TMPro;
using UnityEngine;

namespace MenuModule
{
    // ModMenu.Notify: a line of text in a corner of the screen for a moment, in the game's own font. It is a copy of
    // the settings screen's hint line, put beside that screen so that it also shows while the game is played.
    internal static class Notes
    {
        private const float Seconds = 2.5f;

        private static TextMeshPro text;
        private static string pending;
        private static float until;

        public static bool Visible => text != null && text.gameObject.activeSelf;
        public static string Text => text != null ? text.text : null;

        public static void Show(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            pending = line;
            until = Time.unscaledTime + Seconds;
        }

        public static void Update()
        {
            if (text == null)
            {
                if (pending == null || !SettingsTab.Installed) return;
                text = SettingsTab.MakeNote();
                if (text == null) { pending = null; return; }
            }
            if (pending != null)
            {
                text.text = pending;
                pending = null;
                text.gameObject.SetActive(true);
            }
            if (text.gameObject.activeSelf && Time.unscaledTime > until) text.gameObject.SetActive(false);
        }
    }
}
