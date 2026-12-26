using System;
using System.Collections.Generic;
using UnityEngine;

namespace Radiowave
{
    // Puts any item of the game into the inventory. The list comes from the game's own item table.
    internal sealed class AddItem : Button
    {
        public override string Id => "AddItem";
        public override string Name => "Add Item";
        public override Category Category => Category.Inventory;
        public override string Description => "Adds the chosen item to the inventory.";

        public Setting<string> Choice;
        public Setting<int> Amount;

        internal sealed class Entry { public Items.itemlist Id; public AnItem Item; public string Label; public AnItem.AnItemType Type; }

        private readonly List<Entry> entries = new List<Entry>();
        private Vector2 scroll;
        private int filter = -1;        // AnItemType, or -1 for all
        private static readonly AnItem.AnItemType[] Filters =
        {
            AnItem.AnItemType.Weapon, AnItem.AnItemType.Ammo, AnItem.AnItemType.Health, AnItem.AnItemType.Tool,
            AnItem.AnItemType.Key, AnItem.AnItemType.Object, AnItem.AnItemType.Melee,
        };

        public override void Bind(Host host)
        {
            base.Bind(host);
            Choice = host.Bind("Values", "AddItemChoice", "Health50", "Item that \"Add Item\" adds (a name from the list in the menu).");
            Amount = host.Bind("Values", "AddItemAmount", 1, "How many of it \"Add Item\" adds.", 1, 900);
        }

        // The game's items, read once per level.
        public List<Entry> Entries()
        {
            if (entries.Count > 0 && entries[0].Item != null) return entries;
            entries.Clear();
            foreach (Items.itemlist id in Enum.GetValues(typeof(Items.itemlist)))
            {
                if (id == Items.itemlist.None) continue;
                AnItem item = null;
                try { item = InventoryManager.getItem(id); } catch { }
                if (item == null) continue;
                string label = null;
                try { label = item.localizedName(); } catch { }
                if (string.IsNullOrWhiteSpace(label) || label.StartsWith("!!")) label = item._name;      // (no translation)
                if (string.IsNullOrWhiteSpace(label)) label = id.ToString();
                entries.Add(new Entry { Id = id, Item = item, Label = label.Trim(), Type = item.type });
            }
            entries.Sort((a, b) => string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase));
            return entries;
        }

        public Entry Find(string name)
        {
            foreach (Entry entry in Entries()) if (entry.Id.ToString() == name) return entry;
            return null;
        }

        protected override string Press()
        {
            Entry entry = Find(Choice.Value);
            if (entry == null) return $"No item called {Choice.Value}";
            InventoryManager.AddItem(entry.Item, Amount.Value);
            return $"Added {Amount.Value} x {entry.Label}";
        }

        public override void DrawOptions()
        {
            Amount.Value = Ui.Stepper("Amount", Amount.Value, 1, 900, 1, 10);
            if (!Game.InLevel) { Ui.Note("The item list appears once a save is loaded."); return; }

            GUILayout.BeginHorizontal(Ui.None);
            if (GUILayout.Toggle(filter < 0, "All", GUI.skin.button, Ui.None)) filter = -1;
            foreach (AnItem.AnItemType type in Filters)
                if (GUILayout.Toggle(filter == (int)type, type.ToString(), GUI.skin.button, Ui.None)) filter = (int)type;
            GUILayout.EndHorizontal();

            scroll = GUILayout.BeginScrollView(scroll, Ui.None);
            foreach (Entry entry in Entries())
            {
                if (filter >= 0 && (int)entry.Type != filter) continue;
                bool chosen = entry.Id.ToString() == Choice.Value;
                if (GUILayout.Toggle(chosen, entry.Label, GUI.skin.button, Ui.None) && !chosen) Choice.Value = entry.Id.ToString();
            }
            GUILayout.EndScrollView();
        }
    }
}
