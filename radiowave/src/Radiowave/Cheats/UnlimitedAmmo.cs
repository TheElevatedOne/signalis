namespace Radiowave
{
    // The magazine of the weapon in hand never runs down, so it never needs a reload and no ammunition is used up.
    internal sealed class UnlimitedAmmo : Toggle
    {
        public override string Id => "UnlimitedAmmo";
        public override string Name => "Unlimited Ammo";
        public override Category Category => Category.Inventory;
        public override string Description => "The magazine stays full.";

        protected override void Active()
        {
            AnWeapon weapon = InventoryManager.EquippedWeapon;
            if (weapon != null && weapon.MagSize > 0 && weapon.magAmmo < weapon.MagSize) weapon.magAmmo = weapon.MagSize;
        }
    }
}
