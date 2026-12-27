namespace Radiowave
{
    internal sealed class HealToFull : Button
    {
        public override string Id => "HealToFull";
        public override string Name => "Heal to Full";
        public override Category Category => Category.Player;
        public override string Description => "Restores all health.";
        public override string Caption => "Heal";

        public const int FullHealth = 100;

        protected override string Press()
        {
            PlayerState.hp = FullHealth;
            return "Health restored";
        }
    }
}
