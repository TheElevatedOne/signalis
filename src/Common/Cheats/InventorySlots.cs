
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

        public override void Bind(Host host)
        {
            base.Bind(host);
            Slots = host.Bind("Values", "InventorySlots", 12, "Number of inventory slots while \"Set Inventory Slots\" is on.", 1, 9000);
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

        public override void DrawOptions() => Slots.Value = Ui.Stepper("Slots", Slots.Value, 1, 9000, 1, 6);
    }
}
