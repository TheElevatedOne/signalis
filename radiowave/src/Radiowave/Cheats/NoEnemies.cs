namespace Radiowave
{
    // The game's own "tourist" switch: rooms don't wake their enemies when you walk in.
    internal sealed class NoEnemies : Toggle
    {
        public override string Id => "NoEnemies";
        public override string Name => "No Enemies";
        public override Category Category => Category.Enemies;
        public override string Description => "Rooms you enter have no enemies in them.";

        protected override void Active() => global::Cheats.tourist = true;
        protected override void Disabled() => global::Cheats.tourist = false;
    }
}
