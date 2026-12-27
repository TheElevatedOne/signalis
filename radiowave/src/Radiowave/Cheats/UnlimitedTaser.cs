using HarmonyLib;

namespace Radiowave
{
    // Using the stun prod or a flare takes one out of the inventory. While one of them is being used, that removal
    // is skipped.
    internal sealed class UnlimitedTaser : Toggle
    {
        public override string Id => "UnlimitedTaser";
        public override string Name => "Unlimited Taser";
        public override Category Category => Category.Inventory;
        public override string Description => "The stun prod is not used up.";
    }

    internal sealed class UnlimitedFlares : Toggle
    {
        public override string Id => "UnlimitedFlares";
        public override string Name => "Unlimited Flares";
        public override Category Category => Category.Inventory;
        public override string Description => "Signal flares are not used up.";
    }

    [HarmonyPatch]
    internal static class ConsumablePatches
    {
        private static readonly UnlimitedTaser Taser = CheatList.Get<UnlimitedTaser>();
        private static readonly UnlimitedFlares Flares = CheatList.Get<UnlimitedFlares>();
        private static int keep;

        [HarmonyPatch(typeof(PlayerAttack), nameof(PlayerAttack.useTaser)), HarmonyPrefix]
        private static void UseTaserBefore(out bool __state) => Enter(Taser.On, out __state);
        [HarmonyPatch(typeof(PlayerAttack), nameof(PlayerAttack.useTaser)), HarmonyFinalizer]
        private static void UseTaserAfter(bool __state) => Leave(__state);

        [HarmonyPatch(typeof(PlayerAttack), nameof(PlayerAttack.Taser)), HarmonyPrefix]
        private static void TaserBefore(out bool __state) => Enter(Taser.On, out __state);
        [HarmonyPatch(typeof(PlayerAttack), nameof(PlayerAttack.Taser)), HarmonyFinalizer]
        private static void TaserAfter(bool __state) => Leave(__state);

        [HarmonyPatch(typeof(PlayerAttack), nameof(PlayerAttack.useFusee)), HarmonyPrefix]
        private static void UseFuseeBefore(out bool __state) => Enter(Flares.On, out __state);
        [HarmonyPatch(typeof(PlayerAttack), nameof(PlayerAttack.useFusee)), HarmonyFinalizer]
        private static void UseFuseeAfter(bool __state) => Leave(__state);

        [HarmonyPatch(typeof(PlayerAttack), nameof(PlayerAttack.Fusee)), HarmonyPrefix]
        private static void FuseeBefore(out bool __state) => Enter(Flares.On, out __state);
        [HarmonyPatch(typeof(PlayerAttack), nameof(PlayerAttack.Fusee)), HarmonyFinalizer]
        private static void FuseeAfter(bool __state) => Leave(__state);

        private static void Enter(bool on, out bool entered) { entered = on; if (on) keep++; }
        private static void Leave(bool entered) { if (entered && keep > 0) keep--; }

        [HarmonyPatch(typeof(InventoryManager), nameof(InventoryManager.RemoveItem), typeof(AnItem)), HarmonyPrefix]
        private static bool RemoveOne() => keep == 0;

        [HarmonyPatch(typeof(InventoryManager), nameof(InventoryManager.RemoveItem), typeof(AnItem), typeof(int)), HarmonyPrefix]
        private static bool RemoveSome() => keep == 0;
    }
}
