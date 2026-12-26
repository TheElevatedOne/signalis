using UnityEngine;

namespace Radiowave
{
    // What the cheats need to know about the state of the game.
    internal static class Game
    {
        // A level with the player in it is loaded (not the title screen or a loading screen).
        public static bool InLevel
        {
            get
            {
                try { return PlayerState.player != null && PlayerState.gameState != PlayerState.gameStates.loading; }
                catch { return false; }
            }
        }

        // The player walks around: no menu, cutscene or dialogue.
        public static bool Playing => InLevel && PlayerState.gameState == PlayerState.gameStates.play;
    }
}
