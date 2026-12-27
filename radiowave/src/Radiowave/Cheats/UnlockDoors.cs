using UnityEngine;

namespace Radiowave
{
    internal sealed class UnlockDoors : Button
    {
        public override string Id => "UnlockDoors";
        public override string Name => "Unlock Doors";
        public override Category Category => Category.Game;
        public override string Description => "Unlocks every locked door of the current area.";
        public override string Caption => "Unlock";

        protected override string Press()
        {
            int unlocked = 0;
            foreach (ConnectedDoors door in Object.FindObjectsOfType<ConnectedDoors>())
            {
                if (door == null || !door.locked) continue;
                door.Unlock();
                unlocked++;
            }
            return unlocked == 1 ? "1 door unlocked" : $"{unlocked} doors unlocked";
        }
    }
}
