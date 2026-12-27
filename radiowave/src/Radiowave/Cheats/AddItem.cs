using System;
using System.Collections.Generic;
using MenuModule;
using UnityEngine;

namespace Radiowave
{
    // Puts any item of the game into the inventory. The list comes from the game's own item table.
    internal sealed class AddItem : Button
    {
        public override string Id => "AddItem";
        public override string Name => "Add Item";
        public override Category Category => Category.Inventory;
        public override string Description => "Adds the item chosen below to the inventory.";
        public override string Caption => "Add";

        public Setting<string> Choice;
        public Setting<int> Amount;

        internal sealed class Entry { public Items.itemlist Id; public AnItem Item; public string Label; public AnItem.AnItemType Type; }

        private readonly List<Entry> entries = new List<Entry>();
        private int filter;             // 0 for all, or 1 + an index of Filters
        private static readonly AnItem.AnItemType[] Filters =
        {
            AnItem.AnItemType.Weapon, AnItem.AnItemType.Ammo, AnItem.AnItemType.Health, AnItem.AnItemType.Tool,
            AnItem.AnItemType.Key, AnItem.AnItemType.Object, AnItem.AnItemType.Melee,
        };

        public override void Bind()
        {
            base.Bind();
            Choice = Settings.Bind("Values", "AddItemChoice", "Health50", "Item that \"Add Item\" adds (the game's own name of it; choose it in the Mods tab).");
            Amount = Settings.Bind("Values", "AddItemAmount", 1, "How many of it \"Add Item\" adds.", 1, 900);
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

        // The items of the chosen type, in the order of the list in the Mods tab.
        private List<Entry> Listed()
        {
            if (filter <= 0) return Entries();
            var listed = new List<Entry>();
            foreach (Entry entry in Entries()) if (entry.Type == Filters[filter - 1]) listed.Add(entry);
            return listed;
        }

        private string[] TypeNames()
        {
            var names = new string[Filters.Length + 1];
            names[0] = "All";
            for (int i = 0; i < Filters.Length; i++) names[i + 1] = Filters[i].ToString();
            return names;
        }

        // (The game's item table is only there while a save is loaded.)
        private string[] ItemNames()
        {
            if (!Game.InLevel) return new[] { Choice.Value };
            List<Entry> listed = Listed();
            if (listed.Count == 0) return new[] { "None" };
            var names = new string[listed.Count];
            for (int i = 0; i < names.Length; i++) names[i] = listed[i].Label;
            return names;
        }

        private int ItemIndex()
        {
            if (!Game.InLevel) return 0;
            List<Entry> listed = Listed();
            for (int i = 0; i < listed.Count; i++) if (listed[i].Id.ToString() == Choice.Value) return i;
            return 0;
        }

        private void Pick(int index)
        {
            if (!Game.InLevel) return;
            List<Entry> listed = Listed();
            if (index >= 0 && index < listed.Count) Choice.Value = listed[index].Id.ToString();
        }

        // Another type: the chosen item stays if it is of that type, otherwise the first one of the type is chosen.
        private void SetType(int type)
        {
            filter = Mathf.Clamp(type, 0, Filters.Length);
            if (!Game.InLevel) return;
            List<Entry> listed = Listed();
            if (listed.Count > 0 && !listed.Exists(entry => entry.Id.ToString() == Choice.Value)) Choice.Value = listed[0].Id.ToString();
        }

        public override void Rows(ModPage page, string section)
        {
            base.Rows(page, section);
            page.Choice(section, "Item Type", "Which items the row below offers.", TypeNames, () => filter, SetType);
            page.Choice(section, "Item", "The item that Add Item adds. Confirm opens the list; it is there once a save is loaded.", ItemNames, ItemIndex, Pick);
            page.Stepper(section, "Amount", "How many of it Add Item adds. Hold the direction to count faster.", 1f,
                () => Amount.Value, value => Amount.Value = Mathf.Clamp(Mathf.RoundToInt(value), 1, 900));
        }
    }
}
