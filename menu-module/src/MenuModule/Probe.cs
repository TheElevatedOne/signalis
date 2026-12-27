using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace MenuModule
{
    // Development only (Test.Mode = "probe"): writes down how the game's settings screen is built (objects,
    // components, texts, what the rows call) and takes a picture of every tab. Run it again after a game update to see
    // what moved.
    internal static class Probe
    {
        public static IEnumerator<float> Script()
        {
            float limit = Time.unscaledTime + 120f;
            NewMainMenu main = null;
            while (main == null && Time.unscaledTime < limit) { main = UnityEngine.Object.FindObjectOfType<NewMainMenu>(); yield return 1f; }
            if (main == null) { SelfTest.Log("FAIL probe: no main menu"); yield break; }
            yield return 6f;

            int n = 0;
            foreach (OptionsMenu options in Resources.FindObjectsOfTypeAll<OptionsMenu>())
            {
                SelfTest.Log($"options menu {n}: {Path(options.transform)} scene '{options.gameObject.scene.name}' active {options.gameObject.activeInHierarchy}");
                Dump(options.transform.root, $"options-{n}-closed.txt");
                n++;
            }
            Dump(main.transform.root, "mainmenu-root.txt");

            SelfTest.Log($"main menu: inMenu {main.inMenu} anyKeyWait {main.anyKeyWait} inOptions {main.inOptions}");
            SelfTest.Log("@shot p00-title");
            yield return 1f;
            main.AnyKeyPress();
            yield return 4f;
            SelfTest.Log("@shot p01-menu");
            yield return 1f;
            main.openOptions();
            yield return 3f;
            SelfTest.Log($"main menu: inMenu {main.inMenu} inOptions {main.inOptions}");

            OptionsMenu open = null;
            foreach (OptionsMenu options in Resources.FindObjectsOfTypeAll<OptionsMenu>())
                if (options.gameObject.activeInHierarchy) open = options;
            if (open == null) { SelfTest.Log("FAIL probe: no open options menu"); yield break; }
            Dump(open.transform.root, "options-open.txt");
            TabbedNavigation tabs = open.tabController;
            int count = tabs != null && tabs.tabs != null ? tabs.tabs.Count : 0;
            SelfTest.Log($"open options: {Path(open.transform)}, tabs {count}");
            for (int i = 0; i < count; i++)
            {
                tabs.setTab(i);
                yield return 1f;
                SelfTest.Log($"@shot p1{i}-tab-{tabs.tabs[i].name.Replace(' ', '_')}");
                yield return 1f;
            }
            foreach (Camera camera in Camera.allCameras)
                SelfTest.Log($"camera {camera.name}: ortho {camera.orthographic} size {camera.orthographicSize} pos {V(camera.transform.position)} mask {camera.cullingMask:x} depth {camera.depth} target {(camera.targetTexture != null ? camera.targetTexture.name + " " + camera.targetTexture.width + "x" + camera.targetTexture.height : "-")}");
        }

        public static string Path(Transform t)
        {
            var parts = new List<string>();
            for (; t != null; t = t.parent) parts.Insert(0, t.name);
            return string.Join("/", parts);
        }

        private static string V(Vector3 v) => $"({v.x:0.###},{v.y:0.###},{v.z:0.###})";

        private static string C(Color c) => $"#{ColorUtility.ToHtmlStringRGBA(c)}";

        private static string Calls(UnityEvent e)
        {
            if (e == null) return "null";
            var parts = new List<string>();
            int count = e.GetPersistentEventCount();
            for (int i = 0; i < count; i++)
            {
                UnityEngine.Object target = e.GetPersistentTarget(i);
                parts.Add($"{(target != null ? target.name + ":" + target.GetIl2CppType().Name : "?")}.{e.GetPersistentMethodName(i)}");
            }
            return "[" + string.Join(", ", parts) + "]";
        }

        public static void Dump(Transform root, string file)
        {
            var text = new StringBuilder();
            Walk(root, 0, text);
            string path = System.IO.Path.Combine(SelfTest.Folder, file);
            File.WriteAllText(path, text.ToString());
            SelfTest.Log($"dumped {root.name} to {file}");
        }

        private static void Walk(Transform t, int depth, StringBuilder text)
        {
            string pad = new string(' ', depth * 2);
            GameObject go = t.gameObject;
            text.Append(pad).Append(go.activeSelf ? "+ " : "- ").Append(t.name).Append("  pos ").Append(V(t.localPosition));
            if (t.localScale != Vector3.one) text.Append(" scale ").Append(V(t.localScale));
            if (t.localEulerAngles != Vector3.zero) text.Append(" rot ").Append(V(t.localEulerAngles));
            text.Append(" layer ").Append(go.layer).Append('\n');
            foreach (Component component in go.GetComponents<Component>())
            {
                if (component == null || component.TryCast<Transform>() != null) continue;
                text.Append(pad).Append("    . ").Append(Describe(component)).Append('\n');
            }
            for (int i = 0; i < t.childCount; i++) Walk(t.GetChild(i), depth + 1, text);
        }

        private static string Describe(Component component)
        {
            string type = component.GetIl2CppType().Name;
            try
            {
                var tmp = component.TryCast<TMP_Text>();
                if (tmp != null)
                {
                    RectTransform rect = tmp.rectTransform;
                    return $"{type} \"{(tmp.text ?? "").Replace("\n", "\\n")}\" size {tmp.fontSize} font {(tmp.font != null ? tmp.font.name : "-")} align {tmp.alignment} color {C(tmp.color)} rect {rect.sizeDelta.x:0.##}x{rect.sizeDelta.y:0.##} pivot ({rect.pivot.x:0.##},{rect.pivot.y:0.##}) auto {tmp.enableAutoSizing} wrap {tmp.enableWordWrapping}";
                }
                var sprite = component.TryCast<SpriteRenderer>();
                if (sprite != null) return $"{type} sprite {(sprite.sprite != null ? sprite.sprite.name : "-")} color {C(sprite.color)} size {sprite.size.x:0.###}x{sprite.size.y:0.###} draw {sprite.drawMode} order {sprite.sortingLayerName}/{sprite.sortingOrder} enabled {sprite.enabled}";
                var renderer = component.TryCast<Renderer>();
                if (renderer != null) return $"{type} order {renderer.sortingLayerName}/{renderer.sortingOrder} enabled {renderer.enabled} material {(renderer.sharedMaterial != null ? renderer.sharedMaterial.name : "-")}";
                var inter = component.TryCast<Interaction>();
                if (inter != null) return $"{type} type {inter.type} priority {inter.priority} inRange {inter.inRange} event {Calls(inter.onTriggeredEvent)}";
                var button = component.TryCast<MenuButton>();
                if (button != null) return $"{type} clicked {Calls(button.OnClicked)} over {Calls(button.OnMouseOver)} inter {Name(button.inter)}";
                var controller = component.TryCast<OptionsController>();
                if (controller != null) return $"{type} left {Calls(controller.Left)} right {Calls(controller.Right)} autofire {controller.autofire} inter {Name(controller.inter)}";
                var nav = component.TryCast<MenuNavigation>();
                if (nav != null)
                {
                    var names = new List<string>();
                    if (nav.MenuObjects != null) foreach (Interaction item in nav.MenuObjects) names.Add(Name(item));
                    return $"{type} objects [{string.Join(", ", names)}] current {Name(nav.current)} back {Name(nav.back)} tabNav {nav.TabNavigation} cooldown {nav.cooldown} nav {nav.navigation} enabled {nav.enabled}";
                }
                var tabs = component.TryCast<TabbedNavigation>();
                if (tabs != null)
                {
                    var names = new List<string>();
                    if (tabs.tabs != null) foreach (GameObject tab in tabs.tabs) names.Add(tab != null ? tab.name : "null");
                    var lights = new List<string>();
                    if (tabs.tabHighlight != null) foreach (SpriteRenderer light in tabs.tabHighlight) lights.Add(light != null ? Path(light.transform) : "null");
                    return $"{type} tab {tabs.tab} tabs [{string.Join(", ", names)}] highlight [{string.Join(", ", lights)}] bailout {Name(tabs.bailout)}";
                }
                var tab1 = component.TryCast<MenuTab>();
                if (tab1 != null) return $"{type} inter {Name(tab1.inter)} sr {Name(tab1.SR)}";
                var volume = component.TryCast<VolumeController>();
                if (volume != null) return $"{type} volume {volume.Volume} multiplier {volume.multiplier} trans {Name(volume.trans)}";
                var slider = component.TryCast<VolumeSlidersHighlight>();
                if (slider != null) return $"{type} kind {slider.SliderType} inter {Name(slider.inter)} cursor {Name(slider.cursor)} percentile {Name(slider.percentile)} sr {Name(slider.SR)} navi {Name(slider.navi)}";
                var hint = component.TryCast<OptionsHintBox>();
                if (hint != null) return $"{type} text {Name(hint.text)} navi {Name(hint.navi)} last '{hint.lasterInter}'";
                var mouse = component.TryCast<MenuMouse>();
                if (mouse != null) return $"{type} inter {Name(mouse.inter)} sprite {Name(mouse.SpriteRend)}";
                var light1 = component.TryCast<MenuNavHighlight>();
                if (light1 != null) return $"{type} navigation {Name(light1.navigation)} getSize {light1.getSize}";
                var apply = component.TryCast<SettingsApplyButtonManager>();
                if (apply != null) return $"{type} nav {Name(apply.nav)} inter {Name(apply.inter)} button {Name(apply.button)}";
                var box = component.TryCast<BoxCollider>();
                if (box != null) return $"{type} size {V(box.size)} center {V(box.center)} trigger {box.isTrigger} enabled {box.enabled}";
                var box2 = component.TryCast<BoxCollider2D>();
                if (box2 != null) return $"{type} size ({box2.size.x:0.###},{box2.size.y:0.###}) offset ({box2.offset.x:0.###},{box2.offset.y:0.###}) enabled {box2.enabled}";
                var camera = component.TryCast<Camera>();
                if (camera != null) return $"{type} ortho {camera.orthographic} size {camera.orthographicSize} mask {camera.cullingMask:x} depth {camera.depth}";
                var behaviour = component.TryCast<Behaviour>();
                if (behaviour != null) return $"{type} enabled {behaviour.enabled}";
            }
            catch (Exception e) { return $"{type} !{e.GetType().Name}"; }
            return type;
        }

        private static string Name(Component c) => c != null ? c.name : "null";
        private static string Name(GameObject g) => g != null ? g.name : "null";
    }
}
