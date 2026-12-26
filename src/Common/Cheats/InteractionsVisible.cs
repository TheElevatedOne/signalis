using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Radiowave
{
    // The game only shows what can be used when the player stands next to it and faces it. This marks everything
    // that can be used in the room, all the time.
    internal sealed class InteractionsVisible : Toggle
    {
        public override string Id => "InteractionsVisible";
        public override string Name => "Interactions Always Visible";
        public override Category Category => Category.Game;
        public override string Description => "Marks everything you can look at, take or use.";

        private readonly List<Interaction> found = new List<Interaction>();
        private float nextSearch;
        private GUIStyle style;

        // Markers on screen right now (for the self-test).
        public int Shown { get; private set; }

        protected override void Active()
        {
            if (Time.unscaledTime < nextSearch) return;
            nextSearch = Time.unscaledTime + 0.5f;
            found.Clear();
            foreach (Interaction interaction in Object.FindObjectsOfType<Interaction>())
                if (interaction != null && interaction.isActiveAndEnabled && interaction.type != Interaction.interType.none) found.Add(interaction);
        }

        protected override void Disabled() { found.Clear(); Shown = 0; }

        // Called from OnGUI.
        public void Draw()
        {
            Shown = 0;
            if (!On || !Game.Playing || found.Count == 0) return;
            Camera camera = PlayerState.cameraMain;
            if (camera == null) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box) { fontSize = 11, alignment = TextAnchor.MiddleCenter };
                style.normal.textColor = Color.white;
            }
            foreach (Interaction interaction in found)
            {
                if (interaction == null || !interaction.isActiveAndEnabled) continue;
                Transform point = interaction.pointOfInterest != null ? interaction.pointOfInterest : interaction.transform;
                Vector3 view = camera.WorldToViewportPoint(point.position);
                if (view.z <= 0f || view.x < 0f || view.x > 1f || view.y < 0f || view.y > 1f) continue;
                string text = Label(interaction.type);
                float width = 14f + 7f * text.Length;
                GUI.Box(new Rect(view.x * Screen.width - width / 2f, (1f - view.y) * Screen.height - 10f, width, 20f), text, style);
                Shown++;
            }
        }

        private static string Label(Interaction.interType type)
        {
            switch (type)
            {
                case Interaction.interType.inspect: return "look";
                case Interaction.interType.take: return "take";
                case Interaction.interType.open: return "open";
                case Interaction.interType.move: return "move";
                default: return "use";
            }
        }
    }

    // A door shows its sign (open, locked, broken) while the player is in reach of it. With the cheat on, the sign
    // believes that all the time.
    internal sealed class DoorInteractionsVisible : Toggle
    {
        public override string Id => "DoorInteractionsVisible";
        public override string Name => "Door Interactions Always Visible";
        public override Category Category => Category.Game;
        public override string Description => "Door signs show from anywhere in the room.";
    }

    [HarmonyPatch(typeof(DoorInteractionPopup), nameof(DoorInteractionPopup.Update))]
    internal static class DoorPopupPatch
    {
        private static readonly DoorInteractionsVisible Cheat = CheatList.Get<DoorInteractionsVisible>();

        private static void Prefix(DoorInteractionPopup __instance, out Interaction __state)
        {
            __state = null;
            if (!Cheat.On || __instance == null) return;
            InteractiveLockSingle doorLock = __instance.door;
            Doorway_Double doorway = doorLock != null ? doorLock.door : null;
            Interaction interaction = doorway != null ? doorway.inter : null;
            if (interaction == null || interaction.inRange) return;
            interaction.inRange = true;
            __state = interaction;
        }

        private static void Finalizer(Interaction __state)
        {
            if (__state != null) __state.inRange = false;
        }
    }
}
