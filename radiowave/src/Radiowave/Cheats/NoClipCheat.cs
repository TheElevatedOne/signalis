namespace Radiowave
{
    // The game's own noclip: the player's collider is switched off.
    internal sealed class NoClipCheat : Toggle
    {
        public override string Id => "NoClip";
        public override string Name => "Noclip";
        public override Category Category => Category.Player;
        public override string Description => "Walk through walls and doors.";

        protected override void Active() { if (!global::Cheats.noclip && NoClip.instance != null) NoClip.set(true); }
        protected override void Disabled() { if (NoClip.instance != null) NoClip.set(false); }
    }
}
