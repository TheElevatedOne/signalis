using UnityEngine;

namespace Radiowave
{
    internal sealed class KillEnemies : Button
    {
        public override string Id => "KillEnemies";
        public override string Name => "Kill Enemies in Room";
        public override Category Category => Category.Enemies;
        public override string Description => "Brings down every enemy that is active right now.";
        public override string Caption => "Kill";

        protected override string Press()
        {
            int killed = 0;
            foreach (EnemyController enemy in Object.FindObjectsOfType<EnemyController>())
            {
                if (enemy == null || !enemy.isActiveAndEnabled || enemy.state == EnemyController.enemystate.dead) continue;
                enemy.Kill();
                killed++;
            }
            return killed == 1 ? "1 enemy down" : $"{killed} enemies down";
        }
    }
}
