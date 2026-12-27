namespace Radiowave
{
    // The game's own "hastur" switch: hits on the player are ignored.
    internal sealed class Immortal : Toggle
    {
        public override string Id => "Immortal";
        public override string Name => "Immortal";
        public override Category Category => Category.Player;
        public override string Description => "Enemy attacks do nothing to you.";

        protected override void Active() => global::Cheats.hastur = true;
        protected override void Disabled() => global::Cheats.hastur = false;
    }
}
