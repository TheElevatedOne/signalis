using UnityEngine;

namespace Radiowave
{
    // The game's own "ghost" switch: enemies don't wake up, and those that chase the player go back to sleep. The game
    // leaves an enemy alone that is already attacking; those are sent back to chasing, which ends the same way.
    internal sealed class Invisible : Toggle
    {
        public override string Id => "Invisible";
        public override string Name => "Invisible";
        public override Category Category => Category.Player;
        public override string Description => "Enemies ignore you.";

        private float nextLook;

        protected override void Active()
        {
            global::Cheats.ghost = true;
            if (Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 0.25f;
            foreach (EnemyController enemy in Object.FindObjectsOfType<EnemyController>())
                if (enemy != null && enemy.state == EnemyController.enemystate.attack) enemy.state = EnemyController.enemystate.pursuit;
        }

        protected override void Disabled() => global::Cheats.ghost = false;
    }
}
