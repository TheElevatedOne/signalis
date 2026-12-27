using MenuModule;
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

        public override void Bind()
        {
            base.Bind();
            Speed = Settings.Bind("Values", "GameSpeed", 2f, "Speed of the game while \"Game Speed\" is on (1 is normal).", 0.1f, 20f);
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

        // The speeds of the slider: tenths below normal speed, halves above it.
        private static readonly float[] Speeds = MakeSpeeds();

        private static float[] MakeSpeeds()
        {
            var speeds = new System.Collections.Generic.List<float>();
            for (int i = 1; i < 10; i++) speeds.Add(i / 10f);
            for (int i = 2; i <= 40; i++) speeds.Add(i / 2f);
            return speeds.ToArray();
        }

        private static int Nearest(float speed)
        {
            int best = 0;
            for (int i = 1; i < Speeds.Length; i++) if (Mathf.Abs(Speeds[i] - speed) < Mathf.Abs(Speeds[best] - speed)) best = i;
            return best;
        }

        private static float At(float index) => Speeds[Mathf.Clamp(Mathf.RoundToInt(index), 0, Speeds.Length - 1)];

        public override void Rows(ModPage page, string section)
        {
            base.Rows(page, section);
            page.Slider(section, "Speed", "Speed of the game while Game Speed is on. 1.0x is normal.", 0f, Speeds.Length - 1, 1f,
                () => Nearest(Speed.Value), index => Speed.Value = At(index), index => At(index).ToString("0.0") + "x");
        }
    }
}
