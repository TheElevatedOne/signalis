using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace MenuModule
{
    // The MODS tab of the game's settings screen. Everything on it is a copy of the game's own objects: the tab is a
    // copy of the Gameplay tab, a row is a copy of one of its rows with the slider of an Audio row added, and the game's
    // own components do the navigation, the highlight, the mouse and the sounds (MenuNavigation, MenuButton,
    // OptionsController, HighlightChoice, ExtraUIHightlight, SubNavigation). The game's tabs have a fixed set of rows;
    // here seven rows show a window of a list of any length.
    internal static class SettingsTab
    {
        private const int SlotCount = 7;
        // Where the game puts its rows: the first one and the distance to the next (ExtraUIHightlight counts on it).
        private const float FirstRow = 10.91f, RowStep = 3.2f;
        // Width of the slider line in the game's units (VolumeController.multiplier).
        private const float SliderLength = 30f;

        private static readonly Color Grey = new Color32(0x74, 0x74, 0x74, 0xFF);
        private static readonly Color Blue = new Color32(0x00, 0xAE, 0xEA, 0xFF);
        private static readonly Color Orange = new Color32(0xF5, 0x3A, 0x00, 0xFF);

        private sealed class Slot
        {
            public GameObject Root;
            public TextMeshPro Label, Value, Percent;
            public SpriteRenderer Border, ArrowL, ArrowR, Line, Box;
            public GameObject Reference;
            public VolumeController Knob;
            public Interaction Inter;
            public OptionsController Controller;
            public BoxCollider2D Area;
            public Row Row;
        }

        private static TabbedNavigation tabs;
        private static OptionsMenu options;
        private static GameObject tab, defaultsObject;
        private static MenuNavigation nav, subNav;
        private static Interaction lowerBar, headerDummy, backInter, defaultsInter;
        private static TextMeshPro hint, header, backText, sourceBackText;
        private static Transform cursor;
        private static Slot[] slots;
        private static readonly List<Level> levels = new List<Level>();
        private static int visible;
        private static bool shown, failed;
        private static string headerBefore, hintShown;
        private static float nextTry, resetArmedUntil, heldSince, nextRepeat;
        private static int heldDirection;

        // A key binding or a text is being entered: the row it is for, and the text so far.
        private static Row capturing;
        private static UnityEvent closeSettings;
        private static bool held, heldBefore;       // the game's input is held back (see HoldInput)
        private static int quietFrames;
        private static string typed;

        public static bool Showing => tab != null && tab.activeInHierarchy;
        public static bool Installed => tab != null;
        public static int TabIndex { get; private set; } = -1;
        public static TabbedNavigation Tabs => tabs;
        private static Level Top => levels[levels.Count - 1];

        // ---- for the self-test
        public static int LevelCount => levels.Count;
        public static string Path => string.Join(" / ", levels.ConvertAll(l => l.Title).ToArray());
        public static int Selected => levels.Count > 0 ? Top.Selected : -1;
        public static int RowCount => levels.Count > 0 ? Top.Rows.Count : 0;
        public static string RowLabel(int i) => levels.Count > 0 && i >= 0 && i < Top.Rows.Count ? Top.Rows[i].Label : null;
        public static string SlotText(int i) => slots != null && i >= 0 && i < visible ? $"{slots[i].Label.text}|{(slots[i].Percent.gameObject.activeSelf ? slots[i].Percent.text : slots[i].Value.text)}" : null;
        public static string HintText => hint != null ? hint.text : null;
        public static string HeaderText => header != null ? header.text : null;
        public static int NavIndex => nav != null ? nav.currentInt : -1;
        public static bool OnRow => nav != null && nav.currentInt >= 0 && nav.currentInt < visible;
        public static int VisibleRows => visible;
        public static bool Capturing => capturing != null;
        public static Vector3 SlotPosition(int i, float dx) => slots[i].Root.transform.position + new Vector3(dx, 0f, 0f);
        // What a confirm on the row does: the game's own way from the row's Interaction to its MenuButton.
        public static void Press(int slot) => slots[slot].Inter.triggered = true;
        public static void PressBack() => backInter.triggered = true;
        public static void Select(int slot) => nav.currentInt = slot;

        public static void Update()
        {
            if (failed) return;
            if (tabs == null || tab == null)
            {
                tabs = null;
                if (Time.unscaledTime < nextTry) return;
                nextTry = Time.unscaledTime + 1f;
                try { Install(); }
                catch (Exception e) { failed = true; MenuModuleMod.Log.Error("The Mods tab could not be built: " + e); }
                return;
            }
            try
            {
                HoldInput();
                bool now = tab.activeInHierarchy;
                if (now != shown)
                {
                    shown = now;
                    if (now) Opened(); else Closed();
                }
                if (!now) return;
                // Inside a page Esc only goes back a level. (Esc is also the game's pause key: in the pause menu it
                // would close the settings and go on with the game. On the list of mods it does, as on the game's tabs.)
                if (levels.Count > 1) PauseMenu.delayTimer = Mathf.Max(PauseMenu.delayTimer, 0.4f);
                if (capturing != null) { Capture(); return; }
                Level level = Top;
                if (level.Page != null && level.Built != level.Page.Version) Bind();
                int at = nav.currentInt;
                if (at >= 0 && at < visible) level.Selected = level.Scroll + at;
                float wheel = Input.mouseScrollDelta.y;
                if (wheel != 0f && level.Rows.Count > SlotCount)
                {
                    int scroll = Mathf.Clamp(level.Scroll + (wheel < 0f ? 1 : -1), 0, level.Rows.Count - SlotCount);
                    if (scroll != level.Scroll) { level.Scroll = scroll; Paint(); }
                }
                Hold(at);
                ShowHint(at);
                Live();
            }
            catch (Exception e) { failed = true; MenuModuleMod.Log.Error("The Mods tab stopped: " + e); }
        }

        // ---- building it

        private static GameObject Copy(Transform original, Transform parent) =>
            UnityEngine.Object.Instantiate(original.gameObject, parent).Cast<GameObject>();

        private static Transform Need(Transform parent, string path)
        {
            Transform found = parent.Find(path);
            if (found == null) throw new Exception($"'{path}' is not under '{parent.name}': the game's settings screen has changed");
            return found;
        }

        private static UnityEvent Event(Action action)
        {
            var e = new UnityEvent();
            e.AddListener((UnityAction)new Action(() =>
            {
                try { action(); }
                catch (Exception error) { MenuModuleMod.Log.Error(error.ToString()); }
            }));
            return e;
        }

        private static void Install()
        {
            TabbedNavigation found = null;
            foreach (TabbedNavigation candidate in Resources.FindObjectsOfTypeAll<TabbedNavigation>())
                if (candidate != null && !string.IsNullOrEmpty(candidate.gameObject.scene.name) && candidate.tabs != null && candidate.tabs.Count >= 6 &&
                    candidate.transform.Find("Header/Pivot") != null) found = candidate;
            if (found == null) return;
            Transform root = found.transform, pivot = Need(root, "Header/Pivot");
            if (root.Find("Mods") != null) throw new Exception("there already is a Mods tab");
            Transform gameplay = Need(root, "Gameplay"), musicRow = Need(root, "Audio/Music (1)");

            // ---- the page: a copy of the Gameplay tab without its rows
            GameObject page = Copy(gameplay, root);
            page.name = "Mods";
            page.SetActive(false);
            Transform t = page.transform;
            OptionsHintBox box = page.GetComponent<OptionsHintBox>();
            if (box != null) UnityEngine.Object.Destroy(box);
            MenuNavigation navigation = page.GetComponent<MenuNavigation>();
            if (navigation == null) throw new Exception("the Gameplay tab has no MenuNavigation");
            Transform rowTemplate = Need(t, "Text Speed"), buttonTemplate = Need(t, "CLEAR DATA/Border"), lower = Need(t, "LowerBar");

            var made = new Slot[SlotCount];
            for (int i = 0; i < SlotCount; i++) made[i] = MakeSlot(i, rowTemplate, buttonTemplate, musicRow, t);
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                Transform child = t.GetChild(i);
                if (child.name == "LowerBar" || child.name == "HighlightParent" || child.name.StartsWith("ModRow")) continue;
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }

            // ---- Back and Defaults
            Transform back = Need(lower, "Back"), backCollider = Need(back, "Border (1)/BackCollider");
            Transform defaults = Need(lower, "Defaults"), defaultsCollider = Need(defaults, "Border (1)/DefaultsCollider");
            // What the game's own Back button does (it closes the settings) is kept for the list of mods.
            MenuButton backButton = backCollider.GetComponent<MenuButton>();
            closeSettings = backButton.OnClicked;
            backButton.OnClicked = Event(Back);
            defaultsCollider.GetComponent<MenuButton>().OnClicked = Event(Defaults);
            foreach (string gone in new[] { "Applier", "Apply" })
            {
                Transform extra = lower.Find(gone);
                if (extra != null) { extra.gameObject.SetActive(false); UnityEngine.Object.Destroy(extra.gameObject); }
            }

            // ---- the tab's header: all seven have to fit where six were
            Transform lastTab = Need(pivot, "TabControls");
            GameObject head = Copy(lastTab, pivot);
            head.name = "TabMods";
            foreach (LocalizedTextMesh localized in head.GetComponentsInChildren<LocalizedTextMesh>(true)) UnityEngine.Object.Destroy(localized);
            head.GetComponent<TextMeshPro>().text = "Mods";
            int index = found.tabs.Count;
            Need(head.transform, "TabCollider").GetComponent<MenuButton>().OnClicked = Event(() => tabs.selectTab(index));
            int headers = 0;
            for (int i = 0; i < pivot.childCount; i++)
            {
                Transform one = pivot.GetChild(i);
                if (!one.name.StartsWith("Tab")) continue;
                bool last = one == head.transform;
                // Six of 78 pixels and ours of 82, two pixels apart: the 562 pixels the six of 92 had.
                one.localPosition = new Vector3(last ? 47.5f : -0.7f + 8f * headers, one.localPosition.y, one.localPosition.z);
                SpriteRenderer border = Need(one, "Border").GetComponent<SpriteRenderer>();
                border.size = new Vector2(last ? 8.2f : 7.8f, border.size.y);
                BoxCollider2D collider = Need(one, "TabCollider").GetComponent<BoxCollider2D>();
                collider.size = new Vector2(last ? 8.4f : 8f, collider.size.y);
                TextMeshPro title = one.GetComponent<TextMeshPro>();
                if (title != null)
                {
                    // A longer word (other languages) is made smaller instead of running into the next tab.
                    title.rectTransform.sizeDelta = new Vector2(7.4f, title.rectTransform.sizeDelta.y);
                    title.enableWordWrapping = false;
                    title.fontSizeMin = 8f;
                    title.fontSizeMax = title.fontSize;
                    title.enableAutoSizing = true;
                }
                headers++;
            }

            foreach (OptionsMenu candidate in Resources.FindObjectsOfTypeAll<OptionsMenu>())
                if (candidate != null && candidate.tabController != null && candidate.tabController.Pointer == found.Pointer) options = candidate;

            slots = made;
            nav = navigation;
            lowerBar = lower.GetComponent<Interaction>();
            subNav = Need(lower, "SubNav").GetComponent<MenuNavigation>();
            backText = back.GetComponent<TextMeshPro>();
            sourceBackText = Need(gameplay, "LowerBar/Back").GetComponent<TextMeshPro>();
            backInter = backCollider.GetComponent<Interaction>();
            defaultsInter = defaultsCollider.GetComponent<Interaction>();
            defaultsObject = defaults.gameObject;
            nav.back = backInter;
            hint = Need(root, "HintText").GetComponent<TextMeshPro>();
            header = Need(root, "Header").GetComponent<TextMeshPro>();
            headerDummy = Need(root, "Header/TabHeaderDummy").GetComponent<Interaction>();
            cursor = Need(root, "Cursor");
            found.tabs.Add(page);
            found.tabHighlight.Add(Need(head.transform, "Border").GetComponent<SpriteRenderer>());
            TabIndex = index;
            tab = page;
            tabs = found;
            shown = false;
            // (Puts the new header in the colour of a tab that is not open.)
            if (found.gameObject.activeInHierarchy) found.setTab(found.tab);
            else Need(head.transform, "Border").GetComponent<SpriteRenderer>().color = Need(lastTab, "Border").GetComponent<SpriteRenderer>().color;
            MenuModuleMod.Log.Msg("Mods tab added to the settings");
        }

        private static Slot MakeSlot(int i, Transform rowTemplate, Transform buttonTemplate, Transform musicRow, Transform parent)
        {
            GameObject go = Copy(rowTemplate, parent);
            go.name = "ModRow" + i;
            go.transform.localPosition = new Vector3(rowTemplate.localPosition.x, FirstRow - RowStep * i, rowTemplate.localPosition.z);
            foreach (LocalizedTextMesh localized in go.GetComponentsInChildren<LocalizedTextMesh>(true)) UnityEngine.Object.Destroy(localized);
            Transform t = go.transform, border = Need(t, "Border"), inter = Need(border, "TextSpeedInter");
            inter.name = $"ModRow{i}Inter";
            var slot = new Slot
            {
                Root = go,
                Label = go.GetComponent<TextMeshPro>(),
                Value = Need(t, "TextSpeedState").GetComponent<TextMeshPro>(),
                Border = border.GetComponent<SpriteRenderer>(),
                ArrowL = Need(t, "arrowL").GetComponent<SpriteRenderer>(),
                ArrowR = Need(t, "arrowR").GetComponent<SpriteRenderer>(),
                Inter = inter.GetComponent<Interaction>(),
                Controller = inter.GetComponent<OptionsController>(),
                Area = inter.GetComponent<BoxCollider2D>(),
            };
            slot.Label.enableWordWrapping = false;
            slot.Value.enableWordWrapping = false;
            slot.Value.overflowMode = TextOverflowModes.Ellipsis;
            slot.Value.rectTransform.sizeDelta = new Vector2(14.4f, slot.Value.rectTransform.sizeDelta.y);

            // The slider of an Audio row: the line, the knob on it and the number beside it.
            slot.Line = Copy(Need(musicRow, "Slider"), t).GetComponent<SpriteRenderer>();
            slot.Reference = Copy(Need(musicRow, "Reference Point (1)"), t);
            slot.Knob = slot.Reference.GetComponentInChildren<VolumeController>(true);
            slot.Knob.multiplier = SliderLength;
            HighlightChoiceSprite knobLight = slot.Knob.GetComponent<HighlightChoiceSprite>();
            if (knobLight != null) knobLight.inter = slot.Inter;
            slot.Percent = Copy(Need(musicRow, "PercentMusic"), t).GetComponent<TextMeshPro>();
            slot.Percent.enableWordWrapping = false;

            // The box of a button, as "Hold to Clear" has one, in the colour of Back and Defaults.
            GameObject buttonBox = Copy(buttonTemplate, t);
            for (int c = buttonBox.transform.childCount - 1; c >= 0; c--) UnityEngine.Object.Destroy(buttonBox.transform.GetChild(c).gameObject);
            slot.Box = buttonBox.GetComponent<SpriteRenderer>();
            slot.Box.color = Orange;

            inter.GetComponent<MenuButton>().OnClicked = Event(() => Click(i));
            slot.Controller.Left = Event(() => Turn(i, -1));
            slot.Controller.Right = Event(() => Turn(i, 1));
            Transform left = slot.ArrowL.transform.Find("ApplyCollider"), right = slot.ArrowR.transform.Find("ApplyCollider");
            if (left != null) left.GetComponent<MenuButton>().OnClicked = Event(() => Turn(i, -1));
            if (right != null) right.GetComponent<MenuButton>().OnClicked = Event(() => Turn(i, 1));
            return slot;
        }

        // A copy of the hint line that is not part of the settings screen (for Notes).
        internal static TextMeshPro MakeNote()
        {
            if (hint == null || tabs == null) return null;
            Transform screen = tabs.transform;
            GameObject go = UnityEngine.Object.Instantiate(hint.gameObject, screen.parent).Cast<GameObject>();
            go.name = "ModNote";
            AutoTypingTMProNonGUI typing = go.GetComponent<AutoTypingTMProNonGUI>();
            if (typing != null) UnityEngine.Object.Destroy(typing);
            // The top left corner of the screen, where the hint line is at the bottom left.
            go.transform.localPosition = screen.localPosition + new Vector3(hint.transform.localPosition.x, 19f, hint.transform.localPosition.z);
            TextMeshPro note = go.GetComponent<TextMeshPro>();
            note.color = Color.white;
            go.SetActive(false);
            return note;
        }

        // ---- showing a level

        private static void Opened()
        {
            headerBefore = header.text;
            hintShown = null;
            backText.text = sourceBackText.text;
            if (levels.Count == 0) levels.Add(Catalog.Root(Push));
            Bind();
        }

        private static void Closed()
        {
            if (capturing != null) EndCapture();
            if (headerBefore != null) header.text = headerBefore;
            headerBefore = null;
            // The whole settings screen was closed, not only another tab chosen: start from the list of mods next time.
            if (!tabs.gameObject.activeInHierarchy) levels.Clear();
        }

        private static void Push(Level level)
        {
            levels.Add(level);
            if (level.Page != null && levels.Count == 2) ModMenu.RaiseOpened(level.Page);
            Bind();
        }

        private static void Back()
        {
            resetArmedUntil = 0f;
            if (levels.Count > 1)
            {
                levels.RemoveAt(levels.Count - 1);
                Bind();
            }
            else Close();
        }

        // Out of every level and out of the settings, as Back on the list of mods does it.
        internal static void CloseAll()
        {
            if (!Showing || Capturing) return;
            resetArmedUntil = 0f;
            if (levels.Count > 1) levels.RemoveRange(1, levels.Count - 1);
            Close();
        }

        private static void Close()
        {
            if (closeSettings != null) closeSettings.Invoke();
            else if (options != null) options.Back();
        }

        private static void Defaults()
        {
            Level level = Top;
            if (!Catalog.HasPreferences(level)) return;
            if (Time.unscaledTime > resetArmedUntil)
            {
                resetArmedUntil = Time.unscaledTime + 4f;
                hintShown = null;
                return;
            }
            resetArmedUntil = 0f;
            Catalog.Reset(level);
            hintShown = null;
            Paint();
        }

        // Rows of the level into the slots, and the slots into the game's navigation.
        private static void Bind()
        {
            Level level = Top;
            level.Build();
            int total = level.Rows.Count;
            level.Scroll = Mathf.Clamp(level.Scroll, 0, Math.Max(0, total - SlotCount));
            if (level.Selected < level.Scroll) level.Scroll = level.Selected;
            if (level.Selected >= level.Scroll + SlotCount) level.Scroll = Mathf.Min(level.Selected - SlotCount / 2, Math.Max(0, total - SlotCount));
            visible = Math.Min(SlotCount, total);

            foreach (Slot slot in slots) { slot.Inter.inRange = false; slot.Inter.triggered = false; }
            lowerBar.inRange = false;
            headerDummy.inRange = false;
            var objects = nav.MenuObjects;
            objects.Clear();
            for (int i = 0; i < SlotCount; i++)
            {
                slots[i].Root.SetActive(i < visible);
                if (i < visible) objects.Add(slots[i].Inter);
            }
            objects.Add(lowerBar);
            objects.Add(headerDummy);
            nav.currentInt = Mathf.Clamp(level.Selected - level.Scroll, 0, Math.Max(0, visible - 1));

            bool reset = Catalog.HasPreferences(level);
            defaultsObject.SetActive(reset);
            var lowerObjects = subNav.MenuObjects;
            lowerObjects.Clear();
            lowerObjects.Add(backInter);
            if (reset) lowerObjects.Add(defaultsInter);
            subNav.currentInt = 0;

            header.text = Path;
            hintShown = null;
            Paint();
        }

        private static void Paint()
        {
            Level level = Top;
            for (int i = 0; i < visible; i++) Paint(slots[i], level.Rows[level.Scroll + i]);
        }

        private static void Set(TextMeshPro text, string value)
        {
            if (text.text != value) text.text = value;
        }

        private static void Paint(Slot slot, Row row)
        {
            slot.Row = row;
            Set(slot.Label, row.Label);
            RowKind kind = row.Kind;
            bool slider = kind == RowKind.Slider, button = kind == RowKind.Button;
            bool boxed = kind == RowKind.Option || kind == RowKind.Step || kind == RowKind.Key || kind == RowKind.Text;
            bool arrows = kind == RowKind.Step || (kind == RowKind.Option && row.Names().Length > 1);
            slot.Border.gameObject.SetActive(true);
            slot.Border.enabled = boxed;
            slot.ArrowL.gameObject.SetActive(arrows);
            slot.ArrowR.gameObject.SetActive(arrows || kind == RowKind.Link);
            slot.Line.gameObject.SetActive(slider);
            slot.Reference.SetActive(slider);
            slot.Percent.gameObject.SetActive(slider);
            slot.Box.gameObject.SetActive(button);
            slot.Value.gameObject.SetActive(!slider);
            // (The game's own repeat fires every frame while the key is down; Hold() below does it at a usable pace.)
            slot.Controller.autofire = false;
            // What the mouse can point at: the value's box, or the whole slider.
            slot.Area.size = slider ? new Vector2(SliderLength + 2f, 3f) : new Vector2(12f, 3f);
            slot.Area.offset = slider ? new Vector2(11.9f - 19.9f + SliderLength / 2f, 0f) : Vector2.zero;
            Values(slot, row);
        }

        // The part of a row that can change while it is on screen.
        private static void Values(Slot slot, Row row)
        {
            Color color = row.Marked != null && row.Marked() ? Blue : Grey;
            switch (row.Kind)
            {
                case RowKind.Option:
                    string[] names = row.Names();
                    int index = row.GetIndex();
                    Set(slot.Value, index >= 0 && index < names.Length ? names[index] : "-");
                    break;
                case RowKind.Step:
                    Set(slot.Value, row.Show(row.GetValue()));
                    break;
                case RowKind.Slider:
                    float value = row.GetValue();
                    slot.Knob.Volume = Mathf.InverseLerp(row.Min, row.Max, value);
                    Set(slot.Percent, row.Show(value));
                    break;
                case RowKind.Button:
                    Set(slot.Value, row.Caption);
                    color = Color.black;
                    break;
                case RowKind.Info:
                case RowKind.Link:
                    Set(slot.Value, row.Value != null ? row.Value() ?? "" : "");
                    break;
                case RowKind.Key:
                    Set(slot.Value, capturing == row ? "Press a key" : KeyName(row.GetKey()));
                    if (capturing == row) color = Color.white;
                    break;
                case RowKind.Text:
                    Set(slot.Value, capturing == row ? typed + "_" : row.GetText());
                    if (capturing == row) color = Color.white;
                    break;
            }
            if (slot.Value.color != color) slot.Value.color = color;
        }

        private static void Live()
        {
            for (int i = 0; i < visible; i++) Values(slots[i], slots[i].Row);
        }

        public static string KeyName(KeyCode key) => key == KeyCode.None ? "None" : key.ToString();

        private static void ShowHint(int at)
        {
            Level level = Top;
            string text;
            if (at >= 0 && at < visible) text = slots[at].Row.Description ?? "";
            else if (at == visible)
            {
                bool onDefaults = subNav.current != null && subNav.current.Pointer == defaultsInter.Pointer;
                if (!onDefaults) text = "";
                else if (Time.unscaledTime <= resetArmedUntil) text = $"Press again to put the settings of {level.Title} back to their defaults.";
                else text = "Puts the settings on this page back to their defaults.";
            }
            else text = "";
            if (level.Rows.Count > SlotCount && at >= 0 && at < visible)
                text = $"{level.Selected + 1}/{level.Rows.Count}  {text}";
            if (text == hintShown) return;
            hintShown = text;
            hint.text = text;
        }

        // ---- what the game's navigation tells us

        internal static bool IsNav(MenuNavigation navigation) => nav != null && navigation.Pointer == nav.Pointer && shown && capturing == null;

        // The game moved the selection. Its list ends where the seven rows end; ours may go on.
        internal static void Moved(int before)
        {
            int after = nav.currentInt;
            if (after == before || levels.Count == 0) return;
            Level level = Top;
            int total = level.Rows.Count;
            int stay = -1;
            if (before == visible - 1 && after == visible && level.Scroll + visible < total) { level.Scroll++; stay = visible - 1; }
            else if (before == 0 && after == visible + 1 && level.Scroll > 0) { level.Scroll--; stay = 0; }
            if (stay < 0) return;
            nav.currentInt = stay;
            slots[stay].Inter.inRange = true;
            level.Selected = level.Scroll + stay;
            Paint();
            if (options != null) options.playSFX();
        }

        private static Row RowAt(int slot) => slot >= 0 && slot < visible ? slots[slot].Row : null;

        private static void Click(int slot)
        {
            Row row = RowAt(slot);
            if (row == null || capturing != null) return;
            Top.Selected = Top.Scroll + slot;
            switch (row.Kind)
            {
                case RowKind.Option:
                    string[] names = row.Names();
                    if (names.Length == 0) break;
                    if (names.Length > Catalog.LongChoice) { Push(Catalog.Picker(row, Back)); return; }
                    row.SetIndex((row.GetIndex() + 1) % names.Length);
                    break;
                case RowKind.Slider:
                    // A click on the line puts the knob there.
                    if (MenuButton.KBmode || cursor == null) break;
                    float t = (cursor.position.x - slots[slot].Reference.transform.position.x) / SliderLength;
                    row.SetValue(row.Snap(Mathf.Lerp(row.Min, row.Max, Mathf.Clamp01(t))));
                    break;
                case RowKind.Button:
                case RowKind.Link:
                    row.Pressed?.Invoke();
                    if (row.Kind == RowKind.Link) return;
                    break;
                case RowKind.Key:
                case RowKind.Text:
                    StartCapture(row);
                    break;
            }
            Paint();
        }

        // A direction that stays down on a slider or stepper: after a moment the value runs, then runs faster.
        private static void Hold(int at)
        {
            CharacterAction input = PlayerState.input;
            int direction = 0;
            if (input != null && at >= 0 && at < visible && (slots[at].Row.Kind == RowKind.Slider || slots[at].Row.Kind == RowKind.Step))
                direction = input.uiRight != null && input.uiRight.IsPressed ? 1 : input.uiLeft != null && input.uiLeft.IsPressed ? -1 : 0;
            float now = Time.unscaledTime;
            if (direction != heldDirection)
            {
                heldDirection = direction;
                heldSince = now;
                nextRepeat = now + 0.45f;
                return;
            }
            if (direction == 0 || now < nextRepeat) return;
            float held = now - heldSince;
            nextRepeat = now + 0.06f;
            Turn(at, direction * (held > 8f ? 100 : held > 4f ? 10 : 1));
        }

        private static void Turn(int slot, int direction)
        {
            Row row = RowAt(slot);
            if (row == null || capturing != null) return;
            switch (row.Kind)
            {
                case RowKind.Option:
                    int count = row.Names().Length;
                    if (count < 2) return;
                    row.SetIndex(((row.GetIndex() + Math.Sign(direction)) % count + count) % count);
                    break;
                case RowKind.Slider:
                case RowKind.Step:
                    float before = row.GetValue(), after = row.Snap(before + direction * row.Step);
                    if (Mathf.Approximately(before, after)) return;
                    row.SetValue(after);
                    break;
                default:
                    return;
            }
            Values(slots[slot], row);
        }

        // ---- key bindings and texts

        private static void StartCapture(Row row)
        {
            capturing = row;
            typed = row.Kind == RowKind.Text ? row.GetText() ?? "" : "";
            // The game must not see the keys that are meant for the row.
            nav.enabled = false;
            tabs.enabled = false;
            if (!held) { held = true; heldBefore = PlayerState.suspendInputCheats; }
            quietFrames = 0;
            hintShown = null;
            hint.text = row.Kind == RowKind.Key ? "Press the key. Esc cancels, Backspace removes the key." : "Type the text. Enter keeps it, Esc cancels.";
            hintShown = hint.text;
        }

        private static void EndCapture()
        {
            capturing = null;
            nav.enabled = true;
            tabs.enabled = true;
            // (The key that ended it is still down in this frame; HoldInput lets go once it is up again.)
            nav.cooler = 0.3f;
            quietFrames = 0;
            hintShown = null;
            if (shown) Paint();
        }

        // While a key or a text is taken, and until the last key of it is up again, the game gets no input: its own
        // switch for that, and the pause menu's own delay (Esc is also the pause key, and it acts when it is let go).
        private static void HoldInput()
        {
            if (!held) return;
            PlayerState.suspendInputCheats = true;
            PauseMenu.delayTimer = Mathf.Max(PauseMenu.delayTimer, 0.3f);
            if (capturing != null) return;
            quietFrames = Input.anyKey ? 0 : quietFrames + 1;
            if (quietFrames < 3) return;
            held = false;
            PlayerState.suspendInputCheats = heldBefore;
        }

        private static void Capture()
        {
            Row row = capturing;
            if (Input.GetKeyDown(KeyCode.Escape)) { EndCapture(); return; }
            if (row.Kind == RowKind.Key)
            {
                if (Input.GetKeyDown(KeyCode.Backspace)) { row.SetKey(KeyCode.None); EndCapture(); return; }
                foreach (KeyCode key in Keys.All)
                    if (Input.GetKeyDown(key)) { row.SetKey(key); EndCapture(); return; }
            }
            else
            {
                foreach (char c in Input.inputString)
                {
                    if (c == '\b') { if (typed.Length > 0) typed = typed.Substring(0, typed.Length - 1); }
                    else if (c == '\n' || c == '\r') { row.SetText(typed); EndCapture(); return; }
                    else if (!char.IsControl(c)) typed += c;
                }
            }
            Live();
        }
    }

    // Lets the Mods tab scroll: the game's navigation runs, then the tab looks at where it went.
    [HarmonyPatch(typeof(MenuNavigation), nameof(MenuNavigation.Update))]
    internal static class NavigationPatch
    {
        private static void Prefix(MenuNavigation __instance, out int __state) => __state = SettingsTab.IsNav(__instance) ? __instance.currentInt : -1;

        private static void Postfix(int __state)
        {
            if (__state < 0) return;
            try { SettingsTab.Moved(__state); }
            catch (Exception e) { MenuModuleMod.Log.Error(e.ToString()); }
        }
    }

    internal static class Keys
    {
        // Every key that can be bound: the keyboard, and the mouse buttons that aren't a click.
        public static readonly KeyCode[] All = Build();

        private static KeyCode[] Build()
        {
            var keys = new List<KeyCode>();
            foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
                if (key != KeyCode.None && key != KeyCode.Escape && key != KeyCode.Backspace && key != KeyCode.Mouse0 && key != KeyCode.Mouse1 && key < KeyCode.JoystickButton0)
                    keys.Add(key);
            return keys.ToArray();
        }
    }
}
