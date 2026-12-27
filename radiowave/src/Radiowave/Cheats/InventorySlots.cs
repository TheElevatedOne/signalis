using UnityEngine;
using MenuModule;

namespace Radiowave
{
    internal sealed class InventorySlots : Toggle
    {
        public override string Id => "InventorySlots";
        public override string Name => "Set Inventory Slots";
        public override Category Category => Category.Inventory;
        public override string Description => "Changes how many items you can carry.";

        public Setting<int> Slots;
        private int original = -1;

        public override void Bind()
        {
            base.Bind();
            Slots = Settings.Bind("Values", "InventorySlots", 12, "Number of inventory slots while \"Set Inventory Slots\" is on.", 1, 9000);
        }

        protected override void Enabled() { if (original < 0) original = InventoryManager.maxSlots; }

        protected override void Active()
        {
            if (InventoryManager.maxSlots != Slots.Value) InventoryManager.maxSlots = Slots.Value;
        }

        protected override void Disabled()
        {
            if (original > 0) InventoryManager.maxSlots = original;
            original = -1;
        }

        public override void Rows(ModPage page, string section)
        {
            base.Rows(page, section);
            page.Stepper(section, "Slots", "Number of inventory slots while Set Inventory Slots is on. Hold the direction to count faster.", 1f,
                () => Slots.Value, value => Slots.Value = Mathf.Clamp(Mathf.RoundToInt(value), 1, 9000));
        }
    }
}
