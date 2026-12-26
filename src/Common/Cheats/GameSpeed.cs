using UnityEngine;

namespace Radiowave
{
    // The game itself only ever sets the time scale to 0 (paused, inventory) and back to 1.
    internal sealed class GameSpeed : Toggle
    {
        public override string Id => "GameSpeed";
        public override string Name => "Game Speed";
        public override Category Category => Category.Game;
        public override string Description => "Runs the game slower or faster.";

        public Setting<float> Speed;
        private float applied = 1f;

        public override void Bind(Host host)
        {
            base.Bind(host);
            Speed = host.Bind("Values", "GameSpeed", 2f, "Speed of the game while \"Game Speed\" is on (1 is normal).", 0.1f, 20f);
        }

        protected override void Active()
        {
            float now = Time.timeScale;
            if (now <= 0f || Mathf.Approximately(now, Speed.Value)) return;      // paused, or already set
            if (Mathf.Approximately(now, 1f) || Mathf.Approximately(now, applied)) { Time.timeScale = Speed.Value; applied = Speed.Value; }
        }

        protected override void Disabled()
        {
            if (Time.timeScale > 0f && Mathf.Approximately(Time.timeScale, applied)) Time.timeScale = 1f;
            applied = 1f;
        }

        // Loading screens and the title run at normal speed.
        public override void LevelLeft()
        {
            base.LevelLeft();
            if (Time.timeScale > 0f && Mathf.Approximately(Time.timeScale, applied)) Time.timeScale = 1f;
            applied = 1f;
        }

        public override void DrawOptions()
        {
            float value = Ui.Slider("Speed", Speed.Value, 0.1f, 20f, "0.0x");
            Speed.Value = value < 1f ? Mathf.Round(value * 10f) / 10f : Mathf.Round(value * 2f) / 2f;
        }
    }
}
