using System;
using MelonLoader;
using UnityEngine;

namespace MenuModule
{
    internal enum RowKind { Option, Slider, Step, Button, Info, Key, Text, Link }

    // One line of a page, independent of how it is drawn.
    internal sealed class Row
    {
        public RowKind Kind;
        public string Section = "", Label = "", Description = "";

        public Func<string[]> Options;          // Option: the choices; null = Off / On
        public Func<int> GetIndex;
        public Action<int> SetIndex;

        public float Min, Max, Step = 1f;       // Slider (Min..Max) and Step (no limits)
        public Func<float> GetValue;
        public Action<float> SetValue;
        public Func<float, string> Format;

        public Action Pressed;                  // Button, Link
        public string Caption = "";             // Button: the text on it
        public Func<string> Value;              // Info, Link: the text on the right
        public Func<KeyCode> GetKey;            // Key
        public Action<KeyCode> SetKey;
        public Func<string> GetText;            // Text
        public Action<string> SetText;

        public Func<bool> Marked;               // shown in the game's "best setting" blue; null = never
        public MelonPreferences_Entry Entry;    // the preference behind the row, if any

        public string[] Names() => Options != null ? Options() ?? new string[0] : new[] { "Off", "On" };

        public string Show(float v) => Format != null ? Format(v) : Step >= 1f ? v.ToString("0") : Step >= 0.1f ? v.ToString("0.0") : v.ToString("0.00");

        public float Snap(float v)
        {
            if (Step > 0f) v = Mathf.Round(v / Step) * Step;
            if (Kind == RowKind.Slider) v = Mathf.Clamp(v, Min, Max);
            return v;
        }
    }
}
