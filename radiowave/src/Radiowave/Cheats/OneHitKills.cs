using HarmonyLib;

namespace Radiowave
{
    // An enemy that is hit has no health left when the game works out what the hit did to it, and none of the
    // "gets back up" chances the game gives enemies on their first fall.
    internal sealed class OneHitKills : Toggle
    {
        public override string Id => "OneHitKills";
        public override string Name => "One-Hit Kills";
        public override Category Category => Category.Enemies;
        public override string Description => "Any hit brings an enemy down.";
    }

    [HarmonyPatch]
    internal static class OneHitKillsPatches
    {
        private static readonly OneHitKills Cheat = CheatList.Get<OneHitKills>();

        [HarmonyPatch(typeof(EnemyController), nameof(EnemyController.TakeDamage), new System.Type[0]), HarmonyPrefix]
        private static void Hit(EnemyController __instance) => Apply(__instance);

        [HarmonyPatch(typeof(EnemyController), nameof(EnemyController.TakeDamage), typeof(float), typeof(float), typeof(float), typeof(bool)), HarmonyPrefix]
        private static void HitWithChances(EnemyController __instance) => Apply(__instance);

        private static void Apply(EnemyController enemy)
        {
            if (!Cheat.On || enemy == null) return;
            Hitbox hitbox = enemy.hitbox;
            if (hitbox != null && hitbox.HP > 0) hitbox.HP = 0;
            enemy.revives = 0;
        }
    }
}
