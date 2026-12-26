using UnityEngine;

namespace Radiowave
{
    // The few IMGUI controls the menu is made of.
    internal static class Ui
    {
        private static GUIStyle small, title;
        private static Il2CppReferenceArray<GUILayoutOption> none;

        // No layout options. MelonLoader's game assemblies have no "params" on IMGUI calls, so every call names them.
        public static Il2CppReferenceArray<GUILayoutOption> None => none ??= new Il2CppReferenceArray<GUILayoutOption>(0);

        public static Il2CppReferenceArray<GUILayoutOption> Width(float width)
        {
            var options = new Il2CppReferenceArray<GUILayoutOption>(1);
            options[0] = GUILayout.Width(width);
            return options;
        }

        // Grey, smaller text under a row.
        public static void Note(string text)
        {
            if (small == null)
            {
                small = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = true };
                small.normal.textColor = new Color(0.72f, 0.72f, 0.72f);
            }
            GUILayout.Label(text, small, None);
        }

        public static void Title(string text)
        {
            if (title == null) title = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            GUILayout.Label(text, title, None);
        }

        public static float Slider(string label, float value, float min, float max, string format)
        {
            GUILayout.BeginHorizontal(None);
            GUILayout.Label(label, Width(70));
            value = GUILayout.HorizontalSlider(value, min, max, None);
            GUILayout.Label(value.ToString(format), Width(56));
            GUILayout.EndHorizontal();
            return value;
        }

        // A number with -/+ buttons (IMGUI text fields need key events the game's build doesn't deliver reliably).
        public static int Stepper(string label, int value, int min, int max, int small, int big)
        {
            GUILayout.BeginHorizontal(None);
            GUILayout.Label(label, Width(70));
            if (GUILayout.Button("-" + big, Width(44))) value -= big;
            if (GUILayout.Button("-" + small, Width(36))) value -= small;
            GUILayout.Label(value.ToString(), Width(56));
            if (GUILayout.Button("+" + small, Width(36))) value += small;
            if (GUILayout.Button("+" + big, Width(44))) value += big;
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            return Mathf.Clamp(value, min, max);
        }
    }
}
