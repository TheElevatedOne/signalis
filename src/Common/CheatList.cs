
namespace Radiowave
{
    internal static class CheatList
    {
        // In the order of the menu.
        public static readonly Cheat[] All =
        {
            new Immortal(), new Invisible(), new HealToFull(), new NoClipCheat(),
            new UnlimitedAmmo(), new UnlimitedTaser(), new UnlimitedFlares(), new InventorySlots(), new AddItem(),
            new RapidFire(),
            new OneHitKills(), new NoEnemies(), new KillEnemies(),
            new InteractionsVisible(), new DoorInteractionsVisible(), new GameSpeed(), new RevealMap(), new UnlockDoors(),
        };

        public static void Bind(Host host)
        {
            foreach (Cheat cheat in All) cheat.Bind(host);
        }

        public static T Get<T>() where T : Cheat
        {
            foreach (Cheat cheat in All) if (cheat is T found) return found;
            return null;
        }
    }
}
