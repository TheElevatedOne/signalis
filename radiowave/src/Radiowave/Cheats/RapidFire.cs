using System;
using System.Collections.Generic;

namespace Radiowave
{
    // Every weapon has a pause between two shots; it is cut down for the weapon in hand.
    internal sealed class RapidFire : Toggle
    {
        public override string Id => "RapidFire";
        public override string Name => "Rapid Fire";
        public override Category Category => Category.Weapons;
        public override string Description => "Greatly reduces the time between shots.";

        public const float Factor = 0.1f;
        private readonly Dictionary<IntPtr, float> cooldowns = new Dictionary<IntPtr, float>();
        private readonly List<AnWeapon> changed = new List<AnWeapon>();

        protected override void Active()
        {
            AnWeapon weapon = InventoryManager.EquippedWeapon;
            if (weapon == null || cooldowns.ContainsKey(weapon.Pointer)) return;
            cooldowns[weapon.Pointer] = weapon.Cooldown;
            changed.Add(weapon);
            weapon.Cooldown *= Factor;
        }

        protected override void Disabled()
        {
            foreach (AnWeapon weapon in changed)
                if (weapon != null && cooldowns.TryGetValue(weapon.Pointer, out float cooldown)) weapon.Cooldown = cooldown;
            changed.Clear();
            cooldowns.Clear();
        }
    }
}
